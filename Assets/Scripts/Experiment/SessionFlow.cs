using System.Collections;
using System.Collections.Generic;
using TfgVrEkman.Api;
using TfgVrEkman.UI;
using TfgVrEkman.VR;
using UnityEngine;

namespace TfgVrEkman.Experiment
{
    public sealed class SessionFlow : MonoBehaviour
    {
        [Header("Scene refs")]
        public SessionApiClient Api;
        public QuestionnairePanelUI Questionnaire;
        public HandTrajectorySampler HandSampler;
        public FaceTrackingProvider FaceProvider;
        public EmotionResponsePanel Panel;
        public ResultBuffer Buffer;

        [Header("Panels")]
        [SerializeField] private RegisterPanel registerPanel;
        [SerializeField] private BriefingPanel briefingPanel;
        [SerializeField] private QuestionnairePanelUI questionnairePanel;
        [SerializeField] private EmotionResponsePanel trialPanel;
        [SerializeField] private FinalPanel finalPanel;

        [Header("Services")]
        [SerializeField] private ParticipantService participantService;
        [SerializeField] private SessionService sessionService;
        [SerializeField] private QuestionnaireService questionnaireService;
        [SerializeField] private ResultsService resultsService;
        [SerializeField] private ImageService imageService;

        [Header("VR helpers")]
        [SerializeField] private HandTrackingManager handTrackingManager;
        [SerializeField] private TeleportManager teleportManager;
        [SerializeField] private TrialRecorder trialRecorder;
        [SerializeField] private AppConfig config;

        private Coroutine _flowRoutine;
        private bool _connected;
        private bool _uploadPending;
        private int _participantSequence = 1;
        private ParticipantResponse _participant;
        private SessionResponse _session;

        public SessionPhase CurrentPhase { get; private set; } = SessionPhase.Connection;

        public string CurrentParticipantId
        {
            get { return _participant != null ? _participant.ParticipantId : string.Empty; }
        }

        public string CurrentSessionId
        {
            get { return _session != null ? _session.session_id : string.Empty; }
        }

        private void Start()
        {
            if (config == null && Api != null)
            {
                config = Api.Config;
            }

            if (config == null || config.AutoStartOnPlay)
            {
                BeginFlow();
            }
        }

        public void BeginFlow()
        {
            ResolveDependencies();
            if (_flowRoutine == null)
            {
                _flowRoutine = StartCoroutine(RunMainLoop());
            }
        }

        public void RestartFromRegistration()
        {
            _connected = true;
            ResolveDependencies();

            if (_flowRoutine != null)
            {
                StopCoroutine(_flowRoutine);
            }

            _flowRoutine = StartCoroutine(RunMainLoop());
        }

        private IEnumerator RunMainLoop()
        {
            ResolveDependencies();
            HideAllPanels();

            if (!_connected)
            {
                yield return RunConnectionPhase();
                _connected = true;
            }

            while (true)
            {
                ResetSessionState();
                yield return RunRegistrationPhase();
                yield return RunBriefingPhase();
                yield return RunSessionCreationPhase();
                yield return RunQuestionnairePhase();
                yield return RunExperimentPhase();
                yield return RunUploadPhase();
                yield return RunFinalPhase();
            }
        }

        private IEnumerator RunConnectionPhase()
        {
            SetPhase(SessionPhase.Connection);
            while (true)
            {
                var success = false;
                var error = string.Empty;

                if (Api == null)
                {
                    success = false;
                    error = "ApiClient is not configured.";
                }
                else
                {
                    yield return Api.HealthCheck((ok, message) =>
                    {
                        success = ok;
                        error = message;
                    });
                }

                if (success)
                {
                    finalPanel?.Hide();
                    yield break;
                }

                yield return WaitForRetry("Connection failed", error);
            }
        }

        private IEnumerator RunRegistrationPhase()
        {
            SetPhase(SessionPhase.Registration);
            while (true)
            {
                var request = BuildDefaultParticipantRequest();

                if (registerPanel != null)
                {
                    registerPanel.Show(_participantSequence);
                    yield return new WaitUntil(() => registerPanel.HasSubmission);
                    request = registerPanel.ConsumeSubmission();
                    registerPanel.Hide();
                }

                var success = false;
                var error = string.Empty;
                ParticipantResponse participant = null;

                if (participantService == null)
                {
                    error = "ParticipantService is not configured.";
                }
                else
                {
                    yield return participantService.Create(request, (ok, response, message) =>
                    {
                        success = ok;
                        participant = response;
                        error = message;
                    });
                }

                if (success && participant != null)
                {
                    _participant = participant;
                    _participantSequence++;
                    LocalStorage.SaveRuntimeState(BuildRuntimeState(SessionPhase.Registration));
                    yield break;
                }

                yield return WaitForRetry("Participant registration failed", error);
            }
        }

