using TfgVrEkman;
using TfgVrEkman.Experiment;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private SessionFlow sessionFlow;

    public SessionPhase CurrentPhase
    {
        get { return sessionFlow != null ? sessionFlow.CurrentPhase : SessionPhase.Connection; }
    }

    public string ParticipantId
    {
        get { return sessionFlow != null ? sessionFlow.CurrentParticipantId : string.Empty; }
    }

    public string SessionId
    {
        get { return sessionFlow != null ? sessionFlow.CurrentSessionId : string.Empty; }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (sessionFlow == null)
        {
            sessionFlow = GetComponent<SessionFlow>();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void RestartToRegistration()
    {
        if (sessionFlow != null)
        {
            sessionFlow.RestartFromRegistration();
        }
    }
}
