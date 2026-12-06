using System;
using UnityEngine;

namespace RadiationSim.Core
{
    public enum EmitterMode
    {
        Omnidirectional = 0,
        Cone = 1,
        Beam = 2
    }

    [Serializable]
    public class RadiationEmitterSettings
    {
        public EmitterMode Mode = EmitterMode.Cone;
        [Range(1f, 100f)] public float BaseIntensity = 25f;
        [Range(1f, 50f)] public float ParticleSpeed = 12f;
        [Range(5f, 90f)] public float ConeAngleDegrees = 25f;
        [Range(10, 2000)] public int EmissionRatePerSecond = 300;
        [Range(0.5f, 15f)] public float MinLifetime = 2.5f;
        [Range(0.5f, 20f)] public float MaxLifetime = 5.0f;
        public float ParticleCharge = 1.0f;
        public float ParticleMass = 1.0f;
    }
}
