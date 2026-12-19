using System;
using System.Collections.Generic;
using UnityEngine;

/**
 * The two versions of the world the player can be in.
 */
public enum Realm { Reality, Dream }

/**
 * Why a switch attempt was refused. None means switching is allowed.
 */
public enum SwitchBlockReason { None, NotAtSwitchPoint, PuzzleUnsolved }

/**
 * The two choices the player can make at the final exit.
 */
public enum EndingChoice { ExposeTheTruth, RemainIgnorant }


/**
 * Single source of truth for game progress: current realm, current segment,
 * and which puzzles are solved. Survives realm switches and scene loads.
 * Everything teammates need is a public method or event on
 * ProgressionState.Instance.
 */

[DefaultExecutionOrder(-100)] // Awake runs before other scripts, so Instance is ready in their OnEnable
public class ProgressionState : MonoBehaviour
{
    /**
     * The one ProgressionState in the game.
     */
    public static ProgressionState Instance { get; private set; }

    [Header("Live state (watch these in the Inspector during play)")]
    [SerializeField] private Realm currentRealm = Realm.Reality;
    [SerializeField] private int currentSegment = 1;
    [SerializeField] private List<string> solvedPuzzles = new List<string>();
    [SerializeField] private SwitchPoint activeSwitchPoint;
    [SerializeField] private bool endingStarted;
    [SerializeField] private int pills;
    private int endingChoiceVersion;

    /**
     * Fired after the realm changes. Argument is the new realm.
     */
    public event Action<Realm> RealmChanged;
    /**
     * Fired when a switch attempt is refused ("reality resists").
     */
    public event Action<SwitchBlockReason> SwitchDenied;
    /**
     * Fired the first time a puzzle is marked solved. Argument is its ID.
     */
    public event Action<string> PuzzleSolved;
    /**
     * Fired when the player moves to a different segment.
     */
    public event Action<int> SegmentChanged;
    /**
     * Fired once when the ending begins. The ending screen listens for this to show the final choice.
     */
    public event Action EndingStarted;
    /**
     * Fired when the player makes the final choice. Argument is the chosen ending.
     */
    public event Action<EndingChoice> EndingChosen;

    /**
     * The realm the player is currently in.
     */
    public Realm CurrentRealm => currentRealm;
    /**
     * The segment the player is currently in (1-based).
     */
    public int CurrentSegment => currentSegment;
    /**
     * True once the ending has begun.
     */
    public bool HasEndingStarted => endingStarted;
    /**
     * The player's selected ending, or null until they make a choice.
     */
    public EndingChoice? SelectedEnding { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------- Puzzles ----------

    /**
     * Marks a puzzle as solved. Safe to call more than once.
     * @param puzzleId The puzzle's ID, e.g. "S1_Door".
     */
    public void MarkPuzzleSolved(string puzzleId)
    {
        if (string.IsNullOrEmpty(puzzleId) || solvedPuzzles.Contains(puzzleId)) return;
        solvedPuzzles.Add(puzzleId);
        PuzzleSolved?.Invoke(puzzleId);
    }

    /**
     * Returns true if the puzzle with this ID has been solved.
     * @param puzzleId The puzzle's ID, e.g. "S2_Login".
     * @return True if that puzzle has been solved.
     */
    public bool IsPuzzleSolved(string puzzleId) => solvedPuzzles.Contains(puzzleId);

    // ---------- Segments ----------

    /**
     * Sets the segment the player is in. Call when they cross into a new one.
     * @param segment The number of the segment the player just entered.
     */
    public void SetSegment(int segment)
    {
        if (segment == currentSegment) return;
        currentSegment = segment;
        SegmentChanged?.Invoke(currentSegment);
    }

    // ---------- Ending ----------

    /**
     * Starts the ending hand-off and fires EndingStarted. Called by EndingTrigger
     * at the final exit (or by the debug overlay). Ignored if the ending already started.
     */

    public void StartEnding()
    {
        if (endingStarted) return;
        endingStarted = true;
        int choiceVersion = endingChoiceVersion;
        EndingStarted?.Invoke();
        if (choiceVersion == endingChoiceVersion && SelectedEnding.HasValue)
            EndingChosen?.Invoke(SelectedEnding.Value);
    }

    /**
     * Records the player's first final choice. Fires EndingChosen once the ending has started.
     * @param choice The ending the player picked.
     */
    public void ChooseEnding(EndingChoice choice)
    {
        if (SelectedEnding.HasValue) return;
        SelectedEnding = choice;
        endingChoiceVersion++;
        if (endingStarted) EndingChosen?.Invoke(choice);
    }

    // ---------- Pills ----------

    /**
     * Fired when the pill count changes. Argument is the new count.
     */
    public event Action<int> PillsChanged;

    /**
     * How many pills the player has left.
     */
    public int Pills => pills;

    /**
     * Sets the pill count. Called when a segment starts.
     * @param amount The new pill count. Values below 0 become 0.
     */
    public void SetPills(int amount)
    {
        pills = Mathf.Max(0, amount);
        PillsChanged?.Invoke(pills);
    }

    /**
     * Adds pills to the player's current count.
     * @param amount The number of pills to add.
     */
    public void AddPills(int amount)
    {
        if (amount <= 0) return;
        SetPills(pills + amount);
    }

    // ---------- Switching ----------

    /**
     * Returns why switching is blocked right now, or None if it is allowed.
     * @return The reason switching is blocked, or SwitchBlockReason.None if it is allowed.
     */
    public SwitchBlockReason GetSwitchBlockReason()
    {
        if (activeSwitchPoint == null) return SwitchBlockReason.NotAtSwitchPoint;
        if (!activeSwitchPoint.IsUnlocked) return SwitchBlockReason.PuzzleUnsolved;
        return SwitchBlockReason.None;
    }

    /**
     * Returns true if the player is allowed to switch realms right now.
     * @return True if the player may switch realms right now.
     */
    public bool CanSwitch() => GetSwitchBlockReason() == SwitchBlockReason.None;

    /**
     * Call this when the player presses the switch key. If switching is allowed,
     * flips the realm, fires RealmChanged and returns true. If not, fires
     * SwitchDenied and returns false.
     * @return True if the switch happened, false if it was denied.
     */

    public bool TrySwitch()
    {
        SwitchBlockReason reason = GetSwitchBlockReason();
        if (reason != SwitchBlockReason.None)
        {
            SwitchDenied?.Invoke(reason);
            return false;
        }
        if (pills > 0) SetPills(pills - 1);
        currentRealm = currentRealm == Realm.Reality ? Realm.Dream : Realm.Reality;
        RealmChanged?.Invoke(currentRealm);
        return true;
    }

    /**
     * Called by SwitchPoint when the player walks in. Teammates don't need this.
     * @param point The switch point the player walked into.
     */
    public void EnterSwitchPoint(SwitchPoint point) => activeSwitchPoint = point;

    /**
     * Called by SwitchPoint when the player walks out. Teammates don't need this.
     * @param point The switch point the player walked out of.
     */
    public void ExitSwitchPoint(SwitchPoint point)
    {
        if (activeSwitchPoint == point) activeSwitchPoint = null;
    }
}