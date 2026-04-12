using TfgVrEkman.UI;
using UnityEngine;
using UnityEngine.Events;

public class BriefingPanelUI : MonoBehaviour
{
    [SerializeField] private BriefingPanel briefingPanel;

    [SerializeField] private UnityEvent onReady;
    [SerializeField] private UnityEvent onCancel;

    private void Awake()
    {
        if (briefingPanel == null)
        {
            briefingPanel = GetComponent<BriefingPanel>();
        }
    }

    public void MarkReady()
    {
        briefingPanel?.MarkReady();
        onReady?.Invoke();
    }

    public void Cancel()
    {
        onCancel?.Invoke();
    }
}