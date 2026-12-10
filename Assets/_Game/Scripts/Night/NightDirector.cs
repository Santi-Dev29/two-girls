using System;
using System.Collections;
using System.Collections.Generic;
using TwoGirls.Core;
using TwoGirls.Data;
using TwoGirls.Interaction;
using TwoGirls.Player;
using TwoGirls.UI;
using UnityEngine;

namespace TwoGirls.Night
{
    public enum NightPhase
    {
        Llegada,        // 1
        SegundoGolpe,   // 2
        Recordar,       // 3
        PrimeraRonda,   // 4
        Apagon,         // 5
        SegundaRonda,   // 6
        Amanecer,       // 7
        Final
    }

    /// <summary>
    /// El "director" de la noche: lleva las 7 escenas en orden, el reloj, las acciones de cada ronda,
    /// y decide qué pasa cuando hablás con una Sofía. Todo el flujo está en RunNight(), leído de arriba a abajo.
    /// F2 salta a la escena siguiente (para probar rápido).
    /// </summary>
    public class NightDirector : MonoBehaviour
    {
        public static NightDirector Instance { get; private set; }

        [SerializeField] NightConfig config;

        [Header("Personajes")]
        [SerializeField] SofiaCharacter sofiaBuzoGris;
        [SerializeField] SofiaCharacter sofiaManta;
        [SerializeField] FirstPersonController player;
        [SerializeField] Flashlight flashlight;

        [Header("Puntos de la casa")]
        [SerializeField] Transform buzoGrisArrivalPoint;   // cocina
        [SerializeField] Transform mantaDoorPoint;         // galería, del otro lado de la puerta
        [SerializeField] Transform buzoGrisRoomPoint;      // dormitorio
        [SerializeField] Transform mantaRoomPoint;         // cuarto de huéspedes
        [SerializeField] Transform playerAfterConfrontPoint; // pasillo

        [Header("Puertas y luz")]
        [SerializeField] DoorInteractable frontDoor;
        [SerializeField] DoorInteractable buzoGrisRoomDoor;
        [SerializeField] DoorInteractable mantaRoomDoor;
        [SerializeField] LightSwitchInteractable breaker;

        public NightPhase Phase { get; private set; }

        /// <summary>Acciones que quedan en la ronda actual. -1 fuera de las rondas.</summary>
        public int ActionsLeft { get; private set; } = -1;

        bool InRound => Phase == NightPhase.PrimeraRonda || Phase == NightPhase.SegundaRonda;

        bool arrivalTalkDone;
        bool confrontationDone;
        bool questioningStarted;
        bool skipRequested;
        bool busy; // hay una charla guionada en curso
        DawnChoice? choice;

        static readonly Dictionary<NightPhase, string> Clock = new Dictionary<NightPhase, string>
        {
            { NightPhase.Llegada, "21:40" },
            { NightPhase.SegundoGolpe, "21:52" },
            { NightPhase.Recordar, "22:30" },
            { NightPhase.PrimeraRonda, "00:10" },
            { NightPhase.Apagon, "02:40" },
            { NightPhase.SegundaRonda, "03:50" },
            { NightPhase.Amanecer, "06:20" },
            { NightPhase.Final, "07:00" },
        };

        static readonly Dictionary<NightPhase, string> Titles = new Dictionary<NightPhase, string>
        {
            { NightPhase.Llegada, "1. La llegada" },
            { NightPhase.SegundoGolpe, "2. El segundo golpe" },
            { NightPhase.Recordar, "3. Recordar" },
            { NightPhase.PrimeraRonda, "4. Primera ronda" },
            { NightPhase.Apagon, "5. El apagón" },
            { NightPhase.SegundaRonda, "6. Segunda ronda" },
            { NightPhase.Amanecer, "7. El amanecer" },
        };

        NightScript Script => config.script;

        /// <summary>Usado por el constructor de la escena de prototipo para conectar todo.</summary>
        public void Configure(NightConfig nightConfig, SofiaCharacter buzoGris, SofiaCharacter manta,
            FirstPersonController playerController, Flashlight playerFlashlight,
            Transform arrival, Transform doorPoint, Transform buzoRoom, Transform mantaRoom, Transform afterConfront,
            DoorInteractable front, DoorInteractable buzoDoor, DoorInteractable mantaDoor, LightSwitchInteractable mainBreaker)
        {
            config = nightConfig;
            sofiaBuzoGris = buzoGris;
            sofiaManta = manta;
            player = playerController;
            flashlight = playerFlashlight;
            buzoGrisArrivalPoint = arrival;
            mantaDoorPoint = doorPoint;
            buzoGrisRoomPoint = buzoRoom;
            mantaRoomPoint = mantaRoom;
            playerAfterConfrontPoint = afterConfront;
            frontDoor = front;
            buzoGrisRoomDoor = buzoDoor;
            mantaRoomDoor = mantaDoor;
            breaker = mainBreaker;
        }

