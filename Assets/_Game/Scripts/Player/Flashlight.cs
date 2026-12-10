using TwoGirls.Core;
using UnityEngine;

namespace TwoGirls.Player
{
    /// <summary>Linterna en la mano: F para prender y apagar. Va en la cámara.</summary>
    public class Flashlight : MonoBehaviour
    {
        [SerializeField] Light spot;

        public bool IsOn => spot != null && spot.enabled;

        public void Configure(Light light) => spot = light;

        public void SetOn(bool on)
        {
            if (spot != null) spot.enabled = on;
        }

        void Update()
        {
            if (!PlayerControlLock.IsLocked && GameInput.FlashlightPressed) SetOn(!IsOn);
        }
    }
}
