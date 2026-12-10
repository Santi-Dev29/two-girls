using System.Collections;
using TwoGirls.Data;
using UnityEngine;

namespace TwoGirls.Audio
{
    /// <summary>
    /// Reproduce todos los sonidos. Uso desde cualquier script:
    ///   SoundManager.Play(SoundId.Knock);                 // sonido "en la cabeza"
    ///   SoundManager.PlayAt(SoundId.DoorOpen, posicion);  // sonido 3D en un lugar
    /// También maneja la lluvia de fondo y los relámpagos con trueno.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        [SerializeField] SoundBank bank;
        [SerializeField] Light lightningLight;
        [SerializeField] float rainVolume = 0.35f;
        [SerializeField] Vector2 thunderEverySeconds = new Vector2(18f, 40f);

        AudioSource rainSource;
        AudioSource uiSource;
        float rainTarget;
        float lightningBaseIntensity;

        public bool IsRaining => rainTarget > 0f;

        public void Configure(SoundBank soundBank, Light lightning)
        {
            bank = soundBank;
            lightningLight = lightning;
        }

        void Awake()
        {
            Instance = this;

            rainSource = gameObject.AddComponent<AudioSource>();
            rainSource.loop = true;
            rainSource.playOnAwake = false;
            rainSource.clip = Clip(SoundId.Rain, out _);
            rainSource.volume = 0f;

            uiSource = gameObject.AddComponent<AudioSource>();
            uiSource.playOnAwake = false;

            if (lightningLight != null) lightningBaseIntensity = lightningLight.intensity;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            SetRain(true);
            StartCoroutine(StormLoop());
        }

        void Update()
        {
            rainSource.volume = Mathf.MoveTowards(rainSource.volume, rainTarget, Time.deltaTime * 0.3f);
        }

        // ───────────── API ─────────────

        public static void Play(SoundId id, float volume = 1f, float pitch = 1f)
        {
            if (Instance == null || id == SoundId.None) return;
            var clip = Instance.Clip(id, out float baseVolume);
            if (clip == null) return;
            if (Mathf.Approximately(pitch, 1f))
            {
                Instance.uiSource.PlayOneShot(clip, volume * baseVolume);
                return;
            }
            // Con otro tono usamos una fuente aparte, para no cambiarle el tono a lo que ya suena.
            var go = new GameObject("Sonido_" + id);
            go.transform.SetParent(Instance.transform);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume * baseVolume;
            src.pitch = pitch;
            src.Play();
            Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }

        public static void PlayAt(SoundId id, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            if (Instance == null || id == SoundId.None) return;
            var clip = Instance.Clip(id, out float baseVolume);
            if (clip == null) return;

            var go = new GameObject("Sonido_" + id);
            go.transform.position = position;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume * baseVolume;
            src.pitch = pitch;
            src.spatialBlend = 1f;
            src.minDistance = 1.5f;
            src.maxDistance = 25f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.Play();
            Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }

        /// <summary>Prende o apaga la lluvia de fondo (con fundido).</summary>
        public void SetRain(bool on)
        {
            rainTarget = on ? rainVolume : 0f;
            if (on && !rainSource.isPlaying) rainSource.Play();
        }

        // ───────────── Tormenta ─────────────

        IEnumerator StormLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(thunderEverySeconds.x, thunderEverySeconds.y));
                if (!IsRaining) continue;

                float distance = Random.Range(0.2f, 1f); // 0 = cerca, 1 = lejos
                if (lightningLight != null) yield return Flash(1f - distance);
                // El trueno llega más tarde cuanto más lejos está el relámpago.
                yield return new WaitForSeconds(distance * 3f);
                Play(SoundId.Thunder, Mathf.Lerp(1f, 0.35f, distance), Random.Range(0.85f, 1.1f));
            }
        }

        IEnumerator Flash(float strength)
        {
            for (int i = 0; i < 2; i++)
            {
                lightningLight.intensity = lightningBaseIntensity + 1.5f * strength;
                yield return new WaitForSeconds(0.06f);
                lightningLight.intensity = lightningBaseIntensity;
                yield return new WaitForSeconds(0.08f);
            }
        }

        AudioClip Clip(SoundId id, out float volume)
        {
            var entry = bank != null ? bank.Find(id) : null;
            volume = entry != null ? entry.volume : 1f;
            if (entry != null && entry.clip != null) return entry.clip;
            return PlaceholderSounds.Get(id);
        }
    }
}
