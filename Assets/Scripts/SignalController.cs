using UnityEngine; // For SpriteRenderers and GameObjects
using UnityEngine.EventSystems; // Only keep this if you use "IsPointerOverGameObject"
using UnityEngine.UI; // REQUIRED for Button interaction

public class SignalController : MonoBehaviour
{
    [Header("Signal Lights")]
    public SpriteRenderer signalLightRed;
    public SpriteRenderer signalLightYellow;
    public SpriteRenderer signalLightGreen;

    [Header("UI Panels")]
    public GameObject signalChangePopUP;
    public GameObject confirmationPanel;

    [Header("UI Buttons")]
    public Button RedBtn;
    public Button YellowBtn;
    public Button GreenBtn;

    [Header("Track Reference")]
    public TrackLineController linkedTrackManager;

// ===========    Query ID DSAI: 17-47-24    =============
    [Header("Shared Tracks (always colored regardless of route)")]
    public TrackLineController[] sharedTracks;
// ===========    Query ID DSAI: 17-47-24    =============

// ===========     Query ID DSAI: 15-37-22   =============
    [Header("Interlock")]
    [Tooltip("RLS52 to lock while P72 is proceeding and main-side tracks are occupied")]
    public RoutingSignalController interlockTarget;

    [Tooltip("Main-side tracks whose occupancy triggers the lock on RLS52")]
    public TrackLineController[] guardTracks;

    [HideInInspector] public bool externalLock = false;
// ===========     Query ID DSAI: 15-37-22   =============

    private static GameObject currentActivePanel;
    private static SignalController activeSignal;
    private string pendingColor;
    public string currentColor = "Red";

    void Start()
    {
        SetToInitialState();
    }

    public void SetToInitialState()
    {
        currentColor = "Red";
        if (signalLightRed != null) signalLightRed.color = Color.red;
        if (signalLightYellow != null) signalLightYellow.color = Color.gray;
        if (signalLightGreen != null) signalLightGreen.color = Color.gray;
    }

    void Update()
    {
        DriveInterlock();     // ===========     Query ID DSAI: 15-37-22   =============

        // Auto-force Red if train enters while signal is Green/Yellow
        if (linkedTrackManager != null && linkedTrackManager.isCurrentlyOccupied && currentColor != "Red")
        {
            ForceSignalRed();
        }

        // CRITICAL FIX: Only the ACTIVE signal runs UI updates and auto-Red.
        // This stops multiple signals from fighting over shared buttons.
        if (activeSignal == this)
        {

            // Refresh button lock state every frame while popup is open
            if (signalChangePopUP != null && signalChangePopUP.activeSelf)
            {
                UpdateButtonStates();
            }
        }

        bool anyPanelOpen = (currentActivePanel != null && currentActivePanel.activeSelf) || confirmationPanel.activeSelf;

        if (anyPanelOpen && Input.GetMouseButtonDown(0))
        {
            if (!EventSystem.current.IsPointerOverGameObject() && !IsMouseOverSignal())
            {
                if (currentActivePanel != null) currentActivePanel.SetActive(false);
                confirmationPanel.SetActive(false);
                activeSignal = null;
            }
        }
    }

// ===========     Query ID DSAI: 15-37-22   =============
    void DriveInterlock()
    {

// ===========     Query ID DSAI: 16-10-23   =============
        if (interlockTarget == null) return;

        // "Is P72 currently authorizing the main line?"
        bool isProceed = currentColor == "Green" || currentColor == "Yellow";

        // "Is a train physically in the main-line block?"
        bool mainOccupied = false;
        if (guardTracks != null)
            foreach (var t in guardTracks)
                if (t != null && t.isCurrentlyOccupied) { mainOccupied = true; break; }

        interlockTarget.externalLock = isProceed || mainOccupied;
// ===========     Query ID DSAI: 16-10-23   =============
    }
// ===========     Query ID DSAI: 15-37-22   =============

    private bool IsMouseOverSignal()
    {
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(mousePos, Vector2.zero);
        return hit.collider != null;
    }

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        return;

        activeSignal = this;
        currentActivePanel = signalChangePopUP;

