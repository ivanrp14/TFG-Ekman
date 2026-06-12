using System;
using System.Collections;
using UnityEngine;

namespace TfgVrEkman.Api
{
    public sealed class SessionService : MonoBehaviour
    {
        [SerializeField] private ApiClient apiClient;

        public IEnumerator Create(string participantId, string scenario, Action<bool, SessionResponse, string> onComplete)
        {
            var request = new SessionRequest
            {
                participant_id = participantId,
                scenario = scenario
            };

            var client = ResolveClient();
            if (client == null)
            {
                onComplete?.Invoke(false, null, AppLocalization.T("error.api_client_missing"));
                yield break;
            }

            ApiRequestResult result = null;
            yield return client.PostJson("/sessions", request, response => result = response);

            if (result != null && result.Success && ApiClient.TryParseJson(result.Body, out SessionResponse session))
            {
                onComplete?.Invoke(true, session, string.Empty);
                yield break;
            }

            onComplete?.Invoke(false, null, result != null ? result.ErrorMessage : AppLocalization.T("error.session"));
        }

        public IEnumerator UpdateStatus(string sessionId, string status, string notes, Action<bool, string> onComplete)
        {
            var request = new StatusRequest
            {
                status = status,
                notes = notes
            };

            var client = ResolveClient();
            if (client == null)
            {
                onComplete?.Invoke(false, AppLocalization.T("error.api_client_missing"));
                yield break;
            }

            ApiRequestResult result = null;
            yield return client.PatchJson(
                "/sessions/" + sessionId + "/status",
                request,
                response => result = response);

            onComplete?.Invoke(result != null && result.Success, result != null ? result.ErrorMessage : AppLocalization.T("error.session"));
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
