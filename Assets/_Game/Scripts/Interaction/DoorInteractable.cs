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
                if (TwoGirls.UI.ScreenMessage.Instance != null) TwoGirls.UI.ScreenMessage.Instance.Show(lockedMessage, 2.5f);
                return;
            }

            if (IsOpen)
            {
                targetAngle = 0f;
                return;
            }

            // Rotar +Y lleva el extremo libre hacia -forward: si el jugador está del lado +forward, abre hacia el otro lado.
            Vector3 toPlayer = who.transform.position - transform.position;
            float side = Vector3.Dot(transform.forward, toPlayer);
            targetAngle = side > 0f ? openAngle : -openAngle;
        }

        void Update()
        {
            if (Mathf.Approximately(currentAngle, targetAngle)) return;
            currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, openAngle * speed * Time.deltaTime);
            transform.localRotation = closedRotation * Quaternion.Euler(0f, currentAngle, 0f);
        }
    }
}
