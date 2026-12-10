using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TwoGirls.Core
{
    /// <summary>
    /// Punto único de lectura de controles. Funciona con el Input System nuevo
    /// y con el Input Manager viejo, así no importa cómo esté configurado el proyecto.
    /// Si más adelante se quiere usar un archivo .inputactions, solo se cambia esta clase.
    /// </summary>
    public static class GameInput
    {
        // El delta del mouse del Input System viene en píxeles; lo escalamos
        // para que se parezca al eje "Mouse X" del Input Manager viejo.
        const float NewInputMouseScale = 0.1f;

        public static Vector2 Move
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k == null) return Vector2.zero;
                float x = (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f);
                float y = (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f);
#else
                float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
                float y = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
#endif
                return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            }
        }

        public static Vector2 Look
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current;
                return m == null ? Vector2.zero : m.delta.ReadValue() * NewInputMouseScale;
#else
                return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
#endif
            }
        }

        public static bool InteractPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.E);
#endif
            }
        }

        public static bool CancelPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }

        public static bool RunHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
#else
                return Input.GetKey(KeyCode.LeftShift);
#endif
            }
        }

        public static bool CrouchHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && (k.leftCtrlKey.isPressed || k.cKey.isPressed);
#else
                return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
#endif
            }
        }

        public static bool ClickPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(0);
#endif
            }
        }

        static bool KeyDown(
#if ENABLE_INPUT_SYSTEM
            Key key
#else
            KeyCode key
#endif
        )
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
#else
            return Input.GetKeyDown(key);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        /// <summary>F: linterna.</summary>
        public static bool FlashlightPressed => KeyDown(Key.F);
        /// <summary>Tab: libreta.</summary>
        public static bool NotebookPressed => KeyDown(Key.Tab);
        /// <summary>Espacio: seguir un diálogo.</summary>
        public static bool ContinuePressed => KeyDown(Key.Space) || InteractPressed;
        /// <summary>F2: saltar a la escena siguiente (solo para probar).</summary>
        public static bool DebugSkipPressed => KeyDown(Key.F2);
#else
        public static bool FlashlightPressed => KeyDown(KeyCode.F);
        public static bool NotebookPressed => KeyDown(KeyCode.Tab);
        public static bool ContinuePressed => KeyDown(KeyCode.Space) || InteractPressed;
        public static bool DebugSkipPressed => KeyDown(KeyCode.F2);
#endif
    }
}
