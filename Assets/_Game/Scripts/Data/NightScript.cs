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

        [Header("Escena 7: El amanecer")]
        public List<DialogueLine> dawn = new List<DialogueLine>();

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
    }
}
