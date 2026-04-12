using System;
using System.Collections;
using UnityEngine;

namespace TfgVrEkman.Api
{
    public sealed class QuestionnaireService : MonoBehaviour
    {
        public static QuestionnaireService Instance { get; private set; }

        [SerializeField] private ApiClient apiClient;

        private void Awake()
        {
            Instance = this;
        }

        public IEnumerator Send(string sessionId, QuestionnaireRequest request, Action<bool, string> onComplete)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                onComplete?.Invoke(false, "Questionnaire upload failed: session id is empty.");
                yield break;
            }

            var client = ResolveClient();
            ApiRequestResult result = null;

            yield return client.PostJson(
                "/sessions/" + sessionId + "/questionnaire",
                request,
                response => result = response);

            onComplete?.Invoke(result != null && result.Success, result != null ? result.ErrorMessage : "Questionnaire upload failed");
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