        if (signalChangePopUP != null)
        {
            signalChangePopUP.SetActive(true);

            if (YellowBtn != null)
                YellowBtn.gameObject.SetActive(signalLightYellow != null);

            UpdateButtonStates();
        }
    }

    private void UpdateButtonStates()
    {
// ===========     Query ID DSAI: 15-37-22   =============
        // NEW: interlock override — no buttons work while externally locked
        if (externalLock)
        {
            if (RedBtn    != null) RedBtn.interactable    = false;
            if (GreenBtn  != null) GreenBtn.interactable  = false;
            if (YellowBtn != null) YellowBtn.interactable = false;
            return;
        }
// ===========     Query ID DSAI: 15-37-22   =============

        bool trackIsBusy = linkedTrackManager != null && linkedTrackManager.isCurrentlyOccupied;

        if (RedBtn != null) RedBtn.interactable = !trackIsBusy && (currentColor != "Red");
        if (GreenBtn != null) GreenBtn.interactable = !trackIsBusy && (currentColor != "Green");
        if (YellowBtn != null) YellowBtn.interactable = !trackIsBusy && (currentColor != "Yellow");
    }

    // Called by color buttons (Green / Yellow / Red)
    public void SignalChange_confirmPanel(string colorName)
    {
        // HARD BLOCK: if active track is occupied, swallow the click completely
        if (activeSignal == null) return;
        if (activeSignal.linkedTrackManager != null && activeSignal.linkedTrackManager.isCurrentlyOccupied)
            return;

        activeSignal.pendingColor = colorName;

        if (currentActivePanel != null)
            currentActivePanel.SetActive(false);

        confirmationPanel.SetActive(true);
    }

    // Called by YES button
    public void ConfirmChange()
    {
        if (activeSignal == null || string.IsNullOrEmpty(activeSignal.pendingColor)) return;


// ===========    Query ID DSAI: 17-47-24    =============
        if (activeSignal.sharedTracks != null)
        {
            foreach (var t in activeSignal.sharedTracks)
                if (t != null) t.UpdateTrackColor(activeSignal.pendingColor);
        }

        // Debug.Log($"[SignalController] {activeSignal.name} → {activeSignal.pendingColor}, " +
        //   $"shared={(activeSignal.sharedTracks?.Length ?? 0)} tracks");
// ===========    Query ID DSAI: 17-47-24    =============

        // HARD BLOCK: if track became occupied while confirmation was open, cancel
        if (activeSignal.linkedTrackManager != null && activeSignal.linkedTrackManager.isCurrentlyOccupied)
        {
            confirmationPanel.SetActive(false);
            activeSignal = null;
            return;
        }

        if (activeSignal.signalLightRed != null) activeSignal.signalLightRed.color = Color.gray;
        if (activeSignal.signalLightYellow != null) activeSignal.signalLightYellow.color = Color.gray;
        if (activeSignal.signalLightGreen != null) activeSignal.signalLightGreen.color = Color.gray;

        if (activeSignal.pendingColor == "Green") activeSignal.signalLightGreen.color = Color.green;
        if (activeSignal.pendingColor == "Red") activeSignal.signalLightRed.color = Color.red;
        if (activeSignal.pendingColor == "Yellow" && activeSignal.signalLightYellow != null)
            activeSignal.signalLightYellow.color = Color.yellow;

        if (activeSignal.linkedTrackManager != null)
            activeSignal.linkedTrackManager.UpdateTrackColor(activeSignal.pendingColor);

        activeSignal.currentColor = activeSignal.pendingColor;

        confirmationPanel.SetActive(false);
        activeSignal = null;
    }

    public void SignalDenied()
    {
        confirmationPanel.SetActive(false);
        activeSignal = null;
    }

    public void ForceSignalRed()
    {
        currentColor = "Red";
        if (signalLightRed != null) signalLightRed.color = Color.red;
        if (signalLightYellow != null) signalLightYellow.color = Color.gray;
        if (signalLightGreen != null) signalLightGreen.color = Color.gray;

        if (linkedTrackManager != null)
            linkedTrackManager.UpdateTrackColor("Red");

// ===========    Query ID DSAI: 17-47-24    =============
        if (sharedTracks != null)
            foreach (var t in sharedTracks)
                if (t != null) t.UpdateTrackColor("Red");
// ===========    Query ID DSAI: 17-47-24    =============
    }

    public void ResetSignal()
    {
        currentColor = "Red";
        pendingColor = "Red";

        if (signalLightRed != null) signalLightRed.color = Color.red;
        if (signalLightYellow != null) signalLightYellow.color = Color.gray;
        if (signalLightGreen != null) signalLightGreen.color = Color.gray;

        UpdateButtonStates();
    }

// ===========    Query ID DSAI: 12-02-17    =============
    public void SetLights(string color)
    {
        if (signalLightRed    != null) signalLightRed.color    = Color.gray;
        if (signalLightYellow != null) signalLightYellow.color = Color.gray;
        if (signalLightGreen  != null) signalLightGreen.color  = Color.gray;

        if (color == "Red"    && signalLightRed    != null) signalLightRed.color    = Color.red;
        if (color == "Yellow" && signalLightYellow != null) signalLightYellow.color = Color.yellow;
        if (color == "Green"  && signalLightGreen  != null) signalLightGreen.color  = Color.green;

        currentColor = color;
    }
// ===========    Query ID DSAI: 12-02-17    =============

    public string GetCurrentSignalColor()
    {
        return currentColor;
    }
}