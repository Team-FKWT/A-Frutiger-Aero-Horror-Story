using UnityEngine;

// Place beside the object's normal interaction so reading it records the evidence.
public class EvidenceInteraction : MonoBehaviour
{
    [SerializeField] private EvidenceLog log;
    [SerializeField] private EvidenceEntry entry;
    [Tooltip("Optional reader to open this entry immediately when it is examined.")]
    [SerializeField] private EvidenceLogUI reader;

    public void OnInteract(object playerReference)
    {
        if (playerReference is not GameObject || log == null || entry == null) return;
        bool added = log.Collect(entry);
        if (reader != null) reader.OpenEntry(entry);
        else if (added) ScreenMessage.Show("Evidence recorded. Press J to view the log.");
    }
}
