using UnityEngine;

namespace QuantumScatter
{
    /// <summary>
    /// Interface for controlling laser properties.
    /// </summary>
    /// <remarks>
    /// This interface allows for toggling the laser on and off, as well as setting its color.
    /// </remarks>}


    public interface ILaserControl
    {
        public bool LaserOn { get; set; }
        public Color LaserColor { get; set; }
    }
}
