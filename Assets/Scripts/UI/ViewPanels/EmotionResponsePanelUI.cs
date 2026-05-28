using TMPro;
using TfgVrEkman.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

public class EmotionResponsePanelUI : MonoBehaviour
{
    [SerializeField] private EmotionResponsePanel emotionResponsePanel;

    [SerializeField] private UnityEvent onConfirm;
    [SerializeField] private UnityEvent onCancel;

    private void Awake()
    {
        if (emotionResponsePanel == null)
        {
            emotionResponsePanel = GetComponent<EmotionResponsePanel>();
        }
    }

    public void ConfirmResponse()
    {
        var selectedObject = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        ConfirmResponseFromObject(selectedObject);
    }

    public void ConfirmResponseFromObject(GameObject source)
    {
        if (emotionResponsePanel == null)
        {
            return;
        }

        var emotion = ExtractDisplayValue(source);
        if (string.IsNullOrWhiteSpace(emotion))
        {
            Debug.LogWarning("[EmotionResponsePanelUI] Could not resolve emotion from button.");
            return;
        }

        emotionResponsePanel.ConfirmEmotion(emotion);
        if (emotionResponsePanel.HasConfirmedResponse)
        {
            onConfirm?.Invoke();
        }
    }

    public void ConfirmResponseWithEmotion(string emotion)
    {
        if (emotionResponsePanel == null)
        {
            return;
        }

        emotionResponsePanel.ConfirmEmotion(emotion);
        if (emotionResponsePanel.HasConfirmedResponse)
        {
            onConfirm?.Invoke();
        }
    }

    public void Cancel()
    {
        onCancel?.Invoke();
    }

    private static string ExtractDisplayValue(GameObject source)
    {
        if (source == null)
        {
            return string.Empty;
        }

        var tmpText = source.GetComponentInChildren<TMP_Text>(true);
        if (tmpText != null && !string.IsNullOrWhiteSpace(tmpText.text))
        {
            return tmpText.text;
        }

        var uiText = source.GetComponentInChildren<Text>(true);
        if (uiText != null && !string.IsNullOrWhiteSpace(uiText.text))
        {
            return uiText.text;
        }

        return source.name;
    }
}
