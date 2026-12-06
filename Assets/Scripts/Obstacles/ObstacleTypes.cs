using UnityEngine;
using RadiationSim.Core;

namespace RadiationSim.Obstacles
{
    /// <summary>1. Глухая преграда (полная блокировка потока)</summary>
    public class SolidBlockerObstacle : BaseRadiationObstacle
    {
        public override void OnParticleHit(ref RadiationParticle particle, RaycastHit hit, float effectiveIntensity, RadiationSimulationCore core)
        {
            particle.IsAlive = false;
        }
    }

    /// <summary>2. Настраиваемая преграда (экспоненциальное затухание I = I0 * exp(-k * density * thickness))</summary>
    public class AttenuatingObstacle : BaseRadiationObstacle
    {
        [SerializeField, Range(0.05f, 2f)] private float absorptionCoefficient = 0.35f;

        public override void OnParticleHit(ref RadiationParticle particle, RaycastHit hit, float effectiveIntensity, RadiationSimulationCore core)
        {
            float attenuation = Mathf.Exp(-absorptionCoefficient * density * thickness);
            particle.CurrentIntensity *= attenuation;
            particle.Position = hit.point + particle.Velocity.normalized * 0.05f;

            if (particle.CurrentIntensity < 0.05f)
                particle.IsAlive = false;
        }
    }

    /// <summary>3. Зеркало отражения (отскок с расчетом вектора отражения)</summary>
    public class MirrorObstacle : BaseRadiationObstacle
    {
        [SerializeField, Range(0.1f, 1f)] private float reflectivity = 0.95f;

        public override void OnParticleHit(ref RadiationParticle particle, RaycastHit hit, float effectiveIntensity, RadiationSimulationCore core)
        {
            particle.Velocity = Vector3.Reflect(particle.Velocity, hit.normal);
            particle.CurrentIntensity *= reflectivity;
            particle.Position = hit.point + hit.normal * 0.03f;
        }
    }

    /// <summary>4. Замедлитель (газовая зона, снижающая скорость частиц - назначить IsTrigger = true)</summary>
    public class ModeratorZoneObstacle : BaseRadiationObstacle
    {
        [SerializeField, Range(0.1f, 10f)] private float dragFactor = 2.0f;

        public override void ApplyFieldEffect(ref RadiationParticle particle, float dt, RadiationSimulationCore core)
        {
            float slowMultiplier = Mathf.Exp(-dragFactor * density * 0.25f * dt);
            particle.Velocity *= slowMultiplier;
            if (particle.Velocity.sqrMagnitude < 0.05f)
                particle.IsAlive = false;
        }
    }

    /// <summary>5. Магнит (искривление траектории силой Лоренца F = q * (v x B) - назначить IsTrigger = true)</summary>
    public class MagnetObstacle : BaseRadiationObstacle
    {
        [SerializeField] private Vector3 localFieldAxis = Vector3.up;

        public override void ApplyFieldEffect(ref RadiationParticle particle, float dt, RadiationSimulationCore core)
        {
            if (Mathf.Abs(particle.Charge) < 0.0001f) return;

            Vector3 bField = transform.TransformDirection(localFieldAxis.normalized) * magneticStrength;
            Vector3 lorentzForce = particle.Charge * Vector3.Cross(particle.Velocity, bField);
            Vector3 acceleration = lorentzForce / particle.Mass;

            float speedBefore = particle.Velocity.magnitude;
            particle.Velocity += acceleration * dt;
            // Магнитное поле не совершает работу, сохраняем модуль скорости
            if (particle.Velocity.sqrMagnitude > 0.0001f)
                particle.Velocity = particle.Velocity.normalized * speedBefore;
        }
    }

    /// <summary>6. Сфера-дозиметр (плавный градиент цвета от накопленной дозы)</summary>
    public class DosimeterSphereObstacle : BaseRadiationObstacle
    {
        [SerializeField] private float maxDoseThreshold = 100f;
        [SerializeField] private Gradient doseColorGradient;
        private float _accumulatedDose;
        private Renderer _rend;
        private MaterialPropertyBlock _mpb;

        public float AccumulatedDose => _accumulatedDose;

        protected override void Awake()
        {
            base.Awake();
            _rend = GetComponentInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();

            if (doseColorGradient == null || doseColorGradient.colorKeys.Length == 0)
            {
                doseColorGradient = new Gradient();
                doseColorGradient.SetKeys(
                    new[] { new GradientColorKey(Color.green, 0f), new GradientColorKey(Color.yellow, 0.5f), new GradientColorKey(Color.red, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
                );
            }
            UpdateVisualColor();
        }

        public override void OnParticleHit(ref RadiationParticle particle, RaycastHit hit, float effectiveIntensity, RadiationSimulationCore core)
        {
            _accumulatedDose += effectiveIntensity;
            particle.Position = hit.point + particle.Velocity.normalized * 0.05f;
            UpdateVisualColor();
        }

        public override void ResetState()
        {
            _accumulatedDose = 0f;
            UpdateVisualColor();
        }

        private void UpdateVisualColor()
        {
            if (_rend == null) return;
            float t = Mathf.Clamp01(_accumulatedDose / Mathf.Max(1f, maxDoseThreshold));
            _rend.GetPropertyBlock(_mpb);
            _mpb.SetColor("_Color", doseColorGradient.Evaluate(t));
            _rend.SetPropertyBlock(_mpb);
        }
    }

    /// <summary>7. Объект вторичной эмиссии (например, графитовый стержень)</summary>
    public class SecondaryEmitterObstacle : BaseRadiationObstacle
    {
        [SerializeField] private float criticalDose = 60f;
        [SerializeField] private float secondaryIntensity = 15f;
        [SerializeField] private int secondaryBurstCount = 24;
        [SerializeField] private float emissionCooldown = 0.5f;

        private float _accumulatedDose;
        private float _lastEmissionTime;

        public override void OnParticleHit(ref RadiationParticle particle, RaycastHit hit, float effectiveIntensity, RadiationSimulationCore core)
        {
            _accumulatedDose += effectiveIntensity;
            particle.CurrentIntensity *= 0.5f;
            particle.Position = hit.point + particle.Velocity.normalized * 0.05f;

            if (_accumulatedDose >= criticalDose && Time.time - _lastEmissionTime >= emissionCooldown)
            {
                _lastEmissionTime = Time.time;
                core.EnqueueSecondaryEmission(transform.position, secondaryIntensity, secondaryBurstCount);
            }
        }

        public override void ResetState()
        {
            _accumulatedDose = 0f;
            _lastEmissionTime = -10f;
        }
    }
}
