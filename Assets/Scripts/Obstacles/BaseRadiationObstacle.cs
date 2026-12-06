using UnityEngine;
using RadiationSim.Core;

namespace RadiationSim.Obstacles
{
    public abstract class BaseRadiationObstacle : MonoBehaviour, IRadiationInteractable
    {
        [Header("Общие свойства объекта")]
        [SerializeField] private string displayName = "Физический объект";
        [SerializeField, Range(0.1f, 20f)] protected float density = 2.5f;
        [SerializeField, Range(0.1f, 10f)] protected float thickness = 1.0f;
        [SerializeField, Range(-50f, 50f)] protected float magneticStrength = 10f;
        [SerializeField, Range(0.2f, 5f)] protected float objectScale = 1.0f;

        [Header("Визуализация выделения")]
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color highlightColor = new Color(1f, 0.8f, 0.1f, 1f);

        private MaterialPropertyBlock _propBlock;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public string DisplayName => displayName;

        public float Density
        {
            get => density;
            set => density = Mathf.Clamp(value, 0.1f, 20f);
        }

        public float Thickness
        {
            get => thickness;
            set => thickness = Mathf.Clamp(value, 0.1f, 10f);
        }

        public float MagneticStrength
        {
            get => magneticStrength;
            set => magneticStrength = Mathf.Clamp(value, -50f, 50f);
        }

        public float ObjectScale
        {
            get => objectScale;
            set
            {
                objectScale = Mathf.Clamp(value, 0.2f, 5f);
                transform.localScale = Vector3.one * objectScale;
            }
        }

        protected virtual void Awake()
        {
            if (targetRenderer == null)
                targetRenderer = GetComponentInChildren<Renderer>();
            _propBlock = new MaterialPropertyBlock();
        }

        public void SetHighlighted(bool highlighted)
        {
            if (targetRenderer == null) return;
            targetRenderer.GetPropertyBlock(_propBlock);
            _propBlock.SetColor(EmissionColorId, highlighted ? highlightColor * 0.6f : Color.black);
            targetRenderer.SetPropertyBlock(_propBlock);
        }

        public virtual void OnParticleHit(ref RadiationParticle particle, RaycastHit hit, float effectiveIntensity, RadiationSimulationCore core) { }
        public virtual void ApplyFieldEffect(ref RadiationParticle particle, float dt, RadiationSimulationCore core) { }
        public virtual void ResetState() { }
    }
}
