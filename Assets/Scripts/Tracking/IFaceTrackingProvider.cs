using System.Collections.Generic;

namespace TfgVrEkman.Tracking
{
    /// <summary>Instantànies d’intensitats facials (p. ex. AU) per trial.</summary>
    public interface IFaceTrackingProvider
    {
        Dictionary<string, float> CaptureSnapshot();
    }
}
