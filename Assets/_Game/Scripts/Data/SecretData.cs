using System;
using System.Collections.Generic;
using UnityEngine;

namespace TwoGirls.Data
{
    [Serializable]
    public class SecretLie
    {
        public QuestionData question;

        [TextArea(2, 5)]
        public string answer;
    }

    /// <summary>
    /// Un secreto humano de la Sofía verdadera (fue a la farmacia, perdió el anillo...).
    /// Le hace mentir en algunas preguntas. Solo se entiende si encontrás la evidencia.
    /// </summary>
    [CreateAssetMenu(menuName = "2 Girls/Secreto de la verdadera", fileName = "Secret_Nuevo")]
    public class SecretData : ScriptableObject
    {
        public string id;
        public string title;

        [TextArea(2, 5)]
        public string explanation;

        [Tooltip("Lo que dice la verdadera en vez de su respuesta normal, por este secreto.")]
        public List<SecretLie> lies = new List<SecretLie>();

        [Tooltip("Datos de la casa que solo aparecen si este secreto está en juego.")]
        public List<ClueData> evidence = new List<ClueData>();
    }
}
