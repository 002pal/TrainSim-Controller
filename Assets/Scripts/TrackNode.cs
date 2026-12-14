using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public struct NodeRoute
{
    [Tooltip("e.g. \"Main\", \"Loop\", \"Siding\"")]
    public string routeID;

    [Tooltip("The next node to travel to if this route is selected")]
    public TrackNode nextNode;

    [Tooltip("Optional: the visual/occupancy segment this branch belongs to")]
    public TrackLineController segment;
}

public class TrackNode : MonoBehaviour
{
    [Header("Identity")]
    public string nodeID;   // e.g. "Node_1", "Node_2A"

    [Header("Junction Routing (leave empty on plain pass-through nodes)")]
    public string activeRouteID = "Main";
    public List<NodeRoute> routes = new List<NodeRoute>();

    [Header("Signals guarding THIS node (optional)")]
    public SignalController linkedSignal;
    public JunctionSignalController linkedJunctionSignal;

    public bool IsJunction => routes != null && routes.Count > 0;
    public Vector3 Position => transform.position;

    // Returns the selected route (falls back to first if ID not found)
    public NodeRoute GetActiveRoute()
    {
        if (routes == null || routes.Count == 0)
            return default;

        foreach (var r in routes)
        {
            if (r.routeID == activeRouteID && r.nextNode != null)
                return r;
        }
        return routes[0];
    }

    public TrackNode GetNextNode() => GetActiveRoute().nextNode;

    // Call from UI Buttons / Junction Switches
    public void SetActiveRoute(string routeID)
    {
        activeRouteID = routeID;
        //Debug.Log($"[Node {nodeID}] Route switched to: {routeID}");
    }
}