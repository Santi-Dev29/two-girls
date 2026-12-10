using UnityEngine;

namespace TwoGirls.Data
{
    public enum HandSide
    {
        Ninguna,
        Izquierda,
        Derecha
    }

    /// <summary>
    /// Una marca que trae una Sofía esa noche (una venda nueva, un raspón, un arañazo).
    /// En cada partida cada una recibe una marca distinta, sin importar quién es la copia.
    /// Las dos explican su marca, y las dos explicaciones suenan creíbles: la copia vio lo que pasó.
    /// Si la marca tapa un tema (por ejemplo, la venda tapa "mano"), las preguntas y pruebas
    /// de ese tema no sirven con esa Sofía.
    /// </summary>
    [CreateAssetMenu(menuName = "2 Girls/Marca", fileName = "Mark_Nueva")]
    public class MarkData : ScriptableObject
    {
        public string id;

        [TextArea(1, 3)]
        [Tooltip("Lo que ves al mirarla de cerca. Ej: Tiene una venda nueva en la mano izquierda.")]
        public string description;

        [TextArea(2, 4)] public string explanationReal;
        [TextArea(2, 4)] public string explanationCopy;

        [Header("En el modelo")]
        public HandSide bandage;
        public bool scratchOnCheek;

        [Header("Qué tapa")]
        [Tooltip("Tema que esta marca vuelve inútil con esa Sofía (ej: mano). Vacío = no tapa nada.")]
        public string hidesTopic;

        [TextArea(2, 4)]
        [Tooltip("Lo que pasa si le preguntás o probás algo de ese tema.")]
        public string coveredLine;
    }
}
