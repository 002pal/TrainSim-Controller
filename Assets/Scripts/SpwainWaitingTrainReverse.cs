using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class SpwainWaitingTrainReverse : MonoBehaviour, IPointerDownHandler
{
    [Header("Global Signal Connections")]
    public SignalController reverseSignalController;

    [Header("REVERSE SIDE (Right → Left)")]
    public GameObject reverseTrainPrefab;
    public Transform reverseSpawnPoint;
    public TrackLineController reverseFirstTrack;

    [Header("UI Control")]
    public GameObject trainPopupConf;
    public GameObject trainIconInsideContainer;

    [Header("UI Container UI Panels")]
    public Transform trainContainerBoxREV;

    // ===========    Query ID DSAI: 20-40-29A    =============
    public static SpwainWaitingTrainReverse activeReverseOwner;
    // ===========    Query ID DSAI: 20-40-29A    =============

    private int nextTrainID = 50;
    private float REVtimer = 0f;
    private const float SPAWN_INTERVAL = 1.0f;
    private const int MAX_TrainWait = 3;
    private List<GameObject> reverseTrainQueue = new List<GameObject>();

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
                if (activeReverseOwner == this) activeReverseOwner = null;
            }
        }
// ===========    Query ID DSAI: 19-22-30A    =============
        if (reverseTrainQueue.Count < MAX_TrainWait)
        {
            REVtimer += Time.deltaTime;
            if (REVtimer >= SPAWN_INTERVAL)
            {
                TrainArrivedInContainer();
                REVtimer = 0f;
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
        if (trainIconInsideContainer != null && trainContainerBoxREV != null)
        {
            GameObject newUIClone = Instantiate(trainIconInsideContainer, trainContainerBoxREV);
            newUIClone.SetActive(true);
            reverseTrainQueue.Add(newUIClone);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)trainContainerBoxREV);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
// ===========    Query ID DSAI: 19-22-30A    =============
        if (eventData.pointerEnter != gameObject && !eventData.pointerEnter.transform.IsChildOf(transform)) return;
        if (reverseTrainQueue.Count > 0) OpenConfirmationPanel();
// ===========    Query ID DSAI: 19-22-30A    =============
    }

    public void OpenConfirmationPanel()
    {
// ===========    Query ID DSAI: 19-22-30A    =============
        if (reverseTrainQueue.Count == 0) return;
        if (trainPopupConf == null) return;

        activeReverseOwner = this;
        SpwainWaitingTrain.activeForwardOwner = null;          // ← clear the other side
        trainPopupConf.SetActive(true);

        Debug.Log("[Spawner] Reverse claimed the popup");
// ===========    Query ID DSAI: 19-22-30A    =============
    }

    public void OnYesButtonClick()
    {
        if (activeReverseOwner != this) return; // ← guard
        SpwanReverseTrain();
        if (trainPopupConf != null) trainPopupConf.SetActive(false);
        activeReverseOwner = null;              // ← release
    }

    public void OnNoButtonClick()
    {
        if (activeReverseOwner != this) return; // ← guard
        if (trainPopupConf != null) trainPopupConf.SetActive(false);
        activeReverseOwner = null;
    }

    private void SpwanReverseTrain()
    {
        if (reverseTrainPrefab == null || reverseSpawnPoint == null || reverseTrainQueue.Count == 0) return;

        // Flip 180° so the visual front points LEFT
        Quaternion spawnRotation = reverseSpawnPoint.rotation * Quaternion.Euler(0, 180, 0);

        GameObject newTrainClone = Instantiate(reverseTrainPrefab, reverseSpawnPoint.position, spawnRotation);
        newTrainClone.SetActive(true);

        TrainMovement movement = newTrainClone.GetComponent<TrainMovement>();
        if (movement != null)
        {
            movement.trainID = GenerateTrainID();
            movement.StartEngine(reverseFirstTrack);
        }

        GameObject icon = reverseTrainQueue[0];
        reverseTrainQueue.RemoveAt(0);
        Destroy(icon);

        if (trainContainerBoxREV != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)trainContainerBoxREV);
    }

    public void spwanDetect(Collider2D other)
    {
        TrainMovement train = other.GetComponent<TrainMovement>();
        if (train == null)
        {
            Debug.LogWarning($"Trigger fired, but no TrainMovement on {other.gameObject.name}.");
            return;
        }

        if (train.CurrentSegment == reverseFirstTrack ||
            (reverseSignalController != null && train.CurrentSegment == reverseSignalController.linkedTrackManager))
        {
            if (reverseSignalController != null)
                reverseSignalController.ResetSignal();
        }

        Destroy(other.gameObject);
        Debug.Log("Reverse endpoint reached: signal reset, train removed.");
    }

    private string GenerateTrainID()
    {
        string id = nextTrainID.ToString("D2");
        nextTrainID++;
        if (nextTrainID > 99) nextTrainID = 50;
        return id;
    }

    // ===========    Query ID DSAI: 20-40-29A    =============
    void OnDestroy()
    {
        if (activeReverseOwner == this) activeReverseOwner = null;
    }
    // ===========    Query ID DSAI: 20-40-29A    =============
}