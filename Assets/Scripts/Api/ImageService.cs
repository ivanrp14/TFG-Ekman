using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TfgVrEkman.Api
{
    public sealed class ImageService : MonoBehaviour
    {
        [SerializeField] private ApiClient apiClient;

        private readonly Dictionary<string, Texture2D> _cache = new Dictionary<string, Texture2D>();

        public IEnumerator PreloadAll(IEnumerable<ImageData> images, Action<bool, string> onComplete)
        {
            if (images == null)
            {
                onComplete?.Invoke(true, string.Empty);
                yield break;
            }

            foreach (var image in images)
            {
                if (image == null || string.IsNullOrEmpty(image.imatge_id) || _cache.ContainsKey(image.imatge_id))
                {
                    continue;
                }

                var succeeded = false;
                var error = string.Empty;
                yield return PreloadOne(image, (ok, message) =>
                {
                    succeeded = ok;
                    error = message;
                });

                if (!succeeded)
                {
                    onComplete?.Invoke(false, error);
                    yield break;
                }
            }

            onComplete?.Invoke(true, string.Empty);
        }

        public Texture2D GetCached(string imageId)
        {
            if (string.IsNullOrEmpty(imageId))
            {
                return null;
            }

            _cache.TryGetValue(imageId, out var texture);
            return texture;
        }

        private IEnumerator PreloadOne(ImageData image, Action<bool, string> onComplete)
        {
            var client = ResolveClient();
            if (client == null)
            {
                onComplete?.Invoke(false, "Error en precarregar les imatges: ApiClient no està configurat.");
                yield break;
            }

            Texture2D texture = null;
            ApiRequestResult result = null;

            yield return client.DownloadTextureCandidates(
                BuildCandidatePaths(image),
                (downloadedTexture, response) =>
                {
                    texture = downloadedTexture;
                    result = response;
                });

            if (result != null && result.Success && texture != null)
            {
                _cache[image.imatge_id] = texture;
                onComplete?.Invoke(true, string.Empty);
                yield break;
            }

            Debug.LogError("[ImageService] Failed to preload image " + DescribeImage(image) + ": " +
                           (result != null ? result.ErrorMessage : "Error en precarregar les imatges"));
            onComplete?.Invoke(false, result != null ? result.ErrorMessage : "Error en precarregar les imatges");
        }

        private static string[] BuildCandidatePaths(ImageData image)
        {
            var candidates = new List<string>();
            if (image == null)
            {
                return candidates.ToArray();
            }

            AddCandidate(candidates, image.url);

            if (!string.IsNullOrWhiteSpace(image.imatge_id))
            {
                AddCandidate(candidates, "/images/" + image.imatge_id + "/file");
                AddCandidate(candidates, "/api/unity/images/" + image.imatge_id + "/file");
            }

            return candidates.ToArray();
        }

        private static void AddCandidate(List<string> candidates, string path)
        {
            if (candidates == null || string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            var normalizedPath = NormalizeCandidatePath(path);
            if (string.IsNullOrEmpty(normalizedPath) || candidates.Contains(normalizedPath))
            {
                return;
            }

            candidates.Add(normalizedPath);
        }

        private static string NormalizeCandidatePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            var trimmed = path.Trim();
            if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("/", StringComparison.Ordinal))
            {
                return trimmed;
            }

            return "/" + trimmed;
        }

        private static string DescribeImage(ImageData image)
        {
            if (image == null)
            {
                return "(null)";
            }

            return string.IsNullOrWhiteSpace(image.imatge_id)
                ? "(without id)"
                : image.imatge_id;
        }

        private ApiClient ResolveClient()
        {
            if (apiClient == null)
            {
                apiClient = GetComponent<ApiClient>();
            }

            return apiClient != null ? apiClient : ApiClient.Instance;
        }

        private void OnDestroy()
        {
            foreach (var cachedTexture in _cache.Values)
            {
                Destroy(cachedTexture);
            }

            _cache.Clear();
        }
    }
}
