using TwoGirls.Data;
using TwoGirls.Night;
using UnityEngine;

namespace TwoGirls.Characters
{
    /// <summary>
    /// La parte visual de una Sofía: muestra la venda o el raspón que le tocó en esta partida (ver MarkData).
    /// Los objetos de la venda y el raspón ya existen en el modelo, apagados; acá solo se prenden.
    /// </summary>
    public class SofiaLook : MonoBehaviour
    {
        [SerializeField] SofiaId sofia;
        [SerializeField] GameObject leftBandage;
        [SerializeField] GameObject rightBandage;
        [SerializeField] GameObject cheekScratch;

        public void Configure(SofiaId who, GameObject left, GameObject right, GameObject scratch)
        {
            sofia = who;
            leftBandage = left;
            rightBandage = right;
            cheekScratch = scratch;
        }

        void OnEnable() => NightRun.MarksChanged += Apply;
        void OnDisable() => NightRun.MarksChanged -= Apply;
        void Start() => Apply();

        /// <summary>Para las fotos (y para probar a mano): fuerza una venda y un raspón.</summary>
        public void Show(HandSide bandage, bool scratch)
        {
            if (leftBandage != null) leftBandage.SetActive(bandage == HandSide.Izquierda);
            if (rightBandage != null) rightBandage.SetActive(bandage == HandSide.Derecha);
            if (cheekScratch != null) cheekScratch.SetActive(scratch);
        }

        void Apply()
        {
            if (!NightRun.IsActive) return;
            var mark = NightRun.MarkOf(sofia);
            Show(mark != null ? mark.bandage : HandSide.Ninguna, mark != null && mark.scratchOnCheek);
        }
    }
}
