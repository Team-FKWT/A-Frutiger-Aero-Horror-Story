using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class DesktopUIController : MonoBehaviour
{
    // TODO make button attributes generalised
    [Serializable]
    public class DesktopItem
    {
        [SerializeField] public string itemName;
        [SerializeField] public Texture2D itemIcon;
        [SerializeField] public VisualTreeAsset itemContents;
    }

    [SerializeField] public List<DesktopItem> items;
    [SerializeField] public List<EmailMessage> emails = new List<EmailMessage>();

    // Templates to instantiate
    [SerializeField] public VisualTreeAsset windowTemplate;
    [SerializeField] public VisualTreeAsset itemTemplate;
    
    // References to desktop UI elements
    private VisualElement desktopContentArea;
    private VisualElement iconArea;
    private readonly MessageAppController messenger = new MessageAppController();
    private VisualTreeAsset messengerContents;
    private VisualTreeAsset messageTemplate;
    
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
        // Find base elements of UI
        desktopContentArea = root.Q<VisualElement>("DesktopContents");
        iconArea = desktopContentArea.Q<VisualElement>("Icons");
        // TODO make icon generation programmatic by collection
        // for each icon, instantiate icon and add
        foreach (DesktopItem item in items)
        {
            var itemContainer = itemTemplate.Instantiate();
            var desktopItem = itemContainer.Q<DesktopItemElement>();
            iconArea.Add(desktopItem);
            desktopItem.Init(item.itemIcon, item.itemName, item.itemContents, OpenWindow);
        }
    }

    private void OpenWindow(string title, VisualTreeAsset contents)
    {
        if (contents == messengerContents && messengerContents != null)
        {
            foreach (var child in desktopContentArea.Children())
            {
                if (child is DesktopWindowElement existingWindow && existingWindow.windowContents == contents)
                {
                    existingWindow.BringToFront();
                    messenger.Bind(existingWindow, messageTemplate);
                    return;
                }
            }
        }

        var windowContainer = windowTemplate.Instantiate();
        var desktopWindow = windowContainer.Q<DesktopWindowElement>();
        desktopWindow.style.position = Position.Absolute;
        desktopWindow.style.left = 0;
        desktopWindow.style.top = 0;
        desktopWindow.style.right = 0;
        desktopWindow.style.bottom = 0;
        desktopWindow.pickingMode = PickingMode.Ignore;
        desktopContentArea.Add(desktopWindow);
        desktopWindow.Init(title, contents);

        if (contents == messengerContents && messengerContents != null)
            messenger.Bind(desktopWindow, messageTemplate);

        var securityPanel = desktopWindow.Q<SecuritySystemControlsPanel>();
        if (securityPanel != null)
            securityPanel.OnOpened(this);

        var emailPanel = desktopWindow.Q<EmailAppPanel>();
        if (emailPanel != null)
            emailPanel.Init(emails);
    }

    public void SendMessengerMessage(VisualTreeAsset contents, VisualTreeAsset template, string name, string sender,
        string senderAddr, string time, string date, string body)
    {
        if (contents == null || template == null)
        {
            Debug.LogError("Security controls require a messenger and message template.", this);
            return;
        }

        messengerContents = contents;
        messageTemplate = template;
        var messengerItem = items.Find(item => item.itemContents == contents);
        OpenWindow(messengerItem != null ? messengerItem.itemName : "Secure Messages", contents);
        messenger.SendMessage(name, sender, senderAddr, time, date, body);
    }

    public void SetMessengerAlertStatus(MessageAppController.AlertStatus status)
    {
        messenger.SetAlertStatus(status);
    }

    internal void LockSecurityChoices()
    {
        desktopContentArea.Query<SecuritySystemControlsPanel>().ForEach(panel => panel.LockChoices());
    }
}
