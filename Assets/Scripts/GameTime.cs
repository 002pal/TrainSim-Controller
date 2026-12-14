// ===========    Query ID DSAI: 20-13-41C    =============
using UnityEngine;

public class GameTime : MonoBehaviour
{
    [Header("Settings")]
    public float timeScale = 1f; // 1 real second = 1 game minute
    public float currentGameTimeMinutes = 0f;

    private float uiRefreshTimer = 0f;

    // Event that other scripts can subscribe to
    public System.Action OnUIUpdateTick;

    void Update()
    {
        // Tick the clock forward (using unscaled time so it runs even if the game is paused)
        currentGameTimeMinutes += Time.deltaTime * timeScale;
        
        // Wrap around at 24 hours (1440 minutes)
        if (currentGameTimeMinutes >= 1440f) 
            currentGameTimeMinutes = 0f; 

        // Trigger a UI update every 0.5 seconds
        uiRefreshTimer += Time.deltaTime;
        if (uiRefreshTimer >= 0.5f)
        {
            uiRefreshTimer = 0f;
            OnUIUpdateTick?.Invoke();
        }
    }

    public string GetFormattedTime()
    {
        int totalMins = (int)currentGameTimeMinutes;
        return $"{totalMins / 60:D2}:{totalMins % 60:D2}";
    }
}
// ===========    Query ID DSAI: 20-13-41C    =============