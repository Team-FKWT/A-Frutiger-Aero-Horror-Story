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