using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[Serializable]
public class EmailMessage
{
    public string senderName;
    public string senderAddress;
    public string date;
    public string time;
    public string subject;
    [TextArea(3, 10)] public string body;
}

[UxmlElement]
public partial class EmailAppPanel : VisualElement
{
    public void Init(IList<EmailMessage> emails)
    {
        var rows = this.Q<VisualElement>("InboxRows");
        rows.Clear();
        ShowEmail(null);
        if (emails == null)
            return;

        foreach (var email in emails)
        {
            if (email == null)
                continue;

            var row = new Button(() => ShowEmail(email));
            row.style.flexDirection = FlexDirection.Column;
            row.style.alignItems = Align.Stretch;
            row.style.paddingTop = 6;
            row.style.paddingBottom = 6;
            row.Add(new Label(email.subject) { name = "RowSubject" });
            row.Add(new Label(email.senderName) { name = "RowSender" });
            row.Add(new Label(FormatDate(email)) { name = "RowDate" });
            rows.Add(row);
        }

        foreach (var email in emails)
        {
            if (email == null)
                continue;
            ShowEmail(email);
            break;
        }
    }

    private void ShowEmail(EmailMessage email)
    {
        this.Q<Label>("EmailSubject").text = email?.subject ?? "";
        this.Q<Label>("EmailSender").text = email == null ? "" : FormatSender(email);
        this.Q<Label>("EmailDate").text = email == null ? "" : FormatDate(email);
        this.Q<Label>("EmailBody").text = email?.body ?? "";
    }

    private static string FormatSender(EmailMessage email)
    {
        if (string.IsNullOrEmpty(email.senderName)) return email.senderAddress ?? "";
        if (string.IsNullOrEmpty(email.senderAddress)) return email.senderName;
        return email.senderName + " <" + email.senderAddress + ">";
    }

    private static string FormatDate(EmailMessage email)
    {
        return string.Join(" ", new[] { email.date, email.time }).Trim();
    }
}