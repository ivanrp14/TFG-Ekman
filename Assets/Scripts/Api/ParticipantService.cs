using UnityEngine;

namespace TfgVrEkman.Api
{
    [System.Obsolete("Participants are resolved through ScenarioOrderService and the dashboard-assigned code.")]
    public sealed class ParticipantService : MonoBehaviour
    {
        [SerializeField] private ApiClient apiClient;

        public ApiClient Client
        {
            get { return apiClient != null ? apiClient : ApiClient.Instance; }
        }
    }
}
