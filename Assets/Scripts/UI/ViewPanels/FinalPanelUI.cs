using TfgVrEkman.UI;
using UnityEngine;
using UnityEngine.Events;

public class FinalPanelUI : MonoBehaviour
{
    [SerializeField] private FinalPanel finalPanel;

    [SerializeField] private UnityEvent onRetry;
    [SerializeField] private UnityEvent onNewSession;
    [SerializeField] private UnityEvent onCancel;

    private void Awake()
    {
        if (finalPanel == null)
        {
            finalPanel = GetComponent<FinalPanel>();
        }
    }

    public void RequestRetry()
    {
        finalPanel?.RequestRetry();
        onRetry?.Invoke();
    }

    public void RequestNewSession()
    {
        finalPanel?.RequestNewSession();
        onNewSession?.Invoke();
    }

    public void CopyParticipantCode()
    {
        finalPanel?.CopyParticipantCodeToClipboard();
    }

    public void CopyParticipantId()
    {
        finalPanel?.CopyParticipantIdToClipboard();
    }

    public void CopySessionId()
    {
        finalPanel?.CopySessionIdToClipboard();
    }

    public void Cancel()
    {
        onCancel?.Invoke();
    }
}
