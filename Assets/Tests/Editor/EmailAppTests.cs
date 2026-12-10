using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public class EmailAppTests
{
    private const string AssetFolder = "Assets/UI Toolkit/PuzzleUI/Desktop UI/";
    private GameObject monitor;
    private DesktopUIController desktop;
    private EmailAppController emailController;
    private VisualElement root;
    private VisualTreeAsset emailAsset;

    [SetUp]
    public void SetUp()
    {
        monitor = new GameObject("Test Monitor");
        monitor.AddComponent<PanelRenderer>();
        desktop = monitor.AddComponent<DesktopUIController>();
        emailController = monitor.AddComponent<EmailAppController>();
        emailAsset = Load("EmailApp.uxml");
        desktop.windowTemplate = Load("DesktopWindowElement.uxml");
        desktop.itemTemplate = Load("DesktopItemElement.uxml");
        desktop.items = new List<DesktopUIController.DesktopItem>
        {
            new DesktopUIController.DesktopItem { itemName = "Email", itemContents = emailAsset }
        };
        root = Load("DesktopUI.uxml").Instantiate();
        ReloadDesktop();
    }

    [TearDown]
    public void TearDown()
    {
        UnityEngine.Object.DestroyImmediate(monitor);
    }

    [Test]
    public void OpeningInboxShowsRowsAndFirstMessageAndSelectingRowsChangesDetails()
    {
        var first = new EmailMessage
        {
            senderName = "Ada North",
            senderAddress = "ada@example.test",
            date = "12 May 2006",
            time = "08:15",
            subject = "Welcome aboard",
            body = "First line.\nSecond line.\n\nRegards,\nAda"
        };
        var second = new EmailMessage
        {
            senderName = "Milo West",
            senderAddress = "milo@example.test",
            date = "14 June 2007",
            time = "17:42",
            subject = "An urgent update",
            body = "Please read this.\nIt has two lines."
        };
        emailController.emails.Add(first);
        emailController.emails.Add(second);

        var window = OpenEmail();
        var panel = window.Q<EmailAppPanel>();
        Assert.That(panel, Is.Not.Null);
        var rows = InboxRows(window);
        Assert.That(rows.Count, Is.EqualTo(2));
        AssertRow(rows[0], first);
        AssertRow(rows[1], second);
        AssertDetails(window, first);

        Click(rows[1]);
        AssertDetails(window, second);
        Click(rows[0]);
        AssertDetails(window, first);
    }

    [Test]
    public void EmptyInboxHasNoRowsAndBlankDetails()
    {
        var window = OpenEmail();

        Assert.That(window.Q<EmailAppPanel>(), Is.Not.Null);
        Assert.That(InboxRows(window), Is.Empty);
        foreach (var name in new[] { "EmailSubject", "EmailSender", "EmailDate", "EmailBody" })
        {
            var label = window.Q<Label>(name);
            Assert.That(label, Is.Not.Null, name);
            Assert.That(label.text, Is.Null.Or.Empty, name);
        }
    }

    [Test]
    public void InspectorSerializedEmailsPopulateTheInbox()
    {
        Assert.That(new SerializedObject(desktop).FindProperty("emails"), Is.Null);
        var serialized = new SerializedObject(emailController);
        var emails = serialized.FindProperty("emails");
        Assert.That(emails, Is.Not.Null);
        emails.arraySize = 1;
        var email = emails.GetArrayElementAtIndex(0);
        email.FindPropertyRelative("senderName").stringValue = "Operations";
        email.FindPropertyRelative("senderAddress").stringValue = "ops@example.test";
        email.FindPropertyRelative("date").stringValue = "19 April 2007";
        email.FindPropertyRelative("time").stringValue = "6:03pm";
        email.FindPropertyRelative("subject").stringValue = "Shift update";
        email.FindPropertyRelative("body").stringValue = "First line\nSecond line";
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var window = OpenEmail();

        Assert.That(InboxRows(window).Count, Is.EqualTo(1));
        Assert.That(window.Q<Label>("EmailSubject").text, Is.EqualTo("Shift update"));
        Assert.That(window.Q<Label>("EmailSender").text, Is.EqualTo("Operations <ops@example.test>"));
        Assert.That(window.Q<Label>("EmailDate").text, Is.EqualTo("19 April 2007 6:03pm"));
        Assert.That(window.Q<Label>("EmailBody").text, Is.EqualTo("First line\nSecond line"));
    }

    [Test]
    public void ComputersWithoutEmailControllerHaveNoEmailSettings()
    {
        UnityEngine.Object.DestroyImmediate(emailController);
        Assert.That(monitor.GetComponent<EmailAppController>(), Is.Null);
        Assert.That(new SerializedObject(desktop).FindProperty("emails"), Is.Null);
    }

    [Test]
    public void MissingOptionalFieldsDoNotBreakTheInbox()
    {
        emailController.emails.Add(null);
        emailController.emails.Add(new EmailMessage { senderAddress = "ops@example.test", subject = "Notice" });

        var window = OpenEmail();

        Assert.That(InboxRows(window).Count, Is.EqualTo(1));
        Assert.That(window.Q<Label>("EmailSender").text, Is.EqualTo("ops@example.test"));
        Assert.That(window.Q<Label>("EmailDate").text, Is.Empty);
        Assert.That(window.Q<Label>("EmailBody").text, Is.Empty);
    }

    [Test]
    public void ClosingAndReopeningAndReloadingReinitializesTheInbox()
    {
        var first = new EmailMessage
        {
            senderName = "Rae Green",
            senderAddress = "rae@example.test",
            date = "3 March 2008",
            time = "09:30",
            subject = "Original message",
            body = "Original body\nwith another line."
        };
        var second = new EmailMessage
        {
            senderName = "Kai Blue",
            senderAddress = "kai@example.test",
            date = "4 April 2009",
            time = "16:05",
            subject = "New message",
            body = "New body\nwith another line."
        };
        emailController.emails.Add(first);
        emailController.emails.Add(second);
        var window = OpenEmail();
        Click(InboxRows(window)[1]);
        AssertDetails(window, second);

        Click(window.Q<Button>("CloseButton"));
        Assert.That(root.Query<DesktopWindowElement>().ToList(), Is.Empty);
        window = OpenEmail();
        Assert.That(InboxRows(window).Count, Is.EqualTo(2));
        AssertDetails(window, first);
        Click(InboxRows(window)[1]);
        AssertDetails(window, second);

        root = Load("DesktopUI.uxml").Instantiate();
        ReloadDesktop();
        window = OpenEmail();
        var rows = InboxRows(window);
        Assert.That(rows.Count, Is.EqualTo(2));
        AssertRow(rows[0], first);
        AssertRow(rows[1], second);
        AssertDetails(window, first);
        Click(rows[1]);
        AssertDetails(window, second);
    }

    private DesktopWindowElement OpenEmail()
    {
        foreach (var icon in root.Query<DesktopItemElement>().ToList())
        {
            if (icon.Q<Label>("ItemLabel").text == "Email")
            {
                Click(icon.Q<Button>("DesktopItem"));
                var window = root.Q<DesktopWindowElement>();
                Assert.That(window, Is.Not.Null);
                Assert.That(window.windowContents, Is.EqualTo(emailAsset));
                return window;
            }
        }
        throw new InvalidOperationException("Desktop icon not found: Email");
    }

    private static List<Button> InboxRows(DesktopWindowElement window)
    {
        var inbox = window.Q<VisualElement>("InboxRows");
        Assert.That(inbox, Is.Not.Null);
        var rows = new List<Button>();
        foreach (var child in inbox.Children())
        {
            Assert.That(child, Is.InstanceOf<Button>());
            rows.Add((Button)child);
        }
        return rows;
    }

    private static void AssertRow(Button row, EmailMessage email)
    {
        var text = new List<string>();
        foreach (var label in row.Query<Label>().ToList())
            text.Add(label.text);
        var combined = string.Join(" ", text);
        Assert.That(combined, Does.Contain(email.subject));
        Assert.That(combined, Does.Contain(email.senderName));
        Assert.That(combined, Does.Contain(email.date));
        Assert.That(combined, Does.Contain(email.time));
    }

    private static void AssertDetails(DesktopWindowElement window, EmailMessage email)
    {
        var subject = window.Q<Label>("EmailSubject");
        var sender = window.Q<Label>("EmailSender");
        var date = window.Q<Label>("EmailDate");
        var body = window.Q<Label>("EmailBody");
        Assert.That(subject, Is.Not.Null);
        Assert.That(sender, Is.Not.Null);
        Assert.That(date, Is.Not.Null);
        Assert.That(body, Is.Not.Null);
        Assert.That(subject.text, Does.Contain(email.subject));
        Assert.That(sender.text, Does.Contain(email.senderName));
        Assert.That(sender.text, Does.Contain(email.senderAddress));
        Assert.That(date.text, Does.Contain(email.date));
        Assert.That(date.text, Does.Contain(email.time));
        Assert.That(body.text, Is.EqualTo(email.body));
    }

    private void ReloadDesktop()
    {
        typeof(DesktopUIController).GetMethod("OnUIReload", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(desktop, new object[] { null, root, 0 });
    }

    private static void Click(Button button)
    {
        Assert.That(button, Is.Not.Null);
        typeof(Clickable).GetMethod("Invoke", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(button.clickable, new object[] { null });
    }

    private static VisualTreeAsset Load(string name)
    {
        var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(AssetFolder + name);
        Assert.That(asset, Is.Not.Null, name);
        return asset;
    }
}