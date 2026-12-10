using TwoGirls.Audio;
using TwoGirls.Data;
using UnityEngine;

namespace TwoGirls.Interaction
{
    /// <summary>Prende y apaga un grupo de luces. Sirve también de base para el apagón.</summary>
    public class LightSwitchInteractable : Interactable
    {
        [SerializeField] Light[] lights;
        [SerializeField] bool isOn = true;
        [SerializeField] string onPrompt = "Apagar la luz";
        [SerializeField] string offPrompt = "Prender la luz";

        public bool IsOn => isOn;

        public override string Prompt => isOn ? onPrompt : offPrompt;

        public void Configure(Light[] targets, string promptWhenOn, string promptWhenOff)
        {
            lights = targets;
            onPrompt = promptWhenOn;
            offPrompt = promptWhenOff;
        }

        protected override void OnInteract(PlayerInteractor who)
        {
            SoundManager.PlayAt(SoundId.Click, transform.position);
            SetOn(!isOn);
        }

        public void SetOn(bool value)
        {
            isOn = value;
            if (lights == null) return;
            foreach (var l in lights)
                if (l != null) l.enabled = isOn;
        }
    }
}
