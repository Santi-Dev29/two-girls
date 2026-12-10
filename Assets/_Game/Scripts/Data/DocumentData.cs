using UnityEngine;

namespace TwoGirls.Data
{
    public enum PaperStyle
    {
        Hoja,
        PostIt
    }

    /// <summary>
    /// Un papel que se puede leer en pantalla: notas, post-its, cartas, el calendario, la nota del vecino.
    /// </summary>
    [CreateAssetMenu(menuName = "2 Girls/Documento", fileName = "Doc_Nuevo")]
    public class DocumentData : ScriptableObject
    {
        public string title;

        [TextArea(6, 30)]
        public string body;

        public PaperStyle style = PaperStyle.Hoja;

        [Tooltip("Pista que se descubre al leerlo (opcional).")]
        public ClueData clue;
    }
}
