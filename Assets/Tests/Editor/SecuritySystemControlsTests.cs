using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

public class SecuritySystemControlsTests
{
    private const string AssetFolder = "Assets/UI Toolkit/PuzzleUI/Desktop UI/";
    private GameObject monitor;
    private GameObject progressionObject;
    private ProgressionState progression;
    private ProgressionState originalProgression;
    private DesktopUIController desktop;
    private VisualElement root;
    private VisualTreeAsset messengerAsset;
    private VisualTreeAsset securityAsset;

    [SetUp]
    public void SetUp()
    {
        originalProgression = ProgressionState.Instance;
        progressionObject = new GameObject("Test Progression");
        progression = progressionObject.AddComponent<ProgressionState>();
        SetProgressionInstance(progression);
        monitor = new GameObject("Test Monitor");
        monitor.AddComponent<PanelRenderer>();
        desktop = monitor.AddComponent<DesktopUIController>();
        monitor.AddComponent<SecuritySystemControlsController>();
        messengerAsset = Load("SecureMessenger.uxml");
        securityAsset = Load("SecuritySystemControls.uxml");
        desktop.windowTemplate = Load("DesktopWindowElement.uxml");
        desktop.itemTemplate = Load("DesktopItemElement.uxml");
        desktop.items = new List<DesktopUIController.DesktopItem>
        {
            new DesktopUIController.DesktopItem { itemName = "Secure Messages", itemContents = messengerAsset },
            new DesktopUIController.DesktopItem { itemName = "Paragon Dashboard", itemContents = securityAsset }
        };
        root = Load("DesktopUI.uxml").Instantiate();
        ReloadDesktop();
    }

    [TearDown]
    public void TearDown()
    {
        UnityEngine.Object.DestroyImmediate(monitor);
        UnityEngine.Object.DestroyImmediate(progressionObject);
        SetProgressionInstance(originalProgression);
    }

    [UnityTest]
    public IEnumerator DesktopIconsUseAConsistentColumnWidth()
    {
        var window = ScriptableObject.CreateInstance<EditorWindow>();
        try
        {
            window.position = new Rect(0, 0, 800, 800);
            window.Show();
            window.rootVisualElement.Add(root);
            yield return null;
            yield return null;

            var items = root.Q<VisualElement>("Icons").Query<DesktopItemElement>().ToList();
            Assert.That(items.Count, Is.EqualTo(2));
            var first = items[0].Q<VisualElement>("ItemIcon").worldBound;
            var second = items[1].Q<VisualElement>("ItemIcon").worldBound;
            Assert.That(first.width, Is.GreaterThan(0));
            Assert.That(second.center.x, Is.EqualTo(first.center.x).Within(0.1f));
            Assert.That(second.yMin, Is.GreaterThan(first.yMax));
        }
        finally
        {
            window.Close();
        }
    }

    [Test]
    public void InspectorPuzzleActorIsAvailableToOpenedSecurityPanels()
    {
        var actor = monitor.AddComponent<DoorController>();
        var controller = monitor.GetComponent<SecuritySystemControlsController>();
        Assert.That(new SerializedObject(desktop).FindProperty("securityPuzzleActor"), Is.Null);
        var serialized = new SerializedObject(controller);
        var references = serialized.FindProperty("puzzleActors");
        Assert.That(references, Is.Not.Null);
        references.arraySize = 1;
        references.GetArrayElementAtIndex(0).objectReferenceValue = actor;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        ClickIcon("Paragon Dashboard");
        Assert.That(root.Q<SecuritySystemControlsPanel>().puzzleActors, Does.Contain(actor));

        ClickIcon("Paragon Dashboard");
        foreach (var panel in root.Query<SecuritySystemControlsPanel>().ToList())
            Assert.That(panel.puzzleActors, Does.Contain(actor));
    }

    [Test]
    public void SecurityPanelCanOpenWithoutAnOptionalController()
    {
        UnityEngine.Object.DestroyImmediate(monitor.GetComponent<SecuritySystemControlsController>());
        Assert.That(monitor.GetComponent<SecuritySystemControlsController>(), Is.Null);
        ClickIcon("Paragon Dashboard");
        Assert.That(root.Q<SecuritySystemControlsPanel>().puzzleActors, Is.Null);
    }

