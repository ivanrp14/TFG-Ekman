using System.Collections.Generic;
using UnityEngine;

namespace TfgVrEkman.Experiment
{
    // Compatibilidad con escenas antiguas. El flujo actual registra resultados con TrialRecorder.
    public sealed class ResultBuffer : MonoBehaviour
    {
        private readonly List<TrialResult> _items = new List<TrialResult>();

        public void Clear()
        {
            _items.Clear();
        }

        public void Add(TrialResult trial)
        {
            if (trial != null)
            {
                _items.Add(trial);
            }
        }

        public BulkResultsRequest BuildBulk()
        {
            var bulk = new BulkResultsRequest();
            bulk.responses.AddRange(_items);
            return bulk;
        }
    }
}
