using System;
using UnityEngine;

public class SolvableObstacle : PuzzleActor
{
    [SerializeField] private GameObject unsolvedObject;
    [SerializeField] private GameObject solvedObject;
    
    // If S4_Tagout was solved, set solved state
    public void Start()
    {
        if (ProgressionState.Instance.IsPuzzleSolved("S4_Tagout")) 
            OnSolve();
    }

    public override void OnSolve()
    {
        unsolvedObject.SetActive(false);
        solvedObject.SetActive(true);
    }
}
