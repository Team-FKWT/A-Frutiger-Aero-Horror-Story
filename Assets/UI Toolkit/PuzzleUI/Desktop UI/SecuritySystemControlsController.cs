using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(DesktopUIController))]
public class SecuritySystemControlsController : MonoBehaviour, IDesktopAppController
{
    [SerializeField] public List<PuzzleActor> puzzleActors;

    public void OnWindowOpened(DesktopWindowElement window)
    {
        var panel = window.Q<SecuritySystemControlsPanel>();
        if (panel != null)
            panel.OnOpened(GetComponent<DesktopUIController>(), puzzleActors);
    }
}