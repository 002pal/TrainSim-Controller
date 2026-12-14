using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Query ID DSAI: 16-50-18/B + 12-37-21
/// Mutual interlocking between P72 (main) and RLS52 (route selector).
/// 
/// RULE:
///   P72 proceed AND main occupied  → RLS52 locked
///   RLS52 loop active AND loop occupied → P72 locked
/// </summary>
public class MergeInterlockController : MonoBehaviour
{
    [Header("Signals")]
    [Tooltip("P72 — the main-line plain signal")]
    public SignalController p72;

    [Tooltip("RLS52 — the routing selector at this junction")]
    public RoutingSignalController rls52;

    [Header("Main-Side Occupancy")]
    [Tooltip("Tracks that, when occupied, lock RLS52 if P72 is proceed")]
    public TrackLineController[] mainSideTracks;

    [Header("Loop-Side Occupancy")]
    [Tooltip("Tracks that, when occupied, lock P72 if RLS52 is on Loop")]
    public TrackLineController[] loopSideTracks;

    [Header("Options")]
    public bool enableRlsLock = true;
    public bool enableP72Lock = true;

    [Header("Debug")]
    public bool debugLogs = true;

    private bool lastRlsLocked;
    private bool lastP72Locked;

    // LateUpdate so we override whatever the signal scripts decided this frame.
    void LateUpdate()
    {
        bool mainOccupied = AnyOccupied(mainSideTracks);
        bool loopOccupied = AnyOccupied(loopSideTracks);

        bool p72Proceed  = p72   != null && p72.currentColor != "Red";
        bool loopActive  = rls52 != null && rls52.IsLoopLineActive;

        bool lockRls = enableRlsLock && p72Proceed  && mainOccupied;
        bool lockP72 = enableP72Lock && loopActive  && loopOccupied;

        ApplyRlsLock(lockRls);
        ApplyP72Lock(lockP72);
    }

    bool AnyOccupied(TrackLineController[] list)
    {
        if (list == null) return false;
        foreach (var t in list)
            if (t != null && t.isCurrentlyOccupied) return true;
        return false;
    }

    void ApplyRlsLock(bool locked)
    {
        if (rls52 == null) return;

        if (rls52.mainLineButton != null) rls52.mainLineButton.interactable = !locked;
        if (rls52.loopLineButton != null) rls52.loopLineButton.interactable = !locked;

        if (locked != lastRlsLocked)
        {
            lastRlsLocked = locked;
            if (debugLogs)
                Debug.Log($"[Interlock] RLS52 {(locked ? "LOCKED (P72 proceed + main occupied)" : "unlocked")}");
        }
    }

    void ApplyP72Lock(bool locked)
    {
        if (p72 == null) return;

        // Respect the signal's own colour rules, but force-disable on lock
        if (p72.RedBtn != null)
            p72.RedBtn.interactable    = !locked && p72.currentColor != "Red";
        if (p72.YellowBtn != null)
            p72.YellowBtn.interactable = !locked && p72.currentColor != "Yellow";
        if (p72.GreenBtn != null)
            p72.GreenBtn.interactable  = !locked && p72.currentColor != "Green";

        if (locked != lastP72Locked)
        {
            lastP72Locked = locked;
            if (debugLogs)
                Debug.Log($"[Interlock] P72 {(locked ? "LOCKED (Loop active + loop occupied)" : "unlocked")}");
        }

        if (locked && p72.currentColor != "Red")
        {
            // Force P72 to Red — the route is already committed to Loop
            if (p72.signalLightRed    != null) p72.signalLightRed.color    = Color.red;
            if (p72.signalLightYellow != null) p72.signalLightYellow.color = Color.gray;
            if (p72.signalLightGreen  != null) p72.signalLightGreen.color  = Color.gray;
            p72.currentColor = "Red";
        }
    }
}