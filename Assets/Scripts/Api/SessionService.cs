using System;
using System.Collections;
using UnityEngine;

namespace TfgVrEkman.Api
{
    public sealed class SessionService : MonoBehaviour
    {
        public static SessionService Instance { get; private set; }

        [SerializeField] private ApiClient apiClient;

        private void Awake()
        {
            Instance = this;
        }

        public IEnumerator Create(string participantId, string scenario, Action<bool, SessionResponse, string> onComplete)
        {
            var request = new SessionRequest
            {
                participant_id = participantId,
                escenari = scenario
            };

            var client = ResolveClient();
            ApiRequestResult result = null;
            yield return client.PostJson("/sessions", request, response => result = response);

            if (result != null && result.Success && ApiClient.TryParseJson(result.Body, out SessionResponse session))
            {
                onComplete?.Invoke(true, session, string.Empty);
                yield break;
            }

            onComplete?.Invoke(false, null, result != null ? result.ErrorMessage : "Session creation failed");
        }

        public IEnumerator UpdateStatus(string sessionId, string status, string notes, Action<bool, string> onComplete)
        {
            var request = new StatusRequest
            {
                estat = status,
                notes = notes
            };

            var client = ResolveClient();
            ApiRequestResult result = null;
            yield return client.PatchJsonCandidates(
                new[]
                {
                    "/sessions/" + sessionId + "/status",
                    "/sessions/" + sessionId + "/estat"
                },
                request,
                response => result = response);

            onComplete?.Invoke(result != null && result.Success, result != null ? result.ErrorMessage : "Session status update failed");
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
