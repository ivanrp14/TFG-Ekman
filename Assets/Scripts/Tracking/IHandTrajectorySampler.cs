using System.Collections.Generic;

namespace TfgVrEkman.Tracking
{
    /// <summary>Mostreig ~100 ms de posició de mà (world space).</summary>
    public interface IHandTrajectorySampler
    {
        void BeginTrial();
        void SampleTick();
        List<global::TfgVrEkman.Vec3Sample> Consume();
        int SampleIntervalMs { get; }
    }
}
