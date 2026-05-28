using System;
using System.Collections;
using UnityEngine;

namespace TfgVrEkman.Api
{
    public sealed class ParticipantService : MonoBehaviour
    {
        [SerializeField] private ApiClient apiClient;

        public IEnumerator Create(ParticipantRequest request, Action<bool, ParticipantResponse, string> onComplete)
        {
            var client = ResolveClient();
            if (client == null)
            {
                onComplete?.Invoke(false, null, "Error en registrar el participant: ApiClient no està configurat.");
                yield break;
            }

            ApiRequestResult result = null;
            yield return client.PostJson("/participants", request, response => result = response);

            if (result != null && result.Success && ApiClient.TryParseJson(result.Body, out ParticipantResponse participant))
            {
                onComplete?.Invoke(true, participant, string.Empty);
                yield break;
            }

            onComplete?.Invoke(false, null, result != null ? result.ErrorMessage : "Error en registrar el participant");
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