    [Test]
    public void OpeningSecurityCreatesMessageAndShowsMessengerInFront()
    {
        ClickIcon("Paragon Dashboard");

        var windows = root.Query<DesktopWindowElement>().ToList();
        Assert.That(windows.Count, Is.EqualTo(2));
        Assert.That(windows[0].windowContents, Is.EqualTo(securityAsset));
        Assert.That(windows[1].windowContents, Is.EqualTo(messengerAsset));
        Assert.That(windows[1].style.position.value, Is.EqualTo(Position.Absolute));
        Assert.That(windows[1].Q<Label>("MessageBodyHeader").text, Is.EqualTo("Don't go anywhere!"));
        Assert.That(windows[1].Q<Label>("AlertBar").text, Is.EqualTo("STATUS: Warning"));
        Assert.That(windows[1].Q<Label>("AlertBar").style.backgroundColor.value, Is.EqualTo(Color.yellow));
        Assert.That(windows[1].Query<MessageElement>().ToList().Count, Is.EqualTo(2));
        var newMessage = windows[1].Query<MessageElement>().ToList()[1];
        Assert.That(newMessage.Q<Label>("MessageHint").text, Is.EqualTo("security"));
        windows[1].Q<Label>("MessageBodyHeader").text = "Another message";
        Click(newMessage.Q<Button>("Message"));
        Assert.That(windows[1].Q<Label>("MessageBodyHeader").text, Is.EqualTo("Don't go anywhere!"));
        Assert.That(windows[1].Q<Label>("MessageBodyText").text, Does.Contain("lock down the perimeter"));
    }

    [Test]
    public void ExistingMessengerIsReusedAndMessagesSurviveClosingAndReloading()
    {
        ClickIcon("Secure Messages");
        var existingMessenger = root.Q<DesktopWindowElement>();
        ClickIcon("Paragon Dashboard");
        Assert.That(root.Query<DesktopWindowElement>().ToList().Count, Is.EqualTo(2));
        Assert.That(root.Query<DesktopWindowElement>().ToList()[1], Is.SameAs(existingMessenger));

        ClickIcon("Paragon Dashboard");
        Assert.That(existingMessenger.Query<MessageElement>().ToList().Count, Is.EqualTo(3));
        Assert.That(root.Query<DesktopWindowElement>().ToList()[2], Is.SameAs(existingMessenger));

        Click(existingMessenger.Q<Button>("CloseButton"));
        ClickIcon("Secure Messages");
        var reopenedMessenger = root.Query<DesktopWindowElement>().ToList()[2];
        Assert.That(reopenedMessenger.windowContents, Is.EqualTo(messengerAsset));
        Assert.That(reopenedMessenger.Query<MessageElement>().ToList().Count, Is.EqualTo(3));

        root = Load("DesktopUI.uxml").Instantiate();
        ReloadDesktop();
        ClickIcon("Secure Messages");
        Assert.That(root.Q<DesktopWindowElement>().Query<MessageElement>().ToList().Count, Is.EqualTo(3));
    }

    [Test]
    public void SecurityOpensMessengerEvenWithoutAMessengerDesktopIcon()
    {
        desktop.items.RemoveAt(0);
        root = Load("DesktopUI.uxml").Instantiate();
        ReloadDesktop();

        ClickIcon("Paragon Dashboard");

        var messenger = root.Query<DesktopWindowElement>().ToList()[1];
        Assert.That(messenger.windowContents, Is.EqualTo(messengerAsset));
        Assert.That(messenger.Q<Label>("WindowTitle").text, Is.EqualTo("Secure Messages"));
        Assert.That(messenger.Query<MessageElement>().ToList().Count, Is.EqualTo(2));
    }

