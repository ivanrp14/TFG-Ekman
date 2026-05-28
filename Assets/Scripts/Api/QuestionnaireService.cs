using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace TfgVrEkman.Api
{
    public sealed class QuestionnaireService : MonoBehaviour
    {
        [Serializable]
        private sealed class QuestionnairePayload
        {
            public QuestionnaireRequest responses;
        }

        [Serializable]
        private sealed class QuestionnaireDefinitionEnvelope
        {
            public QuestionnaireDefinitionResponse questionnaire;
            public QuestionnaireDefinitionResponse definition;
            public QuestionnaireDefinitionResponse data;
        }

        [SerializeField] private ApiClient apiClient;

        public IEnumerator FetchDefinition(string scenario, Action<bool, QuestionnaireDefinitionResponse, string> onComplete)
        {
            var client = ResolveClient();
            if (client == null)
            {
                onComplete?.Invoke(false, null, "Error en carregar la definició del qüestionari: ApiClient no està configurat.");
                yield break;
            }

            var config = client.Config;
            var path = config != null && !string.IsNullOrWhiteSpace(config.QuestionnaireDefinitionPath)
                ? config.QuestionnaireDefinitionPath
                : "/questionnaires/active";
            var mode = config != null && !string.IsNullOrWhiteSpace(config.QuestionnaireMode)
                ? config.QuestionnaireMode
                : "vr";

            var query = "?scenario=" + UnityWebRequest.EscapeURL(scenario ?? string.Empty) +
                        "&mode=" + UnityWebRequest.EscapeURL(mode);

            ApiRequestResult result = null;
            yield return client.Get(path + query, response => result = response);

            if (result == null || !result.Success)
            {
                onComplete?.Invoke(false, null, result != null ? result.ErrorMessage : "Error en carregar la definició del qüestionari");
                yield break;
            }

            if (TryParseDefinition(result.Body, out var definition))
            {
                onComplete?.Invoke(true, definition, string.Empty);
                yield break;
            }

            onComplete?.Invoke(false, null, "Error en carregar la definició del qüestionari: resposta JSON no vàlida.");
        }

        public IEnumerator Send(string sessionId, QuestionnaireRequest request, Action<bool, string> onComplete)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                onComplete?.Invoke(false, "Error en desar el qüestionari: l'id de sessió és buit.");
                yield break;
            }

            if (request == null)
            {
                onComplete?.Invoke(false, "Error en desar el qüestionari: la petició és nul·la.");
                yield break;
            }

            var client = ResolveClient();
            if (client == null)
            {
                onComplete?.Invoke(false, "Error en desar el qüestionari: ApiClient no està configurat.");
                yield break;
            }

            var token = client.Config != null ? client.Config.UnityToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token))
            {
                onComplete?.Invoke(false, "Error en desar el qüestionari: falta el token de Unity.");
                yield break;
            }

            ApiRequestResult result = null;
            var payload = new QuestionnairePayload
            {
                responses = request
            };
            var rawJson = MiniJson.Serialize(payload);

            Debug.Log("[QuestionnaireService] Sending questionnaire for session " + sessionId +
                      " | token configured=" + (!string.IsNullOrWhiteSpace(token)) +
                      " | payload=" + rawJson);

            yield return client.PostJson(
                "/sessions/" + sessionId + "/questionnaire",
                payload,
                response => result = response);

            onComplete?.Invoke(result != null && result.Success, result != null ? result.ErrorMessage : "Error en desar el qüestionari");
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
                direct.ResolvedQuestions.Length > 0)
            {
                definition = direct;
                return true;
            }

            if (!ApiClient.TryParseJson(json, out QuestionnaireDefinitionEnvelope envelope) || envelope == null)
            {
                return false;
            }

            definition = envelope.questionnaire ?? envelope.definition ?? envelope.data;
            return definition != null && definition.ResolvedQuestions.Length > 0;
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
