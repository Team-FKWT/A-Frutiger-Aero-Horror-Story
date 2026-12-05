using UnityEngine;

public class DoorController : PuzzleActor
{
    // Instance field to track door state
    [SerializeField] public bool isLocked = false;
    [SerializeField] public bool isOpen = false;
    
    [Header("Audio Settings")]
    [Tooltip("Drag your door opening sound clip here.")]
    public AudioClip openSound;
    [Tooltip("Optional: Drag your door closing sound clip here.")]
    public AudioClip closeSound;
    [Range(0f, 1f)] public float soundVolume = 0.7f;
    private AudioSource audioSource;
    
    // Reference to GameObject to disable
    // TODO actually rotate/move the door
    [SerializeField] public GameObject doorObject;
    private Renderer[] doorRenderers;
    private Collider[] doorColliders;
    
    void Awake()
    {
        // DoorController should be applied to the parent object of the door itself, if the door itself has the 
        // script, adjust the references
        if (doorObject == gameObject)
        {
            doorRenderers = GetComponentsInChildren<Renderer>(true);
            doorColliders = GetComponentsInChildren<Collider>(true);
        }
        // Set up AudioSource
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (doorObject == null) return;
        // Keep this controller alive when the door mesh is on this same object.
        // Disabling the whole object would prevent it from closing again.
        if (doorObject == gameObject)
        {
            foreach (var visual in doorRenderers) visual.enabled = !isOpen;
            foreach (var collider in doorColliders) collider.enabled = !isOpen;
            return;
        }
        // If door is supposed to be open and object is still active...
        if (isOpen && doorObject.activeSelf)
        {
            // Play open sound
            if (openSound)
                audioSource.PlayOneShot(openSound, soundVolume);
            // This is where the door would get opened
            doorObject.SetActive(false);
        }
        // If door is supposed to be closed and object is inactive
        else if (!isOpen && !doorObject.activeSelf)
        {
            // Play close sound
            if (closeSound)
            {
                audioSource.PlayOneShot(closeSound, soundVolume);
            }
            doorObject.SetActive(true);
        }
    }
    // All Interactable-layer objects should implement OnInteract() to handle user interaction.
    public void OnInteract(object playerReference)
    {
        if (isLocked)
        {
            ScreenMessage.Show("This door is locked.");
            return;
        }
        isOpen = !isOpen;
    }
    
    // Method to unlock door for lock mechanisms to manipulate
    public void UnlockDoor()
    {
        isLocked = false;
    }

    public void LockDoor()
    {
        isLocked = true;
    }
    
    // Implement OnSolve() so doors can be unlocked by puzzles
    public override void OnSolve()
    {
        isLocked = false;
    }
}
