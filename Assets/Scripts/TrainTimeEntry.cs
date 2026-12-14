//Query ID DSAI: 17-08-31
using UnityEngine;

public enum TrainStatus { OnTime, Delayed, LongDelay, Fulfilled }

[System.Serializable]
public class TrainTimeEntry
{
    public string trainNo;       // "509"
    public TrainType type;       // Local / Goods / Express / Superfast
    
// ===========    Query ID DSAI: 14-58-40    =============
    public int arrivalMinutes;     // internal, for sorting (hours*60 + minutes)
    public string arrival24h;
    public int dispatchMinutes;   // internal, for sorting (hours*60 + minutes)
    public string dispatch24h;
// ===========    Query ID DSAI: 14-58-40    =============
    public string from;          // "station A"
    public string to;            // "station C"
    public TrainStatus status;   // OnTime / Delayed / Fulfilled

    // [HideInInspector] 
    // public TrainStatus status; // Calculated dynamically
}
