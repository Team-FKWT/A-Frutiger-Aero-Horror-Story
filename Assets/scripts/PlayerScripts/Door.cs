using UnityEngine;

public class InteractiveDoor : MonoBehaviour
{
    private bool isDoorOpen = false;
    
    private MeshRenderer[] doorVisuals;
    private Collider[] allColliders;

    [Header("Audio Settings")]
    [Tooltip("Drag your door opening sound clip here.")]
    public AudioClip openSound;
    [Tooltip("Optional: Drag your door closing sound clip here.")]
    public AudioClip closeSound;
    [Range(0f, 1f)] public float soundVolume = 0.7f;

    private AudioSource audioSource;

    void Start()
    {
        // Puzzle-controlled doors use the player's aimed interaction and lock state.
        if (GetComponent<DoorController>() != null)
        {
            enabled = false;
            return;
        }
        // Set up AudioSource
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;

        // Grab ALL MeshRenderers on this object and any child objects
        doorVisuals = GetComponentsInChildren<MeshRenderer>();

        // Grab ALL existing Colliders on this object and any child objects
        allColliders = GetComponentsInChildren<Collider>();

        // If the door model didn't come with a collider at all, create one automatically
        if (allColliders.Length == 0)
        {
            BoxCollider newCol = gameObject.AddComponent<BoxCollider>();
            allColliders = new Collider[] { newCol };
        }

    }

    // Uses the same centre-screen E raycast as pickups; no nearby-door polling.
    public void OnInteract(object playerReference)
    {
        if (!enabled || GetComponent<DoorController>() != null) return;
        ToggleDoor();
    }

    void ToggleDoor()
    {
        isDoorOpen = !isDoorOpen;

        // Play open/close sound
        if (isDoorOpen && openSound != null)
        {
            audioSource.PlayOneShot(openSound, soundVolume);
        }
        else if (!isDoorOpen && closeSound != null)
        {
            audioSource.PlayOneShot(closeSound, soundVolume);
        }

        // Hide the door meshes when open, show them when closed
        foreach (MeshRenderer renderer in doorVisuals)
        {
            if (renderer != null)
            {
                renderer.enabled = !isDoorOpen;
            }
        }

        // Disable the colliders completely when open so you can walk right through
        foreach (Collider col in allColliders)
        {
            if (col != null)
            {
                col.enabled = !isDoorOpen;
            }
        }
    }
}
