using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace TfgVrEkman.Api
{
    public sealed class QuestionnaireService : MonoBehaviour
    {
        [Serializable]
        private sealed class QuestionnairePayload
        {
            public QuestionnaireSubmitBody responses;
        }

        [Serializable]
        private sealed class QuestionnaireSubmitBody
        {
            public QuestionnaireFormMetadata _form;
            public List<FormAnswerPayload> answers;
        }

        [Serializable]
        private sealed class FormAnswerPayload
        {
            public string field;
            public string type;
            public object value;
            public string label;
            public int ordre;
            public int response_time_ms;
        }

        [Serializable]
        private sealed class QuestionnaireDefinitionEnvelope
        {
            public QuestionnaireDefinitionResponse questionnaire;
            public QuestionnaireDefinitionResponse definition;
            public QuestionnaireDefinitionResponse form;
            public QuestionnaireDefinitionResponse data;
        }

        [Serializable]
        private sealed class ApiErrorEnvelope
        {
            public ApiErrorBody error;
        }

        [Serializable]
        private sealed class ApiErrorBody
        {
            public string code;
            public string message;
        }

        [SerializeField] private ApiClient apiClient;

        public IEnumerator FetchDefinition(string scenario, Action<bool, QuestionnaireDefinitionResponse, string> onComplete)
        {
            var client = ResolveClient();
            if (client == null)
            {
                onComplete?.Invoke(false, null, AppLocalization.T("error.api_client_missing"));
                yield break;
            }

            var config = client.Config;
            yield return FetchFormDefinitionByName(config != null ? config.PreExperimentFormName : string.Empty, onComplete);
        }

        public IEnumerator FetchFormDefinitionByName(string formName, Action<bool, QuestionnaireDefinitionResponse, string> onComplete)
        {
            var client = ResolveClient();
            if (client == null)
            {
                onComplete?.Invoke(false, null, AppLocalization.T("error.api_client_missing"));
                yield break;
            }

            if (string.IsNullOrWhiteSpace(formName))
            {
                onComplete?.Invoke(false, null, AppLocalization.T("error.empty_form_name"));
                yield break;
            }

            ApiRequestResult result = null;
            yield return client.Get(
                AppendLanguageQuery("/forms/by-name/" + UnityWebRequest.EscapeURL(formName.Trim())),
                response => result = response);

            if (result == null || !result.Success)
            {
                onComplete?.Invoke(false, null, result != null ? result.ErrorMessage : AppLocalization.T("error.questionnaire_load"));
                yield break;
            }

            if (TryParseDefinition(result.Body, out var definition))
            {
                NormalizeDefinitionMetadata(definition, formName.Trim());
                onComplete?.Invoke(true, definition, string.Empty);
                yield break;
            }

            onComplete?.Invoke(false, null, AppLocalization.T("error.invalid_form_json"));
        }

        public IEnumerator FetchDefinitionByName(string definitionName, Action<bool, QuestionnaireDefinitionResponse, string> onComplete)
        {
            yield return FetchFormDefinitionByName(definitionName, onComplete);
        }

        public IEnumerator Send(string sessionId, QuestionnaireRequest request, Action<bool, string> onComplete)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                onComplete?.Invoke(false, AppLocalization.T("error.empty_session_id"));
                yield break;
            }

            if (request == null)
            {
                onComplete?.Invoke(false, AppLocalization.T("error.null_questionnaire_request"));
                yield break;
            }

            if (request._form == null)
            {
                onComplete?.Invoke(false, AppLocalization.T("error.missing_form_metadata"));
                yield break;
            }

            var client = ResolveClient();
            if (client == null)
            {
                onComplete?.Invoke(false, AppLocalization.T("error.api_client_missing"));
                yield break;
            }

            var token = client.Config != null ? client.Config.UnityToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token))
            {
                onComplete?.Invoke(false, AppLocalization.T("error.missing_unity_token"));
                yield break;
            }

            ApiRequestResult result = null;
            var payload = new QuestionnairePayload
            {
                responses = new QuestionnaireSubmitBody
                {
                    _form = request._form,
                    answers = BuildAnswerPayloads(request.answers)
                }
            };
            var rawJson = MiniJson.Serialize(payload);

            Debug.Log("[QuestionnaireService] Sending form response for session " + sessionId +
                      " | token configured=" + (!string.IsNullOrWhiteSpace(token)) +
                      " | payload=" + rawJson);

            yield return client.PostJson(
                "/sessions/" + sessionId + "/form-response",
                payload,
                response => result = response);

            if (result != null && (result.Success || IsExistingFormResponse(result)))
            {
                onComplete?.Invoke(true, string.Empty);
                yield break;
            }

            onComplete?.Invoke(false, result != null ? result.ErrorMessage : AppLocalization.T("error.questionnaire_save"));
        }

        private static List<FormAnswerPayload> BuildAnswerPayloads(List<QuestionnaireAnswer> answers)
        {
            var payloads = new List<FormAnswerPayload>();
            if (answers == null)
            {
                return payloads;
            }

            for (var i = 0; i < answers.Count; i++)
            {
                var answer = answers[i];
                if (answer == null || string.IsNullOrWhiteSpace(answer.field))
                {
                    continue;
                }

                payloads.Add(new FormAnswerPayload
                {
                    field = answer.field,
                    type = answer.type ?? string.Empty,
                    value = answer.value,
                    label = answer.label ?? string.Empty,
                    ordre = answer.ordre,
                    response_time_ms = ResolveResponseTimeMs(answer)
                });
            }

            return payloads;
        }

        private static int ResolveResponseTimeMs(QuestionnaireAnswer answer)
        {
            if (answer == null)
            {
                return 0;
            }

            return Mathf.Max(0, answer.response_time_ms > 0
                ? answer.response_time_ms
                : answer.temps_reaccio_ms);
        }

        private static bool TryParseDefinition(string json, out QuestionnaireDefinitionResponse definition)
        {
            definition = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            if (ApiClient.TryParseJson(json, out QuestionnaireDefinitionResponse direct) &&
                direct != null &&
                (direct.ResolvedQuestions.Length > 0 || direct.ResolvedFields.Length > 0))
            {
                definition = direct;
                return true;
            }

            if (!ApiClient.TryParseJson(json, out QuestionnaireDefinitionEnvelope envelope) || envelope == null)
            {
                return false;
            }

            definition = envelope.questionnaire ?? envelope.definition ?? envelope.form ?? envelope.data;
            return definition != null && (definition.ResolvedQuestions.Length > 0 || definition.ResolvedFields.Length > 0);
        }

        private static void NormalizeDefinitionMetadata(QuestionnaireDefinitionResponse definition, string requestedName)
        {
            if (definition == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(definition.name))
            {
                definition.name = requestedName ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(definition.lang))
            {
                definition.lang = AppLocalization.CurrentLanguageCode;
            }
        }

        private static bool IsExistingFormResponse(ApiRequestResult result)
        {
            if (result == null || result.StatusCode != 409)
            {
                return false;
            }

            if (ApiClient.TryParseJson(result.Body, out ApiErrorEnvelope envelope) &&
                envelope != null &&
                envelope.error != null &&
                string.Equals(envelope.error.code, "FORM_RESPONSE_EXISTS", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return !string.IsNullOrEmpty(result.ErrorMessage) &&
                   result.ErrorMessage.IndexOf("FORM_RESPONSE_EXISTS", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string AppendLanguageQuery(string path)
        {
            return path + BuildLanguageQueryParameter(path != null && path.IndexOf("?", StringComparison.Ordinal) >= 0 ? "&" : "?");
        }

        private static string BuildLanguageQueryParameter(string prefix)
        {
            var language = AppLocalization.CurrentLanguageCode;
            return string.IsNullOrWhiteSpace(language)
                ? string.Empty
                : prefix + "lang=" + UnityWebRequest.EscapeURL(language);
        }

        private ApiClient ResolveClient()
        {
            if (apiClient == null)
            {
                apiClient = GetComponent<ApiClient>();
            }

            return apiClient != null ? apiClient : ApiClient.Instance;
        }
    }
}
