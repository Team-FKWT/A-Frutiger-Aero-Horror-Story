using UnityEngine;
using UnityEngine.UIElements;

public class MessageAppController : MonoBehaviour
{
    [SerializeField] public Label messageBodyHeader;
    [SerializeField] public Label messageBodySender;
    [SerializeField] public Label messageBodyDate;
    
    void Awake()
    {
        GetComponent<PanelRenderer>().RegisterUIReloadCallback(OnUIReload);
    }

    void OnDestroy()
    {
        GetComponent<PanelRenderer>().UnregisterUIReloadCallback(OnUIReload);
    }

    private void OnUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
    {
        // Locate base elements for message list and body contents
        
    }
}