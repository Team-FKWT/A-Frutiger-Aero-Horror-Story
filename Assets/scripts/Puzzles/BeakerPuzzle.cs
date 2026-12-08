using UnityEngine;

public class BeakerPuzzle : MonoBehaviour
{
    [Header("Beaker")]
    [SerializeField, Min(1)] private int bottlesRequired = 3;
    [SerializeField] private Transform carryPoint;
    [SerializeField] private Transform[] bottleSlots = new Transform[3];
    [SerializeField] private PuzzleActor completionActor;
    [SerializeField, TextArea] private string pickupMessage = "Chemical bottle picked up.";
    [SerializeField, TextArea] private string depositMessage = "Bottle added to the beaker.";
    [SerializeField, TextArea] private string completedMessage = "The three chemicals combine into a new concoction.";

    private ChemicalBottle carriedBottle;
    private int depositedBottleCount;
    private bool isComplete;

    public int DepositedBottleCount => depositedBottleCount;
    public bool IsComplete => isComplete;

    private void Awake()
    {
        bottlesRequired = Mathf.Max(1, bottlesRequired);
    }

    public void OnInteract(object playerReference)
    {
        if (isComplete || carriedBottle == null) return;

        if (!TryDepositCarriedBottle())
            ScreenMessage.Show("The beaker has no free space.");
    }

    public bool TryPickUp(ChemicalBottle bottle, GameObject player)
    {
        if (isComplete || carriedBottle != null || depositedBottleCount >= bottlesRequired)
            return false;

        Transform target = carryPoint;
        if (target == null && player != null)
        {
            Camera playerCamera = player.GetComponentInChildren<Camera>();
            target = playerCamera != null ? playerCamera.transform : player.transform;
        }

        if (target == null) return false;

        carriedBottle = bottle;
        bottle.BeginCarry(target);
        ScreenMessage.Show(pickupMessage);
        return true;
    }

    private bool TryDepositCarriedBottle()
    {
        if (carriedBottle == null || depositedBottleCount >= bottlesRequired)
            return false;

        Transform slot = depositedBottleCount < bottleSlots.Length
            ? bottleSlots[depositedBottleCount]
            : transform;
        carriedBottle.PlaceInBeaker(slot);
        depositedBottleCount++;
        carriedBottle = null;

        if (depositedBottleCount >= bottlesRequired)
        {
            isComplete = true;
            if (completionActor != null) completionActor.OnSolve();
            ScreenMessage.Show(completedMessage);
        }
        else
        {
            ScreenMessage.Show(depositMessage);
        }

        return true;
    }

    public void ResetPuzzle()
    {
        if (carriedBottle != null)
        {
            carriedBottle.Drop();
            carriedBottle = null;
        }

        depositedBottleCount = 0;
        isComplete = false;
    }
}

public class ChemicalBottle : MonoBehaviour
{
    [SerializeField] private BeakerPuzzle beaker;
    [SerializeField] private Vector3 carryLocalPosition = new Vector3(0f, -0.15f, 0.6f);
    [SerializeField] private Vector3 carryLocalEulerAngles;

    private Transform originalParent;
    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;
    private Rigidbody body;
    private Collider[] colliders;
    private bool isCarried;
    private bool isDeposited;

    public bool IsCarried => isCarried;
    public bool IsDeposited => isDeposited;

    private void Awake()
    {
        originalParent = transform.parent;
        originalLocalPosition = transform.localPosition;
        originalLocalRotation = transform.localRotation;
        body = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
    }

    public void OnInteract(object playerReference)
    {
        if (isCarried || isDeposited || !(playerReference is GameObject player)) return;

        if (beaker == null) beaker = FindAnyObjectByType<BeakerPuzzle>();
        if (beaker != null) beaker.TryPickUp(this, player);
    }

    public void BeginCarry(Transform carryTransform)
    {
        isCarried = true;
        isDeposited = false;
        SetPhysicsEnabled(false);
        transform.SetParent(carryTransform, false);
        transform.localPosition = carryLocalPosition;
        transform.localRotation = Quaternion.Euler(carryLocalEulerAngles);
    }

    public void PlaceInBeaker(Transform slot)
    {
        isCarried = false;
        isDeposited = true;
        SetPhysicsEnabled(false);
        transform.SetParent(slot, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public void Drop()
    {
        isCarried = false;
        isDeposited = false;
        SetPhysicsEnabled(true);
        transform.SetParent(originalParent, false);
        transform.localPosition = originalLocalPosition;
        transform.localRotation = originalLocalRotation;
    }

    private void SetPhysicsEnabled(bool enabled)
    {
        if (body != null)
        {
            body.isKinematic = !enabled;
            body.detectCollisions = enabled;
        }

        foreach (Collider bottleCollider in colliders)
            bottleCollider.enabled = enabled;
    }
}
