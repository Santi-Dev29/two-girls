using TwoGirls.Audio;
using TwoGirls.Data;
using UnityEngine;

namespace TwoGirls.Interaction
{
    /// <summary>
    /// Puerta con bisagra. Este script va en el pivote (el borde de la bisagra) y la hoja es un hijo.
    /// Se abre siempre hacia el lado contrario al jugador.
    /// </summary>
    public class DoorInteractable : Interactable
    {
        [SerializeField] float openAngle = 95f;
        [SerializeField] float speed = 4f;
        [SerializeField] bool locked;
        [SerializeField] string lockedMessage = "Está cerrada con llave.";

        Quaternion closedRotation;
        float currentAngle;
        float targetAngle;

        public bool IsOpen => !Mathf.Approximately(targetAngle, 0f);
        public bool IsLocked => locked;

        public override string Prompt => locked ? "Cerrada con llave" : (IsOpen ? "Cerrar" : "Abrir");

        public void Configure(bool startLocked) => locked = startLocked;

        public void SetLocked(bool value) => locked = value;

        void Awake()
        {
            closedRotation = transform.localRotation;
        }

        protected override void OnInteract(PlayerInteractor who)
        {
            if (locked)
            {
                SoundManager.PlayAt(SoundId.Click, transform.position, 0.6f, 0.7f); // picaporte trabado
                if (TwoGirls.UI.ScreenMessage.Instance != null) TwoGirls.UI.ScreenMessage.Instance.Show(lockedMessage, 2.5f);
                return;
            }

            if (IsOpen) Close();
            else OpenAwayFrom(who.transform.position);
        }

        /// <summary>Abre la puerta hacia el lado contrario a "position" (por ejemplo, la posición del jugador).</summary>
        public void OpenAwayFrom(Vector3 position)
        {
            // Rotar +Y lleva el extremo libre hacia -forward: si "position" está del lado +forward, abre hacia el otro lado.
            float side = Vector3.Dot(transform.forward, position - transform.position);
            targetAngle = side > 0f ? openAngle : -openAngle;
            SoundManager.PlayAt(SoundId.DoorOpen, transform.position, 1f, Random.Range(0.9f, 1.05f));
        }

        public void Close()
        {
            if (!IsOpen) return;
            targetAngle = 0f;
            SoundManager.PlayAt(SoundId.DoorClose, transform.position);
        }

        void Update()
        {
            if (Mathf.Approximately(currentAngle, targetAngle)) return;
            currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, openAngle * speed * Time.deltaTime);
            transform.localRotation = closedRotation * Quaternion.Euler(0f, currentAngle, 0f);
        }
    }
}
