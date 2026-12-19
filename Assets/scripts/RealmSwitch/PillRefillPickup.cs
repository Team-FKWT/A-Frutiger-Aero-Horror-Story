using UnityEngine;
using UnityEngine.UIElements;

/// A single-use Hypnosom bottle that restores the total to ten doses.
public class PillRefillPickup : MonoBehaviour
{
    [SerializeField] private string pickupId = "S3_DreamRoute2_HypnosomRefill";
    [SerializeField] private movementController player;
    [Tooltip("Keep this document on a separate object so confirmation survives collection.")]
    [SerializeField] private UIDocument refillUI;

    private VisualElement uiRoot;
    private VisualElement prompt;
    private VisualElement confirmation;
    private bool collected;

    private void OnEnable()
    {
        if (ProgressionState.Instance != null && ProgressionState.Instance.IsPuzzleSolved(pickupId))
            gameObject.SetActive(false);
    }

    private void Update()
    {
        BindUI();
        if (prompt == null) return;

        bool aimedAtBottle = false;
        if (player != null && player.isActiveAndEnabled && player.camera != null &&
            !TextInputGuard.IsTyping && Time.timeScale > 0f)
        {
            Ray ray = player.camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            aimedAtBottle = Physics.Raycast(ray, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.gameObject == gameObject;
        }

        prompt.style.display = aimedAtBottle ? DisplayStyle.Flex : DisplayStyle.None;
    }

    // Called by the same E-key raycast as the clinic's PillBottle.
    public void OnInteract(object playerReference)
    {
        ProgressionState state = ProgressionState.Instance;
        if (collected || state == null || state.IsPuzzleSolved(pickupId)) return;

        collected = true;
        state.SetPills(10);
        state.MarkPuzzleSolved(pickupId);

        BindUI();
        if (confirmation != null)
        {
            confirmation.style.display = DisplayStyle.Flex;
            VisualElement message = confirmation;
            message.schedule.Execute(() => message.style.display = DisplayStyle.None).StartingIn(3500);
        }
        gameObject.SetActive(false);
    }

    private void BindUI()
    {
        VisualElement root = refillUI != null ? refillUI.rootVisualElement : null;
        if (root == uiRoot) return;

        uiRoot = root;
        prompt = root?.Q<VisualElement>("RefillPrompt");
        confirmation = root?.Q<VisualElement>("RefillConfirmation");
        if (root != null) root.pickingMode = PickingMode.Ignore;
    }

    private void OnDisable()
    {
        if (prompt != null) prompt.style.display = DisplayStyle.None;
    }
}
