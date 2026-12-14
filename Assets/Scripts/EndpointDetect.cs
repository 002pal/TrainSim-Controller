// ===========    Query ID DSAI: 17-58-34    =============
using UnityEngine;

public class TrackEndpointDetect : MonoBehaviour
{
    [Header("Spawner / Endpoint Reference")]
    public TrainTimeTableController timetableController;
    
// ===========    Query ID DSAI: 17-40-42A     =============
    [Header("Station Configuration")]
    public string stationName; // Set this in the inspector (e.g., "ST - A", "ST - C")
// ===========    Query ID DSAI: 17-40-42A     =============

    void Start()
    {
        // Auto-assign if attached to the exact same GameObject
        if (timetableController == null)
        {
            timetableController = GetComponent<TrainTimeTableController>();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Debug.Log($"<color=cyan>[TEST SUCCESS] Trigger detected object: {other.gameObject.name}</color>");

        if (timetableController != null)
        {
            // Pass the hit collider into spwanDetect
            timetableController.spwanDetect(other, stationName);
        }
        else
        {
            // Debug.LogError("[EndpointPhysicsTest] SpwainWaitingTrain reference is missing!");
        }
    }
}
// ===========    Query ID DSAI: 17-58-34    =============