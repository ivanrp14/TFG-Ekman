using TfgVrEkman.UI;
using UnityEngine;
using UnityEngine.Events;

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
        // Assuming there's a method to confirm
        onConfirm?.Invoke();
    }

    public void Cancel()
    {
        onCancel?.Invoke();
    }
}