        void Awake()
        {
            Instance = this;
            ClueLog.Clear();
            Notebook.Clear();
            NightRun.Setup(config); // antes de cualquier Start: ClueAvailability lo necesita
        }

        void OnEnable() => ClueLog.Discovered += OnClueFound;

        void OnDisable() => ClueLog.Discovered -= OnClueFound;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start() => StartCoroutine(RunNight());

        void Update()
        {
            if (GameInput.DebugSkipPressed)
            {
                skipRequested = true;
                Debug.Log("[2 Girls] Saltando a la escena siguiente.");
            }
        }

        // ───────────────────────────── La noche, de arriba a abajo ─────────────────────────────

        IEnumerator RunNight()
        {
            // 1. La llegada: Sofía (buzo gris) está en la cocina. Hablale para que empiece todo.
            sofiaManta.gameObject.SetActive(false);
            sofiaBuzoGris.MoveTo(buzoGrisArrivalPoint);
            if (flashlight != null) flashlight.SetOn(false);
            EnterPhase(NightPhase.Llegada);
            yield return WaitUntilOrSkip(() => arrivalTalkDone && !busy);
            yield return WaitSecondsOrSkip(config.secondsUntilKnock);

            // 2. El segundo golpe: aparece la otra Sofía en la galería.
            EnterPhase(NightPhase.SegundoGolpe);
            if (frontDoor != null) frontDoor.Close();
            sofiaManta.gameObject.SetActive(true);
            sofiaManta.MoveTo(mantaDoorPoint);
            ShowMessage(Script.knockMessage, 4f);
            yield return WaitUntilOrSkip(() => confrontationDone && !busy);

            // Fundido: cada una a su cuarto, y el jugador al pasillo.
            yield return FadeOut();
            sofiaBuzoGris.MoveTo(buzoGrisRoomPoint);
            sofiaManta.MoveTo(mantaRoomPoint);
            if (frontDoor != null) frontDoor.Close();
            if (buzoGrisRoomDoor != null) buzoGrisRoomDoor.Close();
            if (mantaRoomDoor != null) mantaRoomDoor.Close();
            if (player != null && playerAfterConfrontPoint != null)
                player.Teleport(playerAfterConfrontPoint.position, playerAfterConfrontPoint.eulerAngles.y);
            yield return FadeIn();

            // 3. Recordar: investigar la casa. Termina cuando le hablás a una de las dos.
            EnterPhase(NightPhase.Recordar);
            ShowMessage(Script.recallMessage, 6f);
            yield return WaitUntilOrSkip(() => questioningStarted);

            // 4. Primera ronda: preguntar con un límite de acciones (empieza al hablarle a una, ver TalkTo).
            if (!InRound) StartRound(NightPhase.PrimeraRonda, config.round1Actions);
            yield return WaitUntilOrSkip(() => ActionsLeft <= 0 && !DialogueIsOpen());
            EndRound();

            // 5. El apagón: hay que ir al tablero del galpón. Al volver, una puerta está abierta.
            EnterPhase(NightPhase.Apagon);
            if (breaker != null) breaker.SetOn(false);
            if (flashlight != null) flashlight.SetOn(true);
            ShowMessage(Script.blackoutMessage, 6f);
            yield return WaitUntilOrSkip(() => breaker == null || breaker.IsOn);
            if (breaker != null) breaker.SetOn(true);
            OpenOneRoomDoor();
            ShowMessage(Script.doorOpenMessage, 5f);

            // 6. Segunda ronda.
            StartRound(NightPhase.SegundaRonda, config.round2Actions);
            yield return WaitUntilOrSkip(() => ActionsLeft <= 0 && !DialogueIsOpen());
            EndRound();

            // 7. El amanecer: decidir.
            EnterPhase(NightPhase.Amanecer);
            yield return PlayLines(Script.dawn);
            choice = null;
            if (DecisionScreen.Instance != null) DecisionScreen.Instance.Open(c => choice = c);
            yield return new WaitUntil(() => choice.HasValue);

            // Final
            Phase = NightPhase.Final;
            yield return FadeOut();
            var ending = Script.GetEnding(EndingFor(choice.Value));
            if (EndingScreen.Instance != null) EndingScreen.Instance.Show(ending);
            yield return FadeIn();
        }

        // ───────────────────────────── Hablar con una Sofía ─────────────────────────────

