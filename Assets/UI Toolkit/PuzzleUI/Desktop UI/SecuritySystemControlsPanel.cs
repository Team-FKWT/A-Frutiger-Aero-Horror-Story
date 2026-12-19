using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class SecuritySystemControlsPanel : VisualElement
{
    [UxmlAttribute("messenger-contents")] public VisualTreeAsset messengerContents;
    [UxmlAttribute("message-template")] public VisualTreeAsset messageTemplate;
    public List<PuzzleActor> puzzleActors { get; private set; }

    public void OnOpened(DesktopUIController desktop, List<PuzzleActor> actors)
    {
        puzzleActors = actors;
        desktop.SendMessengerMessage(messengerContents, messageTemplate,
            "Don't go anywhere!", "security", "security@mullerin.com",
            "6:04pm", "4/19/2007 at 6:04pm",
            "We see what you've been up to. Don't panic, we're not going to hurt you.\nWhat you've done here today counts as trespassing, corporate espionage, and theft of controlled substances.\nWe're not going to hurt you, but we need you to talk to us. Don't go anywhere, lock down the perimeter and we'll come to let you out safely.\nFailure to comply will have severe consequences.\n\nAct wisely.");
        desktop.SetMessengerAlertStatus(MessageAppController.AlertStatus.Warning);
        this.Q<Button>("LockdownButton").clicked += () => SetSecurityMode(desktop,
            MessageAppController.AlertStatus.Alarm, EndingChoice.RemainIgnorant);
        this.Q<Button>("UnlockButton").clicked += () =>
        {
            SetSecurityMode(desktop,
                MessageAppController.AlertStatus.Disabled, EndingChoice.ExposeTheTruth);
            // Unlock doors when emergency mode is activated
            foreach (PuzzleActor actor in puzzleActors)
            {
                actor.OnSolve();
            }
        };
        if (ProgressionState.Instance != null && ProgressionState.Instance.SelectedEnding.HasValue)
            LockChoices();
    }

    internal void LockChoices()
    {
        this.Q<Button>("LockdownButton").SetEnabled(false);
        this.Q<Button>("UnlockButton").SetEnabled(false);
    }

    private void LockOpenPanels()
    {
        var window = this.GetFirstAncestorOfType<DesktopWindowElement>();
        window?.parent?.Query<SecuritySystemControlsPanel>().ForEach(panel => panel.LockChoices());
    }

    private void SetSecurityMode(DesktopUIController desktop, MessageAppController.AlertStatus status, EndingChoice choice)
    {
        var progression = ProgressionState.Instance;
        if (progression != null && progression.SelectedEnding.HasValue)
        {
            LockOpenPanels();
            return;
        }

        desktop.SetMessengerAlertStatus(status);
        if (progression == null)
        {
            Debug.LogError("Security controls require a ProgressionState to record the ending choice.");
            return;
        }

        progression.ChooseEnding(choice);
        LockOpenPanels();
        if (choice == EndingChoice.ExposeTheTruth)
            desktop.SendMessengerMessage(messengerContents, messageTemplate,
                "Bad move.", "security", "security@mullerin.com",
                "6:05pm", "4/19/2007 at 6:05pm", "You're not gonna like how this ends.");
    }
}