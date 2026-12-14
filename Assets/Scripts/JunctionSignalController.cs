using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class JunctionSignalController : MonoBehaviour
{
    [Header("Signal Lights")]
    public SpriteRenderer signalLightRed;
    public SpriteRenderer signalLightYellow;
    public SpriteRenderer signalLightGreen;

    [Header("UI")]
    public GameObject signalChangePopUP;
    public GameObject confirmationPanel;

    [Header("UI Buttons")]
    public Button RedBtn;
    public Button YellowBtn;
    public Button GreenBtn;

// ===========    Query ID DSAI: 12-43-44    =============
    [Header("Routeing Selector")]
    public RoutingSignalController[] routeSelector;
// ===========    Query ID DSAI: 12-43-44    =============

    [Header("Main Line Tracks (colored when main active)")]
    public TrackLineController[] mainLineTracks;

    [Header("Loop Line Tracks (colored when loop active)")]
    public TrackLineController[] loopLineTracks;

    [Header("Shared Tracks (always colored regardless of route)")]
    public TrackLineController[] sharedTracks;

    [Header("Track Reference")]
    public TrackLineController[] linkedTrackManager;

// ===========    Query ID DSAI: 20-28-26    =============
    [Header("Track-Triggered Reset")]
    [Tooltip("Junction holds reset (Red + buttons unlocked) while ANY of these tracks is occupied")]
    public TrackLineController[] resetTriggerTracks;

    [Tooltip("Enable/disable this reset mode without removing the track list")]
    public bool enableTrackTriggerReset = true;
// ===========    Query ID DSAI: 20-28-26    =============
    private bool trackTriggerResetActive = false;
    public static JunctionSignalController activeSignal;
    private static GameObject currentActivePanel;
    private string pendingColor;
    public string currentColor = "Red";

    void Start()
    {
        SetToInitialState();
    }

    public void SetToInitialState()
    {
        currentColor = "Red";
        SetLights("Red");
        SetAllTracksGray();
    }

    void Update()
    {
        bool protectedTrackPhysicallyOccupied = false;
        CheckResetTriggerTracks();
// ===========    Query ID DSAI: 19-23-09    =============
        foreach (var t in mainLineTracks)
            if (t != null && t.isPhysicallyOccupied) { protectedTrackPhysicallyOccupied = true; break; }
        if (!protectedTrackPhysicallyOccupied)
            foreach (var t in loopLineTracks)
                if (t != null && t.isPhysicallyOccupied) { protectedTrackPhysicallyOccupied = true; break; }
        if (!protectedTrackPhysicallyOccupied)
            foreach (var t in sharedTracks)
                if (t != null && t.isPhysicallyOccupied) { protectedTrackPhysicallyOccupied = true; break; }

        // ===========    Query ID DSAI: 18-08-25/A    =============
        if (protectedTrackPhysicallyOccupied && currentColor != "Red" && !trackTriggerResetActive)
            ForceSignalRed();
// ===========    Query ID DSAI: 19-23-09    =============

        if (activeSignal == this)
        {
            if (signalChangePopUP != null && signalChangePopUP.activeSelf)
                UpdateButtonStates();
            bool anyPanelOpen = (currentActivePanel != null && currentActivePanel.activeSelf) || (confirmationPanel != null && confirmationPanel.activeSelf);
            if (anyPanelOpen && Input.GetMouseButtonDown(0))
            {
                if (!EventSystem.current.IsPointerOverGameObject() && !IsMouseOverSignal())
                {
                    if (signalChangePopUP != null) signalChangePopUP.SetActive(false);
                    if (activeSignal.confirmationPanel != null) activeSignal.confirmationPanel.SetActive(false);
                    activeSignal = null;
                    return;
                }
            }
        }
    }

    bool IsMouseOverSignal()
    {
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(mousePos, Vector2.zero);
        return hit.collider != null && hit.collider.gameObject == gameObject;
    }

    void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        activeSignal = this;
        currentActivePanel = signalChangePopUP;

        if (signalChangePopUP != null)
        {
            signalChangePopUP.SetActive(true);
            UpdateButtonStates();
        }
    }

    void UpdateButtonStates()
    {
        bool occupied = IsAnyTrackOccupied();
        //bool routeLocked = routeSelector != null && routeSelector.routeLocked;

        // ===========    Query ID DSAI: 12-43-44    =============
        bool routeLocked = IsAnyRouteLocked();
// ===========    Query ID DSAI: 18-08-25/A    =============
        // NEW: node-triggered unlock overrides occupancy gating
        if (trackTriggerResetActive)
        {
            if (RedBtn    != null) RedBtn.interactable    = currentColor != "Red";
            if (GreenBtn  != null) GreenBtn.interactable  = !routeLocked && currentColor != "Green";
            if (YellowBtn != null) YellowBtn.interactable = !routeLocked && currentColor != "Yellow";
            return;
        }
// ===========    Query ID DSAI: 18-08-25/A    =============

        if (RedBtn != null) RedBtn.interactable = !occupied && currentColor != "Red";
        if (GreenBtn != null) GreenBtn.interactable = !occupied && !routeLocked && currentColor != "Green";
        if (YellowBtn != null) YellowBtn.interactable = !occupied && !routeLocked && currentColor != "Yellow";
    }

    bool IsAnyTrackOccupied()
    {
        foreach (var t in linkedTrackManager) if (t != null && t.isCurrentlyOccupied) return true;
        foreach (var t in mainLineTracks) if (t != null && t.isCurrentlyOccupied) return true;
        foreach (var t in loopLineTracks) if (t != null && t.isCurrentlyOccupied) return true;
        foreach (var t in sharedTracks) if (t != null && t.isCurrentlyOccupied) return true;

        return false;
    }

    public void SignalChange_confirmPanel(string colorName)
    {
        if (activeSignal == null) return;

        activeSignal.pendingColor = colorName;

        if (activeSignal.signalChangePopUP != null)
            activeSignal.signalChangePopUP.SetActive(false);
        if (confirmationPanel != null)
            confirmationPanel.SetActive(true);
    }

    public void ConfirmChange()
    {
        if (activeSignal == null || string.IsNullOrEmpty(activeSignal.pendingColor))
            return;

        // NEW: bypass occupancy block while the trigger latch is on —
        // the reset already fired; the operator is now free to override.
        // ===========    Query ID DSAI: 18-08-25/A    =============
        if (!activeSignal.trackTriggerResetActive && activeSignal.IsAnyTrackOccupied())
        {
            if (activeSignal.confirmationPanel != null)
                activeSignal.confirmationPanel.SetActive(false);
            activeSignal = null;
            return;
        }

        string color = activeSignal.pendingColor;
        activeSignal.SetLights(color);

        // Apply color based on RLS42 route state
        //if (activeSignal.routeSelector != null && activeSignal.routeSelector.IsLoopLineActive)

        // ===========    Query ID DSAI: 12-43-44    =============
        if (activeSignal.IsAnyLoopLineActive())
        {
            foreach (var t in activeSignal.loopLineTracks) if (t != null) t.UpdateTrackColor(color);
            foreach (var t in activeSignal.sharedTracks) if (t != null) t.UpdateTrackColor(color);
        }
        else
        {
            foreach (var t in activeSignal.mainLineTracks) if (t != null) t.UpdateTrackColor(color);
            foreach (var t in activeSignal.sharedTracks) if (t != null) t.UpdateTrackColor(color);
        }

        activeSignal.currentColor = color;
        if (activeSignal.confirmationPanel != null)
            activeSignal.confirmationPanel.SetActive(false);

        activeSignal = null;
    }

    public void SignalDenied()
    {
        if (confirmationPanel != null) confirmationPanel.SetActive(false);
        activeSignal = null;
    }

    public void ForceSignalRed()
    {
        currentColor = "Red";
        SetLights("Red");
        SetAllTracksGray();
    }

    public void SetLights(string color)
    {
        if (signalLightRed != null) signalLightRed.color = Color.gray;
        if (signalLightYellow != null) signalLightYellow.color = Color.gray;
        if (signalLightGreen != null) signalLightGreen.color = Color.gray;

        if (color == "Red" && signalLightRed != null) signalLightRed.color = Color.red;
        if (color == "Yellow" && signalLightYellow != null) signalLightYellow.color = Color.yellow;
        if (color == "Green" && signalLightGreen != null) signalLightGreen.color = Color.green;
    }

    void SetAllTracksGray()
    {
        foreach (var t in mainLineTracks) if (t != null) t.UpdateTrackColor("Gray");
        foreach (var t in loopLineTracks) if (t != null) t.UpdateTrackColor("Gray");
        foreach (var t in sharedTracks) if (t != null) t.UpdateTrackColor("Gray");
    }

