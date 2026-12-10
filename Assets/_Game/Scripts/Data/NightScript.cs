using System;
using System.Collections.Generic;
using UnityEngine;

namespace TwoGirls.Data
{
    public enum Speaker
    {
        Narrador,
        Vos,
        SofiaBuzoGris,
        SofiaManta
    }

    [Serializable]
    public class DialogueLine
    {
        public Speaker speaker;

        [TextArea(1, 4)]
        public string text;

        public DialogueLine() { }

        public DialogueLine(Speaker who, string line)
        {
            speaker = who;
            text = line;
        }
    }

    public enum EndingType
    {
        LaManana,      // echás a la copia
        LaQueSeQuedo,  // echás a la verdadera
        Nadie,         // echás a las dos
        LasDos         // no echás a ninguna
    }

    [Serializable]
    public class EndingText
    {
        public EndingType type;
        public string title;

        [TextArea(3, 10)]
        public string text;
    }

    /// <summary>El evento con el que termina una escena (el teléfono, los rasguños, el audio...).</summary>
    [Serializable]
    public class PhaseClosing
    {
        public NightPhase phase;

        [TextArea(1, 3)]
        public string message;

        public List<DialogueLine> lines = new List<DialogueLine>();

        [Tooltip("Dato que se anota solo (por ejemplo, el audio de WhatsApp).")]
        public ClueData clueGiven;

        [Tooltip("Sonido que acompaña el evento (golpe, teléfono, rasguños...).")]
        public SoundId sound;

        [Tooltip("Si está tildado, la lluvia para en este evento (el silencio da más miedo).")]
        public bool stopsRain;
    }

    /// <summary>
    /// El guion de la noche: líneas de cada momento, títulos de las escenas y los textos de los finales.
    /// Todo el texto narrativo está acá para poder reescribirlo sin tocar código.
    /// </summary>
    [CreateAssetMenu(menuName = "2 Girls/Guion de la noche", fileName = "Guion_Noche")]
    public class NightScript : ScriptableObject
    {
        [Header("Nombres")]
        public string nameBuzoGris = "Sofía (buzo gris)";
        public string nameManta = "Sofía (manta)";
        public string namePlayer = "Vos";

        [Header("Escena 1: La llegada")]
        public List<DialogueLine> arrival = new List<DialogueLine>();
        public List<DialogueLine> arrivalRepeat = new List<DialogueLine>();

        [Header("Escena 2: El segundo golpe")]
        public string knockMessage = "Golpean la puerta.";
        public List<DialogueLine> goSeeTheDoor = new List<DialogueLine>();
        public List<DialogueLine> confrontation = new List<DialogueLine>();

        [Header("Escena 3: Recordar")]
        public string recallMessage = "Antes de preguntar, recordá.";
        public List<DialogueLine> startQuestioning = new List<DialogueLine>();

        [Header("Escena 5: El apagón")]
        public string blackoutMessage = "Se corta la luz.";
        public List<DialogueLine> duringBlackout = new List<DialogueLine>();
        public string doorOpenMessage = "Una de las puertas está abierta.";

        [Header("Escena 5: la Sofía fuera de su cuarto")]
        [Tooltip("Lo que dice cuando la encontrás fuera del cuarto después del apagón.")]
        public List<DialogueLine> foundOutsideRoom = new List<DialogueLine>();
        public string missingMessage = "La puerta está abierta y adentro no hay nadie.";

        [Header("Escena 8: El amanecer")]
        public List<DialogueLine> dawn = new List<DialogueLine>();

        [Header("Eventos de cierre de cada escena")]
        public List<PhaseClosing> closings = new List<PhaseClosing>();

        [Header("Cosas que hacen solas entre acciones")]
        [Tooltip("Usá {nombre} para el nombre de la Sofía. Ej: {nombre} golpea la puerta.")]
        public List<string> ambient = new List<string>();

        [Header("Probar es acusar")]
        [Tooltip("Lo que dice cuando ya no se deja probar.")]
        public string refusal = "\"No. Basta. No soy un experimento, Gordo.\" Se da vuelta y no te mira más.";
        [Tooltip("Cómo está según el enojo (0, 1, 2, 3...).")]
        public List<string> angerStates = new List<string> { "tranquila", "incómoda", "ofendida", "no te quiere ni mirar" };
        [Tooltip("Lo que se le escapa cuando la atendés (baja el enojo).")]
        public string calmedDown = "Se le afloja un poco la cara.";

        [Header("Finales")]
        public List<EndingText> endings = new List<EndingText>();

        public string NameOf(Speaker s)
        {
            switch (s)
            {
                case Speaker.Vos: return namePlayer;
                case Speaker.SofiaBuzoGris: return nameBuzoGris;
                case Speaker.SofiaManta: return nameManta;
                default: return "";
            }
        }

        public string NameOf(SofiaId id) => id == SofiaId.BuzoGris ? nameBuzoGris : nameManta;

        public EndingText GetEnding(EndingType type) => endings.Find(e => e.type == type);

        public PhaseClosing GetClosing(NightPhase phase) => closings.Find(c => c.phase == phase);
    }
}
