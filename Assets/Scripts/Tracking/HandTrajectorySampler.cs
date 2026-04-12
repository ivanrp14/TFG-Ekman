using System.Collections.Generic;
using TfgVrEkman.Tracking;
using UnityEngine;

namespace TfgVrEkman
{
    public class HandTrajectorySampler : MonoBehaviour, IHandTrajectorySampler
    {
        [SerializeField] private AppConfig config;
        [SerializeField] private Transform handPoseSource;

        private float _trialStartedAt;
        private readonly List<Vec3Sample> _samples = new List<Vec3Sample>();

        public int SampleIntervalMs
        {
            get { return config != null ? config.HandSampleIntervalMs : 100; }
        }

        public void BeginTrial()
        {
            _samples.Clear();
            _trialStartedAt = Time.realtimeSinceStartup;
        }

        public void SampleTick()
        {
            var position = handPoseSource != null ? handPoseSource.position : Vector3.zero;
            _samples.Add(new Vec3Sample
            {
                x = position.x,
                y = position.y,
                z = position.z,
                t = (Time.realtimeSinceStartup - _trialStartedAt) * 1000f
            });
        }

        public List<Vec3Sample> Consume()
        {
            return new List<Vec3Sample>(_samples);
        }
    }
}