// ===========    Query ID DSAI: 12-43-44    =============
    // Checks if ANY connected routing selector is currently set to Loop
    public bool IsAnyLoopLineActive()
    {
        if (routeSelector != null)
        {
            foreach (var rs in routeSelector)
            {
                if (rs != null && rs.IsLoopLineActive) 
                    return true;
            }
        }
        return false;
    }

    // Checks if ANY connected routing selector is currently locked during a transition
    public bool IsAnyRouteLocked()
    {
        if (routeSelector != null)
        {
            foreach (var rs in routeSelector)
            {
                if (rs != null && rs.routeLocked) 
                    return true;
            }
        }
        return false;
    }
// ===========    Query ID DSAI: 12-43-44    =============

    public string GetCurrentSignalColor()
    {
        return currentColor;
    }

// ===========    Query ID DSAI: 20-28-26/A    =============
void CheckResetTriggerTracks()
{
    if (!enableTrackTriggerReset) return;
    if (resetTriggerTracks == null || resetTriggerTracks.Length == 0) return;

    bool anyTriggerOccupied = false;
    foreach (var t in resetTriggerTracks)
        if (t != null && t.isCurrentlyOccupied) { anyTriggerOccupied = true; break; }

    // RISING EDGE only: reset fires ONCE when track first becomes occupied.
    // After that, the operator can override — the latch just keeps buttons unlocked.
    if (anyTriggerOccupied && !trackTriggerResetActive)
    {
        currentColor = "Red";
        SetLights("Red");
        SetAllTracksGray();
        trackTriggerResetActive = true;
        UpdateButtonStates();
        // Debug.Log($"[{name}] Track-triggered reset engaged (buttons unlocked)");
    }
    else if (!anyTriggerOccupied && trackTriggerResetActive)
    {
        trackTriggerResetActive = false;
        // Debug.Log($"[{name}] Track-triggered reset cleared");
    }
    // else: occupied and latch already on — DO NOTHING. Operator's manual
    // change (if any) must survive. This is the key difference from the
    // level-triggered version.
}
// ===========    Query ID DSAI: 20-28-26/A    =============

// ===========    Query ID DSAI: 21-39-13    =============
    public void OnTrackOccupied(TrackLineController track)
    {
        // Junction is now in use → return to Red, lock buttons
        if (currentColor != "Red")
        {
            currentColor = "Red";
            SetLights("Red");
        }
        // Don't wipe the colors set by SetOccupied — the cascade already owns them.
        // Only lock buttons.
        UpdateButtonStates();
        // Debug.Log($"[R42] Track {track.name} occupied → signal locked Red");
    }
// ===========    Query ID DSAI: 21-39-13    =============
}