using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

public class RoutingSignalController : MonoBehaviour
{
    [Header("Route Popup")]
    public GameObject routePopup;
    public Button mainLineButton;
    public Button loopLineButton;

    [Header("Visibility Toggle")]
    public GameObject[] mainLineOnlyObjects;
    public GameObject[] loopLineOnlyObjects;

    [Header("Signal Lights (RLS 42)")]
    public SpriteRenderer[] signalLights;

    [Header("Junction Signal (RS42)")]
    public JunctionSignalController junctionSignal;

    [Header("Junction Node (owns Main/Loop routes)")]
    public TrackNode[] junctionNodes;   // replace single junctionNode  // ===========    Query ID DSAI: 22-42-14    =============
    public string mainRouteID = "M01"; // EXACT match to node's Routes list
    public string loopRouteID = "TX1"; // EXACT match to node's Routes list

// ===========     Query ID DSAI: 15-37-22   =============
    [Header("Interlock")]
    [Tooltip("P72 to lock while RLS52 is on Loop and loop-side tracks are occupied")]
    public SignalController interlockTarget;

    [Tooltip("Loop-side tracks whose occupancy triggers the lock on P72")]
    public TrackLineController[] guardTracks;

    [HideInInspector] public bool externalLock = false;
// ===========     Query ID DSAI: 15-37-22   =============

    public bool IsLoopLineActive => isLoopLineActive;
    public bool routeLocked = false;
    private bool isLoopLineActive = false;
    private Coroutine transitionCoroutine;
    private static RoutingSignalController activeSignal;    // CRITICAL FIX: Tracks exactly which routing signal is currently open

    void Start()
    {
        if (mainLineButton != null) mainLineButton.onClick.AddListener(OnMainLineSelected);
        if (loopLineButton != null) loopLineButton.onClick.AddListener(OnLoopLineSelected);
        if (routePopup != null) routePopup.SetActive(false);
        UpdateButtonStates();

        foreach (var obj in loopLineOnlyObjects) 
        {
            if (obj != null) 
            {
                obj.SetActive(false);
            }
        }
    }

    void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        // Set THIS specific router as the active one when clicked
        activeSignal = this;
        
        if (routePopup != null)
        {
            routePopup.SetActive(true);
            UpdateButtonStates();
        }
    }

    void Update()
    {
        DriveInterlock();   // ===========     Query ID DSAI: 15-37-22   =============

        // CRITICAL FIX: Only the active router runs UI and closing checks
        if (activeSignal == this)
        {
            if (routePopup != null && routePopup.activeSelf)
            {
                UpdateButtonStates();

                if (Input.GetMouseButtonDown(0))
                {
                    if (!EventSystem.current.IsPointerOverGameObject() && !IsMouseOverThisSignal())
                    {
                        routePopup.SetActive(false);
                        activeSignal = null; // Clear active state when closed
                    }
                }
            }
        }
    }

// ===========     Query ID DSAI: 15-37-22   =============
    void DriveInterlock()
    {
// ===========     Query ID DSAI: 16-10-23   =============
        if (interlockTarget == null) return;

        // "Has the operator committed the route to Loop?"
        bool loopActive = IsLoopLineActive;

        // "Is a train physically in the loop block?"
        bool loopOccupied = false;
        if (guardTracks != null)
            foreach (var t in guardTracks)
                if (t != null && t.isCurrentlyOccupied) { loopOccupied = true; break; }

        // Lock P72 on EITHER condition.
        // - Loop selected, no train yet  → lock (route committed)
        // - Loop selected, train present → lock
        // - Back to Main, loop empty     → unlock
        interlockTarget.externalLock = loopActive || loopOccupied;
// ===========     Query ID DSAI: 16-10-23   =============
    }