        private IEnumerator RunBriefingPhase()
        {
            SetPhase(SessionPhase.Briefing);

            if (briefingPanel != null)
            {
                briefingPanel.Show();
                yield return new WaitUntil(() => briefingPanel.HasReadySignal);
                briefingPanel.ConsumeReady();
                briefingPanel.Hide();
            }
            else
            {
                yield return null;
            }
        }

        private IEnumerator RunSessionCreationPhase()
        {
            SetPhase(SessionPhase.SessionCreation);
            while (true)
            {
                var success = false;
                var error = string.Empty;
                SessionResponse session = null;

                if (sessionService == null)
                {
                    error = "SessionService is not configured.";
                }
                else
                {
                    yield return sessionService.Create(CurrentParticipantId, GetScenario(), (ok, response, message) =>
                    {
                        success = ok;
                        session = response;
                        error = message;
                    });
                }

                if (!success || session == null)
                {
                    yield return WaitForRetry("Session creation failed", error);
                    continue;
                }

                _session = session;
                Debug.Log("[SessionFlow] Session created: " + _session.session_id +
                          " | images=" + (_session.OrderedImages != null ? _session.OrderedImages.Length : 0));
                LocalStorage.SaveRuntimeState(BuildRuntimeState(SessionPhase.SessionCreation));

                if (imageService != null)
                {
                    var preloadOk = false;
                    var preloadError = string.Empty;
                    yield return imageService.PreloadAll(_session.OrderedImages, (ok, message) =>
                    {
                        preloadOk = ok;
                        preloadError = message;
                    });

                    if (!preloadOk)
                    {
                        Debug.LogError("[SessionFlow] Image preload failed: " + preloadError);
                        yield return WaitForRetry("Image preload failed", preloadError);
                        continue;
                    }
                }

                if (trialRecorder != null)
                {
                    trialRecorder.BeginSession(_session.session_id, _session.OrderedImages);
                }

                Buffer?.Clear();
                yield break;
            }
        }

        private IEnumerator RunQuestionnairePhase()
        {
            SetPhase(SessionPhase.Questionnaire);

            QuestionnaireRequest request;
            if (questionnairePanel != null)
            {
                questionnairePanel.Show();
                yield return new WaitUntil(() => questionnairePanel.HasConfirmed);
                request = questionnairePanel.ConsumeSubmission();
                questionnairePanel.Hide();
            }
            else
            {
                request = new QuestionnaireRequest();
            }

            LocalStorage.SaveQuestionnaire(CurrentSessionId, request);

            while (true)
            {
                var success = false;
                var error = string.Empty;

                if (questionnaireService == null)
                {
                    success = true;
                }
                else
                {
                    yield return questionnaireService.Send(CurrentSessionId, request, (ok, message) =>
                    {
                        success = ok;
                        error = message;
                    });
                }

                if (success)
                {
                    yield break;
                }

                yield return WaitForRetry("Questionnaire upload failed", error);
            }
        }

        private IEnumerator RunExperimentPhase()
        {
            SetPhase(SessionPhase.Experiment);

            var images = _session != null ? _session.OrderedImages : null;
            if (images == null)
            {
                yield break;
            }

            for (var i = 0; i < images.Length; i++)
            {
                yield return RunSingleTrial(images[i], i + 1);
            }
        }

