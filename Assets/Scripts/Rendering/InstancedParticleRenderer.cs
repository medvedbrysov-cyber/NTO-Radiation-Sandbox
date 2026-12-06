using System.Collections.Generic;
using UnityEngine;
using RadiationSim.Core;

namespace RadiationSim.Rendering
{
    public class InstancedParticleRenderer : MonoBehaviour
    {
        [Header("Настройки GPU Instancing")]
        [SerializeField] private Mesh particleMesh;
        [SerializeField] private Material instancedMaterial;
        [SerializeField] private float particleVisualScale = 0.08f;

        private const int BatchSize = 1023;
        private readonly Matrix4x4[] _matrices = new Matrix4x4[BatchSize];
        private readonly Vector4[] _colors = new Vector4[BatchSize];
        private MaterialPropertyBlock _propertyBlock;
        private static readonly int ColorPropId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
            if (instancedMaterial != null)
                instancedMaterial.enableInstancing = true;
        }

        public void RenderParticles(IReadOnlyList<RadiationParticle> particles)
        {
            if (particleMesh == null || instancedMaterial == null || particles == null || particles.Count == 0)
                return;

            int total = particles.Count;
            int index = 0;

            while (index < total)
            {
                int count = Mathf.Min(BatchSize, total - index);
                for (int i = 0; i < count; i++)
                {
                    RadiationParticle p = particles[index + i];
                    float lifeRatio = 1f - Mathf.Clamp01(p.Age / p.MaxLifetime);
                    float scale = particleVisualScale * Mathf.Lerp(0.4f, 1.0f, lifeRatio);

                    _matrices[i] = Matrix4x4.TRS(p.Position, Quaternion.identity, Vector3.one * scale);

                    float intensityNorm = Mathf.Clamp01(p.CurrentIntensity / Mathf.Max(1f, p.BaseIntensity));
                    _colors[i] = new Vector4(0.2f + 0.8f * intensityNorm, 0.9f * lifeRatio, 1.0f, lifeRatio);
                }

                _propertyBlock.SetVectorArray(ColorPropId, _colors);
                Graphics.DrawMeshInstanced(
                    particleMesh,
                    0,
                    instancedMaterial,
                    _matrices,
                    count,
                    _propertyBlock
                );

                index += count;
            }
        }
    }
}
