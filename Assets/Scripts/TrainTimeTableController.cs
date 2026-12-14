// ===========    Query ID DSAI: 17-08-31     =============
// ===========    Query ID DSAI: 14-58-40A     =============
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;

public class TrainTimeTableController : MonoBehaviour
{
    [Header("UI Refs")]
    public Transform rowContainer;      // Vertical Layout Group parent
    public GameObject rowPrefab;        // prefab with TrainTimeRowUI
    // <-- ADD THIS (If using TextMeshPro, use TMPro.TextMeshProUGUI)    
    public TMPro.TextMeshProUGUI popupTrainNO; // ===========   Query ID DSAI: 21-35-36     =============
    public Text scoreText; // ===========    Query ID DSAI: 12-10-39    =============
    
// ===========   Query ID DSAI: 19-58-33A    =============
    [Header("Endpoint Signals (For Cleanup)")]
    public SignalController forwardSignalController;
    public SignalController reverseSignalController;
// ===========   Query ID DSAI: 19-58-33A    =============

// ===========   Query ID DSAI: 19-58-33    =============
    [Header("Popup UI")]
    public GameObject trainPopupConf; // The shared YES/NO panel

    [Header("Spawn - FORWARD (Left → Right)")]
    public GameObject forwardTrainPrefab;
    public Transform forwardSpawnPoint;
    public TrackLineController forwardFirstTrack;

    [Header("Spawn - REVERSE (Right → Left)")]
    public GameObject reverseTrainPrefab;
    public Transform reverseSpawnPoint;
    public TrackLineController reverseFirstTrack;

    [Header("Station Direction Logic")]
    [Tooltip("Stations located on the LEFT side of the track")]
    public string[] leftStations = { "ST - A" };
    [Tooltip("Stations located on the RIGHT side of the track")]
    public string[] rightStations = { "ST - C" };
// ===========   Query ID DSAI: 19-58-33    =============

    [Header("Capacity")]
    public int maxRows = 6;

    [Header("Timing")]
    public float newEntryInterval = 6f;    // seconds between new rows

    [Header("Station Pools")]
    public string[] stationNames = { "ST-A", "ST-B" };

    [Header("Train No. Range")]
    public int trainNoMin = 100;
    public int trainNoMax = 9999;

// ===========    Query ID DSAI: 20-13-41C    =============
    [Header("Clock Reference")]
    public GameTime gameClock;
// ===========    Query ID DSAI: 20-13-41C    =============

    // 60 minutes = 1:00 AM Change later to 0
    private int lastGeneratedTimeMinutes = 0; // ===========    Query ID DSAI: 20-13-41    =============
    // public int currentScore = 0;  // ===========    Query ID DSAI: 12-10-39    =============
    private readonly List<TrainTimeEntry> entries = new List<TrainTimeEntry>();
    private readonly List<TrainTimeRowUI> rows = new List<TrainTimeRowUI>();

    private float newTimer;

// ===========    Query ID DSAI: 17-40-42A    =============
    public class SpawnedTrainData
    {
        public string trainID;
        public TrainType type;
        public string expectedDestination;
        public int arrivalTimeMins;
        public int dispatchTimeMins;
    }

    // Change this to float!
    public float currentScore = 0f; 
    private float scoreTimer = 0f;
    private System.Collections.Generic.Dictionary<string, SpawnedTrainData> activeTrains = new System.Collections.Generic.Dictionary<string, SpawnedTrainData>();
// ===========    Query ID DSAI: 17-40-42A    =============

    // Tracks which row was clicked
    private TrainTimeEntry pendingSpawnEntry;    // ===========   Query ID DSAI: 19-58-33    =============

    void Start()
    {
        if (trainPopupConf != null) trainPopupConf.SetActive(false);// ===========   Query ID DSAI: 19-58-33    =============
        
        // Seed 3 rows on start so the panel isn't empty
        for (int i = 0; i < 3 && entries.Count < maxRows; i++)
            AddRandomEntry();
        
// ===========    Query ID DSAI: 20-13-41C    =============
        // Subscribe to the clock's update event
        if (gameClock == null) gameClock = FindObjectOfType<GameTime>();
        if (gameClock != null) gameClock.OnUIUpdateTick += UpdateAllStatusesAndUI;
    }

    void OnDestroy()
    {
        // Unsubscribe to prevent memory leaks
        if (gameClock != null) gameClock.OnUIUpdateTick -= UpdateAllStatusesAndUI;
    }
// ===========    Query ID DSAI: 20-13-41C    =============

