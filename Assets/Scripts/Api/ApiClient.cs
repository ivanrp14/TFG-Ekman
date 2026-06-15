using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace TfgVrEkman.Api
{
    public sealed class ApiRequestResult
    {
        public bool Success;
        public long StatusCode;
        public string Body;
        public string ErrorMessage;
        public string Path;
    }

    public class ApiClient : MonoBehaviour
    {
        public static ApiClient Instance { get; private set; }

        [SerializeField] private AppConfig config;
        [SerializeField, TextArea(2, 6)] private string lastRequestBody;
        [SerializeField, TextArea(2, 8)] private string lastResponseBody;
        [SerializeField, TextArea(2, 4)] private string lastErrorMessage;
        [SerializeField] private string lastRequestMethod;
        [SerializeField] private string lastRequestPath;
        [SerializeField] private long lastStatusCode;
        [SerializeField] private int lastAttempt;

        public AppConfig Config
        {
            get { return config; }
        }

        public string LastRequestBody
        {
            get { return lastRequestBody; }
        }

        public string LastResponseBody
        {
            get { return lastResponseBody; }
        }

        public string LastErrorMessage
        {
            get { return lastErrorMessage; }
        }

        public string LastRequestMethod
        {
            get { return lastRequestMethod; }
        }

        public string LastRequestPath
        {
            get { return lastRequestPath; }
        }

        public long LastStatusCode
        {
            get { return lastStatusCode; }
        }

        public void Configure(AppConfig newConfig, bool overwriteExisting = false)
        {
            if (newConfig == null)
            {
                return;
            }

            if (config != null && !overwriteExisting)
            {
                return;
            }

            config = newConfig;
        }

        protected virtual void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        protected virtual void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public IEnumerator HealthCheck(Action<bool, string> onComplete)
        {
            if (config != null && config.SkipConnectionCheck)
            {
                onComplete?.Invoke(true, string.Empty);
                yield break;
            }

            ApiRequestResult result = null;
            yield return Get("/health", response => result = response);
            if (result == null || !result.Success)
            {
                onComplete?.Invoke(false, result != null ? result.ErrorMessage : "No response from /health");
                yield break;
            }

            yield return Get("/health/db", response => result = response);
            onComplete?.Invoke(result != null && result.Success, result != null ? result.ErrorMessage : "No response from /health/db");
        }

        public IEnumerator Get(string path, Action<ApiRequestResult> onComplete, int? maxRetries = null)
        {
            yield return SendTextRequest(UnityWebRequest.kHttpVerbGET, path, null, onComplete, maxRetries);
        }

        public IEnumerator PostJson(string path, object payload, Action<ApiRequestResult> onComplete, int? maxRetries = null)
        {
            yield return SendTextRequest(UnityWebRequest.kHttpVerbPOST, path, payload, onComplete, maxRetries);
        }

        public IEnumerator PatchJson(string path, object payload, Action<ApiRequestResult> onComplete, int? maxRetries = null)
        {
            yield return SendTextRequest("PATCH", path, payload, onComplete, maxRetries);
        }

        public IEnumerator DownloadTextureCandidates(string[] paths, Action<Texture2D, ApiRequestResult> onComplete, int? maxRetries = null)
        {
            ApiRequestResult lastResult = null;
            for (var i = 0; i < paths.Length; i++)
            {
                Texture2D texture = null;
                ApiRequestResult currentResult = null;
                yield return DownloadTexture(paths[i], (downloadedTexture, result) =>
                {
                    texture = downloadedTexture;
                    currentResult = result;
                }, maxRetries);

                lastResult = currentResult;
                if (currentResult != null && currentResult.Success)
                {
                    onComplete?.Invoke(texture, currentResult);
                    yield break;
                }

                if (currentResult == null || !IsEndpointMissing(currentResult))
                {
                    break;
                }
            }

            onComplete?.Invoke(null, lastResult);
        }

        public static bool IsEndpointMissing(ApiRequestResult result)
        {
            return result != null && (result.StatusCode == 404 || result.StatusCode == 405);
        }

        public static bool TryParseJson<T>(string json, out T value)
        {
            value = default;
            if (string.IsNullOrEmpty(json))
            {
                return false;
            }

            try
            {
                value = JsonUtility.FromJson<T>(json);
                return value != null;
            }
            catch
            {
                return false;
            }
        }

        private IEnumerator SendTextRequest(string method, string path, object payload, Action<ApiRequestResult> onComplete, int? maxRetries)
        {
            var requestBody = payload is string rawJson ? rawJson : (payload != null ? MiniJson.Serialize(payload) : string.Empty);
            var totalRetries = Mathf.Max(1, maxRetries ?? (config != null ? config.MaxRetries : 3));

            for (var attempt = 1; attempt <= totalRetries; attempt++)
            {
                TraceRequestStart(method, path, requestBody, attempt);
                using (var request = BuildRequest(method, path, requestBody))
                {
                    yield return request.SendWebRequest();
                    var result = BuildResult(request, path);
                    TraceRequestEnd(result);

                    if (result.Success || !ShouldRetry(request, result, attempt, totalRetries))
                    {
                        onComplete?.Invoke(result);
                        yield break;
                    }
                }

                yield return new WaitForSecondsRealtime(attempt);
            }

            onComplete?.Invoke(new ApiRequestResult
            {
                Success = false,
                StatusCode = 0,
                ErrorMessage = AppLocalization.F("error.request_retries_failed", path),
                Path = path
            });
        }

        private IEnumerator DownloadTexture(string path, Action<Texture2D, ApiRequestResult> onComplete, int? maxRetries)
        {
            var totalRetries = Mathf.Max(1, maxRetries ?? (config != null ? config.MaxRetries : 3));

            for (var attempt = 1; attempt <= totalRetries; attempt++)
            {
                TraceRequestStart("GET_TEXTURE", path, string.Empty, attempt);
                using (var request = UnityWebRequestTexture.GetTexture(BuildUrl(path)))
                {
                    request.timeout = config != null ? config.TimeoutSeconds : 10;
                    request.SetRequestHeader("X-Unity-Token", config != null ? config.UnityToken : string.Empty);
                    request.SetRequestHeader("Accept", "image/*");
                    request.SetRequestHeader("Accept-Language", AppLocalization.CurrentLanguageCode);

                    yield return request.SendWebRequest();
                    var result = BuildResult(request, path);
                    TraceRequestEnd(result);

                    if (result.Success)
                    {
                        onComplete?.Invoke(DownloadHandlerTexture.GetContent(request), result);
                        yield break;
                    }

                    if (!ShouldRetry(request, result, attempt, totalRetries))
                    {
                        onComplete?.Invoke(null, result);
                        yield break;
                    }
                }

                yield return new WaitForSecondsRealtime(attempt);
            }

            onComplete?.Invoke(null, new ApiRequestResult
            {
                Success = false,
                StatusCode = 0,
                ErrorMessage = AppLocalization.F("error.texture_retries_failed", path),
                Path = path
            });
        }

        private UnityWebRequest BuildRequest(string method, string path, string jsonPayload)
        {
            var request = new UnityWebRequest(BuildUrl(path), method);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = config != null ? config.TimeoutSeconds : 10;
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("X-Unity-Token", config != null ? config.UnityToken : string.Empty);
            request.SetRequestHeader("Accept-Language", AppLocalization.CurrentLanguageCode);

            if (!string.Equals(method, UnityWebRequest.kHttpVerbGET, StringComparison.OrdinalIgnoreCase))
            {
                var payloadBytes = Encoding.UTF8.GetBytes(string.IsNullOrEmpty(jsonPayload) ? "{}" : jsonPayload);
                request.uploadHandler = new UploadHandlerRaw(payloadBytes);
                request.uploadHandler.contentType = "application/json";
                request.SetRequestHeader("Content-Type", "application/json");
            }

            return request;
        }

        private ApiRequestResult BuildResult(UnityWebRequest request, string path)
        {
            var isSuccess = request.result == UnityWebRequest.Result.Success &&
                            request.responseCode >= 200 &&
                            request.responseCode < 300;

            var body = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
            var errorMessage = isSuccess ? string.Empty : BuildErrorMessage(request, body);

            return new ApiRequestResult
            {
                Success = isSuccess,
                StatusCode = request.responseCode,
                Body = body,
                ErrorMessage = errorMessage,
                Path = path
            };
        }

        private bool ShouldRetry(UnityWebRequest request, ApiRequestResult result, int attempt, int totalRetries)
        {
            if (attempt >= totalRetries)
            {
                return false;
            }

            if (result == null)
            {
                return true;
            }

            if (request.result == UnityWebRequest.Result.ConnectionError ||
                request.result == UnityWebRequest.Result.DataProcessingError)
            {
                return true;
            }

            return result.StatusCode == 0 || result.StatusCode >= 500;
        }

        private string BuildUrl(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return config != null ? config.BaseUrl : "http://localhost:8000";
            }

            if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }

            var baseUrl = config != null ? config.BaseUrl : "http://localhost:8000";
            var normalizedPath = path.StartsWith("/", StringComparison.Ordinal) ? path : "/" + path;
            return baseUrl.TrimEnd('/') + normalizedPath;
        }

        private static string BuildErrorMessage(UnityWebRequest request, string body)
        {
            switch (request.responseCode)
            {
                case 401:
                case 403:
                    return AppLocalization.T("error.http_unauthorized");
                case 404:
                    return AppLocalization.T("error.http_not_found");
                case 409:
                    return AppLocalization.T("error.http_conflict");
                case 422:
                    return AppLocalization.T("error.http_validation");
            }

            if (request.responseCode >= 500)
            {
                return AppLocalization.T("error.http_server");
            }

            if (request.result == UnityWebRequest.Result.ConnectionError)
            {
                return AppLocalization.T("error.connection");
            }

            if (!string.IsNullOrEmpty(request.error))
            {
                return request.error;
            }

            return AppLocalization.F("error.http_status", request.responseCode);
        }

        private void TraceRequestStart(string method, string path, string body, int attempt)
        {
            lastRequestMethod = method;
            lastRequestPath = path;
            lastRequestBody = body ?? string.Empty;
            lastResponseBody = string.Empty;
            lastErrorMessage = string.Empty;
            lastStatusCode = 0;
            lastAttempt = attempt;

            if (config == null || !config.EnableApiDebugLogs)
            {
                return;
            }

            var message = "[ApiClient] -> " + method + " " + path + " (attempt " + attempt + ")";
            if (config.LogRequestBodies && !string.IsNullOrEmpty(body))
            {
                message += "\n" + body;
            }

            Debug.Log(message);
        }

        private void TraceRequestEnd(ApiRequestResult result)
        {
            if (result == null)
            {
                return;
            }

            lastStatusCode = result.StatusCode;
            lastResponseBody = result.Body ?? string.Empty;
            lastErrorMessage = result.ErrorMessage ?? string.Empty;

            if (config == null || !config.EnableApiDebugLogs)
            {
                return;
            }

            var prefix = result.Success ? "[ApiClient] <- OK " : "[ApiClient] <- FAIL ";
            var message = prefix + result.StatusCode + " " + result.Path;

            if (!result.Success && !string.IsNullOrEmpty(result.ErrorMessage))
            {
                message += "\n" + result.ErrorMessage;
            }
            else if (config.LogResponseBodies && !string.IsNullOrEmpty(result.Body))
            {
                message += "\n" + result.Body;
            }

            if (result.Success)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }
        }
    }
}

