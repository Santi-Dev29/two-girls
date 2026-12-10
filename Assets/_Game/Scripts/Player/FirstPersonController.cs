using TwoGirls.Audio;
using TwoGirls.Core;
using TwoGirls.Data;
using UnityEngine;

namespace TwoGirls.Player
{
    /// <summary>
    /// Controlador en primera persona: caminar, correr suave, agacharse, mirar con el mouse
    /// y cabeceo al caminar. El GameObject raíz está a la altura de los pies.
    /// Jerarquía esperada: Player (este script + CharacterController) > CameraPivot > Camera.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] Transform cameraPivot;
        [SerializeField] Camera playerCamera;

        [Header("Movimiento")]
        [SerializeField] float walkSpeed = 2.2f;
        [SerializeField] float runSpeed = 3.6f;
        [SerializeField] float crouchSpeed = 1.2f;
        [SerializeField] float acceleration = 12f;
        [SerializeField] float gravity = -15f;

        [Header("Mirar")]
        [SerializeField] float mouseSensitivity = 2f;
        [SerializeField] float maxPitch = 85f;
        [SerializeField] bool invertY = false;

        [Header("Agacharse")]
        [SerializeField] float standHeight = 1.75f;
        [SerializeField] float crouchHeight = 1.1f;
        [SerializeField] float crouchTransitionSpeed = 6f;
        [SerializeField] float eyeOffsetFromTop = 0.12f;

        [Header("Cabeceo al caminar")]
        [SerializeField] float bobFrequency = 1.8f;
        [SerializeField] float bobVertical = 0.035f;
        [SerializeField] float bobHorizontal = 0.02f;

        CharacterController controller;
        float yaw;
        float pitch;
        Vector3 planarVelocity;
        float verticalVelocity;
        float currentHeight;
        float bobTimer;
        int lastStep;
        Vector3 bobOffset;

        public Camera Camera => playerCamera;
        public bool IsCrouching { get; private set; }

        /// <summary>Usado por el constructor de la escena de prototipo.</summary>
        public void Configure(Transform pivot, Camera cam)
        {
            cameraPivot = pivot;
            playerCamera = cam;
        }

        /// <summary>Mueve al jugador de golpe (por ejemplo, después de un fundido a negro).</summary>
        public void Teleport(Vector3 position, float newYaw)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            yaw = newYaw;
            pitch = 0f;
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
        }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
            currentHeight = standHeight;
            ApplyHeight();
        }

        void Start()
        {
            PlayerControlLock.Refresh();
        }

        void Update()
        {
            bool locked = PlayerControlLock.IsLocked;

            // En el editor, Esc suelta el mouse: con un clic se vuelve a capturar.
            if (!locked && Cursor.lockState != CursorLockMode.Locked && GameInput.ClickPressed)
                PlayerControlLock.Refresh();

            UpdateLook(locked ? Vector2.zero : GameInput.Look);
            UpdateCrouch(!locked && GameInput.CrouchHeld);
            UpdateMovement(locked ? Vector2.zero : GameInput.Move, !locked && GameInput.RunHeld);
            UpdateHeadBob();
        }

        void UpdateLook(Vector2 look)
        {
            yaw += look.x * mouseSensitivity;
            pitch -= look.y * mouseSensitivity * (invertY ? -1f : 1f);
            pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);

            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void UpdateCrouch(bool wantsCrouch)
        {
            if (wantsCrouch) IsCrouching = true;
            else if (IsCrouching && CanStandUp()) IsCrouching = false;

            float target = IsCrouching ? crouchHeight : standHeight;
            currentHeight = Mathf.MoveTowards(currentHeight, target, crouchTransitionSpeed * Time.deltaTime);
            ApplyHeight();
        }

        bool CanStandUp()
        {
            float distance = standHeight - currentHeight;
            if (distance <= 0.01f) return true;
            float radius = controller.radius * 0.9f;
            Vector3 origin = transform.position + Vector3.up * (currentHeight - radius);
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, distance, ~0, QueryTriggerInteraction.Ignore);
        }

        void ApplyHeight()
        {
            controller.height = currentHeight;
            controller.center = new Vector3(0f, currentHeight * 0.5f, 0f);
            if (cameraPivot != null)
                cameraPivot.localPosition = new Vector3(0f, currentHeight - eyeOffsetFromTop, 0f);
        }

        void UpdateMovement(Vector2 input, bool run)
        {
            float speed = IsCrouching ? crouchSpeed : (run ? runSpeed : walkSpeed);
            Vector3 desired = (transform.right * input.x + transform.forward * input.y) * speed;
            planarVelocity = Vector3.MoveTowards(planarVelocity, desired, acceleration * Time.deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;

            controller.Move((planarVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        void UpdateHeadBob()
        {
            if (playerCamera == null) return;

            Vector3 v = controller.velocity;
            float planarSpeed = new Vector3(v.x, 0f, v.z).magnitude;

            Vector3 target = Vector3.zero;
            if (controller.isGrounded && planarSpeed > 0.1f)
            {
                bobTimer += Time.deltaTime * bobFrequency * (planarSpeed / walkSpeed);
                float phase = bobTimer * Mathf.PI * 2f;

                // Un paso cada vez que la cabeza llega a su punto más bajo (una vez por ciclo del Sin).
                int step = Mathf.FloorToInt(bobTimer + 0.25f);
                if (step != lastStep)
                {
                    lastStep = step;
                    float volume = planarSpeed > walkSpeed * 1.2f ? 0.9f : (planarSpeed < walkSpeed * 0.8f ? 0.35f : 0.6f);
                    SoundManager.Play(SoundId.Footstep, volume, Random.Range(0.9f, 1.1f));
                }
                target = new Vector3(Mathf.Cos(phase * 0.5f) * bobHorizontal, Mathf.Sin(phase) * bobVertical, 0f);
            }

            bobOffset = Vector3.Lerp(bobOffset, target, 10f * Time.deltaTime);
            playerCamera.transform.localPosition = bobOffset;
        }
    }
}
