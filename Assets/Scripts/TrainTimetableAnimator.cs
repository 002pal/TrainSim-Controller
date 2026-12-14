// create in GIMINI AI
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class TrainTimetableAnimator : MonoBehaviour
{
    [Header("UI References")]
    public GameObject timetablePanel;        // Drag your entire TimeTable_Panel GameObject here
    public RectTransform timetablePanelRect; // Drag its RectTransform here
    public Button openButton;                // Drag the button that OPENS the panel

    [Header("Slide Coordinates (Anchored Position Y)")]
    public float hiddenYPosition = 600f;     // Off-screen position (top)
    public float shownYPosition = -20f;      // On-screen position (visible view)
    public float animationDuration = 0.3f;   // Speed of the slide

    private bool isOpen = false;
    private Coroutine slideCoroutine;

    void Start()
    {
        if (timetablePanel != null)
        {
            timetablePanel.SetActive(false); // Ensure it starts hidden
        }
    }

    void Update()
    {
        // When the panel is open, listen for any left-click on the screen
        if (isOpen && Input.GetMouseButtonDown(0))
        {
            // Check if click is outside the timetable panel
            bool clickedOutsidePanel = !RectTransformUtility.RectangleContainsScreenPoint(
                timetablePanelRect, Input.mousePosition, null);

            // Check if click is on the open button (so opening it doesn't instantly trigger a close)
            bool clickedOpenButton = false;
            if (openButton != null)
            {
                clickedOpenButton = RectTransformUtility.RectangleContainsScreenPoint(
                    openButton.GetComponent<RectTransform>(), Input.mousePosition, null);
            }

            // If clicked outside the panel AND not clicking the open button, hide it!
            if (clickedOutsidePanel && !clickedOpenButton)
            {
                CloseTimetable();
            }
        }
    }

    // Call this method from your OPEN button OnClick event
    public void OpenTimetable()
    {
        if (isOpen) return;
        isOpen = true;

        if (slideCoroutine != null)
            StopCoroutine(slideCoroutine);

        slideCoroutine = StartCoroutine(SlideRoutine(true));
    }

    // Call this method from a CLOSE button or when clicking outside
    public void CloseTimetable()
    {
        if (!isOpen) return;
        isOpen = false;

        if (slideCoroutine != null)
            StopCoroutine(slideCoroutine);

        slideCoroutine = StartCoroutine(SlideRoutine(false));
    }

    private IEnumerator SlideRoutine(bool opening)
    {
        float targetY = opening ? shownYPosition : hiddenYPosition;

        if (opening)
        {
            timetablePanel.SetActive(true);
            Vector2 startPos = timetablePanelRect.anchoredPosition;
            startPos.y = hiddenYPosition;
            timetablePanelRect.anchoredPosition = startPos;
        }

        Vector2 currentStartPos = timetablePanelRect.anchoredPosition;
        Vector2 endPos = new Vector2(currentStartPos.x, targetY);
        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / animationDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            timetablePanelRect.anchoredPosition = Vector2.Lerp(currentStartPos, endPos, t);
            yield return null;
        }

        timetablePanelRect.anchoredPosition = endPos;

        if (!opening)
        {
            timetablePanel.SetActive(false);
        }
    }
}