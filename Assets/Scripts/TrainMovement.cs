using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using TMPro;

public enum TrainType { Local, Goods, Express, Superfast }  // ===========    Query ID DSAI: 12-10-39    =============

public class TrainMovement : MonoBehaviour
{
    [Header("Speed")]
    public float TrainSpeed = 0.4f;
    public float rotationSpeed = 0.1f;
    public float rotationDegPerSec = 180f; // ← NEW: real degrees/second
    public float waypointThreshold = 0.08f;
    private float currentSpeed;

    [Header("Detection")]
    public float noseOffset = 0.25f;
    public float sensorLength = 1f;

    [Header("Route Tracking")]
    public string trainID;

// ===========    Query ID DSAI: 12-10-39    =============
    [Header("Train Info")]
    public TrainType trainType;
// ===========    Query ID DSAI: 12-10-39    =============

// ===========    Query ID DSAI: 16-25-37    =============
    [Header("UI Label")]
    public TMPro.TextMeshPro trainLabel; // <-- ADD THIS
// ===========    Query ID DSAI: 16-25-37    =============

    public TrackLineController startSegment;
    private TrackLineController currentSegment;
    public TrackLineController CurrentSegment => currentSegment;

// ===========    Query ID DSAI: 20-37-20/A    =============
    public TrackNode CurrentNode
    {
        get
        {
            if (currentSegment == null || currentSegment.waypoints == null) return null;
            if (currentNodeIndex < 0 || currentNodeIndex >= currentSegment.waypoints.Length) return null;

            Transform wp = currentSegment.waypoints[currentNodeIndex];
            if (wp == null) return null;

            return wp.GetComponent<TrackNode>();
        }
    }
// ===========    Query ID DSAI: 20-37-20/A    =============

// ===========   Query ID DSAI : 19-38-05    =============
    private readonly HashSet<TrackLineController> physicallyOccupiedSegments = new HashSet<TrackLineController>();
    
    private int currentNodeIndex;
    private bool isEngineRunning;
    private bool isReversed;
    public bool IsEngineRunning => isEngineRunning;

