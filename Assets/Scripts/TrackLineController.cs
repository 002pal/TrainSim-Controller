using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class TrackLineController : MonoBehaviour
{
    [Header("Node Waypoints (in travel order)")]
    public Transform[] waypoints;   // these should have TrackNode components

    [Header("Colors")]
    public Color defaultColor = new Color(0.42f, 0.42f, 0.42f);
    public Color occupiedColor = Color.red;
    public Color warningColor = Color.yellow;
    public Color goColor = Color.green;

    [Header("Settings")]
    public float clearDelay = 1.5f;

    [Header("References")]
    public SignalController linkedSignal;
    public JunctionSignalController linkedJunctionSignal;
/// Query ID DSAI: 12-02-17
// ===========    Query ID DSAI: 22-19-07    =============
    [Header("Reservation Cascade (occupied together)")]
    [Tooltip("When this group becomes occupied, occupy these too. " + "Use for junction approach → exit reservation.")]
    public TrackLineController[] reserveWith;
// ===========    Query ID DSAI: 22-19-07    =============

// ===========    Query ID DSAI: 21-39-13    =============
    [Header("Reservation Cascade")]
    [Tooltip("Reserved when the junction is set to MAIN")]
    public TrackLineController[] reserveWithMain;
    [Tooltip("Reserved when the junction is set to LOOP")]
    public TrackLineController[] reserveWithLoop;
    [Tooltip("The routing selector at this junction. Leave null if this track is not at a junction.")]
    public RoutingSignalController routeSelector;
// ===========    Query ID DSAI: 21-39-13    =============

    public string CurrentStatus = "Gray";
    public bool isCurrentlyOccupied = false;    // any occupancy (reserved or physical)
    public bool isPhysicallyOccupied = false;      // belly raycast only    // ===========    Query ID DSAI: 19-23-09    =============

    private List<SpriteRenderer> trackSegments = new List<SpriteRenderer>();
    private SpriteRenderer spriteRenderer;
    private Coroutine resetCoroutine;
    private Dictionary<SpriteRenderer, Coroutine> segmentResets = new Dictionary<SpriteRenderer, Coroutine>();

    public TrackNode EndNode =>
        (waypoints != null && waypoints.Length > 0)
        ? waypoints[waypoints.Length - 1].GetComponent<TrackNode>()
        : null;

    void Awake()
    {
        trackSegments.AddRange(GetComponentsInChildren<SpriteRenderer>());
        spriteRenderer = GetComponent<SpriteRenderer>();
        SetColor("Gray");
    }

    private Color GetColor(string status)
    {
        switch (status)
        {
            case "Red": return occupiedColor;
            case "Yellow": return warningColor;
            case "Green": return goColor;
            default: return defaultColor;
        }
    }

    public void SetColor(string status)
    {
        CurrentStatus = status;
        Color col = GetColor(status);
        if (spriteRenderer != null) spriteRenderer.color = col;
        foreach (var seg in trackSegments)
            if (seg != null) seg.color = col;
    }

    public void UpdateTrackColor(string signalColor)
    {
        if (isCurrentlyOccupied) return;
        StopResetTimer();
        SetColor(signalColor);
        if (signalColor == "Red")
            resetCoroutine = StartCoroutine(ResetToGray());
    }

    public Vector3 GetWaypointPosition(int index)
    {
        if (waypoints == null || waypoints.Length == 0) return transform.position;
        return waypoints[Mathf.Clamp(index, 0, waypoints.Length - 1)].position;
    }

    // ---------- Occupancy ----------
    private void StopResetTimer()
    {
        if (resetCoroutine != null) { StopCoroutine(resetCoroutine); resetCoroutine = null; }
    }

    private IEnumerator ResetToGray()
    {
        yield return new WaitForSeconds(clearDelay);
        isCurrentlyOccupied = false;
        isPhysicallyOccupied = false;   // ===========    Query ID DSAI: 19-23-09    =============
        SetColor("Gray");
        resetCoroutine = null;
    }

    public void SetOccupied(bool occupied)
    {
        if (occupied)
        {
            StopResetTimer();
            StopAllSegmentResets();
            isCurrentlyOccupied = true;
            SetColor("Red");
            if (linkedJunctionSignal != null)
                linkedJunctionSignal.OnTrackOccupied(this);

// ===========    Query ID DSAI: 21-39-13    =============
            // Pick the cascade list that matches the current route
            bool loopActive = routeSelector != null && routeSelector.IsLoopLineActive;
            TrackLineController[] active = loopActive ? reserveWithLoop : reserveWithMain;
// ===========    Query ID DSAI: 21-39-13    =============
            
// ===========    Query ID DSAI: 22-19-07    =============
            // NEW: cascade reservation to downstream groups
            foreach (var t in reserveWith)
            {
                if (t != null && !t.isCurrentlyOccupied && !loopActive)
                    t.SetOccupied(true);
                    //  Debug.Log($"[Cascade] {name} → {t.name} ({(loopActive ? "LOOP" : "MAIN")})");
            }
// ===========    Query ID DSAI: 22-19-07    =============

        }
        else
        {
            if (!isCurrentlyOccupied) return;
            StopAllSegmentResets();
            StopResetTimer();
            resetCoroutine = StartCoroutine(ResetToGray());
            // NOTE: no cascade release here — downstream groups are released
            // by their own belly overlap when the train physically leaves them.
        }
    }

// ===========    Query ID DSAI: 19-23-09    =============
    // NEW: reservation — visual + logical only, never sets isPhysicallyOccupied
    public void SetReserved(bool reserved)
    {
        if (reserved)
        {
            isCurrentlyOccupied = true;
            SetColor("Red");
        }
        else
        {
            isCurrentlyOccupied = false;
            isPhysicallyOccupied = false;
            SetColor("Gray");
        }
    }
// ===========    Query ID DSAI: 19-23-09    =============

    public void ResetIndividualSegment(SpriteRenderer segment)
    {
        if (segment == null) return;
        if (segmentResets.TryGetValue(segment, out var old) && old != null)
            StopCoroutine(old);
        segmentResets[segment] = StartCoroutine(SegmentResetRoutine(segment));
    }

    private IEnumerator SegmentResetRoutine(SpriteRenderer segment)
    {
        yield return new WaitForSeconds(clearDelay);
        if (segment != null) segment.color = defaultColor;
        segmentResets.Remove(segment);
    }

    private void StopAllSegmentResets()
    {
        foreach (var kvp in segmentResets)
            if (kvp.Value != null) StopCoroutine(kvp.Value);
        segmentResets.Clear();
    }

    private void OnDrawGizmos()
    {
        if (waypoints == null || waypoints.Length < 2) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i < waypoints.Length - 1; i++)
        {
            if (waypoints[i] != null && waypoints[i + 1] != null)
            {
                Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
                Gizmos.DrawWireSphere(waypoints[i].position, 0.08f);
            }
        }
    }
}