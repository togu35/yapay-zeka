using UnityEngine;

/// <summary>
/// Oyuncunun hareketi, koşması, ses üretmesi ve etkileşimi.
/// Girişler yalnızca Input System'den (PlayerControls) okunur.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour, IDebuggable
{
    [Header("Hareket")]
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float sprintSpeed = 7f;
    [SerializeField] private float turnSpeed = 720f;     // derece / saniye
    [SerializeField] private float gravity = -20f;

    [Header("Ses (Görev 2 bekçileri duyar)")]
    [Tooltip("Koşarken üretilen sesin yarıçapı (Unity birimi). Sessiz yürürken ses 0'dır.")]
    [SerializeField] private float sprintNoiseRadius = 10f;

    [Header("Etkileşim")]
    [SerializeField] private float interactRadius = 2f;
    [SerializeField] private LayerMask interactMask = ~0;

    [Header("Kamera")]
    [Tooltip("Boş bırakılırsa Main Camera kullanılır. Hareket kameraya göre hesaplanır.")]
    [SerializeField] private Transform cameraTransform;

    private CharacterController controller;
    private PlayerControls controls;
    private float verticalVelocity;
    private readonly Collider[] interactHits = new Collider[16];

    /// <summary>Oyuncu şu anda koşuyor mu (hareket ederken Sprint basılı).</summary>
    public bool IsSprinting { get; private set; }

    /// <summary>Oyuncunun şu anki ses yarıçapı. Hearing bileşeni bunu okur.</summary>
    public float CurrentNoiseRadius => IsSprinting ? sprintNoiseRadius : 0f;

    /// <summary>Kontroller kilitliyse (örneğin bitiş ekranı) oyuncu hareket etmez.</summary>
    public bool InputLocked { get; set; }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        controls = new PlayerControls();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

private void OnEnable()
    {
        if (controls == null) controls = new PlayerControls(); // oyun modunda kod yeniden derlenirse
        controls.Player.Enable();
        controls.Player.Interact.performed += OnInteract;
    }

private void OnDisable()
    {
        if (controls == null) return;
        controls.Player.Interact.performed -= OnInteract;
        controls.Player.Disable();
    }

    private void OnDestroy()
    {
        controls.Dispose();
    }

    private void Update()
    {
        Vector2 input = InputLocked ? Vector2.zero : controls.Player.Move.ReadValue<Vector2>();
        Vector3 move = ToWorldDirection(input);

        bool moving = move.sqrMagnitude > 0.01f;
        IsSprinting = moving && controls.Player.Sprint.IsPressed();
        float speed = IsSprinting ? sprintSpeed : walkSpeed;

        if (moving)
        {
            Quaternion target = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -1f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = move * speed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    /// <summary>2B girişi kameranın baktığı yöne göre yere paralel bir dünya yönüne çevirir.</summary>
    private Vector3 ToWorldDirection(Vector2 input)
    {
        if (input.sqrMagnitude < 0.0001f) return Vector3.zero;

        Vector3 forward = Vector3.forward;
        Vector3 right = Vector3.right;
        if (cameraTransform != null)
        {
            forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        }

        Vector3 dir = forward * input.y + right * input.x;
        return Vector3.ClampMagnitude(dir, 1f);
    }

    private void OnInteract(UnityEngine.InputSystem.InputAction.CallbackContext _)
    {
        if (InputLocked) return;

        int count = Physics.OverlapSphereNonAlloc(transform.position, interactRadius, interactHits, interactMask, QueryTriggerInteraction.Collide);
        IInteractable closest = null;
        float best = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            var interactable = interactHits[i].GetComponentInParent<IInteractable>();
            if (interactable == null || !interactable.CanInteract(gameObject)) continue;

            float d = (interactHits[i].transform.position - transform.position).sqrMagnitude;
            if (d < best) { best = d; closest = interactable; }
        }

        closest?.Interact(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, sprintNoiseRadius);
    }


public void AppendDebugText(System.Text.StringBuilder sb)
    {
        sb.Append(IsSprinting ? "Koşuyor (ses " + sprintNoiseRadius.ToString("0") + ")" : "Sessiz").Append('\n');
    }

    public void DrawDebug(AIDebugDraw draw)
    {
        if (IsSprinting) draw.Circle(transform.position, sprintNoiseRadius, new Color(1f, 0.5f, 0f));
    }
}
