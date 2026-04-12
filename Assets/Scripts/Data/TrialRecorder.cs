using System;
using System.Collections.Generic;
using UnityEngine;

namespace TfgVrEkman
{
    public sealed class TrialRecorder : MonoBehaviour
    {
        private readonly List<TrialResult> _results = new List<TrialResult>();
        private readonly Dictionary<string, ImageData> _imageIndex = new Dictionary<string, ImageData>();
        private string _sessionId;

        public int TotalResults
        {
            get { return _results.Count; }
        }

        public int CorrectResults
        {
            get
            {
                var correctCount = 0;
                for (var i = 0; i < _results.Count; i++)
                {
                    if (_results[i].correcta)
                    {
                        correctCount++;
                    }
                }

                return correctCount;
            }
        }

        public void BeginSession(string sessionId, IEnumerable<ImageData> orderedImages)
        {
            _sessionId = sessionId;
            _results.Clear();
            _imageIndex.Clear();

            if (orderedImages == null)
            {
                return;
            }

            foreach (var image in orderedImages)
            {
                if (image != null && !string.IsNullOrEmpty(image.imatge_id))
                {
                    _imageIndex[image.imatge_id] = image;
                }
            }
        }

        public void RecordTrial(TrialResult trialResult)
        {
            if (trialResult == null)
            {
                return;
            }

            if (string.IsNullOrEmpty(trialResult.emocio_correcta) &&
                !string.IsNullOrEmpty(trialResult.imatge_id) &&
                _imageIndex.TryGetValue(trialResult.imatge_id, out var image))
            {
                trialResult.emocio_correcta = image.emocio;
            }

            trialResult.correcta = string.Equals(
                trialResult.emocio_correcta,
                trialResult.emocio_resposta,
                StringComparison.OrdinalIgnoreCase);

            _results.Add(trialResult);

            if (!string.IsNullOrEmpty(_sessionId))
            {
                LocalStorage.SaveTrialResult(_sessionId, trialResult);
            }
        }

        public List<TrialResult> SnapshotResults()
        {
            return new List<TrialResult>(_results);
        }
    }
}
