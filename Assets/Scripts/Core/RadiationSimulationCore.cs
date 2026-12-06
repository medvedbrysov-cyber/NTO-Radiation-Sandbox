using System;
using System.Collections.Generic;
using UnityEngine;
using RadiationSim.Obstacles;

namespace RadiationSim.Core
{
    public class RadiationSimulationCore
    {
        public struct SecondaryEmissionRequest
        {
            public Vector3 Position;
            public float Intensity;
            public int Count;
        }

        private readonly List<RadiationParticle> _particles = new List<RadiationParticle>(8192);
        private readonly List<IRadiationInteractable> _interactables = new List<IRadiationInteractable>(64);
        private readonly Queue<SecondaryEmissionRequest> _secondaryQueue = new Queue<SecondaryEmissionRequest>();
        private readonly RaycastHit[] _raycastBuffer = new RaycastHit[16];
        private readonly Collider[] _overlapBuffer = new Collider[16];

        private float _emissionAccumulator;
        private readonly System.Random _rng = new System.Random();

        public IReadOnlyList<RadiationParticle> Particles => _particles;
        public int ActiveParticleCount => _particles.Count;
        public int RegisteredObjectsCount => _interactables.Count;

        public RadiationEmitterSettings EmitterSettings { get; } = new RadiationEmitterSettings();
        public Vector3 EmitterPosition { get; set; } = Vector3.zero;
        public Vector3 EmitterForward { get; set; } = Vector3.forward;

        public bool IsPaused { get; set; }
        public float SimulationSpeed { get; set; } = 1.0f;
        public int MaxParticlesLimit { get; set; } = 10000;
        public LayerMask InteractionLayerMask { get; set; } = ~0;

        public event Action OnSimulationReset;

        public void RegisterInteractable(IRadiationInteractable item)
        {
            if (item != null && !_interactables.Contains(item))
                _interactables.Add(item);
        }

        public void UnregisterInteractable(IRadiationInteractable item)
        {
            if (item != null)
                _interactables.Remove(item);
        }

        public void EnqueueSecondaryEmission(Vector3 position, float intensity, int count)
        {
            _secondaryQueue.Enqueue(new SecondaryEmissionRequest
            {
                Position = position,
                Intensity = intensity,
                Count = count
            });
        }

        public void ResetSimulation()
        {
            _particles.Clear();
            _secondaryQueue.Clear();
            _emissionAccumulator = 0f;
            for (int i = 0; i < _interactables.Count; i++)
            {
                _interactables[i].ResetState();
            }
            OnSimulationReset?.Invoke();
        }

        public void Step(float deltaTime)
        {
            if (IsPaused || deltaTime <= 0f) return;

            float dt = deltaTime * Mathf.Clamp(SimulationSpeed, 0.05f, 5f);

            EmitPrimaryParticles(dt);
            ProcessSecondaryQueue();
            UpdateParticles(dt);
        }

        private void EmitPrimaryParticles(float dt)
        {
            _emissionAccumulator += EmitterSettings.EmissionRatePerSecond * dt;
            int toSpawn = Mathf.FloorToInt(_emissionAccumulator);
            if (toSpawn <= 0) return;

            _emissionAccumulator -= toSpawn;
            for (int i = 0; i < toSpawn; i++)
            {
                if (_particles.Count >= MaxParticlesLimit) break;

                Vector3 dir = SampleEmissionDirection(EmitterSettings.Mode, EmitterForward, EmitterSettings.ConeAngleDegrees);
                float lifetime = Mathf.Lerp(EmitterSettings.MinLifetime, EmitterSettings.MaxLifetime, (float)_rng.NextDouble());
                float speedJitter = EmitterSettings.ParticleSpeed * Mathf.Lerp(0.9f, 1.1f, (float)_rng.NextDouble());

                _particles.Add(new RadiationParticle(
                    EmitterPosition,
                    dir * speedJitter,
                    EmitterSettings.BaseIntensity,
                    EmitterSettings.ParticleCharge,
                    EmitterSettings.ParticleMass,
                    lifetime
                ));
            }
        }

