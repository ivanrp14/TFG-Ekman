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
        private sealed class QuestionnaireDefinitionListEnvelope
        {
            public QuestionnaireDefinitionResponse[] forms;
            public QuestionnaireDefinitionResponse[] questionnaires;
            public QuestionnaireDefinitionResponse[] definitions;
            public QuestionnaireDefinitionResponse[] items;
            public QuestionnaireDefinitionResponse[] data;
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

        public IEnumerator FetchDefinitionByMoment(
            string moment,
            string scenario,
            string fallbackName,
            Action<bool, QuestionnaireDefinitionResponse, string> onComplete)
        {
            QuestionnaireDefinitionResponse[] definitions = null;
            yield return FetchDefinitionsByMoment(moment, scenario, fallbackName, (ok, response, message) =>
            {
                definitions = response;
                onComplete?.Invoke(ok, definitions != null && definitions.Length > 0 ? definitions[0] : null, message);
            });
        }

        public IEnumerator FetchDefinitionsByMoment(
            string moment,
            string scenario,
            Action<bool, QuestionnaireDefinitionResponse[], string> onComplete)
        {
            yield return FetchDefinitionsByMoment(moment, scenario, string.Empty, onComplete);
        }

        public IEnumerator FetchDefinitionsByMoment(
            string moment,
            string scenario,
            string fallbackName,
            Action<bool, QuestionnaireDefinitionResponse[], string> onComplete)
        {
            var client = ResolveClient();
            if (client == null)
            {
                onComplete?.Invoke(false, null, AppLocalization.T("error.api_client_missing"));
                yield break;
            }

            if (string.IsNullOrWhiteSpace(moment))
            {
                yield return FetchOptionalFallbackListByName(fallbackName, onComplete);
                yield break;
            }

            ApiRequestResult lastResult = null;
            var paths = BuildMomentCandidatePaths(moment);
            for (var i = 0; i < paths.Length; i++)
            {
                ApiRequestResult result = null;
                yield return client.Get(paths[i], response => result = response);
                lastResult = result;

                if (result != null && result.Success)
                {
                    if (TryParseDefinitionsForMoment(result.Body, moment, out var definitions))
                    {
                        NormalizeDefinitionsMetadata(definitions, moment);
                        LogDefinitionsForMoment(moment, definitions);
                        onComplete?.Invoke(true, definitions ?? Array.Empty<QuestionnaireDefinitionResponse>(), string.Empty);
                        yield break;
                    }

                    if (TryParseDefinitionForMoment(result.Body, moment, out var definition))
                    {
                        if (definition == null)
                        {
                            onComplete?.Invoke(true, Array.Empty<QuestionnaireDefinitionResponse>(), string.Empty);
                            yield break;
                        }

                        NormalizeDefinitionMetadata(definition, !string.IsNullOrWhiteSpace(definition.name) ? definition.name : moment);
                        if (string.IsNullOrWhiteSpace(definition.moment))
                        {
                            definition.moment = moment;
                        }

                        LogDefinitionsForMoment(moment, new[] { definition });
                        onComplete?.Invoke(true, new[] { definition }, string.Empty);
                        yield break;
                    }

                    onComplete?.Invoke(false, null, AppLocalization.T("error.invalid_form_json"));
                    yield break;
                }

                if (result == null || !ApiClient.IsEndpointMissing(result))
                {
                    break;
                }
            }

            if (!string.IsNullOrWhiteSpace(fallbackName))
            {
                Debug.LogWarning("[QuestionnaireService] No form found by moment '" + moment +
                                 "'. Falling back to configured form name '" + fallbackName + "'.");
                yield return FetchOptionalFallbackListByName(fallbackName, onComplete);
                yield break;
            }

            if (lastResult != null && !ApiClient.IsEndpointMissing(lastResult))
            {
                onComplete?.Invoke(false, null, lastResult.ErrorMessage);
                yield break;
            }

            onComplete?.Invoke(true, Array.Empty<QuestionnaireDefinitionResponse>(), string.Empty);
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
                    ordre = answer.order,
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
                : answer.reaction_time_ms);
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

        private static bool TryParseDefinitionForMoment(string json, string moment, out QuestionnaireDefinitionResponse definition)
        {
            if (TryParseDefinition(json, out definition))
            {
                if (!MatchesMomentAndLanguage(definition, moment))
                {
                    definition = null;
                }

                return true;
            }

            if (!TryParseDefinitionList(json, out var definitions))
            {
                definition = null;
                return false;
            }

            if (definitions == null || definitions.Length == 0)
            {
                definition = null;
                return true;
            }

            var normalizedMoment = NormalizeLookup(moment);
            var normalizedLanguage = NormalizeLookup(AppLocalization.CurrentLanguageCode);
            for (var i = 0; i < definitions.Length; i++)
            {
                var candidate = definitions[i];
                if (candidate == null)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(candidate.moment) ||
                    NormalizeLookup(candidate.moment) == normalizedMoment)
                {
                    if (MatchesLanguage(candidate, normalizedLanguage))
                    {
                        definition = candidate;
                        return true;
                    }
                }
            }

            definition = null;
            return definition != null;
        }

        private static bool TryParseDefinitionsForMoment(string json, string moment, out QuestionnaireDefinitionResponse[] definitions)
        {
            definitions = null;
            if (!TryParseDefinitionList(json, out var candidates))
            {
                return false;
            }

            if (candidates == null || candidates.Length == 0)
            {
                definitions = Array.Empty<QuestionnaireDefinitionResponse>();
                return true;
            }

            var normalizedMoment = NormalizeLookup(moment);
            var normalizedLanguage = NormalizeLookup(AppLocalization.CurrentLanguageCode);
            var momentMatches = new List<QuestionnaireDefinitionResponse>();
            var languageMatches = new List<QuestionnaireDefinitionResponse>();
            var neutralLanguageMatches = new List<QuestionnaireDefinitionResponse>();
            for (var i = 0; i < candidates.Length; i++)
            {
                var candidate = candidates[i];
                if (candidate == null)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(candidate.moment) ||
                    NormalizeLookup(candidate.moment) == normalizedMoment)
                {
                    momentMatches.Add(candidate);
                    if (string.IsNullOrWhiteSpace(candidate.lang))
                    {
                        neutralLanguageMatches.Add(candidate);
                    }
                    else if (MatchesLanguage(candidate, normalizedLanguage))
                    {
                        languageMatches.Add(candidate);
                    }
                }
            }

            if (languageMatches.Count > 0)
            {
                definitions = languageMatches.ToArray();
                return true;
            }

            definitions = neutralLanguageMatches.Count > 0
                ? neutralLanguageMatches.ToArray()
                : Array.Empty<QuestionnaireDefinitionResponse>();

            if (momentMatches.Count > 0 && definitions.Length == 0)
            {
                Debug.LogWarning("[QuestionnaireService] Forms found for moment '" + moment +
                                 "', but none match lang='" + AppLocalization.CurrentLanguageCode + "'.");
            }

            return true;
        }

        private static bool MatchesMomentAndLanguage(QuestionnaireDefinitionResponse definition, string moment)
        {
            if (definition == null)
            {
                return false;
            }

            var normalizedMoment = NormalizeLookup(moment);
            if (!string.IsNullOrWhiteSpace(definition.moment) &&
                NormalizeLookup(definition.moment) != normalizedMoment)
            {
                return false;
            }

            return MatchesLanguage(definition, NormalizeLookup(AppLocalization.CurrentLanguageCode));
        }

        private static bool MatchesLanguage(QuestionnaireDefinitionResponse definition, string normalizedLanguage)
        {
            return definition == null ||
                   string.IsNullOrWhiteSpace(definition.lang) ||
                   NormalizeLookup(definition.lang) == normalizedLanguage;
        }

        private static bool TryParseDefinitionList(string json, out QuestionnaireDefinitionResponse[] definitions)
        {
            definitions = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            var normalizedJson = json.TrimStart().StartsWith("[", StringComparison.Ordinal)
                ? "{\"forms\":" + json + "}"
                : json;

            if (!ApiClient.TryParseJson(normalizedJson, out QuestionnaireDefinitionListEnvelope envelope) || envelope == null)
            {
                return false;
            }

            definitions = FirstNonEmpty(
                envelope.forms,
                envelope.questionnaires,
                envelope.definitions,
                envelope.items,
                envelope.data);

            return true;
        }

        private static QuestionnaireDefinitionResponse[] FirstNonEmpty(params QuestionnaireDefinitionResponse[][] candidates)
        {
            if (candidates == null)
            {
                return null;
            }

            for (var i = 0; i < candidates.Length; i++)
            {
                if (candidates[i] != null && candidates[i].Length > 0)
                {
                    return candidates[i];
                }
            }

            return null;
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

        private static void NormalizeDefinitionsMetadata(QuestionnaireDefinitionResponse[] definitions, string requestedMoment)
        {
            if (definitions == null)
            {
                return;
            }

            for (var i = 0; i < definitions.Length; i++)
            {
                var definition = definitions[i];
                if (definition == null)
                {
                    continue;
                }

                NormalizeDefinitionMetadata(definition, !string.IsNullOrWhiteSpace(definition.name)
                    ? definition.name
                    : requestedMoment);
                if (string.IsNullOrWhiteSpace(definition.moment))
                {
                    definition.moment = requestedMoment;
                }
            }
        }

        private static void LogDefinitionsForMoment(string moment, QuestionnaireDefinitionResponse[] definitions)
        {
            var count = definitions != null ? definitions.Length : 0;
            var message = "[QuestionnaireService] Forms for moment='" + moment +
                          "' lang='" + AppLocalization.CurrentLanguageCode +
                          "' count=" + count;

            if (definitions != null)
            {
                for (var i = 0; i < definitions.Length; i++)
                {
                    var definition = definitions[i];
                    if (definition == null)
                    {
                        continue;
                    }

                    message += "\n  - " + (string.IsNullOrWhiteSpace(definition.name) ? "<unnamed>" : definition.name) +
                               " | lang=" + (string.IsNullOrWhiteSpace(definition.lang) ? "<empty>" : definition.lang) +
                               " | moment=" + (string.IsNullOrWhiteSpace(definition.moment) ? "<empty>" : definition.moment);
                }
            }

            Debug.Log(message);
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

        private static string[] BuildMomentCandidatePaths(string moment)
        {
            var escapedMoment = UnityWebRequest.EscapeURL(moment.Trim());

            return new[]
            {
                AppendLanguageQuery("/forms/by-moment/" + escapedMoment),
                AppendLanguageQuery("/forms/active?moment=" + escapedMoment),
                AppendLanguageQuery("/forms?moment=" + escapedMoment)
            };
        }

        private IEnumerator FetchOptionalFallbackByName(
            string fallbackName,
            Action<bool, QuestionnaireDefinitionResponse, string> onComplete)
        {
            if (string.IsNullOrWhiteSpace(fallbackName))
            {
                onComplete?.Invoke(true, null, string.Empty);
                yield break;
            }

            yield return FetchFormDefinitionByName(fallbackName, onComplete);
        }

        private IEnumerator FetchOptionalFallbackListByName(
            string fallbackName,
            Action<bool, QuestionnaireDefinitionResponse[], string> onComplete)
        {
            if (string.IsNullOrWhiteSpace(fallbackName))
            {
                onComplete?.Invoke(true, Array.Empty<QuestionnaireDefinitionResponse>(), string.Empty);
                yield break;
            }

            QuestionnaireDefinitionResponse definition = null;
            yield return FetchFormDefinitionByName(fallbackName, (ok, response, message) =>
            {
                definition = response;
                onComplete?.Invoke(ok, ok && definition != null
                    ? new[] { definition }
                    : Array.Empty<QuestionnaireDefinitionResponse>(), message);
            });
        }

        private static string BuildLanguageQueryParameter(string prefix)
        {
            var language = AppLocalization.CurrentLanguageCode;
            return string.IsNullOrWhiteSpace(language)
                ? string.Empty
                : prefix + "lang=" + UnityWebRequest.EscapeURL(language);
        }

        private static string NormalizeLookup(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Trim().ToLowerInvariant().Replace("-", "_");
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
