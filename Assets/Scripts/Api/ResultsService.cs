using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TfgVrEkman.Api
{
    public sealed class ResultsService : MonoBehaviour
    {
        [SerializeField] private ApiClient apiClient;

        public IEnumerator UploadBulk(string sessionId, IList<TrialResult> results, Action<bool, string> onComplete)
        {
            var payload = new BulkResultsRequest();
            payload.respostes.AddRange(results);

            var client = ResolveClient();
            if (client == null)
            {
                onComplete?.Invoke(false, "Error en pujar els resultats: ApiClient no està configurat.");
                yield break;
            }

            ApiRequestResult result = null;
            yield return client.PostJson(
                "/sessions/" + sessionId + "/results",
                payload,
                response => result = response);

            onComplete?.Invoke(result != null && result.Success, result != null ? result.ErrorMessage : "Error en pujar els resultats");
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
