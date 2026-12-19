using UnityEngine;

/**
 * Opens and closes extra door pieces together with a DoorController's main Door Object.
 * Use it for doors made of more than one panel (like a double sliding glass door):
 * put it on the same object as the DoorController and list the other panels.
 * Whenever the main Door Object hides (door open) or shows (door closed), the extra
 * panels do the same.
 */
public class DoorExtraPanels : MonoBehaviour
{
    [Tooltip("The DoorController whose Door Object the extra panels follow. Leave empty to use the one on this object.")]
    [SerializeField] private DoorController door;

    [Tooltip("Other door pieces that should open and close with the main Door Object.")]
    [SerializeField] private GameObject[] extraPanels;

    private void Awake()
    {
        if (door == null) door = GetComponent<DoorController>();
    }

    private void LateUpdate()
    {
        if (door == null || door.doorObject == null) return;
        bool closed = door.doorObject.activeSelf;
        foreach (GameObject panel in extraPanels)
        {
            if (panel != null && panel.activeSelf != closed)
                panel.SetActive(closed);
        }
    }
}