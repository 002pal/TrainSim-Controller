// Query ID DSAI: 17-08-31
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class TrainTimeRowUI : MonoBehaviour, IPointerDownHandler
{
    [Header("Column Texts")]
    public Text trainNoText;
    public Text typeText;
    public Text arrivalTimeText;    // ===========    Query ID DSAI: 14-58-40    =============
    public Text fromText;
    public Text toText;
    public Text dispatchTimeText;    // ===========    Query ID DSAI: 14-58-40    =============
    public Text statusText;
    // Will show the same time for all rows
    public Text currentTimeText;    // ===========    Query ID DSAI: 14-58-40    =============

    [Header("Status Colors")]
    public Color onTimeColor    = new Color(0.5f, 0.5f, 0.0f);   // green
    public Color delayedColor   = new Color(0.945f, 0.596f, 0.000f);   // orange
    public Color longdelayedColor   = new Color(0.906f, 0.008f, 0.008f);   // red
    public Color fulfilledColor = new Color(0.35f, 0.35f, 0.35f);   // grey

// ===========   Query ID DSAI: 19-58-33    =============
    private TrainTimeEntry myEntry;
    private TrainTimeTableController myController;

    public void Setup(TrainTimeEntry entry, TrainTimeTableController controller)
    {
        myEntry = entry;
        myController = controller;
        //Bind(entry);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // PREVENT NULL REFERENCE EXCEPTION
        if (myEntry == null || myController == null) return; 

        // Don't spawn if already fulfilled
        if (myEntry.status == TrainStatus.Fulfilled) return;
        
        if (myController != null)
            myController.OnRowClicked(myEntry);
    }
// ===========   Query ID DSAI: 19-58-33    =============

// ===========    Query ID DSAI: 14-58-40    =============
    public void UpdateUI(TrainTimeEntry e, string currentGameTime)
    {
        myEntry = e;

        if (trainNoText  != null) trainNoText.text  = e.trainNo;
        if (typeText     != null) typeText.text     = e.type.ToString();
        if (arrivalTimeText != null) arrivalTimeText.text = e.arrival24h;
        if (fromText     != null) fromText.text     = e.from;
        if (toText       != null) toText.text       = e.to;
        if (dispatchTimeText != null) dispatchTimeText.text = e.dispatch24h;
        if (statusText   != null) statusText.text   = e.status.ToString();
        if (currentTimeText != null) currentTimeText.text = currentGameTime;

        // Determine Color
        Color statusColor = Color.white;
        switch (e.status)
        {
            case TrainStatus.OnTime:    statusColor = onTimeColor;    break;
            case TrainStatus.Delayed:   statusColor = delayedColor;   break;
            case TrainStatus.LongDelay: statusColor = longdelayedColor; break;
            case TrainStatus.Fulfilled: statusColor = Color.gray;     break;
        }

// ===========   Query ID DSAI: 19-28-31A    =============
        // 3. Apply the color to ALL text components in the row
        // Apply to the whole row (or just statusText if you prefer)
        if (trainNoText  != null) trainNoText.color  = statusColor;
        if (typeText     != null) typeText.color     = statusColor;
        if (arrivalTimeText     != null) arrivalTimeText.color     = statusColor;
        if (dispatchTimeText != null) dispatchTimeText.color = statusColor;
        if (fromText     != null) fromText.color     = statusColor;
        if (toText       != null) toText.color       = statusColor;
        if (statusText   != null) statusText.color   = statusColor;
        if (currentTimeText != null) currentTimeText.color = statusColor; 
// ===========   Query ID DSAI: 19-28-31A    =============
    }
// ===========    Query ID DSAI: 14-58-40    =============
}