    void Update()
    {
// ===========    Query ID DSAI: 18-11-35    =============
        // Close popup and cancel spawn if clicking on empty space or a world object
        if (trainPopupConf != null && trainPopupConf.activeSelf && Input.GetMouseButtonDown(0))
        {
            if (!EventSystem.current.IsPointerOverGameObject() && !IsMouseOverSignal())
            {
                trainPopupConf.SetActive(false);
                pendingSpawnEntry = null; // <-- Critical: Cancels the pending spawn
            }
        }
// ===========    Query ID DSAI: 18-11-35    =============

// ===========    Query ID DSAI: 14-58-40    =============
        // 3. Generate new rows on timer (this uses the clock's time to ensure it only adds when the panel is active)
        newTimer += Time.deltaTime;
        if (newTimer >= newEntryInterval)
        {
            newTimer = 0f;
            if (entries.Count < maxRows) AddRandomEntry();
        }
// ===========    Query ID DSAI: 14-58-40    =============

// ===========    Query ID DSAI: 17-40-42A    =============
        // 30-Second Penalty Timer for active trains
        scoreTimer += Time.deltaTime;
        if (scoreTimer >= 30f)
        {
            scoreTimer = 0f;
            PointCalculation();
        }
// ===========    Query ID DSAI: 17-40-42A    =============

    }

// ===========    Query ID DSAI: 18-11-35    =============
    private bool IsMouseOverSignal()
    {
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(mousePos, Vector2.zero);
        return hit.collider != null;
    }
// ===========    Query ID DSAI: 18-11-35    =============

    // ---------------- Click & Spawn Logic ----------------
    public void OnRowClicked(TrainTimeEntry entry)
    {
        pendingSpawnEntry = entry;

        // ===========   Query ID DSAI: 21-35-36     =============
        if (trainPopupConf != null) 
        {
            // Update the popup text with the specific train details
            if (popupTrainNO != null)
                popupTrainNO.text = $"{entry.trainNo}";
            trainPopupConf.SetActive(true);
        }
        // ===========   Query ID DSAI: 21-35-36     =============
    }

    // Link this to the YES button on your popup
    public void OnYesButtonClick()
    {
        if (pendingSpawnEntry == null) return;
        SpawnTrain(pendingSpawnEntry);
        // Remove row from table
        entries.Remove(pendingSpawnEntry);
        pendingSpawnEntry = null;
        
        if (trainPopupConf != null) trainPopupConf.SetActive(false);
        RebuildRows();
    }

    // Link this to the NO button on your popup
    public void OnNoButtonClick()
    {
        pendingSpawnEntry = null;
        if (trainPopupConf != null) trainPopupConf.SetActive(false);
    }

// ===========   Query ID DSAI: 19-58-33    =============
    private void SpawnTrain(TrainTimeEntry entry)
    {
        bool isForward = CheckIsForward(entry.from, entry.to);
        GameObject prefab = isForward ? forwardTrainPrefab : reverseTrainPrefab;
        Transform spawnPoint = isForward ? forwardSpawnPoint : reverseSpawnPoint;
        TrackLineController firstTrack = isForward ? forwardFirstTrack : reverseFirstTrack;

        if (prefab == null || spawnPoint == null || firstTrack == null) return;
        
        // Reverse spawn needs a 180-degree flip
        Quaternion spawnRot = isForward ? spawnPoint.rotation : spawnPoint.rotation * Quaternion.Euler(0, 180, 0);
        GameObject clone = Instantiate(prefab, spawnPoint.position, spawnRot);
        clone.SetActive(true);

        TrainMovement movement = clone.GetComponent<TrainMovement>();
        if (movement != null)
        {
            movement.trainID = entry.trainNo; // Assign Train No. to Train ID
            movement.trainType = entry.type;  // ===========    Query ID DSAI: 12-10-39    =============
            movement.StartEngine(firstTrack);

// ===========    Query ID DSAI: 17-40-42A    =============
            // 1. Store data for active tracking
            SpawnedTrainData data = new SpawnedTrainData
            {
                trainID = entry.trainNo,
                type = entry.type,
                expectedDestination = entry.to,
                arrivalTimeMins = entry.arrivalMinutes,
                dispatchTimeMins = entry.dispatchMinutes
            };
            activeTrains[movement.trainID] = data;

            // 2. Immediate Spawn Penalty (if delayed)
            float currentTime = gameClock != null ? gameClock.currentGameTimeMinutes : 0f;
            TrainStatus currentStatus = GetCurrentStatus(currentTime, data);

            ApplyPenaltyForStatus(data.type, currentStatus);
// ===========    Query ID DSAI: 17-40-42A    =============
        }
    }

    private bool CheckIsForward(string from, string to)
    {
        bool fromLeft = System.Array.Exists(leftStations, s => s == from);
        bool toRight = System.Array.Exists(rightStations, s => s == to);

        // If it starts on the left and goes right -> Forward
        return (fromLeft && toRight);
    }
// ===========   Query ID DSAI: 19-58-33    =============

