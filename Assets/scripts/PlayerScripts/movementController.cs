using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

[RequireComponent(typeof(CharacterController))]
public class movementController : MonoBehaviour
{
    public Camera camera;

    private CharacterController controller;

    public float walkspeed = 15f;
    public float sprintSpeed = 22f;
    public float speed;

    public float gravity = 9.8f * 2f; //gravity in normal world, dream may be floaty ~9
    public float jumpHeight = 3f;

    [Header("Realm Movement")]
    [SerializeField] private ProgressionState progressionState;
    private bool doubleJumpUsed;

    [Header("Platforming")]
    [Min(0f)] public float coyoteTime = 0.12f;
    [Min(0f)] public float jumpBufferTime = 0.12f;
    [Min(0.1f)] public float dreamGravityMultiplier = 0.65f;
    private float lastGroundedTime = float.NegativeInfinity;
    private float lastJumpTime = float.NegativeInfinity;
    private bool groundJumpUsed;

    [Header("Slide (Shift + C / Ctrl)")]
    [Min(0.05f)] public float slideDuration = 0.5333333f;
    [Min(0f)] public float slideSpeed = 14f;
    [Min(0f)] public float traversalCooldown = 0.35f;
    public bool IsSliding => traversing;
    private bool traversing;
    private float traversalElapsed;
    private float nextTraversalTime;
    private Vector3 traversalDirection;


    public Transform groundDetect;
    public float groundDistance = 0.4f;
    public LayerMask groundMask;

    private Vector3 velocity;
    private bool onGround;

    public float detectionLevel = 0;

    public bool isDetected = false;

    public float crouchHeight = 1f;
    public float crouchSpeed = 6f;
    public float crouchTransitionSpeed = 10f;

    private CapsuleCollider capsule;
    private float standHeight;
    private Vector3 standCenter;
    private float capsuleStandHeight;
    private Vector3 capsuleStandCenter;
    private Vector3 cameraStandPosition;
    private float currentHeight;
    public bool crouching;

    public LayerMask interactableMask;
    private const float InteractDistance = 5.0f;

    public GameObject pausePanel;

    //check if in dream or not, changes ur moveset
    // this is a property (not a field) so it re-checks the current realm every time it's read
    public bool inDream => (progressionState != null ? progressionState : ProgressionState.Instance) is ProgressionState state
        && state.CurrentRealm == Realm.Dream;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (speed <= 0f)
        {
            speed = walkspeed;
        }

        standHeight = controller.height;
        standCenter = controller.center;
        currentHeight = standHeight;

        // Optional extra capsule collider, kept in sync with the controller.
        capsule = GetComponent<CapsuleCollider>();
        if (capsule != null)
        {
            capsuleStandHeight = capsule.height;
            capsuleStandCenter = capsule.center;
        }

        crouchHeight = Mathf.Clamp(crouchHeight, controller.radius * 2f, standHeight);

        StartCoroutine(ResetDetection());