        private void ProcessSecondaryQueue()
        {
            while (_secondaryQueue.Count > 0)
            {
                var req = _secondaryQueue.Dequeue();
                for (int i = 0; i < req.Count; i++)
                {
                    if (_particles.Count >= MaxParticlesLimit) break;
                    Vector3 dir = SampleEmissionDirection(EmitterMode.Omnidirectional, Vector3.forward, 180f);
                    float lifetime = Mathf.Lerp(1.5f, 3.5f, (float)_rng.NextDouble());
                    _particles.Add(new RadiationParticle(
                        req.Position + dir * 0.15f,
                        dir * (EmitterSettings.ParticleSpeed * 0.8f),
                        req.Intensity,
                        0f,
                        1f,
                        lifetime
                    ));
                }
            }
        }

        private void UpdateParticles(float dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                RadiationParticle p = _particles[i];
                p.Age += dt;

                if (p.Age >= p.MaxLifetime || p.CurrentIntensity <= 0.01f)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                // 1. Влияние объемных полей (магниты - сила Лоренца, замедлители)
                int overlapCount = Physics.OverlapSphereNonAlloc(p.Position, 0.05f, _overlapBuffer, InteractionLayerMask, QueryTriggerInteraction.Collide);
                for (int c = 0; c < overlapCount; c++)
                {
                    if (_overlapBuffer[c].TryGetComponent<IRadiationInteractable>(out var fieldObj))
                    {
                        fieldObj.ApplyFieldEffect(ref p, dt, this);
                    }
                }

                // 2. Закон обратных квадратов I = I0 / (1 + d^2)
                float distSq = (p.Position - p.OriginPosition).sqrMagnitude;
                float inverseSquareFactor = 1f / (1f + distSq * 0.05f);
                float effectiveIntensity = p.CurrentIntensity * inverseSquareFactor;

                // 3. Перемещение и проверка столкновений
                Vector3 displacement = p.Velocity * dt;
                float stepDist = displacement.magnitude;
                if (stepDist > 0.0001f)
                {
                    Vector3 stepDir = displacement / stepDist;
                    int hitCount = Physics.RaycastNonAlloc(p.Position, stepDir, _raycastBuffer, stepDist, InteractionLayerMask, QueryTriggerInteraction.Ignore);
                    if (hitCount > 0)
                    {
                        int closestIdx = 0;
                        float minDist = _raycastBuffer[0].distance;
                        for (int h = 1; h < hitCount; h++)
                        {
                            if (_raycastBuffer[h].distance < minDist)
                            {
                                minDist = _raycastBuffer[h].distance;
                                closestIdx = h;
                            }
                        }

                        RaycastHit hit = _raycastBuffer[closestIdx];
                        p.Position = hit.point;

                        if (hit.collider.TryGetComponent<IRadiationInteractable>(out var obstacle))
                        {
                            obstacle.OnParticleHit(ref p, hit, effectiveIntensity, this);
                        }
                    }
                    else
                    {
                        p.Position += displacement;
                    }
                }

                if (!p.IsAlive || p.CurrentIntensity <= 0.01f)
                {
                    _particles.RemoveAt(i);
                }
                else
                {
                    _particles[i] = p;
                }
            }
        }

        private Vector3 SampleEmissionDirection(EmitterMode mode, Vector3 forward, float coneAngleDeg)
        {
            Vector3 fwd = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            if (mode == EmitterMode.Beam)
                return fwd;

            if (mode == EmitterMode.Omnidirectional)
            {
                float z = (float)(_rng.NextDouble() * 2.0 - 1.0);
                float theta = (float)(_rng.NextDouble() * 2.0 * Math.PI);
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - z * z));
                return new Vector3(r * Mathf.Cos(theta), r * Mathf.Sin(theta), z);
            }

            // Cone mode
            float maxRad = coneAngleDeg * Mathf.Deg2Rad;
            float cosAngle = Mathf.Lerp(1f, Mathf.Cos(maxRad), (float)_rng.NextDouble());
            float sinAngle = Mathf.Sqrt(Mathf.Max(0f, 1f - cosAngle * cosAngle));
            float phi = (float)(_rng.NextDouble() * 2.0 * Math.PI);

            Vector3 localDir = new Vector3(sinAngle * Mathf.Cos(phi), sinAngle * Mathf.Sin(phi), cosAngle);
            return Quaternion.FromToRotation(Vector3.forward, fwd) * localDir;
        }
    }
}
