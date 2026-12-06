using UnityEngine;
using RadiationSim.Core;

namespace RadiationSim.Obstacles
{
    public interface IRadiationInteractable
    {
        string DisplayName { get; }
        void OnParticleHit(ref RadiationParticle particle, RaycastHit hit, float effectiveIntensity, RadiationSimulationCore core);
        void ApplyFieldEffect(ref RadiationParticle particle, float dt, RadiationSimulationCore core);
        void ResetState();
    }
}
