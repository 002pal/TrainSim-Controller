using UnityEngine;

[System.Serializable]
public class MergeApproach
{
    [Tooltip("The last node of this approach — where a train announces itself")]
    public TrackNode approachNode;

    [Tooltip("Track segment immediately before the merge (used for occupancy fallback)")]
    public TrackLineController approachTrack;

    [Tooltip("Plain signal guarding this approach (Red / Yellow)")]
    public SignalController approachPlainSignal;

    [Tooltip("Junction signal guarding this approach (Red / Yellow)")]
    public JunctionSignalController approachJunctionSignal;

    [Tooltip("Display name for logs — e.g. 'Main', 'Loop'")]
    public string label = "Approach";

    [HideInInspector] public bool hasRequest;
    [HideInInspector] public float requestTime;
}

/// <summary>
/// Query ID DSAI: 20-37-20
/// Merge node: arbitrates N approaches into 1 shared exit.
/// Reads: TrainMovement.CurrentNode, TrackLineController.isCurrentlyOccupied
/// Writes: SignalController lamps + currentColor, JunctionSignalController aspect
/// Does NOT modify or depend on any existing script's internals.
/// </summary>
public class MergeNode : MonoBehaviour
{
    public enum PriorityPolicy { FirstComeFirstServed, FixedOrder }

    [Header("Approaches (many → one)")]
    public MergeApproach[] approaches = new MergeApproach[2];

    [Header("Merge Output (one → next)")]
    [Tooltip("The TrackNode on this same GameObject")]
    public TrackNode mergeNode;

    [Tooltip("Where the merged block releases — a train reaching this node frees the merge")]
    public TrackNode exitNode;

    [Tooltip("Track segment after the merge")]
    public TrackLineController exitTrack;

    [Header("Arbitration")]
    public PriorityPolicy policy = PriorityPolicy.FirstComeFirstServed;
    [Tooltip("Only used when policy = FixedOrder. Lower index = higher priority.")]
    public int[] fixedPriorityOrder;

    [Header("Timing")]
    public float checkInterval = 0.1f;

    [Header("Trains (auto-discovered if empty)")]
    public TrainMovement[] trains;

    [Header("Debug")]
    public bool debugLogs = true;

    private float nextCheck;
    private bool mergedBlockOccupied;
    private int grantedApproachIndex = -1;

    void Start()
    {
        if (trains == null || trains.Length == 0)
            trains = FindObjectsByType<TrainMovement>(FindObjectsSortMode.None);

        if (mergeNode == null) mergeNode = GetComponent<TrackNode>();
        if (mergeNode == null)
            Debug.LogError($"[MergeNode:{name}] No TrackNode component found.");

        ForceAllRed();
        if (debugLogs)
            Debug.Log($"[MergeNode:{name}] Ready. Approaches={approaches.Length}");
    }

    void Update()
    {
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + checkInterval;

        SampleApproaches();
        SampleExit();
        Arbitrate();
        DriveSignals();
    }

    // ---------- 1. Watch approach nodes + tracks ----------
    void SampleApproaches()
    {
        foreach (var a in approaches)
        {
            if (a == null) continue;

            bool atNode = false;
            foreach (var t in trains)
            {
                if (t == null) continue;
                if (t.CurrentNode == a.approachNode) { atNode = true; break; }
            }

            bool onTrack = a.approachTrack != null && a.approachTrack.isCurrentlyOccupied;
            bool nowRequesting = atNode || onTrack;

            if (nowRequesting && !a.hasRequest)
            {
                a.hasRequest = true;
                a.requestTime = Time.time;
                if (debugLogs)
                    Debug.Log($"[MergeNode:{name}] Request ← '{a.label}'");
            }
            else if (!nowRequesting && a.hasRequest)
            {
                a.hasRequest = false;
                if (debugLogs)
                    Debug.Log($"[MergeNode:{name}] Request cleared ← '{a.label}'");
            }
        }
    }