    [TestCase("LockdownButton", "STATUS: ALARM", EndingChoice.RemainIgnorant)]
    [TestCase("UnlockButton", "STATUS: DISABLED", EndingChoice.ExposeTheTruth)]
    public void SecurityButtonUpdatesAlertAndSelectsEnding(string buttonName, string status, EndingChoice choice)
    {
        EndingChoice? chosen = null;
        progression.EndingChosen += value => chosen = value;
        ClickIcon("Paragon Dashboard");
        var windows = root.Query<DesktopWindowElement>().ToList();

        Assert.That(progression.SelectedEnding, Is.Null);
        Click(windows[0].Q<Button>(buttonName));

        Assert.That(windows[1].Q<Label>("AlertBar").text, Is.EqualTo(status));
        Assert.That(windows[1].Q<Label>("AlertBar").style.backgroundColor.value,
            Is.EqualTo(buttonName == "LockdownButton" ? Color.red : Color.cadetBlue));
        Assert.That(progression.HasEndingStarted, Is.False);
        Assert.That(progression.SelectedEnding, Is.EqualTo(choice));
        Assert.That(chosen, Is.Null);
        progression.StartEnding();
        Assert.That(chosen, Is.EqualTo(choice));
    }

    [Test]
    public void FirstChoiceAndAlertSurviveMessengerCloseAndDesktopReload()
    {
        EndingChoice? chosen = null;
        progression.EndingChosen += value => chosen = value;
        ClickIcon("Paragon Dashboard");
        var windows = root.Query<DesktopWindowElement>().ToList();
        Click(windows[0].Q<Button>("LockdownButton"));
        Click(windows[1].Q<Button>("CloseButton"));
        Click(windows[0].Q<Button>("UnlockButton"));
        ClickIcon("Secure Messages");

        var reopened = root.Query<DesktopWindowElement>().ToList()[1];
        Assert.That(reopened.Q<Label>("AlertBar").text, Is.EqualTo("STATUS: ALARM"));
        root = Load("DesktopUI.uxml").Instantiate();
        ReloadDesktop();
        ClickIcon("Secure Messages");
        Assert.That(root.Q<DesktopWindowElement>().Q<Label>("AlertBar").text, Is.EqualTo("STATUS: ALARM"));
        progression.StartEnding();
        Assert.That(chosen, Is.EqualTo(EndingChoice.RemainIgnorant));
    }

    [Test]
    public void OpeningSecurityAgainResetsTheAlertToWarning()
    {
        ClickIcon("Paragon Dashboard");
        var windows = root.Query<DesktopWindowElement>().ToList();
        Click(windows[0].Q<Button>("LockdownButton"));
        ClickIcon("Paragon Dashboard");

        Assert.That(windows[1].Q<Label>("AlertBar").text, Is.EqualTo("STATUS: Warning"));
        Assert.That(progression.SelectedEnding, Is.EqualTo(EndingChoice.RemainIgnorant));
        var reopenedSecurity = root.Query<DesktopWindowElement>().ToList()[1];
        Assert.That(reopenedSecurity.Q<Button>("LockdownButton").enabledInHierarchy, Is.False);
        Assert.That(reopenedSecurity.Q<Button>("UnlockButton").enabledInHierarchy, Is.False);
        EndingChoice? chosen = null;
        progression.EndingChosen += value => chosen = value;
        progression.StartEnding();
        Assert.That(chosen, Is.EqualTo(EndingChoice.RemainIgnorant));
    }

    [TestCase("LockdownButton", "STATUS: ALARM", EndingChoice.RemainIgnorant)]
    [TestCase("UnlockButton", "STATUS: DISABLED", EndingChoice.ExposeTheTruth)]
    public void SecurityButtonChoosesImmediatelyWhenEndingHasStarted(string buttonName, string status, EndingChoice choice)
    {
        var choices = new List<EndingChoice>();
        progression.EndingChosen += choices.Add;
        progression.StartEnding();
        ClickIcon("Paragon Dashboard");
        var windows = root.Query<DesktopWindowElement>().ToList();

        Click(windows[0].Q<Button>(buttonName));

        Assert.That(windows[1].Q<Label>("AlertBar").text, Is.EqualTo(status));
        Assert.That(progression.SelectedEnding, Is.EqualTo(choice));
        Assert.That(choices, Is.EqualTo(new[] { choice }));
    }

