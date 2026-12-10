using TwoGirls.Data;
using TwoGirls.Interaction;
using UnityEngine;

namespace TwoGirls.Night
{
    /// <summary>
    /// Una de las dos Sofías. Al hablarle, el NightDirector decide qué pasa según la escena
    /// (una charla guionada, o el menú de preguntas en las rondas).
    /// </summary>
    public class SofiaCharacter : Interactable
    {
        [SerializeField] SofiaId id;

        public SofiaId Id => id;

        public override string Prompt
        {
            get
            {
                var script = NightRun.Config != null ? NightRun.Config.script : null;
                return "Hablar con " + (script != null ? script.NameOf(id) : id.ToString());
            }
        }

        public void Configure(SofiaId sofia) => id = sofia;

        protected override void OnInteract(PlayerInteractor who)
        {
            if (NightDirector.Instance != null) NightDirector.Instance.TalkTo(this);
        }

        /// <summary>Mueve a Sofía a un punto (por ejemplo, de la cocina al dormitorio).</summary>
        public void MoveTo(Transform point)
        {
            if (point == null) return;
            transform.SetPositionAndRotation(point.position, point.rotation);
        }
    }
}
