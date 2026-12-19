using UnityEngine;

/**
 * An item the player picks up with E. Picking it up marks a puzzle solved in
 * ProgressionState, optionally gives pills, optionally triggers a PuzzleActor (such as
 * unlocking a DoorController), shows a message, and hides the item. If the puzzle is
 * already solved when the scene loads (for example after a stealth reset), the item
 * starts hidden and the actor is triggered again, so nothing is repeated or farmed.
 * Put this on an object on the Interactable layer with a collider.
 */
public class PuzzlePickup : MonoBehaviour
{
    [Tooltip("Puzzle ID marked solved on pickup, e.g. S2_Override. Also remembers that this item was taken.")]
    [SerializeField] private string puzzleId = "S2_Override";
    [Tooltip("Pills added on pickup (0 for none).")]
    [SerializeField, Min(0)] private int pillsGiven = 0;
    [Tooltip("Optional: triggered on pickup, e.g. a DoorController to unlock.")]
    [SerializeField] private PuzzleActor puzzleActor;
    [SerializeField, TextArea]
    private string pickupMessage =
        "Picked up: Director's elevator override.\nThe office door unlocks from the inside.";

    private void Start()
    {
        // Already picked up before a reload: restore the result quietly (no extra pills).
        if (IsSolved())
        {
            if (puzzleActor != null) puzzleActor.OnSolve();
            gameObject.SetActive(false);
        }
    }

    /**
     * Called by the player's interact raycast (E). Marks the puzzle solved, gives any pills,
     * shows the pickup message and hides the item. Does nothing if the puzzle is already solved.
     * @param playerReference The player that interacted. Not used.
     */
    public void OnInteract(object playerReference)
    {
        if (IsSolved()) return;
        ProgressionState state = ProgressionState.Instance;
        if (state != null)
        {
            state.MarkPuzzleSolved(puzzleId);
            if (pillsGiven > 0) state.AddPills(pillsGiven);
        }
        if (puzzleActor != null) puzzleActor.OnSolve();
        if (!string.IsNullOrEmpty(pickupMessage)) ScreenMessage.Show(pickupMessage);
        gameObject.SetActive(false);
    }

    private bool IsSolved() =>
        ProgressionState.Instance != null && ProgressionState.Instance.IsPuzzleSolved(puzzleId);
}