        private IEnumerator RunSingleTrial(ImageData image, int order)
        {
            trialPanel?.ShowBlackScreen();
            yield return new WaitForSecondsRealtime(GetBlackScreenSeconds());

            var texture = imageService != null ? imageService.GetCached(image.imatge_id) : null;
            trialPanel?.BeginTrial(image, texture);

            FaceProvider?.BeginTrial();
            HandSampler?.BeginTrial();

            var nextHandSampleAt = Time.realtimeSinceStartup;

            if (trialPanel != null)
            {
                while (!trialPanel.HasConfirmedResponse)
                {
                    if (HandSampler != null && Time.realtimeSinceStartup >= nextHandSampleAt)
                    {
                        HandSampler.SampleTick();
                        nextHandSampleAt = Time.realtimeSinceStartup + (HandSampler.SampleIntervalMs / 1000f);
                    }

                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSecondsRealtime(0.1f);
            }

            if (HandSampler != null && Time.realtimeSinceStartup >= nextHandSampleAt)
            {
                HandSampler.SampleTick();
            }

            var result = new TrialResult
            {
                imatge_id = image.imatge_id,
                ordre = order,
                emocio_correcta = image.emocio,
                emocio_resposta = trialPanel != null && !string.IsNullOrEmpty(trialPanel.SelectedEmotion) ? trialPanel.SelectedEmotion : image.emocio,
                temps_reaccio_ms = trialPanel != null ? trialPanel.LastReactionTimeMs : 0,
                trajectoria_ma = HandSampler != null ? HandSampler.Consume() : new List<Vec3Sample>(),
                face_tracking = FaceProvider != null ? FaceProvider.EndTrial() : new Dictionary<string, float>()
            };

            result.correcta = string.Equals(result.emocio_correcta, result.emocio_resposta, System.StringComparison.OrdinalIgnoreCase);

            trialRecorder?.RecordTrial(result);
            Buffer?.Add(result);

            if (trialPanel != null)
            {
                trialPanel.ShowFeedback(result.emocio_resposta, result.correcta);
            }

            handTrackingManager?.TriggerConfirmHaptics();
            yield return new WaitForSecondsRealtime(GetInterTrialPauseSeconds());

            if (trialPanel != null)
            {
                trialPanel.Hide();
            }
        }

        private IEnumerator RunUploadPhase()
        {
            SetPhase(SessionPhase.Upload);

            var results = trialRecorder != null ? trialRecorder.SnapshotResults() : (Buffer != null ? Buffer.BuildBulk().respostes : new List<TrialResult>());
            _uploadPending = false;

            if (resultsService != null)
            {
                var success = false;
                var error = string.Empty;
                yield return resultsService.UploadBulk(CurrentSessionId, results, (ok, message) =>
                {
                    success = ok;
                    error = message;
                });

                if (!success)
                {
                    _uploadPending = true;
                    LocalStorage.SaveBulkResults(CurrentSessionId, results);
                    Debug.LogWarning("[SessionFlow] Bulk upload failed: " + error);
                }
            }

            if (sessionService != null)
            {
                yield return sessionService.UpdateStatus(
                    CurrentSessionId,
                    "completada",
                    _uploadPending ? "results_saved_locally" : string.Empty,
                    (_, message) =>
                    {
                        if (!string.IsNullOrEmpty(message))
                        {
                            Debug.LogWarning("[SessionFlow] Status update: " + message);
                        }
                    });
            }

            LocalStorage.SaveRuntimeState(BuildRuntimeState(SessionPhase.Upload));
        }

        private IEnumerator RunFinalPhase()
        {
            SetPhase(SessionPhase.Final);

            var totalCount = _session != null && _session.OrderedImages != null ? _session.OrderedImages.Length : 0;
            var correctCount = trialRecorder != null ? trialRecorder.CorrectResults : CountCorrect(Buffer != null ? Buffer.BuildBulk().respostes : null);

            if (finalPanel != null)
            {
                finalPanel.ShowSummary(correctCount, totalCount, _uploadPending);
                yield return new WaitUntil(() => finalPanel.HasNewSessionRequest);
                finalPanel.ConsumeNewSession();
                finalPanel.Hide();
            }
            else
            {
                yield return null;
            }

            LocalStorage.ClearRuntimeState();
        }

        private IEnumerator WaitForRetry(string title, string message)
        {
            SetPhase(SessionPhase.Error);
            var resolvedMessage = string.IsNullOrEmpty(message) ? title : message;
            Debug.LogError("[SessionFlow] " + title + ": " + resolvedMessage);

            if (finalPanel != null)
            {
                finalPanel.ShowBlockingError(title, resolvedMessage);
                yield return new WaitUntil(() => finalPanel.HasRetryRequest);
                finalPanel.ConsumeRetry();
                finalPanel.Hide();
            }
            else
            {
                Debug.LogWarning("[SessionFlow] finalPanel is not configured, retrying automatically.");
                yield return new WaitForSecondsRealtime(1f);
            }
        }

        private ParticipantRequest BuildDefaultParticipantRequest()
        {
            return new ParticipantRequest
            {
                codi = "P" + _participantSequence.ToString("000"),
                edat = 18,
                origen = "unknown",
                exp_vr = "cap",
                genere = "na",
                exp_vr_hores = 0
            };
        }

        private SessionRuntimeState BuildRuntimeState(SessionPhase phase)
        {
            return new SessionRuntimeState
            {
                participant_id = CurrentParticipantId,
                participant_code = _participant != null ? _participant.codi : string.Empty,
                session_id = CurrentSessionId,
                phase = phase.ToString(),
                saved_at_unix = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
        }

        private void ResolveDependencies()
        {
            if (Api == null)
            {
                Api = GetComponent<SessionApiClient>();
            }

            if (Questionnaire != null && questionnairePanel == null)
            {
                questionnairePanel = Questionnaire;
            }

            if (Panel != null && trialPanel == null)
            {
                trialPanel = Panel;
            }

            if (registerPanel == null)
            {
                registerPanel = GetComponentInChildren<RegisterPanel>(true);
            }

            if (briefingPanel == null)
            {
                briefingPanel = GetComponentInChildren<BriefingPanel>(true);
            }

            if (questionnairePanel == null)
            {
                questionnairePanel = GetComponentInChildren<QuestionnairePanelUI>(true);
            }

            if (trialPanel == null)
            {
                trialPanel = GetComponentInChildren<EmotionResponsePanel>(true);
            }

            if (finalPanel == null)
            {
                finalPanel = GetComponentInChildren<FinalPanel>(true);
            }

            if (participantService == null)
            {
                participantService = GetComponent<ParticipantService>();
            }

            if (sessionService == null)
            {
                sessionService = GetComponent<SessionService>();
            }

            if (questionnaireService == null)
            {
                questionnaireService = GetComponent<QuestionnaireService>();
            }

            if (resultsService == null)
            {
                resultsService = GetComponent<ResultsService>();
            }

            if (imageService == null)
            {
                imageService = GetComponent<ImageService>();
            }

            if (handTrackingManager == null)
            {
                handTrackingManager = GetComponentInChildren<HandTrackingManager>(true);
            }

            if (teleportManager == null)
            {
                teleportManager = GetComponentInChildren<TeleportManager>(true);
            }

            if (trialRecorder == null)
            {
                trialRecorder = GetComponent<TrialRecorder>();
            }

            if (HandSampler == null)
            {
                HandSampler = GetComponentInChildren<HandTrajectorySampler>(true);
            }

            if (FaceProvider == null)
            {
                FaceProvider = GetComponentInChildren<FaceTrackingProvider>(true);
            }

            if (Buffer == null)
            {
                Buffer = GetComponent<ResultBuffer>();
            }

            if (config == null && Api != null)
            {
                config = Api.Config;
            }
        }

        private void ResetSessionState()
        {
            _participant = null;
            _session = null;
            _uploadPending = false;
            HideAllPanels();
        }

        private void HideAllPanels()
        {
            registerPanel?.Hide();
            briefingPanel?.Hide();
            questionnairePanel?.Hide();
            trialPanel?.Hide();
            finalPanel?.Hide();
        }

        private void SetPhase(SessionPhase phase)
        {
            CurrentPhase = phase;
            Debug.Log("[SessionFlow] Phase => " + phase);
        }

        private string GetScenario()
        {
            return config != null && !string.IsNullOrEmpty(config.Scenario) ? config.Scenario : "museu";
        }

        private float GetBlackScreenSeconds()
        {
            return (config != null ? config.BlackScreenMs : 200) / 1000f;
        }

        private float GetInterTrialPauseSeconds()
        {
            return (config != null ? config.InterTrialPauseMs : 1500) / 1000f;
        }

        private static int CountCorrect(IList<TrialResult> results)
        {
            if (results == null)
            {
                return 0;
            }

            var correctCount = 0;
            for (var i = 0; i < results.Count; i++)
            {
                if (results[i] != null && results[i].correcta)
                {
                    correctCount++;
                }
            }

            return correctCount;
        }
    }
}