    void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (!isEngineRunning) StartEngine(startSegment);
    }

    void Update()
    {
        if (!isEngineRunning || currentSegment == null || currentSegment.waypoints == null) return;
        MoveTrain();
    }

    private void MoveTrain()
    {
        // Debug.Log($"[{trainID}] seg={currentSegment.name} " +
        //       $"idx={currentNodeIndex}/{currentSegment.waypoints.Length - 1} " +
        //       $"pos={transform.position} tgt={currentSegment.GetWaypointPosition(currentNodeIndex)}");
            
        Vector3 targetPos = currentSegment.GetWaypointPosition(currentNodeIndex);
        bool isHeadingToEndNode = (currentNodeIndex >= currentSegment.waypoints.Length - 1);

        // Signal check ONLY when heading for the end node.
        // Blocked trains still creep forward until they park AT the end node.
        if (isHeadingToEndNode && !CanProceedPastEndNode())
        {
            currentSpeed = 0f;

            // Creep to the end node every frame while blocked — parks at the signal
            transform.position = Vector3.MoveTowards(transform.position, targetPos, TrainSpeed * Time.deltaTime);
            transform.position = Vector3.MoveTowards(transform.position, targetPos, currentSpeed * Time.deltaTime); // ===========    Query ID DSAI: 22-42-14    =============

            // Keep facing the direction of travel while parked
            Vector3 dir = (targetPos - transform.position).normalized;
            if (dir != Vector3.zero)
            {
                float ta = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                if (isReversed) ta += 180f;
                float newZ = Mathf.MoveTowardsAngle(transform.eulerAngles.z, ta, rotationDegPerSec * Time.deltaTime);
                transform.rotation = Quaternion.Euler(0, 0, newZ);
            }
            return;
        }

        //canMove = true;
        currentSpeed = GetSignalAdjustedSpeed();
        transform.position = Vector3.MoveTowards(transform.position, targetPos, currentSpeed * Time.deltaTime);

        Vector3 dirMove = (targetPos - transform.position).normalized;
        if (dirMove != Vector3.zero)
        {
            float targetAngle = Mathf.Atan2(dirMove.y, dirMove.x) * Mathf.Rad2Deg;
            if (isReversed) targetAngle += 180f;

// ===========    Query ID DSAI: 20-23-15    =============
            float newZ = Mathf.MoveTowardsAngle(
                transform.eulerAngles.z,
                targetAngle,
                rotationDegPerSec * Time.deltaTime);

            transform.rotation = Quaternion.Euler(0, 0, newZ);
// ===========    Query ID DSAI: 20-23-15    =============
        }

        if (Vector3.Distance(transform.position, targetPos) <= waypointThreshold)
        {
            if (currentNodeIndex < currentSegment.waypoints.Length - 1)
                currentNodeIndex++;
            else
                TransitionThroughJunction();
        }
    }

    // NODE-WISE ROUTE HANDOFF 
    private void TransitionThroughJunction()
    {
        TrackNode endNode = currentSegment.EndNode;
        if (endNode == null)
        {
            //Debug.LogWarning($"[Train {trainID}] STOP: End node of segment has no TrackNode");
            return;
        }

        NodeRoute route = endNode.GetActiveRoute();
        if (route.nextNode == null || !route.nextNode.gameObject.activeInHierarchy)
        {
            return;
        }

        // The segment we enter is the one whose waypoints START at the route's next node.
        // Parent lookup works if nodes are children of their segment; otherwise drag the
        // segment into the NodeRoute.segment field in the Inspector.
        TrackLineController nextSegment = route.segment != null
            ? route.segment
            : route.nextNode.GetComponentInParent<TrackLineController>();

        if (nextSegment == null || nextSegment.waypoints == null || nextSegment.waypoints.Length == 0)
        {
            //Debug.LogWarning($"[Train {trainID}] STOP: No segment found after node {endNode.nodeID}");
            return;
        }

        //Debug.Log($"[Train {trainID}] Node {endNode.nodeID} --[{route.routeID}]--> Node {route.nextNode.nodeID}");

        currentSegment = nextSegment;
        currentNodeIndex = 0;

        // Overlapping nodes (Node_1 == Node_2 == Node_2A) -> distance is 0.0, skip duplicate
        float distToStart = Vector3.Distance(transform.position, currentSegment.GetWaypointPosition(0));
        if (distToStart <= waypointThreshold * 3f && currentSegment.waypoints.Length > 1)
            currentNodeIndex = 1;
    }

