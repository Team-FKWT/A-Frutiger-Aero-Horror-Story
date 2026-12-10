using UnityEngine.UIElements;

[UxmlElement]
public partial class MessageElement: VisualElement
{
    private Label MessageName => this.Q<Label>("MessageName");
    private Label MessageHint => this.Q<Label>("MessageHint");
    private Label MessageTime => this.Q<Label>("MessageTime");
    private Button MessageButton => this.Q<Button>("Message");

    private string name;
    private string sentDate;
    private string senderAddr;
    private string messageBodyText;

    public void Init(string name, string sender, string senderAddr, string time, string date, string bodyText, VisualElement messageBody)
    {
        this.name = name;
        MessageName.text = name;
        MessageHint.text = sender;
        this.senderAddr = senderAddr;
        this.messageBodyText = bodyText;
        MessageTime.text = time;
        this.sentDate = date;
        MessageButton.clicked += () =>
        {
            messageBody.Q<Label>("MessageBodyHeader").text = name;
            messageBody.Q<Label>("MessageBodyTime").text = date;
            messageBody.Q<Label>("MessageBodySender").text = senderAddr;
            messageBody.Q<Label>("MessageBodyText").text = bodyText;
        };
    }
    
    public MessageElement() {}
}