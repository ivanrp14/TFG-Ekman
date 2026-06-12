using System.Collections;
using System.Collections.Generic;
using TfgVrEkman.Api;
using TfgVrEkman.UI;
using TfgVrEkman.VR;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        public ResultBuffer Buffer; // Referencia antigua de escenas; los resultados actuales los guarda TrialRecorder.

        [Header("Panels")]
        [SerializeField] private RegisterPanel registerPanel;
        [SerializeField] private BriefingPanel briefingPanel;
        [SerializeField] private QuestionnairePanelUI questionnairePanel;
        [SerializeField] private EmotionResponsePanel trialPanel;
        [SerializeField] private FinalPanel finalPanel;
        [SerializeField] private LoadingPanel loadingPanel;

        [Header("Loading")]
        [SerializeField, Min(0f)] private float loadingDelaySeconds = 0.2f;

        [Header("Services")]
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
        private ParticipantResponse _participant;
        private SessionResponse _session;
        private readonly List<TrialResult> _sessionResults = new List<TrialResult>();
        private Coroutine _loadingRoutine;
        private bool _leavingForMenu;

        public SessionPhase CurrentPhase { get; private set; } = SessionPhase.Connection;

        public string CurrentParticipantId
        {
            get { return _participant != null ? _participant.ParticipantId : string.Empty; }
        }

        public string CurrentParticipantCode
        {
            get { return _participant != null ? _participant.codi : string.Empty; }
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
                _leavingForMenu = false;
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

            _leavingForMenu = false;
            _flowRoutine = StartCoroutine(RunMainLoop());
        }

        private IEnumerator RunMainLoop()
        {
            ResolveDependencies();

            if (ShouldRunPendingFinalQuestionnaireInUi())
            {
                yield return RunPendingFinalQuestionnaireInUi();
                yield break;
            }

            while (true)
            {
                ResetSessionState();
                yield return RunRegistrationPhase();
                if (_leavingForMenu)
                {
                    yield break;
                }

                if (!_connected)
                {
                    yield return RunConnectionPhase();
                    _connected = true;
                }

                yield return RunBriefingPhase();
                yield return RunSessionCreationPhase();
                yield return RunInitialQuestionnairePhase();
                yield return RunExperimentPhase();
                yield return RunUploadPhase();
                yield return RunPostScenarioQuestionnairePhase();
                yield return RunCloseSessionPhase();
                yield return RunFinalExperimentQuestionnairePhase();
                yield return RunFinalPhase();

                if (_leavingForMenu)
                {
                    yield break;
                }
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
                    error = AppLocalization.T("error.api_client_missing");
                }
                else
                {
                    ShowLoading(AppLocalization.T("loading.connecting"));
                    yield return Api.HealthCheck((ok, message) =>
                    {
                        success = ok;
                        error = message;
                    });
                    HideLoading();
                }

                if (success)
                {
                    HideLoading();
                    finalPanel?.Hide();
                    yield break;
                }

                HideLoading();
                yield return WaitForRetry(AppLocalization.T("error.connection"), error);
            }
        }

        private IEnumerator RunRegistrationPhase()
        {
            SetPhase(SessionPhase.Registration);
            if (TryUseExistingSequenceParticipant())
            {
                yield break;
            }

            yield return ShowParticipantResolutionError();
            ReturnToMenu();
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
                    error = AppLocalization.T("error.session_service_missing");
                }
                else
                {
                    ShowLoading(AppLocalization.T("loading.session"));
                    yield return sessionService.Create(CurrentParticipantId, GetScenario(), (ok, response, message) =>
                    {
                        success = ok;
                        session = response;
                        error = message;
                    });
                    HideLoading();
                }

                if (!success || session == null)
                {
                    HideLoading();
                    yield return WaitForRetry(AppLocalization.T("error.session"), error);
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
                    ShowLoading(AppLocalization.T("loading.images"));
                    yield return imageService.PreloadAll(_session.OrderedImages, (ok, message) =>
                    {
                        preloadOk = ok;
                        preloadError = message;
                    });
                    HideLoading();

                    if (!preloadOk)
                    {
                        Debug.LogError("[SessionFlow] Error en precarregar les imatges: " + preloadError);
                        HideLoading();
                        yield return WaitForRetry(AppLocalization.T("error.images"), preloadError);
                        continue;
                    }
                }

                if (trialRecorder != null)
                {
                    trialRecorder.BeginSession(_session.session_id, _session.OrderedImages);
                }

                _sessionResults.Clear();
                yield break;
            }
        }

        private IEnumerator RunInitialQuestionnairePhase()
        {
            SetPhase(SessionPhase.Questionnaire);
            if (ShouldSkipInitialQuestionnaire())
            {
                questionnairePanel?.Hide();
                ExperimentSequenceProgress.MarkQuestionnaireCompleted(string.Empty);
                yield break;
            }

            yield return FetchPresentAndSendQuestionnaire(
                GetPreExperimentQuestionnaireDefinitionName(),
                "pre_experiment",
                true);
        }

        private IEnumerator RunPostScenarioQuestionnairePhase()
        {
            var definitionName = GetPostScenarioQuestionnaireDefinitionName();
            if (string.IsNullOrWhiteSpace(definitionName))
            {
                yield break;
            }

            SetPhase(SessionPhase.Questionnaire);
            yield return FetchPresentAndSendQuestionnaire(
                definitionName,
                "post_scenario",
                false);
        }

        private IEnumerator RunFinalExperimentQuestionnairePhase()
        {
            var definitionName = GetFinalQuestionnaireDefinitionName();
            if (string.IsNullOrWhiteSpace(definitionName) || !ShouldRunFinalQuestionnaire())
            {
                yield break;
            }

            SetPhase(SessionPhase.Questionnaire);
            yield return FetchPresentAndSendQuestionnaire(
                definitionName,
                "final_experiment",
                false);
        }

        private IEnumerator FetchPresentAndSendQuestionnaire(
            string definitionName,
            string backupKind,
            bool markSequenceQuestionnaireCompleted)
        {
            while (true)
            {
                var definitionOk = false;
                var definitionError = string.Empty;
                QuestionnaireDefinitionResponse definition = null;

                if (questionnaireService == null)
                {
                    yield return WaitForRetry(AppLocalization.T("error.questionnaire_load"), AppLocalization.T("error.questionnaire_service_missing"));
                    continue;
                }

                ShowLoading(AppLocalization.T("loading.questionnaire"));
                if (!string.IsNullOrWhiteSpace(definitionName))
                {
                    yield return questionnaireService.FetchDefinitionByName(definitionName, (ok, response, message) =>
                    {
                        definitionOk = ok;
                        definition = response;
                        definitionError = message;
                    });
                }
                else
                {
                    yield return questionnaireService.FetchDefinition(GetScenario(), (ok, response, message) =>
                    {
                        definitionOk = ok;
                        definition = response;
                        definitionError = message;
                    });
                }
                HideLoading();

                if (definitionOk && definition != null)
                {
                    yield return PresentAndSendQuestionnaire(
                        definition,
                        backupKind,
                        markSequenceQuestionnaireCompleted);
                    yield break;
                }

                HideLoading();
                yield return WaitForRetry(AppLocalization.T("error.questionnaire_load"), definitionError);
            }
        }

        private IEnumerator PresentAndSendQuestionnaire(
            QuestionnaireDefinitionResponse definition,
            string backupKind,
            bool markSequenceQuestionnaireCompleted)
        {
            QuestionnaireRequest request;
            if (questionnairePanel != null)
            {
                questionnairePanel.SetRuntimeContext(
                    CurrentSessionId,
                    GetFormScenarioId(),
                    CurrentParticipantCode);
                questionnairePanel.SetDefinition(definition);
                questionnairePanel.Show();
                yield return new WaitUntil(() => questionnairePanel.HasConfirmed);
                request = questionnairePanel.ConsumeSubmission();
                questionnairePanel.Hide();
            }
            else
            {
                request = new QuestionnaireRequest();
            }

            LocalStorage.SaveQuestionnaire(CurrentSessionId, request, backupKind);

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
                    ShowLoading(AppLocalization.T("loading.save_questionnaire"));
                    yield return questionnaireService.Send(CurrentSessionId, request, (ok, message) =>
                    {
                        success = ok;
                        error = message;
                    });
                    HideLoading();
                }

                if (success)
                {
                    if (markSequenceQuestionnaireCompleted && ExperimentSequenceProgress.IsSequenceActive)
                    {
                        ExperimentSequenceProgress.MarkQuestionnaireCompleted(CurrentSessionId);
                    }

                    HideLoading();
                    yield break;
                }

                HideLoading();
                yield return WaitForRetry(AppLocalization.T("error.questionnaire_save"), error);
            }
        }

        private IEnumerator RunExperimentPhase()
        {
            SetPhase(SessionPhase.Experiment);
            HideLoading();

            var images = _session != null ? _session.OrderedImages : null;
            if (images == null)
            {
                yield break;
            }

            for (var i = 0; i < images.Length; i++)
            {
                yield return RunSingleTrial(images[i], i + 1, images.Length);
            }

            HideLoading();
        }

        private IEnumerator RunSingleTrial(ImageData image, int order, int totalImages)
        {
            if (order <= 1)
            {
                trialPanel?.Hide();
            }

            var blackScreenSeconds = GetBlackScreenSeconds();
            if (blackScreenSeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(blackScreenSeconds);
            }

            var texture = imageService != null ? imageService.GetCached(image.imatge_id) : null;
            if (texture == null)
            {
                Debug.LogWarning("[SessionFlow] Cached texture missing for image " + image.imatge_id + ". Continuing without per-image loading screen.");
            }

            trialPanel?.BeginTrial(image, texture, order, totalImages);
            HideLoading();

            if (trialPanel != null)
            {
                yield return new WaitUntil(() => trialPanel.IsResponseWindowActive);
            }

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
            _sessionResults.Add(result);

            if (trialPanel != null)
            {
                trialPanel.ShowFeedback(result.emocio_resposta, result.correcta);
            }

            handTrackingManager?.TriggerConfirmHaptics();

            if (order >= totalImages)
            {
                trialPanel?.Hide();
            }

            var interTrialPauseSeconds = GetInterTrialPauseSeconds();
            if (interTrialPauseSeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(interTrialPauseSeconds);
            }
        }

        private IEnumerator RunUploadPhase()
        {
            SetPhase(SessionPhase.Upload);

            var results = trialRecorder != null ? trialRecorder.SnapshotResults() : new List<TrialResult>(_sessionResults);
            _uploadPending = false;

            if (resultsService != null)
            {
                var success = false;
                var error = string.Empty;
                ShowLoading(AppLocalization.T("loading.upload"), true);
                yield return resultsService.UploadBulk(CurrentSessionId, results, (ok, message) =>
                {
                    success = ok;
                    error = message;
                });
                HideLoading();

                if (!success)
                {
                    _uploadPending = true;
                    LocalStorage.SaveBulkResults(CurrentSessionId, results);
                    Debug.LogWarning("[SessionFlow] Error en pujar resultats: " + error);
                }
            }

            HideLoading();
            LocalStorage.SaveRuntimeState(BuildRuntimeState(SessionPhase.Upload));
        }

        private IEnumerator RunCloseSessionPhase()
        {
            SetPhase(SessionPhase.Upload);

            if (sessionService != null)
            {
                ShowLoading(AppLocalization.T("loading.close_session"), true);
                yield return sessionService.UpdateStatus(
                    CurrentSessionId,
                    "completed",
                    _uploadPending ? "results_saved_locally" : string.Empty,
                    (_, message) =>
                    {
                        if (!string.IsNullOrEmpty(message))
                        {
                            Debug.LogWarning("[SessionFlow] Status update: " + message);
                        }
                    });
                HideLoading();
            }

            HideLoading();
            LocalStorage.SaveRuntimeState(BuildRuntimeState(SessionPhase.Upload));
        }

        private IEnumerator RunFinalPhase()
        {
            SetPhase(SessionPhase.Final);

            var totalCount = _session != null && _session.OrderedImages != null ? _session.OrderedImages.Length : 0;
            var correctCount = trialRecorder != null ? trialRecorder.CorrectResults : CountCorrect(_sessionResults);

            finalPanel?.Hide();

            if (ShouldReturnToSequenceFlow())
            {
                yield return RunSequenceSceneTransition(correctCount, totalCount);
                yield break;
            }

            if (finalPanel != null)
            {
                finalPanel.ShowSummary(correctCount, totalCount, _uploadPending, CurrentParticipantCode, CurrentParticipantId, CurrentSessionId);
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
                Debug.LogWarning("[SessionFlow] finalPanel no està configurat; es reintenta automàticament.");
                yield return new WaitForSecondsRealtime(1f);
            }
        }

        private IEnumerator ShowParticipantResolutionError()
        {
            SetPhase(SessionPhase.Error);
            var title = AppLocalization.T("error.register");
            var message = AppLocalization.T("error.participant_unresolved");
            Debug.LogError("[SessionFlow] " + title + ": " + message);

            if (finalPanel != null)
            {
                finalPanel.ShowBlockingError(title, message);
                yield return new WaitForSecondsRealtime(1.5f);
                finalPanel.Hide();
            }
            else
            {
                yield return null;
            }
        }

        private bool TryUseExistingSequenceParticipant()
        {
            if (!ExperimentSequenceProgress.IsSequenceActive)
            {
                return false;
            }

            var participantId = ExperimentSequenceProgress.ParticipantId;
            var participantCode = ExperimentSequenceProgress.PeekParticipantCode();
            if (string.IsNullOrEmpty(participantId) || string.IsNullOrEmpty(participantCode))
            {
                return false;
            }

            _participant = new ParticipantResponse
            {
                participant_id = participantId,
                codi = participantCode
            };
            LocalStorage.SaveRuntimeState(BuildRuntimeState(SessionPhase.Registration));
            return true;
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

            if (loadingPanel == null)
            {
                loadingPanel = GetComponentInChildren<LoadingPanel>(true);
            }

            if (loadingPanel == null)
            {
                loadingPanel = FindAnyObjectByType<LoadingPanel>(FindObjectsInactive.Include);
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
            _sessionResults.Clear();
            HideAllPanels();
        }

        private void HideAllPanels()
        {
            registerPanel?.Hide();
            briefingPanel?.Hide();
            questionnairePanel?.Hide();
            trialPanel?.Hide();
            finalPanel?.Hide();
            HideLoading();
        }

        private void SetPhase(SessionPhase phase)
        {
            CurrentPhase = phase;
            Debug.Log("[SessionFlow] Phase => " + phase);
        }

        private string GetScenario()
        {
            if (ExperimentSequenceProgress.TryGetScenarioForScene(SceneManager.GetActiveScene().name, out var sequenceScenario))
            {
                return sequenceScenario;
            }

            return config != null && !string.IsNullOrEmpty(config.Scenario) ? config.Scenario : "museum";
        }

        private bool ShouldReturnToSequenceFlow()
        {
            var activeSceneName = SceneManager.GetActiveScene().name;
            return ExperimentSequenceProgress.IsSequenceActive &&
                   ExperimentSequenceProgress.IsSequenceScene(activeSceneName);
        }

        private IEnumerator RunSequenceSceneTransition(int correctCount, int totalCount)
        {
            var activeSceneName = SceneManager.GetActiveScene().name;
            ExperimentSequenceProgress.MarkSceneCompleted(
                activeSceneName,
                CurrentParticipantCode,
                CurrentParticipantId,
                CurrentSessionId,
                GetScenario(),
                correctCount,
                totalCount,
                _uploadPending);

            var nextScene = ExperimentSequenceProgress.GetNextScene();
            var allScenesCompleted = nextScene == null || ExperimentSequenceProgress.AllScenesCompleted;
            if (allScenesCompleted)
            {
                try
                {
                    var exportPath = SessionDataExporter.ExportSequenceData();
                    ExperimentSequenceProgress.SetLastExportPath(exportPath);
                }
                catch (System.Exception exception)
                {
                    Debug.LogError("[SessionFlow] Error exporting sequence data: " + exception.Message);
                }

                ExperimentSequenceProgress.MarkFinalQuestionnairePending(CurrentSessionId);
            }

            if (finalPanel != null)
            {
                if (allScenesCompleted)
                {
                    finalPanel.ShowFinalQuestionnaireTransition();
                }
                else
                {
                    finalPanel.ShowSequenceTransition(GetSequenceSceneDisplayName(nextScene));
                }

                yield return new WaitUntil(() => finalPanel.HasNewSessionRequest);
                finalPanel.ConsumeNewSession();
                finalPanel.Hide();
            }

            LocalStorage.ClearRuntimeState();
            _leavingForMenu = true;
            SceneManager.LoadScene(allScenesCompleted ? GetUiSceneName() : nextScene.SceneName);
        }

        private void ReturnToMenu()
        {
            LocalStorage.ClearRuntimeState();
            _leavingForMenu = true;
            if (!string.Equals(SceneManager.GetActiveScene().name, ExperimentSequenceProgress.MenuSceneName, System.StringComparison.OrdinalIgnoreCase))
            {
                SceneManager.LoadScene(ExperimentSequenceProgress.MenuSceneName);
            }
        }

        private float GetBlackScreenSeconds()
        {
            return (config != null ? config.BlackScreenMs : 200) / 1000f;
        }

        private float GetInterTrialPauseSeconds()
        {
            return (config != null ? config.InterTrialPauseMs : 250) / 1000f;
        }

        private void ShowLoading(string message, bool immediate = false)
        {
            if (loadingPanel == null)
            {
                return;
            }

            if (_loadingRoutine != null)
            {
                StopCoroutine(_loadingRoutine);
            }

            if (immediate)
            {
                _loadingRoutine = null;
                loadingPanel.Show(message);
                return;
            }

            _loadingRoutine = StartCoroutine(ShowLoadingDelayed(message));
        }

        private IEnumerator ShowLoadingDelayed(string message)
        {
            if (loadingDelaySeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(loadingDelaySeconds);
            }

            loadingPanel?.Show(message);
            _loadingRoutine = null;
        }

        private void HideLoading()
        {
            if (_loadingRoutine != null)
            {
                StopCoroutine(_loadingRoutine);
                _loadingRoutine = null;
            }

            loadingPanel?.Hide();
        }

        private bool ShouldSkipInitialQuestionnaire()
        {
            if (config != null && !config.RunInitialQuestionnaireOncePerSequence)
            {
                return false;
            }

            return ExperimentSequenceProgress.IsSequenceActive &&
                   ExperimentSequenceProgress.IsQuestionnaireCompleted;
        }

        private string GetPreExperimentQuestionnaireDefinitionName()
        {
            return config != null ? config.PreExperimentFormName : "pre_experiment_v1";
        }

        private string GetPostScenarioQuestionnaireDefinitionName()
        {
            return config != null ? config.PostScenarioFormName : "post_scenario_presence_v1";
        }

        private string GetFinalQuestionnaireDefinitionName()
        {
            return config != null ? config.FinalExperimentFormName : "final_experiment_v1";
        }

        private bool ShouldRunPendingFinalQuestionnaireInUi()
        {
            return ExperimentSequenceProgress.IsSequenceActive &&
                   ExperimentSequenceProgress.IsFinalQuestionnairePending &&
                   string.Equals(SceneManager.GetActiveScene().name, GetUiSceneName(), System.StringComparison.OrdinalIgnoreCase);
        }

        private IEnumerator RunPendingFinalQuestionnaireInUi()
        {
            ResetSessionState();
            TryUseExistingSequenceParticipant();

            var sessionId = ExperimentSequenceProgress.FinalQuestionnaireSessionId;
            if (string.IsNullOrEmpty(sessionId))
            {
                sessionId = ExperimentSequenceProgress.GetLastCompletedSessionId();
            }

            _session = new SessionResponse
            {
                session_id = sessionId,
                scenario = "ui",
                escenari = "ui"
            };

            yield return RunFinalExperimentQuestionnairePhase();
            ExperimentSequenceProgress.MarkFinalQuestionnaireCompleted();

            if (finalPanel != null)
            {
                finalPanel.ShowCompletionMessage(AppLocalization.T("ui.final.title"), AppLocalization.T("ui.final.subtitle"));
                yield return new WaitUntil(() => finalPanel.HasNewSessionRequest);
                finalPanel.ConsumeNewSession();
                finalPanel.Hide();
            }

            LocalStorage.ClearRuntimeState();
            ReturnToMenu();
        }

        private static string GetUiSceneName()
        {
            var uiScene = ExperimentSequenceProgress.GetScene(0);
            return uiScene != null && !string.IsNullOrEmpty(uiScene.SceneName) ? uiScene.SceneName : "UIScene";
        }

        private static string GetSequenceSceneDisplayName(SequenceSceneInfo scene)
        {
            if (scene == null)
            {
                return string.Empty;
            }

            if (string.Equals(scene.Scenario, "museum", System.StringComparison.OrdinalIgnoreCase))
            {
                return AppLocalization.T("scene.museum");
            }

            if (string.Equals(scene.Scenario, "tension", System.StringComparison.OrdinalIgnoreCase))
            {
                return AppLocalization.T("scene.tension");
            }

            if (string.Equals(scene.Scenario, "relaxed", System.StringComparison.OrdinalIgnoreCase))
            {
                return AppLocalization.T("scene.relaxed");
            }

            if (string.Equals(scene.Scenario, "ui", System.StringComparison.OrdinalIgnoreCase))
            {
                return AppLocalization.T("scene.ui");
            }

            return scene.DisplayName;
        }

        private string GetFormScenarioId()
        {
            var scenario = GetScenario();
            if (string.Equals(scenario, "museum", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(scenario, "museu", System.StringComparison.OrdinalIgnoreCase))
            {
                return "museum";
            }

            if (string.Equals(scenario, "relaxed", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(scenario, "relaxat", System.StringComparison.OrdinalIgnoreCase))
            {
                return "relaxed";
            }

            if (string.Equals(scenario, "tension", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(scenario, "tensio", System.StringComparison.OrdinalIgnoreCase))
            {
                return "tension";
            }

            return string.IsNullOrWhiteSpace(scenario) ? "ui" : scenario;
        }

        private bool ShouldRunFinalQuestionnaire()
        {
            if (!ExperimentSequenceProgress.IsSequenceActive)
            {
                return true;
            }

            var activeSceneName = SceneManager.GetActiveScene().name;
            if (ExperimentSequenceProgress.IsFinalQuestionnairePending &&
                string.Equals(activeSceneName, GetUiSceneName(), System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return !ExperimentSequenceProgress.IsSequenceScene(activeSceneName);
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
