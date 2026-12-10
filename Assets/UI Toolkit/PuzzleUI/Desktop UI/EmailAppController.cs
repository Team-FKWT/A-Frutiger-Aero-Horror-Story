using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(DesktopUIController))]
public class EmailAppController : MonoBehaviour, IDesktopAppController
{
    [SerializeField] public List<EmailMessage> emails = new List<EmailMessage>();

    public void OnWindowOpened(DesktopWindowElement window)
    {
        var panel = window.Q<EmailAppPanel>();
        if (panel != null)
            panel.Init(emails);
    }
}