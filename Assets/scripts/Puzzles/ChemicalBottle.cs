using UnityEngine;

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