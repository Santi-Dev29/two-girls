using System;
using System.Collections.Generic;
using UnityEngine;

namespace TwoGirls.Core
{
    /// <summary>
    /// Cualquier sistema que necesite frenar al jugador (una hoja abierta, la computadora,
    /// un diálogo, una cinemática) pide un "lock" con su propia referencia y lo suelta al terminar.
    /// Mientras haya al menos un lock, el jugador no se mueve ni interactúa.
    /// </summary>
    public static class PlayerControlLock
    {
        static readonly HashSet<object> owners = new HashSet<object>();
        static readonly HashSet<object> cursorOwners = new HashSet<object>();

        public static bool IsLocked => owners.Count > 0;

        /// <summary>Frame en el que cambió el estado. Sirve para que la misma tecla no abra y cierre a la vez.</summary>
        public static int LastChangeFrame { get; private set; } = -1;

        public static event Action<bool> Changed;

        public static void Lock(object owner, bool showCursor = true)
        {
            if (owner == null) return;
            bool changed = owners.Add(owner);
            if (showCursor) cursorOwners.Add(owner);
            if (changed) Apply();
        }

        public static void Unlock(object owner)
        {
            if (owner == null) return;
            cursorOwners.Remove(owner);
            if (owners.Remove(owner)) Apply();
        }

        public static void Refresh() => ApplyCursor();

        static void Apply()
        {
            LastChangeFrame = Time.frameCount;
            ApplyCursor();
            Changed?.Invoke(IsLocked);
        }

        static void ApplyCursor()
        {
            bool free = cursorOwners.Count > 0;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            owners.Clear();
            cursorOwners.Clear();
            Changed = null;
            LastChangeFrame = -1;
        }
    }
}
