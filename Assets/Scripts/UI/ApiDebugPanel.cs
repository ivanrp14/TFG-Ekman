using System.Text;
using TfgVrEkman.Api;
using UnityEngine;

namespace TfgVrEkman.UI
{
    public sealed class ApiDebugPanel : MonoBehaviour
    {
        [SerializeField] private ApiClient apiClient;
        [SerializeField] private AppConfig config;
        [SerializeField] private Rect windowRect = new Rect(20f, 20f, 520f, 360f);

        private Vector2 _scrollPosition;

        private void OnGUI()
        {
            if (config != null && !config.ShowDebugOverlay)
            {
                return;
            }

            if (apiClient == null)
            {
                apiClient = ApiClient.Instance;
            }

            if (apiClient == null)
            {
                return;
            }

            windowRect = GUI.Window(GetInstanceID(), windowRect, DrawWindow, "API Debug");
        }

        private void DrawWindow(int windowId)
        {
            var builder = new StringBuilder();
            builder.AppendLine("Base URL: " + (apiClient.Config != null ? apiClient.Config.BaseUrl : "n/a"));
            builder.AppendLine("Method: " + apiClient.LastRequestMethod);
            builder.AppendLine("Path: " + apiClient.LastRequestPath);
            builder.AppendLine("Status: " + apiClient.LastStatusCode);
            builder.AppendLine();
            builder.AppendLine("Request body:");
            builder.AppendLine(string.IsNullOrEmpty(apiClient.LastRequestBody) ? "(empty)" : apiClient.LastRequestBody);
            builder.AppendLine();
            builder.AppendLine("Response body:");
            builder.AppendLine(string.IsNullOrEmpty(apiClient.LastResponseBody) ? "(empty)" : apiClient.LastResponseBody);
            builder.AppendLine();
            builder.AppendLine("Last error:");
            builder.AppendLine(string.IsNullOrEmpty(apiClient.LastErrorMessage) ? "(none)" : apiClient.LastErrorMessage);

            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition, GUILayout.Width(500f), GUILayout.Height(310f));
            GUILayout.TextArea(builder.ToString(), GUILayout.ExpandHeight(true));
            GUILayout.EndScrollView();

            GUI.DragWindow(new Rect(0f, 0f, 10000f, 20f));
        }
    }
}
