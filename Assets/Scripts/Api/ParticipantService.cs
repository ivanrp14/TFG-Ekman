using System;
using System.Collections;
using UnityEngine;

namespace TfgVrEkman.Api
{
    public sealed class ParticipantService : MonoBehaviour
    {
        public static ParticipantService Instance { get; private set; }

        [SerializeField] private ApiClient apiClient;

        private void Awake()
        {
            Instance = this;
        }

        public IEnumerator Create(ParticipantRequest request, Action<bool, ParticipantResponse, string> onComplete)
        {
            var client = ResolveClient();
            ApiRequestResult result = null;
            yield return client.PostJson("/participants", request, response => result = response);

            if (result != null && result.Success && ApiClient.TryParseJson(result.Body, out ParticipantResponse participant))
            {
                onComplete?.Invoke(true, participant, string.Empty);
                yield break;
            }

            onComplete?.Invoke(false, null, result != null ? result.ErrorMessage : "Participant registration failed");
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
