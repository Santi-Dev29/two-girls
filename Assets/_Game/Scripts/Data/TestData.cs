using System.Collections.Generic;
using UnityEngine;

namespace TwoGirls.Data
{
    /// <summary>
    /// Una prueba física (cebarle un mate con café escondido, pedirle que tararee, llevarla al espejo...).
    /// Se desbloquea igual que una pregunta, gasta una acción, y lo que importa es cómo reacciona.
    /// También sirve para los pedidos de las Sofías (agua, una toalla): marcá "isRequest".
    /// </summary>
    [CreateAssetMenu(menuName = "2 Girls/Prueba", fileName = "Test_Nueva")]
    public class TestData : ScriptableObject
    {
        public string id;

        [TextArea(1, 3)]
        [Tooltip("Lo que hace el jugador. Ej: Cebarle un mate (con café escondido en la yerba)")]
        public string text;

        [Tooltip("Aparece cuando encontrás CUALQUIERA de estos datos. Vacío = disponible desde el principio.")]
        public List<ClueData> unlockedBy = new List<ClueData>();

        [Tooltip("Si pertenece a una pista en capas, solo aparece cuando esa pista está en juego.")]
        public LayeredClueData layer;

        [Header("Reacciones")]
        [TextArea(2, 6)] public string realReaction;
        [TextArea(2, 6)] public string copyReaction;
        [TextArea(2, 6)] public string copyReactionIfFlipped;

        [Header("Prueba en dos pasos (ej: la mano)")]
        [Tooltip("La primera vez las dos reaccionan igual; hay que repetirla en otra ronda para ver la diferencia.")]
        public bool twoSteps;
        [TextArea(2, 6)] public string firstStepReaction;

        [Header("Pedido de Sofía")]
        [Tooltip("Si está marcado, solo aparece cuando esa Sofía lo pidió (segunda ronda).")]
        public bool isRequest;
        [Tooltip("Lo que grita Sofía desde el cuarto al pedirlo.")]
        public string requestCall;
    }
}
