using UnityEngine;
using UnityEngine.UIElements;

public class MessageAppController : MonoBehaviour
{
    // Fields in 
    [SerializeField] private VisualElement messageBody;
    [SerializeField] private VisualElement messageList;
    [SerializeField] private Label alertBar;

    private VisualTreeAsset messageTemplate;
    
    
    public enum AlertStatus
    {
        Warning,
        Alarm,
        Clear,
        Disabled
    }
    
    void Awake()
    {
        GetComponent<PanelRenderer>().RegisterUIReloadCallback(OnUIReload);
        // TODO remove
        // SendMessage("ALERT<Floor_2>", "autoalert", "autoalert@internal.mullerin.com", "5:12pm", "4/19/2007 at 5:12pm", "================\n  AUTOMATED ALERT\n================\n\nDETECTED MOTION IN Floor_2 DURING ALERTING PERIOD\n\nThis message was sent as part of your alert parameters. No further action is required. ");
    }

    void OnDestroy()
    {
        GetComponent<PanelRenderer>().UnregisterUIReloadCallback(OnUIReload);
    }

    private void OnUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
    {
        // Locate base elements for message list and body contents
        messageBody= root.Q<VisualElement>("MessageBody");
        messageList = root.Q<Label>("Messages");
        alertBar = root.Q<Label>("AlertBar");
    }

    public void SetAlertStatus(AlertStatus status)
    {
        switch (status)
        {
            case AlertStatus.Alarm:
                alertBar.style.backgroundColor = Color.red;
                alertBar.text = "STATUS: ALARM";
                break;
            case AlertStatus.Warning:
                alertBar.style.backgroundColor = Color.yellow;
                alertBar.text = "STATUS: Warning";
                break;
            case AlertStatus.Clear:
                alertBar.style.backgroundColor = new Color(142, 142, 142);
                alertBar.text = "STATUS: No Alert";
                break;
            case AlertStatus.Disabled:
                alertBar.style.backgroundColor = Color.cadetBlue;
                alertBar.text = "STATUS: DISABLED";
                break;
        }
    }

    public void SendMessage(string name, string sender, string senderAddr, string time, string date, string body)
    {
        var msgContainer = messageTemplate.Instantiate();
        var messageElement = msgContainer.Q<MessageElement>();
        messageList.Add(messageElement);
        messageElement.Init(name, sender, senderAddr, time, date, body, messageBody);
    }
}