// ===========    Query ID DSAI: 21-17-11    =============
    private bool CanProceedPastEndNode()
    {   
        TrackNode endNode = currentSegment.EndNode;
        if (endNode == null)
        {
            //Debug.LogWarning($"[{trainID}] BLOCK: end node of '{currentSegment.name}' has no TrackNode");
            return false;
        }

        NodeRoute route = endNode.GetActiveRoute();
        if (route.nextNode == null)
        {
            //Debug.LogWarning($"[{trainID}] BLOCK: node {endNode.nodeID} route '{endNode.activeRouteID}' has no nextNode");
            return false;
        }

        TrackLineController branchSegment = route.segment != null
            ? route.segment
            : route.nextNode.GetComponentInParent<TrackLineController>();

        if (branchSegment == null)
        {
            //Debug.LogWarning($"[{trainID}] BLOCK: no branch segment after node {endNode.nodeID}");
            return false;
        }

// ===========    Query ID DSAI: 19-23-09    =============
        // "Ours" = either physically under the train, OR reserved via cascade.
        bool branchIsOurs = IsMyReservation(branchSegment) || physicallyOccupiedSegments.Contains(branchSegment);

        // Check 1 — occupancy: block only if another train occupies it
        if (branchSegment.isCurrentlyOccupied && !branchIsOurs)
        {
            //Debug.Log($"[{trainID}] BLOCK: '{branchSegment.name}' occupied by another train");
            return false;
        }

        // Check 2 — color: block only if not ours
        if (!branchIsOurs &&
            (branchSegment.CurrentStatus == "Red" || branchSegment.CurrentStatus == "Gray"))
        {
            //Debug.Log($"[{trainID}] BLOCK: '{branchSegment.name}' CurrentStatus = {branchSegment.CurrentStatus}");
            return false;
        }

        // Check 3 — signals: only when the branch is genuinely another territory
        if (!branchIsOurs)
        {
            SignalController normalSig =
                endNode.linkedSignal != null ? endNode.linkedSignal :
                branchSegment.linkedSignal;

            JunctionSignalController junctionSig =
                endNode.linkedJunctionSignal != null ? endNode.linkedJunctionSignal :
                branchSegment.linkedJunctionSignal;

            // Fail-safe: a boundary with no signal wired at all
            if (normalSig == null && junctionSig == null)
            {
                //Debug.LogWarning($"[{trainID}] BLOCK: node {endNode.nodeID} has no exit signal");
                return false;
            }

            if (normalSig != null)
            {
                string c = normalSig.GetCurrentSignalColor();
                if (c == "Red" || c == "Gray" || string.IsNullOrEmpty(c))
                {
                    //Debug.Log($"[{trainID}] BLOCK: normal signal = {c}");
                    return false;
                }
            }

            if (junctionSig != null)
            {
                string c = junctionSig.GetCurrentSignalColor();
                if (c == "Red" || c == "Gray" || string.IsNullOrEmpty(c))
                {
                    //Debug.Log($"[{trainID}] BLOCK: junction signal = {c}");
                    return false;
                }
            }

            //Debug.Log($"[{trainID}] endNode={endNode.nodeID} activeRoute='{endNode.activeRouteID}' " +
            //    $"→ nextNode={route.nextNode?.nodeID} seg={route.segment?.name}");
        }
// ===========    Query ID DSAI: 19-23-09    =============
        return true;
    }

    private bool IsMyReservation(TrackLineController branch)
    {
        if (branch == null || physicallyOccupiedSegments == null) return false;
        foreach (var g in physicallyOccupiedSegments)
        {
            if (g == null || g.reserveWith == null) continue;
            foreach (var r in g.reserveWith)
                if (r == branch) return true;
        }
        return false;
    }
// ===========    Query ID DSAI: 21-17-11    =============


    private float GetSignalAdjustedSpeed()
    {
        // Yellow on the segment we're entering (or its end node) = half speed
        TrackNode endNode = currentSegment.EndNode;
        TrackLineController branch = null;
        if (endNode != null)
        {
            var route = endNode.GetActiveRoute();
            branch = route.segment != null ? route.segment : route.nextNode?.GetComponentInParent<TrackLineController>();
        }

        foreach (var sig in new SignalController[] {
            currentSegment.linkedSignal,
            branch != null ? branch.linkedSignal : null })
        {
            if (sig != null && sig.GetCurrentSignalColor() == "Yellow")
                return TrainSpeed * 0.5f;
        }
        foreach (var jsig in new JunctionSignalController[] {
            currentSegment.linkedJunctionSignal,
            branch != null ? branch.linkedJunctionSignal : null,
            endNode != null ? endNode.linkedJunctionSignal : null })
        {
            if (jsig != null && jsig.GetCurrentSignalColor() == "Yellow")
                return TrainSpeed * 0.5f;
        }
        return TrainSpeed;
    }

