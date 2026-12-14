using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class SpwainWaitingTrain : MonoBehaviour, IPointerDownHandler
{
    [Header("Global Signal Connections")]
    public SignalController forwardSignalController;

    [Header("FORWARD SIDE (Left → Right)")]
    public GameObject forwardTrainPrefab;
    public Transform forwardSpawnPoint;
    public TrackLineController forwardFirstTrack;   // segment starting at Node_0

    [Header("UI Control")]
    public GameObject trainPopupConf;
    public GameObject trainIconInsideContainer;

    [Header("UI Container UI Panels")]
    public Transform trainContainerBoxFWD;

// ===========    Query ID DSAI: 20-40-29A    =============
    public static SpwainWaitingTrain activeForwardOwner;
// ===========    Query ID DSAI: 20-40-29A    =============

    private int nextTrainID = 10;

    private float FWDtimer = 0f;
    private const float SPAWN_INTERVAL = 1.0f;
    private const int MAX_TrainWait = 3;

    private List<GameObject> forwardTrainQueue = new List<GameObject>();

    void Start()
    {
        if (trainPopupConf != null) trainPopupConf.SetActive(false);
        if (trainIconInsideContainer != null) trainIconInsideContainer.SetActive(false);
    }

    void Update()
    {
// ===========    Query ID DSAI: 19-22-30A    =============
        if (trainPopupConf != null && trainPopupConf.activeSelf && Input.GetMouseButtonDown(0))
        {
            if (!EventSystem.current.IsPointerOverGameObject() && !IsMouseOverSignal())
            {
                trainPopupConf.SetActive(false);
                if (activeForwardOwner == this) activeForwardOwner = null;
            }
        }
// ===========    Query ID DSAI: 19-22-30A    =============
        if (forwardTrainQueue.Count < MAX_TrainWait)
        {
            FWDtimer += Time.deltaTime;
            if (FWDtimer >= SPAWN_INTERVAL)
            {
                TrainArrivedInContainer();
                FWDtimer = 0f;
            }
        }
    }

    private bool IsMouseOverSignal()
    {
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(mousePos, Vector2.zero);
        return hit.collider != null;
    }

    void TrainArrivedInContainer()
    {
        if (trainIconInsideContainer != null && trainContainerBoxFWD != null)
        {
            GameObject newUIClone = Instantiate(trainIconInsideContainer, trainContainerBoxFWD);
            newUIClone.SetActive(true);
            forwardTrainQueue.Add(newUIClone);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)trainContainerBoxFWD);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
// ===========    Query ID DSAI: 19-22-30A    =============
        // Only claim if the click was on THIS container
        if (eventData.pointerEnter != gameObject &&
            !eventData.pointerEnter.transform.IsChildOf(transform)) return;

        if (forwardTrainQueue.Count > 0) OpenConfirmationPanel();
// ===========    Query ID DSAI: 19-22-30A    =============
    }

    public void OpenConfirmationPanel()
    {
// ===========    Query ID DSAI: 19-22-30A    =============
        if (forwardTrainQueue.Count == 0) return;
        if (trainPopupConf == null) return;

        activeForwardOwner = this;
        SpwainWaitingTrainReverse.activeReverseOwner = null;   // ← clear the other side
        trainPopupConf.SetActive(true);

        Debug.Log("[Spawner] Forward claimed the popup");
// ===========    Query ID DSAI: 19-22-30A    =============
    }

    public void VisibleTrainPopupConf()
    {
        trainPopupConf.SetActive(true);
    }

    public void OnYesButtonClick()
    {
        // ← MUST be first line
        if (activeForwardOwner != this) return;     // ===========    Query ID DSAI: 19-22-30B    =============

        SpwanForwardTrain();
        if (trainPopupConf != null) trainPopupConf.SetActive(false);
        
        activeForwardOwner = null;     // ===========    Query ID DSAI: 19-22-30B    =============
    }

    private void SpwanForwardTrain()
    {
        if (forwardTrainPrefab != null && forwardSpawnPoint != null && forwardTrainQueue.Count > 0)
        {
            GameObject newTrainClone = Instantiate(forwardTrainPrefab, forwardSpawnPoint.position, forwardSpawnPoint.rotation);
            newTrainClone.SetActive(true);

            TrainMovement movement = newTrainClone.GetComponent<TrainMovement>();
            if (movement != null)
            {
                movement.trainID = GenerateTrainID();
                movement.StartEngine(forwardFirstTrack);
            }

            GameObject icon = forwardTrainQueue[0];
            forwardTrainQueue.RemoveAt(0);
            Destroy(icon);

            if (trainContainerBoxFWD != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)trainContainerBoxFWD);
        }
    }

    public void OnNoButtonClick()
    {
        if (trainPopupConf != null) trainPopupConf.SetActive(false);
    }

    // ENDPOINT TRIGGER: reset signal and despawn train
    public void spwanDetect(Collider2D other)
    {
        TrainMovement train = other.GetComponent<TrainMovement>();

        // FIXED: currentGroup -> CurrentSegment
        if (train != null)
        {
            if (train.CurrentSegment == forwardFirstTrack ||
                (forwardSignalController != null && train.CurrentSegment == forwardSignalController.linkedTrackManager))
            {
                if (forwardSignalController != null)
                    forwardSignalController.ResetSignal();
            }

            Destroy(other.gameObject);
            Debug.Log("Endpoint reached: signal reset, train removed.");
        }
        else
        {
            Debug.LogWarning($"Trigger fired, but no TrainMovement on {other.gameObject.name}.");
        }
    }

    private string GenerateTrainID()
    {
        string id = nextTrainID.ToString("D2");
        nextTrainID++;
        if (nextTrainID > 99) nextTrainID = 10;
        return id;
    }

// ===========    Query ID DSAI: 20-40-29A    =============
    void OnDestroy()
    {
        if (activeForwardOwner == this) activeForwardOwner = null;
    }
// ===========    Query ID DSAI: 20-40-29A    =============
}