    // ---------------- Entry Creation ----------------
    void AddRandomEntry()
    {
// ===========    Query ID DSAI: 14-58-40    =============
        var e = new TrainTimeEntry
        {
            trainNo = Random.Range(trainNoMin, trainNoMax + 1).ToString(),
            type = (TrainType)Random.Range(0, System.Enum.GetValues(typeof(TrainType)).Length),
            from = stationNames[Random.Range(0, stationNames.Length)],
        };
// ===========    Query ID DSAI: 14-58-40    =============

        string to;
        int guard = 0;
        do { to = stationNames[Random.Range(0, stationNames.Length)]; }
        while (to == e.from && ++guard < 10);
        e.to = to;

// ===========    Query ID DSAI: 20-13-41    =============
        // Sequential Arrival Time
        // First train gets 0 interval (arrives at 00:00), subsequent trains get 5-45 min
        int interval = (entries.Count == 0) ? 0 : Random.Range(5, 46); 
        lastGeneratedTimeMinutes += interval;

        // Wrap around at 24h
        if (lastGeneratedTimeMinutes >= 1440) lastGeneratedTimeMinutes = 0; // Wrap around at 24h
// ===========    Query ID DSAI: 20-13-41    =============

        e.arrivalMinutes = lastGeneratedTimeMinutes;
        e.arrival24h = $"{e.arrivalMinutes / 60:D2}:{e.arrivalMinutes % 60:D2}";

        // Dispatch Time  (Arrival + 5 to 30 mins gap)
        int dispatchGap = Random.Range(5, 31);
        e.dispatchMinutes = e.arrivalMinutes + dispatchGap;
        e.dispatch24h = $"{e.dispatchMinutes / 60:D2}:{e.dispatchMinutes % 60:D2}";
        // ===========    Query ID DSAI: 14-58-40    =============

        entries.Add(e); // Since time is always moving forward, we can just add to the end
        RebuildRows();
        UpdateAllStatusesAndUI(); // ===========    Query ID DSAI: 14-58-40    =============
    }

// ===========    Query ID DSAI: 14-58-40    =============
    void UpdateAllStatusesAndUI()
    {
// ===========    Query ID DSAI: 20-13-41C    =============
        if (rowContainer == null || rowPrefab == null || gameClock == null) return;
        
        string currentClockString = gameClock.GetFormattedTime();
        float currentTime = gameClock.currentGameTimeMinutes;

        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];

            // Calculate Status based on Game Clock
            if (currentTime < e.arrivalMinutes)
                e.status = TrainStatus.OnTime;
            else if (currentTime >= e.arrivalMinutes && currentTime < e.dispatchMinutes)
                e.status = TrainStatus.Delayed;
            else 
                e.status = TrainStatus.LongDelay;
// ===========    Query ID DSAI: 20-13-41C    =============

            // Update the visual row
            if (i < rows.Count && rows[i] != null)
            {
                rows[i].UpdateUI(e, currentClockString);
            }
        }
    }

    // ---------------- UI sync ----------------
    void RebuildRows()
    {
        // Destroy old row objects
        foreach (var r in rows) if (r != null) Destroy(r.gameObject);
        rows.Clear();

        if (rowPrefab == null || rowContainer == null) return;

        //string currentClockString = $"{(int)currentGameTimeMinutes / 60:D2}:{(int)currentGameTimeMinutes % 60:D2}";

        string currentClockString = gameClock != null ? gameClock.GetFormattedTime() : "00:00";// ===========    Query ID DSAI: 20-13-41C    =============

        foreach (var e in entries)
        {
            GameObject go = Instantiate(rowPrefab, rowContainer);
            TrainTimeRowUI ui = go.GetComponent<TrainTimeRowUI>();
            if (ui != null)
            {
                ui.Setup(e, this); // <-- THIS is the magic line that prevents the error
                ui.UpdateUI(e, currentClockString); // Force immediate text update
                rows.Add(ui);
            }
        }
    }

    public void MarkFulfilled(string trainNo)
    {
        for (int i = 0; i < entries.Count; i++)
            if (entries[i].trainNo == trainNo)
            {
                entries.RemoveAt(i);
                RebuildRows();
                return;
            }
    }

