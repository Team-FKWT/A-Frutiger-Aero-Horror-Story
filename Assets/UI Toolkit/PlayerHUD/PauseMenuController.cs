using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

public class PauseMenuController : MonoBehaviour
{
    private Button exitButton;
    private Button resumeButton;
    
    private movementController movementController;
    private mouseController mouseController;

    [SerializeField] public GameObject loadingScreenPanel;
    [SerializeField] public string introScene;
    
    void Awake()
    {
        GetComponent<PanelRenderer>().RegisterUIReloadCallback(OnUIReload);
    }

    void OnDestroy()
    {
        GetComponent<PanelRenderer>().UnregisterUIReloadCallback(OnUIReload);
    }

    void OnEnable()
    {
        // Take over movement and mouse control
        movementController = gameObject.GetComponentInParent<movementController>();
        mouseController = gameObject.GetComponentInParent<mouseController>();
        movementController.enabled = false;
        mouseController.enabled = false;
        // Enable cursor
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = true;
    }

    private void OnUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
    {
        exitButton = root.Q<Button>("ExitButton");
        resumeButton = root.Q<Button>("ResumeButton");
        // When exit is clicked, load IntroMenu scene
        exitButton.clicked += () =>
        {
            // Clear the carried-over progress so the next run starts fresh (same as pressing M)
            Time.timeScale = 1f;
            if (ProgressionState.Instance != null)
                Destroy(ProgressionState.Instance.gameObject);
            // Tell controller to load the scene
            loadingScreenPanel.GetComponent<LoadingScreenController>().sceneName = introScene;
            loadingScreenPanel.SetActive(true);
            // Check that the specified scene exists
            // if (Application.CanStreamedLevelBeLoaded(introScene))
            //     SceneManager.LoadScene(introScene);
            // else
            //     Debug.Log("Couldn't load intro menu scene (" + introScene + ")");
        };
        // When resume button is clicked, dismiss pause menu
        resumeButton.clicked += () =>
        {
            // Relinquish movement and mouse control
            gameObject.SetActive(false);
            movementController.enabled = true;
            mouseController.enabled = true;
            // Capture cursor
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        };
    }
}
