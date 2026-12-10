using TwoGirls.Data;
using UnityEngine;

namespace TwoGirls.Night
{
    /// <summary>
    /// Va en un objeto de la casa que muestra un dato que no siempre está (por ejemplo, una
    /// de las dos versiones del post-it). Si en esta partida el dato no está en juego, el objeto desaparece.
    /// </summary>
    public class ClueAvailability : MonoBehaviour
    {
        [SerializeField] ClueData clue;

        public void Configure(ClueData data) => clue = data;

        void Start()
        {
            // Start corre después de que NightDirector hizo el sorteo en su Awake.
            if (!NightRun.IsClueAvailable(clue)) gameObject.SetActive(false);
        }
    }
}
