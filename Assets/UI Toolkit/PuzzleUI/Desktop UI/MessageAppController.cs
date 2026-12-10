using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class MessageAppController
{
    private VisualElement messageBody;
    private VisualElement messageList;
    private Label alertBar;
    private VisualElement boundWindow;
    private VisualTreeAsset messageTemplate;
    private readonly List<Message> messages = new List<Message>();
    private AlertStatus? alertStatus;

    private class Message
    {
        public string name;
        public string sender;
        public string senderAddr;
        public string time;
        public string date;
        public string body;
    }
    
    
    public enum AlertStatus
    {
        Warning,
        Alarm,
        Clear,
        Disabled
    }
    
    public void Bind(VisualElement window, VisualTreeAsset template)
    {
        if (boundWindow == window)
            return;

        boundWindow = window;
        messageTemplate = template;
        messageBody = window.Q<VisualElement>("MessageBody");
        messageList = window.Q<VisualElement>("Messages");
        alertBar = window.Q<Label>("AlertBar");
        foreach (var message in messages)
            AddMessageElement(message);
        if (messages.Count > 0)
            ShowMessage(messages[messages.Count - 1]);
        if (alertStatus.HasValue)
            SetAlertStatus(alertStatus.Value);
    }

    public void SetAlertStatus(AlertStatus status)
    {
        alertStatus = status;
        if (alertBar == null)
            return;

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
                alertBar.style.backgroundColor = new Color(142f / 255, 142f / 255, 142f / 255);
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
        var message = new Message { name = name, sender = sender, senderAddr = senderAddr, time = time, date = date, body = body };
        messages.Add(message);
        if (messageList == null)
            return;

        AddMessageElement(message);
        ShowMessage(message);
    }

    private void AddMessageElement(Message message)
    {
        var msgContainer = messageTemplate.Instantiate();
        var messageElement = msgContainer.Q<MessageElement>();
        messageList.Add(messageElement);
        messageElement.Init(message.name, message.sender, message.senderAddr, message.time, message.date, message.body, messageBody);
    }

    private void ShowMessage(Message message)
    {
        messageBody.Q<Label>("MessageBodyHeader").text = message.name;
        messageBody.Q<Label>("MessageBodyTime").text = message.date;
        messageBody.Q<Label>("MessageBodySender").text = message.senderAddr;
        messageBody.Q<Label>("MessageBodyText").text = message.body;
    }
}