// ===========     Query ID DSAI: 15-37-22   =============

    bool IsMouseOverThisSignal()
    {
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(mousePos, Vector2.zero);
        return hit.collider != null && hit.collider.gameObject == gameObject;
    }

    void UpdateButtonStates()
    {
// ===========     Query ID DSAI: 15-37-22   =============
        if (externalLock)
        {
            if (mainLineButton != null) mainLineButton.interactable = false;
            if (loopLineButton != null) loopLineButton.interactable = false;
            return;
        }
// ===========     Query ID DSAI: 15-37-22   =============

        bool locked = routeLocked || (junctionSignal != null && junctionSignal.currentColor != "Red");

        if (mainLineButton != null) mainLineButton.interactable = !locked && isLoopLineActive;
        if (loopLineButton != null) loopLineButton.interactable = !locked && !isLoopLineActive;
    }

    public void UnlockRoute()
    {
        routeLocked = false;
        UpdateButtonStates();
    }

    void OnMainLineSelected()
    {
        // HARD BLOCK: If this router isn't the active one, ignore the button click
        if (activeSignal != this) return;

        StopTransition();
        isLoopLineActive = false;

// ===========    Query ID DSAI: 22-42-14    =============
        foreach (var n in junctionNodes)
            if (n != null) n.SetActiveRoute(mainRouteID);
// ===========    Query ID DSAI: 22-42-14    =============

        if (routePopup != null) 
            routePopup.SetActive(false);
        
        activeSignal = null; // Release control
        transitionCoroutine = StartCoroutine(MainLineTransition());
    }

    void OnLoopLineSelected()
    {
        // HARD BLOCK: If this router isn't the active one, ignore the button click
        if (activeSignal != this) return;

        StopTransition();
        isLoopLineActive = true;

// ===========    Query ID DSAI: 22-42-14    =============
    foreach (var n in junctionNodes)
        if (n != null) n.SetActiveRoute(loopRouteID);
// ===========    Query ID DSAI: 22-42-14    =============

        if (routePopup != null) 
            routePopup.SetActive(false);
        
        activeSignal = null; // Release control
        transitionCoroutine = StartCoroutine(LoopLineTransition());
    }

    void StopTransition()
    {
        if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
        transitionCoroutine = null;
    }

    IEnumerator MainLineTransition()
    {
        foreach (var light in signalLights)
            if (light != null) light.color = Color.gray;

        yield return new WaitForSeconds(1.0f);

        foreach (var obj in loopLineOnlyObjects) 
            if (obj != null) 
                obj.SetActive(false);
        
        yield return new WaitForSeconds(1.5f);

        foreach (var obj in mainLineOnlyObjects) if (obj != null) obj.SetActive(true);

        yield return new WaitForSeconds(1.0f);

        if (junctionSignal != null) junctionSignal.ForceSignalRed();

        routeLocked = false;
        UpdateButtonStates();
        transitionCoroutine = null;
    }

    IEnumerator LoopLineTransition()
    {
        foreach (var obj in mainLineOnlyObjects) if (obj != null) obj.SetActive(false);

        yield return new WaitForSeconds(1.5f);

        //Debug.Log("dalay 1.5 at LoopLienTracsition");

        foreach (var obj in loopLineOnlyObjects) if (obj != null) obj.SetActive(true);

        yield return new WaitForSeconds(1.0f);

        //Debug.Log("dalay 1 at LoopLienTracsition");

        foreach (var light in signalLights)
            if (light != null) light.color = Color.white;
      
// ===========    Query ID:01.31-19    =============
        // CHANGE: Set RS42 signal to Yellow AND color loop tracks
        if (junctionSignal != null)
        {
            junctionSignal.SetLights("Yellow");
            junctionSignal.currentColor = "Yellow";

            // ADD: Color loop tracks Yellow (not just white lights)
            foreach (var t in junctionSignal.loopLineTracks)
                if (t != null) t.UpdateTrackColor("Yellow");
            foreach (var t in junctionSignal.sharedTracks)
                if (t != null) t.UpdateTrackColor("Yellow");
        }
// ===========    Query ID:01.31-19    =============

        UpdateButtonStates();
        transitionCoroutine = null;
    }

    void OnDestroy()
    {
        StopTransition();
        if (mainLineButton != null) mainLineButton.onClick.RemoveAllListeners();
        if (loopLineButton != null) loopLineButton.onClick.RemoveAllListeners();
    }
}