// ===========   Query ID DSAI: 19-58-33A    =============
    // ---------------- Endpoint Cleanup ----------------
    // Update spwanDetect to accept the station name from the trigger
    public void spwanDetect(Collider2D other, string actualStationName)
    {
        TrainMovement train = other.GetComponent<TrainMovement>();
        if (train == null) return;

        // ===========    Query ID DSAI: 12-10-39    =============
        // 1. Calculate Score
        // int pointsEarned = 0;
        // switch (train.trainType)
        // {
        //     case TrainType.Local:     pointsEarned = 1; break;
        //     case TrainType.Express:   pointsEarned = 2; break;
        //     case TrainType.Goods:     pointsEarned = 3; break;
        //     case TrainType.Superfast: pointsEarned = 5; break;
        // }

        // currentScore += pointsEarned;
        // UpdateScoreUI();
        
// ===========    Query ID DSAI: 17-40-42A     =============
        // 1. Check Destination Match
        if (activeTrains.ContainsKey(train.trainID))
        {
            SpawnedTrainData data = activeTrains[train.trainID];

            if (data.expectedDestination == actualStationName)
            {
                currentScore += 2f; // Correct station!
                Debug.Log($"<color=green>[Score]</color> Train {train.trainID} reached correct station {actualStationName}. +2");
            }
            else
            {
                currentScore -= 4f; // Wrong station!
                Debug.Log($"<color=red>[Score]</color> Train {train.trainID} reached WRONG station. Expected {data.expectedDestination}, got {actualStationName}. -4");
            }

            UpdateScoreUI();
            activeTrains.Remove(train.trainID); // Stop tracking
        }
// ===========    Query ID DSAI: 17-40-42A     =============

        // 2. Reset Signals
        if (train.CurrentSegment == forwardFirstTrack || 
           (forwardSignalController != null && train.CurrentSegment == forwardSignalController.linkedTrackManager))
        {
            if (forwardSignalController != null) forwardSignalController.ResetSignal();
        }
        else
        {
            if (reverseSignalController != null) reverseSignalController.ResetSignal();
        }
        // ===========    Query ID DSAI: 12-10-39    =============

        // 3. Remove Row & Destroy Train
        RemoveRow(train.trainID);
        Destroy(other.gameObject);
    }

    public void RemoveRow(string trainNo)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].trainNo == trainNo)
            {
                entries.RemoveAt(i);
                RebuildRows();
                return;
            }
        }
    }

// ===========    Query ID DSAI: 17-40-42A     =============
    private TrainStatus GetCurrentStatus(float currentTime, SpawnedTrainData data)
    {
        if (currentTime < data.arrivalTimeMins) return TrainStatus.OnTime;
        else if (currentTime >= data.arrivalTimeMins && currentTime < data.dispatchTimeMins) return TrainStatus.Delayed;
        else return TrainStatus.LongDelay;
    }

    private void ApplyPenaltyForStatus(TrainType type, TrainStatus status)
    {
        float penalty = 0f;

        if (status == TrainStatus.Delayed)
        {
            switch (type)
            {
                case TrainType.Local: penalty = -0.2f; break;
                case TrainType.Express: penalty = -0.4f; break;
                case TrainType.Goods: penalty = -0.1f; break;
                case TrainType.Superfast: penalty = -1.0f; break;
            }
        }
        else if (status == TrainStatus.LongDelay)
        {
            switch (type)
            {
                case TrainType.Local: penalty = -0.4f; break;
                case TrainType.Express: penalty = -0.8f; break;
                case TrainType.Goods: penalty = -0.2f; break;
                case TrainType.Superfast: penalty = -2.0f; break;
            }
        }

        if (penalty != 0f)
        {
            currentScore += penalty;
            UpdateScoreUI();
        }
    }

    private void PointCalculation()
    {
        if (gameClock == null) return;

        float currentTime = gameClock.currentGameTimeMinutes;

        // Iterate through a copy of the dictionary to avoid modification issues
        foreach (var kvp in activeTrains)
        {
            SpawnedTrainData data = kvp.Value;
            TrainStatus status = GetCurrentStatus(currentTime, data);

            // 1. Standard Delay Penalty
            ApplyPenaltyForStatus(data.type, status);

            // 2. Express/Superfast Late Penalty (-0.5 every 30s if past arrival time)
            if ((data.type == TrainType.Express || data.type == TrainType.Superfast) 
                && currentTime > data.arrivalTimeMins)
            {
                currentScore -= 0.5f;
                UpdateScoreUI();
            }
        }
    }
// ===========    Query ID DSAI: 17-40-42A     =============

// ===========    Query ID DSAI: 12-10-39    =============
    private void UpdateScoreUI()
    {
        if (scoreText != null)
            // scoreText.text = $"{currentScore}";

            // F1 formats to 1 decimal place (e.g. -0.7)
            scoreText.text = $"{currentScore:F1}";  // ===========    Query ID DSAI: 17-40-42A     =============
    }
// ===========    Query ID DSAI: 12-10-39    =============
}
// ===========    Query ID DSAI: 14-58-40A     =============