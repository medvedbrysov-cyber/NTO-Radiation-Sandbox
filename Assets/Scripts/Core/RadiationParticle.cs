using UnityEngine;

namespace RadiationSim.Core
{
    public struct RadiationParticle
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public Vector3 OriginPosition;
        public float BaseIntensity;
        public float CurrentIntensity;
        public float Charge;
        public float Mass;
        public float Age;
        public float MaxLifetime;
        public bool IsAlive;

        public RadiationParticle(
            Vector3 position,
            Vector3 velocity,
            float baseIntensity,
            float charge,
            float mass,
            float maxLifetime)
        {
            Position = position;
            OriginPosition = position;
            Velocity = velocity;
            BaseIntensity = baseIntensity;
            CurrentIntensity = baseIntensity;
            Charge = charge;
            Mass = Mathf.Max(0.001f, mass);
            Age = 0f;
            MaxLifetime = Mathf.Max(0.1f, maxLifetime);
            IsAlive = true;
        }
    }
}
