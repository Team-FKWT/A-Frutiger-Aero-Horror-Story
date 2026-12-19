using System;
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class DesktopItemElement: VisualElement
{
    // References to item attributes
    private VisualElement itemIcon => this.Q<VisualElement>("ItemIcon");
    private Label itemLabel => this.Q<Label>("ItemLabel");
    private Button itemButton => this.Q<Button>("DesktopItem");
    
    public void Init(Texture2D icon, string label, VisualTreeAsset contents, Action<string, VisualTreeAsset> openWindow)
    {
        // Set visible elements from parameters
        itemIcon.style.backgroundImage = icon;
        itemLabel.text = label;
        // When button is clicked, open itemWindow in DesktopContents
        itemButton.clicked += () => openWindow(label, contents);
    }

    public DesktopItemElement() {}
}