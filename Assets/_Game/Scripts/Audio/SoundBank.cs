using System;
using System.Collections.Generic;
using TwoGirls.Data;
using UnityEngine;

namespace TwoGirls.Audio
{
    [Serializable]
    public class SoundEntry
    {
        public SoundId id;
        [Tooltip("Arrastrá acá un sonido real. Si está vacío, se usa uno provisorio generado por código.")]
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    /// <summary>
    /// Qué archivo de audio usa cada sonido. Para reemplazar un sonido provisorio por uno real
    /// (por ejemplo, de freesound.org), agregá una fila con su SoundId y arrastrá el AudioClip.
    /// </summary>
    [CreateAssetMenu(menuName = "2 Girls/Banco de sonidos", fileName = "SoundBank")]
    public class SoundBank : ScriptableObject
    {
        public List<SoundEntry> sounds = new List<SoundEntry>();

        public SoundEntry Find(SoundId id) => sounds.Find(s => s.id == id);
    }
}