        /// <summary>Lo llama SofiaCharacter cuando el jugador aprieta E sobre ella.</summary>
        public void TalkTo(SofiaCharacter sofia)
        {
            if (busy || DialogueIsOpen()) return;

            switch (Phase)
            {
                case NightPhase.Llegada:
                    if (sofia.Id == SofiaId.BuzoGris)
                        StartCoroutine(Talk(arrivalTalkDone ? Script.arrivalRepeat : Script.arrival, () => arrivalTalkDone = true));
                    break;

                case NightPhase.SegundoGolpe:
                    if (sofia.Id == SofiaId.Manta)
                        StartCoroutine(Talk(Script.confrontation, () => confrontationDone = true));
                    else
                        StartCoroutine(Talk(Script.goSeeTheDoor, null));
                    break;

                case NightPhase.Recordar:
                    StartCoroutine(Talk(Script.startQuestioning, () =>
                    {
                        questioningStarted = true;
                        StartRound(NightPhase.PrimeraRonda, config.round1Actions);
                        if (DialogueScreen.Instance != null) DialogueScreen.Instance.OpenQuestions(sofia.Id);
                    }));
                    break;

                case NightPhase.PrimeraRonda:
                case NightPhase.SegundaRonda:
                    if (ActionsLeft > 0 && DialogueScreen.Instance != null) DialogueScreen.Instance.OpenQuestions(sofia.Id);
                    break;

                case NightPhase.Apagon:
                    StartCoroutine(Talk(Script.duringBlackout, null));
                    break;
            }
        }

        IEnumerator Talk(List<DialogueLine> lines, Action onDone)
        {
            busy = true;
            yield return PlayLines(lines);
            busy = false;
            onDone?.Invoke();
        }

        /// <summary>Lo llama DialogueScreen al cerrar el menú de preguntas.</summary>
        public void OnConversationClosed()
        {
            if (InRound && ActionsLeft > 0)
                ShowMessage(ActionsLeft == 1 ? "Te queda tiempo para una cosa más." : $"Te quedan {ActionsLeft} acciones.", 2.5f);
        }

        // ───────────────────────────── Acciones ─────────────────────────────

        void StartRound(NightPhase phase, int actions)
        {
            ActionsLeft = Mathf.Max(1, actions);
            EnterPhase(phase);
            if (NightHUD.Instance != null) NightHUD.Instance.SetActions(ActionsLeft);
        }

        void EndRound()
        {
            ActionsLeft = -1;
            if (NightHUD.Instance != null) NightHUD.Instance.SetActions(-1);
        }

        /// <summary>Gasta una acción. Fuera de las rondas es gratis (devuelve true).</summary>
        public bool TrySpendAction()
        {
            if (!InRound) return true;
            if (ActionsLeft <= 0) return false;
            ActionsLeft--;
            if (NightHUD.Instance != null) NightHUD.Instance.SetActions(ActionsLeft);
            return true;
        }

        void OnClueFound(ClueData clue)
        {
            // Durante las rondas, salir a investigar también lleva tiempo.
            if (InRound && ActionsLeft > 0 && TrySpendAction())
                ShowMessage("Buscar eso te llevó tiempo.", 2.5f);
        }

        // ───────────────────────────── Ayudas ─────────────────────────────

        void EnterPhase(NightPhase phase)
        {
            Phase = phase;
            skipRequested = false;
            if (NightHUD.Instance == null) return;
            NightHUD.Instance.SetClock(Clock[phase]);
            if (Titles.TryGetValue(phase, out var title)) NightHUD.Instance.ShowTitle(title, Clock[phase]);
        }

        void OpenOneRoomDoor()
        {
            var door = UnityEngine.Random.value < 0.5f ? buzoGrisRoomDoor : mantaRoomDoor;
            if (door != null) door.OpenAwayFrom(playerAfterConfrontPoint != null ? playerAfterConfrontPoint.position : Vector3.zero);
        }

        EndingType EndingFor(DawnChoice c)
        {
            switch (c)
            {
                case DawnChoice.EcharBuzoGris:
                    return NightRun.Copy == SofiaId.BuzoGris ? EndingType.LaManana : EndingType.LaQueSeQuedo;
                case DawnChoice.EcharManta:
                    return NightRun.Copy == SofiaId.Manta ? EndingType.LaManana : EndingType.LaQueSeQuedo;
                case DawnChoice.EcharAmbas:
                    return EndingType.Nadie;
                default:
                    return EndingType.LasDos;
            }
        }

        static bool DialogueIsOpen() => DialogueScreen.Instance != null && DialogueScreen.Instance.IsOpen;

        static void ShowMessage(string text, float seconds)
        {
            if (!string.IsNullOrEmpty(text) && ScreenMessage.Instance != null) ScreenMessage.Instance.Show(text, seconds);
        }

        IEnumerator PlayLines(List<DialogueLine> lines)
        {
            if (DialogueScreen.Instance != null) yield return DialogueScreen.Instance.PlayLines(lines);
        }

        IEnumerator FadeOut()
        {
            if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeOut(1f);
        }

        IEnumerator FadeIn()
        {
            if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeIn(1f);
        }

        IEnumerator WaitUntilOrSkip(Func<bool> condition)
        {
            while (!condition())
            {
                if (skipRequested && !busy && !DialogueIsOpen())
                {
                    skipRequested = false;
                    yield break;
                }
                yield return null;
            }
        }

        IEnumerator WaitSecondsOrSkip(float seconds)
        {
            float end = Time.time + seconds;
            yield return WaitUntilOrSkip(() => Time.time >= end);
        }
    }
}
