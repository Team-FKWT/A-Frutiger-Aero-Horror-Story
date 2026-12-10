using System.Collections.Generic;
using UnityEngine;

/// Step 1: the reception desk release unlocks the clinic entrance.
public class PuzzleButton : MonoBehaviour
{
    public const string PuzzleId = "S1_DeskButton";
    [SerializeField] private List<PuzzleActor> targets;
    [SerializeField] private Renderer indicator;
    [SerializeField] private string AlreadySolvedMessage = "";
    private bool pressed;

    public void Configure(List<PuzzleActor> puzzleActors, Renderer light)
    {
        targets = puzzleActors;
        indicator = light;
    }
    
    public void Configure(PuzzleActor puzzleActor, Renderer light)
    {
        targets.Add(puzzleActor);
        indicator = light;
    }

    private void Start()
    {
        // If puzzle has already been unlocked, open door
        if (ProgressionState.Instance != null && ProgressionState.Instance.IsPuzzleSolved(PuzzleId))
            SolveActors();
    }

    public void OnInteract(object playerReference)
    {
        if (!pressed) {
            SolveActors();
            if (ProgressionState.Instance != null)
                ProgressionState.Instance.MarkPuzzleSolved(PuzzleId);
            ScreenMessage.Show("Clinic door unlocked. Press E at the door to open it.");
        } else if (AlreadySolvedMessage != "") 
            ScreenMessage.Show(AlreadySolvedMessage);
    }

    private void SolveActors()
    {
        pressed = true;
        foreach (PuzzleActor actor in targets)
            actor.OnSolve();
        // Set visible indicator to green
        if (indicator == null) return;
        var properties = new MaterialPropertyBlock();
        indicator.GetPropertyBlock(properties);
        properties.SetColor("_BaseColor", Color.green);
        properties.SetColor("_Color", Color.green);
        indicator.SetPropertyBlock(properties);
    }
}