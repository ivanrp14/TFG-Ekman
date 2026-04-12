using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TfgVrEkman.Api
{
    public sealed class ResultsService : MonoBehaviour
    {
        public static ResultsService Instance { get; private set; }

        [SerializeField] private ApiClient apiClient;

        private void Awake()
        {
            Instance = this;
        }

        public IEnumerator UploadBulk(string sessionId, IList<TrialResult> results, Action<bool, string> onComplete)
        {
            var payload = new BulkResultsRequest();
            payload.respostes.AddRange(results);

            var client = ResolveClient();
            ApiRequestResult result = null;
            yield return client.PostJson(
                "/sessions/" + sessionId + "/results",
                payload,
                response => result = response);

            if (result != null && result.Success)
            {
                onComplete?.Invoke(true, string.Empty);
                yield break;
            }

            if (!ApiClient.IsEndpointMissing(result))
            {
                onComplete?.Invoke(false, result != null ? result.ErrorMessage : "Results upload failed");
                yield break;
            }

            result = null;
            yield return client.PostJson(
                "/sessions/" + sessionId + "/respostes",
                payload,
                response => result = response);

            onComplete?.Invoke(result != null && result.Success, result != null ? result.ErrorMessage : "Legacy results upload failed");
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
