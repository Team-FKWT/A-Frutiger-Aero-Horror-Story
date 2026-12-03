using UnityEngine;

/// Step 1: the reception desk release unlocks the clinic entrance.
public class ClinicDeskButton : MonoBehaviour
{
    public const string PuzzleId = "S1_ReceptionDoor";
    [SerializeField] private DoorController clinicDoor;
    [SerializeField] private Renderer indicator;
    private bool pressed;

    public void Configure(DoorController door, Renderer light)
    {
        clinicDoor = door;
        indicator = light;
    }

    private void Start()
    {
        if (ProgressionState.Instance != null && ProgressionState.Instance.IsPuzzleSolved(PuzzleId))
            ReleaseDoor();
    }

    public void OnInteract(object playerReference)
    {
        if (clinicDoor == null) return;
        if (pressed)
        {
            ScreenMessage.Show("The clinic door is already unlocked.");
            return;
        }
        ReleaseDoor();
        if (ProgressionState.Instance != null)
            ProgressionState.Instance.MarkPuzzleSolved(PuzzleId);
        ScreenMessage.Show("Clinic door unlocked. Press E at the door to open it.");
    }

    private void ReleaseDoor()
    {
        pressed = true;
        clinicDoor.UnlockDoor();
        if (indicator == null) return;
        var properties = new MaterialPropertyBlock();
        indicator.GetPropertyBlock(properties);
        properties.SetColor("_BaseColor", Color.green);
        properties.SetColor("_Color", Color.green);
        indicator.SetPropertyBlock(properties);
    }
}
