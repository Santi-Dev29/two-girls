using System;
using System.Collections;
using System.Collections.Generic;
using TwoGirls.Audio;
using TwoGirls.Core;
using TwoGirls.Data;
using TwoGirls.Interaction;
using TwoGirls.Player;
using TwoGirls.UI;
using UnityEngine;

namespace TwoGirls.Night
{
    /// <summary>
    /// El "director" de la noche: lleva las 8 escenas en orden, el reloj, las acciones de cada ronda,
    /// los eventos de cierre, lo que hacen las Sofías solas, y decide qué pasa cuando hablás con una.
    /// Todo el flujo está en RunNight(), leído de arriba a abajo. F2 salta a la escena siguiente.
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
        [SerializeField] Transform buzoGrisArrivalPoint;     // cocina
        [SerializeField] Transform mantaDoorPoint;           // galería, del otro lado de la puerta
        [SerializeField] Transform buzoGrisRoomPoint;        // dormitorio
        [SerializeField] Transform mantaRoomPoint;           // cuarto de huéspedes
        [SerializeField] Transform playerAfterConfrontPoint; // pasillo
        [Tooltip("Dónde puede aparecer la Sofía que sale de su cuarto en el apagón.")]
        [SerializeField] Transform[] outsideRoomPoints;

        [Header("Puertas y luz")]
        [SerializeField] DoorInteractable frontDoor;
        [SerializeField] DoorInteractable buzoGrisRoomDoor;
        [SerializeField] DoorInteractable mantaRoomDoor;
        [SerializeField] LightSwitchInteractable breaker;

        public NightPhase Phase { get; private set; }

        /// <summary>Acciones que quedan en la ronda actual. -1 fuera de las rondas.</summary>
        public int ActionsLeft { get; private set; } = -1;

        bool InRound => Phase == NightPhase.PrimeraRonda || Phase == NightPhase.SegundaRonda || Phase == NightPhase.UltimaHora;

        bool arrivalTalkDone;
        bool confrontationDone;
        SofiaId? recallTalkedTo;
        SofiaCharacter missingSofia;
        bool missingFound;
        bool skipRequested;
        bool busy; // hay una charla guionada en curso
        DawnChoice? choice;
        readonly Dictionary<SofiaId, TestData> requests = new Dictionary<SofiaId, TestData>();

        static readonly Dictionary<NightPhase, string> Clock = new Dictionary<NightPhase, string>
        {
            { NightPhase.Llegada, "21:40" },
            { NightPhase.SegundoGolpe, "21:52" },
            { NightPhase.Recordar, "22:30" },
            { NightPhase.PrimeraRonda, "00:10" },
            { NightPhase.Apagon, "02:15" },
            { NightPhase.SegundaRonda, "03:20" },
            { NightPhase.UltimaHora, "05:10" },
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
            { NightPhase.UltimaHora, "7. La última hora" },
            { NightPhase.Amanecer, "8. El amanecer" },
        };

        NightScript Script => config.script;