// ===========   Query ID DSAI : 19-38-05    =============
    void FixedUpdate()
    {   
        if (!isEngineRunning) return;

        int trackLayer = LayerMask.GetMask("Track");
        const float probeRadius = 0.15f;

        // --- 1. Sample belly AND tail every frame ---
        var activeGroups = new HashSet<TrackLineController>();

        foreach (var c in Physics2D.OverlapCircleAll(transform.position, probeRadius, trackLayer))
        {
            var t = c.GetComponentInParent<TrackLineController>();
            if (t != null) activeGroups.Add(t);
        }

        //Vector3 tailPos = transform.position - transform.right * noseOffset;
// ===========   Query ID DSAI: 20-40-29    =============
        // Reverse trains have transform.right pointing AGAINST travel; flip for tail.
        Vector3 forward = isReversed ? -transform.right : transform.right;
        Vector3 tailPos = transform.position - forward * noseOffset;

        foreach (var c in Physics2D.OverlapCircleAll(tailPos, probeRadius, trackLayer))
        {
            var t = c.GetComponentInParent<TrackLineController>();
            if (t != null) activeGroups.Add(t);
        }

        // --- 2. Release groups the train has fully left ---
        var toRelease = new List<TrackLineController>();
        foreach (var g in physicallyOccupiedSegments)
            if (!activeGroups.Contains(g)) toRelease.Add(g);

        foreach (var g in toRelease)
        {
            g.SetOccupied(false);
            physicallyOccupiedSegments.Remove(g);
            //Debug.Log($"[{trainID}] RELEASED → {g.name}");
        }

        // --- 3. Occupy every group currently under the train ---
        foreach (var g in activeGroups)
        {
            if (physicallyOccupiedSegments.Add(g))     // new group
            {
                g.SetOccupied(true);
                //Debug.Log($"[{trainID}] OCCUPIED → {g.name}");
            }
            else if (!g.isCurrentlyOccupied)           // safety restore
            {
                g.SetOccupied(true);
            }
        }

        // --- 4. Per-segment reset (visual only, on groups being left) ---
        // Only reset sprites that belong to a group we've RELEASED this frame,
        // not to a group still occupied.
        foreach (var c in Physics2D.OverlapCircleAll(tailPos, probeRadius, trackLayer))
        {
            var tailGroup = c.GetComponentInParent<TrackLineController>();
            var tailSprite = c.GetComponent<SpriteRenderer>();
            if (tailGroup == null || tailSprite == null) continue;
            if (!physicallyOccupiedSegments.Contains(tailGroup)) continue;  // leaving it
            tailGroup.ResetIndividualSegment(tailSprite);
        }
    }
// ===========   Query ID DSAI : 19-38-05    =============

    public void StartEngine(TrackLineController segment)
    {
        if (segment == null || segment.waypoints == null || segment.waypoints.Length == 0)
        {
            //Debug.LogError($"[Train {trainID}] Cannot start: segment or nodes missing!");
            return;
        }

// ===========    Query ID DSAI: 16-25-37    =============
        // Update the visual label under the train
        if (trainLabel != null)
        {
            trainLabel.text = trainID;
        }
// ===========    Query ID DSAI: 16-25-37    =============

        startSegment = segment;
        currentSegment = segment;
        isEngineRunning = true;
        currentSpeed = TrainSpeed;
        isReversed = (transform.eulerAngles.y > 150f && transform.eulerAngles.y < 210f);
        transform.position = segment.GetWaypointPosition(0);

        if (segment.waypoints.Length > 1)
        {
            Vector3 startDir = (segment.GetWaypointPosition(1) - segment.GetWaypointPosition(0)).normalized;
            if (startDir != Vector3.zero)
            {
                float a = Mathf.Atan2(startDir.y, startDir.x) * Mathf.Rad2Deg;
                if (isReversed) a += 180f;
                transform.rotation = Quaternion.Euler(0, 0, a);
            }
            currentNodeIndex = 1;
        }
        else currentNodeIndex = 0;

        //Debug.Log($"[Train {trainID}] Started on segment with {segment.waypoints.Length} nodes");
    }

    void OnDestroy()
    {
// ===========   Query ID DSAI : 19-38-05    =============
        foreach (var g in physicallyOccupiedSegments)
        {
            if (g != null) g.SetOccupied(false);
        }
        physicallyOccupiedSegments.Clear();
// ===========   Query ID DSAI : 19-38-05    =============
    }
}