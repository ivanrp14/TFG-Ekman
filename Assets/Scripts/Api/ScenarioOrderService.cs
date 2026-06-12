using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace TfgVrEkman.Api
{
    public sealed class ScenarioOrderService : MonoBehaviour
    {
        [SerializeField] private ApiClient apiClient;

        public IEnumerator FetchByCode(string codi, Action<bool, ScenarioOrderByCodeResponse, string> onComplete)
        {
            var client = ResolveClient();
            if (client == null)
            {
                onComplete?.Invoke(false, null, AppLocalization.T("error.api_client_missing"));
                yield break;
            }

            if (string.IsNullOrWhiteSpace(codi))
            {
                onComplete?.Invoke(false, null, AppLocalization.T("error.empty_participant_code"));
                yield break;
            }

            var requestedCode = codi.Trim();
            ApiRequestResult result = null;
            yield return client.Get(
                "/scenario-orders/by-code/" + UnityWebRequest.EscapeURL(requestedCode),
                response => result = response);

            if (result != null &&
                result.Success &&
                ApiClient.TryParseJson(result.Body, out ScenarioOrderByCodeResponse order) &&
                order != null)
            {
                order.Normalize(requestedCode);

                if (!string.IsNullOrWhiteSpace(order.ParticipantId) &&
                    !string.IsNullOrWhiteSpace(order.codi) &&
                    order.ResolvedOrder.Length > 0)
                {
                    onComplete?.Invoke(true, order, string.Empty);
                    yield break;
                }
            }

            var errorMessage = result != null && !string.IsNullOrWhiteSpace(result.ErrorMessage)
                ? result.ErrorMessage
                : AppLocalization.T("error.order");
            onComplete?.Invoke(false, null, errorMessage);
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
