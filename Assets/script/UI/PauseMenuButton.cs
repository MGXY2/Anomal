using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

[RequireComponent(typeof(TextMeshProUGUI))]
[RequireComponent(typeof(CanvasGroup))]
public class PauseMenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("Colors")]
    public Color normalColor = Color.white;
    public Color hoverColor = Color.red;

    [Header("Audio (Optional Override)")]
    [Tooltip("Leave blank to use the default sound from PauseManager.")]
    public AudioClip customHoverSFX;
    public AudioClip customClickSFX;

    [Header("Click Action")]
    public UnityEvent onClick;

    private TextMeshProUGUI buttonText;
    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;

    private Vector2 targetAnchoredPos;
    private Vector2 startAnchoredPos;

    private void Awake()
    {
        buttonText = GetComponent<TextMeshProUGUI>();
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();

        targetAnchoredPos = rectTransform.anchoredPosition;
        // Start 300 units off to the left
        startAnchoredPos = new Vector2(targetAnchoredPos.x - 300f, targetAnchoredPos.y);

        buttonText.color = normalColor;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        buttonText.color = hoverColor;
        PlayHoverSFX();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        buttonText.color = normalColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Don't trigger if interaction was disabled
        if (canvasGroup != null && !canvasGroup.interactable) return;

        PlayClickSFX();
        onClick?.Invoke();
    }

    private void PlayHoverSFX()
    {
        if (PauseManager.Instance == null || PauseManager.Instance.uiAudioSource == null) return;

        AudioClip clipToPlay = customHoverSFX != null ? customHoverSFX : PauseManager.Instance.buttonHoverSFX;
        if (clipToPlay != null)
        {
            PauseManager.Instance.uiAudioSource.pitch = 1f;
            PauseManager.Instance.uiAudioSource.PlayOneShot(clipToPlay);
        }
    }

    private void PlayClickSFX()
    {
        if (PauseManager.Instance == null || PauseManager.Instance.uiAudioSource == null) return;

        AudioClip clipToPlay = customClickSFX != null ? customClickSFX : PauseManager.Instance.buttonClickSFX;
        if (clipToPlay != null)
        {
            PauseManager.Instance.uiAudioSource.pitch = 1f;
            PauseManager.Instance.uiAudioSource.PlayOneShot(clipToPlay);
        }
    }

    public void AnimateIn(float duration)
    {
        StartCoroutine(SlideInRoutine(duration));
    }

    private IEnumerator SlideInRoutine(float duration)
    {
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;

        rectTransform.anchoredPosition = startAnchoredPos;
        canvasGroup.alpha = 0f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;
            t = Mathf.Sin(t * Mathf.PI * 0.5f); // Smooth ease out

            rectTransform.anchoredPosition = Vector2.Lerp(startAnchoredPos, targetAnchoredPos, t);
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, t);
            yield return null;
        }

        rectTransform.anchoredPosition = targetAnchoredPos;
        canvasGroup.alpha = 1f;
    }

    public void InstantHide()
    {
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        rectTransform.anchoredPosition = startAnchoredPos;
    }

    // Fades in cleanly in place (no sliding from left) for the Game Over screen
    public void FadeInOnly(float duration)
    {
        StartCoroutine(FadeInOnlyRoutine(duration));
    }

    private IEnumerator FadeInOnlyRoutine(float duration)
    {
        // FIX: Snap position back to the intended center/target position!
        rectTransform.anchoredPosition = targetAnchoredPos;

        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;
        canvasGroup.alpha = 0f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / duration);
            yield return null;
        }

        canvasGroup.alpha = 1f;
    }
}