        if (camera == null)
        {
            camera = GetComponentInChildren<Camera>();
        }
        if (camera != null)
        {
            cameraStandPosition = camera.transform.localPosition;
        }
    }

    void Update()
    {
        if (!controller.enabled || Time.timeScale == 0f) return;
        bool acceptsInput = !TextInputGuard.IsTyping && Cursor.lockState == CursorLockMode.Locked;
        Keyboard keyboard = Keyboard.current;
        if (acceptsInput && keyboard != null && keyboard.escapeKey.wasPressedThisFrame && pausePanel != null)
        {
            pausePanel.SetActive(true);
            return;
        }

        onGround = controller.isGrounded;
        if (groundDetect != null && groundMask.value != 0 && velocity.y <= 0f)
            onGround |= Physics.CheckSphere(groundDetect.position, groundDistance,
                groundMask, QueryTriggerInteraction.Ignore);

        if (onGround && velocity.y <= 0f)
        {
            velocity.y = -2f;
            lastGroundedTime = Time.time;
            doubleJumpUsed = false;
            groundJumpUsed = false;
        }

        Vector2 input = Vector2.zero;
        bool wantsSprint = false;
        bool wantsCrouch = false;
        bool pressedCrouch = false;
        if (acceptsInput && keyboard != null)
        {
            if (keyboard.eKey.wasPressedThisFrame) CastInteract();
            input.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
            input.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
            wantsCrouch = keyboard.leftCtrlKey.isPressed || keyboard.cKey.isPressed;
            pressedCrouch = keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.cKey.wasPressedThisFrame;
            wantsSprint = keyboard.leftShiftKey.isPressed;
            if (keyboard.spaceKey.wasPressedThisFrame) lastJumpTime = Time.time;
        }
        else lastJumpTime = float.NegativeInfinity;

        if (traversing && !acceptsInput) EndTraversal();
        if (acceptsInput && !traversing && pressedCrouch && wantsSprint && input.y > 0f
            && onGround && velocity.y <= 0f && Time.time >= nextTraversalTime)
        {
            traversing = true;
            traversalElapsed = 0f;
            traversalDirection = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        }

        crouching = traversing || wantsCrouch || (currentHeight < standHeight - 0.01f && !CanStand());
        if (!traversing && !crouching && Time.time - lastJumpTime <= jumpBufferTime)
        {
            bool groundJump = !groundJumpUsed && Time.time - lastGroundedTime <= coyoteTime;
            if (groundJump || (inDream && !onGround && !doubleJumpUsed))
            {
                velocity.y = Mathf.Sqrt(jumpHeight * 2f * EffectiveGravity);
                if (!groundJump) doubleJumpUsed = true;
                groundJumpUsed = true;
                lastGroundedTime = float.NegativeInfinity;
                lastJumpTime = float.NegativeInfinity;
            }
        }

        UpdateCrouchHeight();

        input = Vector2.ClampMagnitude(input, 1f);
        Vector3 move = transform.right * input.x + transform.forward * input.y;
        velocity.y -= EffectiveGravity * Time.deltaTime;
        float movementSpeed = speed;

        if (crouching)
        {
            movementSpeed = crouchSpeed;
        }
        else if (wantsSprint && input.sqrMagnitude > 0f)
        {
            movementSpeed = sprintSpeed;
        }

        if (traversing)
        {
            float duration = Mathf.Max(0.05f, slideDuration);
            float progress = Mathf.Clamp01(traversalElapsed / duration);
            move = traversalDirection;
            movementSpeed = Mathf.Lerp(slideSpeed, crouchSpeed, progress);
            traversalElapsed += Time.deltaTime;
        }

        CollisionFlags collisions =
            controller.Move((move * movementSpeed + velocity) * Time.deltaTime);

        if (traversing && (traversalElapsed >= Mathf.Max(0.05f, slideDuration)
            || (collisions & CollisionFlags.Sides) != 0 || !controller.isGrounded))
            EndTraversal();

        if ((collisions & CollisionFlags.Above) != 0 && velocity.y > 0f)
        {
            velocity.y = 0f;
        }
    }

    private float EffectiveGravity => Mathf.Max(0.01f, gravity * (inDream ? dreamGravityMultiplier : 1f));

    private void EndTraversal()
    {
        traversing = false;
        nextTraversalTime = Time.time + traversalCooldown;
    }

    private void OnDisable()
    {
        EndTraversal();
        lastJumpTime = lastGroundedTime = float.NegativeInfinity;
        velocity = Vector3.zero;
    }

    // Test only the space above the current capsule, ignoring the player's own colliders.
    bool CanStand()
    {
        float radius = controller.radius * 0.95f;
        Vector3 bottom = transform.position + standCenter + Vector3.down * (standHeight * 0.5f - controller.radius);
        Vector3 start = bottom + Vector3.up * (currentHeight - controller.radius * 2f + controller.skinWidth);
        Vector3 top = bottom + Vector3.up * (standHeight - controller.radius * 2f + controller.skinWidth);

        foreach (Collider hit in Physics.OverlapCapsule(start, top, radius, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(transform))
            {
                return false;
            }
        }
        return true;
    }

    // Shrinks the capsule from the top so the feet stay planted, and lowers the camera with it.
    void UpdateCrouchHeight()
    {
        float targetHeight = crouching ? crouchHeight : standHeight;
        currentHeight = Mathf.MoveTowards(currentHeight, targetHeight,
            crouchTransitionSpeed * Time.deltaTime);

        float drop = standHeight - currentHeight;
        controller.height = currentHeight;
        controller.center = standCenter + Vector3.down * (drop * 0.5f);

        if (capsule != null)
        {
            capsule.height = capsuleStandHeight - drop;
            capsule.center = capsuleStandCenter + Vector3.down * (drop * 0.5f);
        }

        if (camera != null)
        {
            camera.transform.localPosition = cameraStandPosition + Vector3.down * drop;
        }
    }

    IEnumerator ResetDetection()
    {
        while (true)
        {
            if (!isDetected)
            {
                detectionLevel -= 2;
                detectionLevel = Mathf.Clamp(detectionLevel, 0, 100);
            }
            else
            {
                isDetected = false;
            }
            yield return new WaitForSeconds(0.5f);
        }
    }
    void CastInteract()
    {
        if (camera == null)
            return;

        Ray ray = camera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        RaycastHit hitData;

        // Imported doors can have their collider on a child or on the Default layer.
        // Only the first solid surface under the crosshair can be a door target.
        bool hitSurface = Physics.Raycast(ray, out RaycastHit surface, InteractDistance, ~0, QueryTriggerInteraction.Ignore);
        if (hitSurface)
        {
            DoorController door = surface.collider.GetComponentInParent<DoorController>();
            if (door)
            {
                door.OnInteract(gameObject);
                return;
            }
            InteractiveDoor legacyDoor = surface.collider.GetComponentInParent<InteractiveDoor>();
            if (legacyDoor)
            {
                legacyDoor.OnInteract(gameObject);
                return;
            }
        }

        if (Physics.Raycast(
            ray,
            out hitData,
            InteractDistance,
            interactableMask))
        {
            // Some doors (like the S2 office doors) use a separate trigger on the
            // Interactable layer whose doorObject points at a model elsewhere.
            // Those still open here, unless a solid wall sits in front of the trigger.
            DoorController triggerDoor = hitData.collider.GetComponentInParent<DoorController>();
            if (triggerDoor)
            {
                if (!IsBlockedBySurface(hitSurface, surface, hitData, triggerDoor))
                    triggerDoor.OnInteract(gameObject);
                return;
            }
            // Legacy doors are only opened through the solid-surface check above.
            if (hitData.collider.GetComponentInParent<InteractiveDoor>()) return;
            Debug.Log("Interacting with: " + hitData.transform.name);

            hitData.transform.SendMessage(
                "OnInteract",
                gameObject,
                SendMessageOptions.DontRequireReceiver
            );
        }
    }

    // True when something solid (that isn't part of the door itself) is clearly
    // in front of a door's interact trigger, such as a wall between player and door.
    bool IsBlockedBySurface(bool hitSurface, RaycastHit surface, RaycastHit trigger, DoorController door)
    {
        if (!hitSurface) return false;
        // The door's own model (or a piece of it) counts as part of the door.
        if (door.doorObject != null && surface.collider.transform.IsChildOf(door.doorObject.transform))
            return false;
        // Triggers usually sit inside the door panel, so allow a little overlap.
        const float doorThickness = 0.25f;
        return surface.distance + doorThickness < trigger.distance;
    }
}