    // ---------- 2. Release when a train reaches the exit node ----------
    void SampleExit()
    {
        foreach (var t in trains)
        {
            if (t == null) continue;
            if (t.CurrentNode == exitNode && mergedBlockOccupied)
            {
                mergedBlockOccupied = false;
                grantedApproachIndex = -1;
                if (debugLogs)
                    Debug.Log($"[MergeNode:{name}] Exit reached — block clear");
            }
        }

        if (exitTrack != null && exitTrack.isCurrentlyOccupied)
            mergedBlockOccupied = true;
    }

    // ---------- 3. Choose one approach to grant ----------
    void Arbitrate()
    {
        if (grantedApproachIndex >= 0)
        {
            var g = approaches[grantedApproachIndex];
            if (g == null || !g.hasRequest)
            {
                if (debugLogs)
                    Debug.Log($"[MergeNode:{name}] Grant released by '{g?.label}'");
                grantedApproachIndex = -1;
            }
            return;
        }

        if (mergedBlockOccupied) return;

        int winner = SelectWinner();
        if (winner < 0) return;

        grantedApproachIndex = winner;
        mergedBlockOccupied = true;
        if (debugLogs)
            Debug.Log($"[MergeNode:{name}] GRANTED → '{approaches[winner].label}'");
    }

    int SelectWinner()
    {
        if (policy == PriorityPolicy.FirstComeFirstServed)
        {
            int best = -1;
            float bestTime = float.MaxValue;
            for (int i = 0; i < approaches.Length; i++)
            {
                var a = approaches[i];
                if (a == null || !a.hasRequest) continue;
                if (a.requestTime < bestTime) { bestTime = a.requestTime; best = i; }
            }
            return best;
        }

        if (fixedPriorityOrder != null && fixedPriorityOrder.Length > 0)
            foreach (int idx in fixedPriorityOrder)
                if (idx >= 0 && idx < approaches.Length &&
                    approaches[idx] != null && approaches[idx].hasRequest)
                    return idx;

        for (int i = 0; i < approaches.Length; i++)
            if (approaches[i] != null && approaches[i].hasRequest) return i;

        return -1;
    }

    // ---------- 4. Signal output ----------
    void DriveSignals()
    {
        for (int i = 0; i < approaches.Length; i++)
        {
            var a = approaches[i];
            if (a == null) continue;

            string aspect = (i == grantedApproachIndex) ? "Yellow" : "Red";
            ApplyPlain(a.approachPlainSignal, aspect);
            ApplyJunction(a.approachJunctionSignal, aspect);
        }
    }

    void ForceAllRed()
    {
        foreach (var a in approaches)
        {
            if (a == null) continue;
            ApplyPlain(a.approachPlainSignal, "Red");
            ApplyJunction(a.approachJunctionSignal, "Red");
        }
    }

    void ApplyPlain(SignalController sig, string color)
    {
        if (sig == null || sig.currentColor == color) return;

        if (sig.signalLightRed    != null) sig.signalLightRed.color    = Color.gray;
        if (sig.signalLightYellow != null) sig.signalLightYellow.color = Color.gray;
        if (sig.signalLightGreen  != null) sig.signalLightGreen.color  = Color.gray;

        if (color == "Red"    && sig.signalLightRed    != null) sig.signalLightRed.color    = Color.red;
        if (color == "Yellow" && sig.signalLightYellow != null) sig.signalLightYellow.color = Color.yellow;
        if (color == "Green"  && sig.signalLightGreen  != null) sig.signalLightGreen.color  = Color.green;

        sig.currentColor = color;
    }

    void ApplyJunction(JunctionSignalController sig, string color)
    {
        if (sig == null || sig.currentColor == color) return;
        sig.SetLights(color);
        sig.currentColor = color;
    }

    void OnDrawGizmos()
    {
        if (mergeNode != null)
        {
            Gizmos.color = mergedBlockOccupied ? Color.red : Color.green;
            Gizmos.DrawWireSphere(mergeNode.transform.position, 0.4f);
        }

        if (approaches != null)
        {
            for (int i = 0; i < approaches.Length; i++)
            {
                var a = approaches[i];
                if (a?.approachNode == null) continue;
                Gizmos.color = (i == grantedApproachIndex) ? Color.yellow : Color.gray;
                Gizmos.DrawWireSphere(a.approachNode.transform.position, 0.35f);
            }
        }

        if (exitNode != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(exitNode.transform.position, 0.35f);
        }
    }
}