        /// <summary>Usado por el constructor de la escena de prototipo para conectar todo.</summary>
        public void Configure(NightConfig nightConfig, SofiaCharacter buzoGris, SofiaCharacter manta,
            FirstPersonController playerController, Flashlight playerFlashlight,
            Transform arrival, Transform doorPoint, Transform buzoRoom, Transform mantaRoom, Transform afterConfront,
            Transform[] outsidePoints,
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
            outsideRoomPoints = outsidePoints;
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

        void Start()
        {
            StartCoroutine(RunNight());
            StartCoroutine(AmbientLoop());
        }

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
            yield return Closing(NightPhase.Llegada); // golpean la puerta

            // 2. El segundo golpe: aparece la otra Sofía en la galería.
            EnterPhase(NightPhase.SegundoGolpe);
            if (frontDoor != null) frontDoor.Close();
            sofiaManta.gameObject.SetActive(true);
            sofiaManta.MoveTo(mantaDoorPoint);
            yield return WaitUntilOrSkip(() => confrontationDone && !busy);

            // Fundido: cada una a su cuarto, y el jugador al pasillo.
            yield return FadeOut();
            sofiaBuzoGris.MoveTo(buzoGrisRoomPoint);
            sofiaManta.MoveTo(mantaRoomPoint);
            CloseAllDoors();
            if (player != null && playerAfterConfrontPoint != null)
                player.Teleport(playerAfterConfrontPoint.position, playerAfterConfrontPoint.eulerAngles.y);
            yield return FadeIn();
            yield return Closing(NightPhase.SegundoGolpe); // te gritan las dos a la vez

            // 3. Recordar: investigar la casa. Termina con el tiempo, con varios datos, o si le hablás a una.
            EnterPhase(NightPhase.Recordar);
            ShowMessage(Script.recallMessage, 6f);
            float recallEnd = Time.time + config.recallMaxSeconds;
            yield return WaitUntilOrSkip(() => recallTalkedTo.HasValue || Time.time >= recallEnd ||
                (config.cluesToEndRecall > 0 && ClueLog.Found.Count >= config.cluesToEndRecall));
            yield return WaitUntilIdle();
            yield return Closing(NightPhase.Recordar); // suena el teléfono

            // 4. Primera ronda
            StartRound(NightPhase.PrimeraRonda, config.round1Actions);
            yield return PlayLines(Script.startQuestioning);
            if (recallTalkedTo.HasValue && DialogueScreen.Instance != null) DialogueScreen.Instance.OpenQuestions(recallTalkedTo.Value);
            yield return WaitRoundOver();
            EndRound();
            yield return Closing(NightPhase.PrimeraRonda); // rasguños en la ventana

            // 5. El apagón: al tablero del galpón. Al volver, una Sofía no está en su cuarto.
            EnterPhase(NightPhase.Apagon);
            SoundManager.Play(SoundId.PowerCut);
            if (breaker != null) breaker.SetOn(false);
            if (flashlight != null) flashlight.SetOn(true);
            ShowMessage(Script.blackoutMessage, 6f);
            yield return WaitUntilOrSkip(() => breaker == null || breaker.IsOn);
            if (breaker != null) breaker.SetOn(true);

            missingSofia = UnityEngine.Random.value < 0.5f ? sofiaBuzoGris : sofiaManta;
            missingFound = false;
            var missingDoor = missingSofia == sofiaBuzoGris ? buzoGrisRoomDoor : mantaRoomDoor;
            if (missingDoor != null) missingDoor.OpenAwayFrom(playerAfterConfrontPoint != null ? playerAfterConfrontPoint.position : Vector3.zero);
            if (outsideRoomPoints != null && outsideRoomPoints.Length > 0)
                missingSofia.MoveTo(outsideRoomPoints[UnityEngine.Random.Range(0, outsideRoomPoints.Length)]);
            SoundManager.Play(SoundId.Sting, 0.8f);
            ShowMessage(Script.missingMessage, 6f);
            yield return WaitUntilOrSkip(() => missingFound && !busy);

            yield return FadeOut();
            missingSofia.MoveTo(missingSofia == sofiaBuzoGris ? buzoGrisRoomPoint : mantaRoomPoint);
            CloseAllDoors();
            missingSofia = null;
            yield return FadeIn();
            yield return Closing(NightPhase.Apagon);

            // 6. Segunda ronda: ahora ellas también te piden cosas.
            StartRound(NightPhase.SegundaRonda, config.round2Actions);
            StartCoroutine(AssignRequests());
            yield return WaitRoundOver();
            EndRound();
            requests.Clear();
            yield return Closing(NightPhase.SegundaRonda); // audio de WhatsApp

            // 7. La última hora: pocas acciones, última chance.
            StartRound(NightPhase.UltimaHora, config.lastHourActions);
            yield return WaitRoundOver();
            EndRound();
            yield return Closing(NightPhase.UltimaHora); // pasos en el techo, para la lluvia

            // 8. El amanecer: decidir.
            EnterPhase(NightPhase.Amanecer);
            SoundManager.Play(SoundId.Sting, 0.5f, 0.8f);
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
                    recallTalkedTo = sofia.Id; // termina la escena y arranca la primera ronda con ella
                    break;

                case NightPhase.Apagon:
                    if (sofia == missingSofia && !missingFound)
                        StartCoroutine(Talk(Script.foundOutsideRoom, () => missingFound = true));
                    else
                        StartCoroutine(Talk(Script.duringBlackout, null));
                    break;

                case NightPhase.PrimeraRonda:
                case NightPhase.SegundaRonda:
                case NightPhase.UltimaHora:
                    if (ActionsLeft > 0 && DialogueScreen.Instance != null) DialogueScreen.Instance.OpenQuestions(sofia.Id);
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

        IEnumerator WaitRoundOver() => WaitUntilOrSkip(() => ActionsLeft <= 0 && !DialogueIsOpen());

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

        // ───────────────────────────── Las Sofías solas ─────────────────────────────

        /// <summary>Entre acciones, de vez en cuando una Sofía hace algo: llama, golpea, llora...</summary>
        IEnumerator AmbientLoop()
        {
            var lines = Script.ambient;
            while (true)
            {
                float wait = UnityEngine.Random.Range(config.ambientEverySeconds.x, Mathf.Max(config.ambientEverySeconds.x, config.ambientEverySeconds.y));
                yield return new WaitForSeconds(wait);

                bool active = InRound || Phase == NightPhase.Recordar;
                if (!active || lines == null || lines.Count == 0 || PlayerControlLock.IsLocked || busy) continue;

                var who = UnityEngine.Random.value < 0.5f ? SofiaId.BuzoGris : SofiaId.Manta;
                string line = lines[UnityEngine.Random.Range(0, lines.Count)].Replace("{nombre}", Script.NameOf(who));
                ShowMessage(line, 4f);
                PlayAmbientSound(line, who);
            }
        }

        /// <summary>Si la línea habla de golpes o rasguños, que también se escuche, desde donde está ella.</summary>
        void PlayAmbientSound(string line, SofiaId who)
        {
            string lower = line.ToLowerInvariant();
            SoundId id = SoundId.None;
            if (lower.Contains("golpe")) id = SoundId.Knock;
            else if (lower.Contains("rasgu") || lower.Contains("araña")) id = SoundId.Scratch;
            else if (lower.Contains("pasos") || lower.Contains("camina")) id = SoundId.Footstep;
            if (id == SoundId.None) return;

            var sofia = who == SofiaId.BuzoGris ? sofiaBuzoGris : sofiaManta;
            if (sofia != null) SoundManager.PlayAt(id, sofia.transform.position, 0.8f);
            else SoundManager.Play(id, 0.5f);
        }

        /// <summary>Segunda ronda: cada Sofía pide algo. Si se lo das, gasta una acción pero puede dejar escapar un detalle.</summary>
        IEnumerator AssignRequests()
        {
            var pool = config.tests.FindAll(t => t != null && t.isRequest);
            if (pool.Count == 0) yield break;

            foreach (var who in new[] { SofiaId.BuzoGris, SofiaId.Manta })
            {
                yield return new WaitForSeconds(UnityEngine.Random.Range(8f, 20f));
                if (Phase != NightPhase.SegundaRonda) yield break;
                var request = pool[UnityEngine.Random.Range(0, pool.Count)];
                requests[who] = request;
                var caller = who == SofiaId.BuzoGris ? sofiaBuzoGris : sofiaManta;
                if (caller != null) SoundManager.PlayAt(SoundId.Knock, caller.transform.position, 0.8f);
                ShowMessage($"{Script.NameOf(who)} golpea la puerta: \"{request.requestCall}\"", 5f);
            }
        }

        public bool HasRequest(SofiaId who, TestData t) => requests.TryGetValue(who, out var r) && r == t;

        public void ClearRequest(SofiaId who, TestData t)
        {
            if (HasRequest(who, t)) requests.Remove(who);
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

        /// <summary>El evento con el que termina una escena: mensaje, líneas y, a veces, un dato.</summary>
        IEnumerator Closing(NightPhase phase)
        {
            var closing = Script.GetClosing(phase);
            if (closing == null) yield break;
            SoundManager.Play(closing.sound);
            if (closing.stopsRain && SoundManager.Instance != null) SoundManager.Instance.SetRain(false);
            ShowMessage(closing.message, 5f);
            if (closing.clueGiven != null) ClueLog.Discover(closing.clueGiven);
            if (closing.lines != null && closing.lines.Count > 0)
            {
                yield return new WaitForSeconds(1.5f);
                yield return PlayLines(closing.lines);
            }
            else
            {
                yield return new WaitForSeconds(2.5f);
            }
        }

        void CloseAllDoors()
        {
            if (frontDoor != null) frontDoor.Close();
            if (buzoGrisRoomDoor != null) buzoGrisRoomDoor.Close();
            if (mantaRoomDoor != null) mantaRoomDoor.Close();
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

        /// <summary>Espera a que no haya ninguna pantalla abierta (hoja, computadora, libreta, charla).</summary>
        IEnumerator WaitUntilIdle()
        {
            while (PlayerControlLock.IsLocked || busy) yield return null;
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