    [Test]
    public void EarlyChoiceIsAnnouncedAfterTheEndingStarts()
    {
        var notifications = new List<string>();
        progression.EndingStarted += () => notifications.Add("started");
        progression.EndingChosen += choice => notifications.Add(choice.ToString());
        progression.ChooseEnding(EndingChoice.RemainIgnorant);

        progression.StartEnding();

        Assert.That(notifications, Is.EqualTo(new[] { "started", "RemainIgnorant" }));
    }

    [Test]
    public void EndingWithoutAnEarlyChoiceStillWaitsForAChoice()
    {
        var choices = new List<EndingChoice>();
        progression.EndingChosen += choices.Add;

        progression.StartEnding();
        Assert.That(choices, Is.Empty);
        progression.ChooseEnding(EndingChoice.ExposeTheTruth);
        Assert.That(progression.SelectedEnding, Is.EqualTo(EndingChoice.ExposeTheTruth));
        Assert.That(choices, Is.EqualTo(new[] { EndingChoice.ExposeTheTruth }));
        progression.StartEnding();
        Assert.That(choices.Count, Is.EqualTo(1));
    }

    [Test]
    public void EarlyChoiceCannotBeChangedWhenEndingStarts()
    {
        var choices = new List<EndingChoice>();
        progression.ChooseEnding(EndingChoice.RemainIgnorant);
        progression.EndingChosen += choices.Add;
        progression.EndingStarted += () => progression.ChooseEnding(EndingChoice.ExposeTheTruth);

        progression.StartEnding();

        Assert.That(progression.SelectedEnding, Is.EqualTo(EndingChoice.RemainIgnorant));
        Assert.That(choices, Is.EqualTo(new[] { EndingChoice.RemainIgnorant }));
    }

    [Test]
    public void ChoiceMadeWhenEndingStartsIsNotAnnouncedTwice()
    {
        var choices = new List<EndingChoice>();
        progression.EndingChosen += choices.Add;
        progression.EndingStarted += () => progression.ChooseEnding(EndingChoice.ExposeTheTruth);

        progression.StartEnding();

        Assert.That(progression.SelectedEnding, Is.EqualTo(EndingChoice.ExposeTheTruth));
        Assert.That(choices, Is.EqualTo(new[] { EndingChoice.ExposeTheTruth }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void EndingChoiceCannotBeChangedOrAnnouncedAgain(bool startEndingFirst)
    {
        var choices = new List<EndingChoice>();
        progression.EndingChosen += choices.Add;
        if (startEndingFirst) progression.StartEnding();

        progression.ChooseEnding(EndingChoice.RemainIgnorant);
        progression.ChooseEnding(EndingChoice.RemainIgnorant);
        progression.ChooseEnding(EndingChoice.ExposeTheTruth);
        progression.StartEnding();

        Assert.That(progression.SelectedEnding, Is.EqualTo(EndingChoice.RemainIgnorant));
        Assert.That(choices, Is.EqualTo(new[] { EndingChoice.RemainIgnorant }));
    }

    [TestCase("LockdownButton", "UnlockButton", EndingChoice.RemainIgnorant, "STATUS: ALARM", 3)]
    [TestCase("UnlockButton", "LockdownButton", EndingChoice.ExposeTheTruth, "STATUS: DISABLED", 4)]
    public void FirstSecurityChoiceLocksEveryOpenWindow(string firstButton, string otherButton,
        EndingChoice expectedChoice, string expectedStatus, int expectedMessages)
    {
        ClickIcon("Paragon Dashboard");
        var firstPanel = root.Query<SecuritySystemControlsPanel>().ToList()[0];
        ClickIcon("Paragon Dashboard");
        var panels = root.Query<SecuritySystemControlsPanel>().ToList();
        var messenger = root.Query<DesktopWindowElement>().ToList()[2];

        Click(firstPanel.Q<Button>(firstButton));

        foreach (var panel in panels)
        {
            Assert.That(panel.Q<Button>("LockdownButton").enabledInHierarchy, Is.False);
            Assert.That(panel.Q<Button>("UnlockButton").enabledInHierarchy, Is.False);
        }
        Click(panels[1].Q<Button>(otherButton));
        Click(firstPanel.Q<Button>(firstButton));
        Assert.That(progression.SelectedEnding, Is.EqualTo(expectedChoice));
        Assert.That(messenger.Q<Label>("AlertBar").text, Is.EqualTo(expectedStatus));
        Assert.That(messenger.Query<MessageElement>().ToList().Count, Is.EqualTo(expectedMessages));
    }

    [Test]
    public void SecurityWindowOpenedAfterAnExistingChoiceIsLocked()
    {
        progression.ChooseEnding(EndingChoice.RemainIgnorant);

        ClickIcon("Paragon Dashboard");

        var panel = root.Q<SecuritySystemControlsPanel>();
        var messenger = root.Query<DesktopWindowElement>().ToList()[1];
        Assert.That(panel.Q<Button>("LockdownButton").enabledInHierarchy, Is.False);
        Assert.That(panel.Q<Button>("UnlockButton").enabledInHierarchy, Is.False);
        Click(panel.Q<Button>("UnlockButton"));
        Assert.That(progression.SelectedEnding, Is.EqualTo(EndingChoice.RemainIgnorant));
        Assert.That(messenger.Query<MessageElement>().ToList().Count, Is.EqualTo(2));
    }

    [Test]
    public void EmergencyChoiceSendsMessageAndRestoresItAfterMessengerReopensAndDesktopReloads()
    {
        ClickIcon("Paragon Dashboard");
        var windows = root.Query<DesktopWindowElement>().ToList();
        Click(windows[1].Q<Button>("CloseButton"));

        Click(windows[0].Q<Button>("UnlockButton"));

        var messenger = root.Query<DesktopWindowElement>().ToList()[1];
        Assert.That(messenger.Q<Label>("MessageBodyText").text, Is.EqualTo("Bad move."));
        Assert.That(messenger.Q<Label>("AlertBar").text, Is.EqualTo("STATUS: DISABLED"));
        Assert.That(messenger.Query<MessageElement>().ToList().Count, Is.EqualTo(3));
        Click(messenger.Q<Button>("CloseButton"));
        root = Load("DesktopUI.uxml").Instantiate();
        ReloadDesktop();
        ClickIcon("Secure Messages");
        messenger = root.Q<DesktopWindowElement>();
        Assert.That(messenger.Q<Label>("MessageBodyText").text, Is.EqualTo("Bad move."));
        Assert.That(messenger.Query<MessageElement>().ToList().Count, Is.EqualTo(3));
        ClickIcon("Paragon Dashboard");
        var panel = root.Q<SecuritySystemControlsPanel>();
        Assert.That(panel.Q<Button>("LockdownButton").enabledInHierarchy, Is.False);
        Assert.That(panel.Q<Button>("UnlockButton").enabledInHierarchy, Is.False);
    }

    [Test]
    public void MissingProgressionStillUpdatesTheAlertAndReportsTheProblem()
    {
        SetProgressionInstance(null);
        ClickIcon("Paragon Dashboard");
        var windows = root.Query<DesktopWindowElement>().ToList();
        LogAssert.Expect(LogType.Error, "Security controls require a ProgressionState to record the ending choice.");

        Click(windows[0].Q<Button>("LockdownButton"));

        Assert.That(windows[1].Q<Label>("AlertBar").text, Is.EqualTo("STATUS: ALARM"));
    }

    private static void SetProgressionInstance(ProgressionState instance)
    {
        typeof(ProgressionState).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { instance });
    }

    private void ReloadDesktop()
    {
        typeof(DesktopUIController).GetMethod("OnUIReload", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(desktop, new object[] { null, root, 0 });
    }

    private void ClickIcon(string label)
    {
        foreach (var icon in root.Query<DesktopItemElement>().ToList())
        {
            if (icon.Q<Label>("ItemLabel").text == label)
            {
                Click(icon.Q<Button>("DesktopItem"));
                return;
            }
        }
        throw new InvalidOperationException("Desktop icon not found: " + label);
    }

    private static void Click(Button button)
    {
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