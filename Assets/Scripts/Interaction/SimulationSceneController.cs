using System;
using System.Collections.Generic;
using UnityEngine;
using RadiationSim.Core;
using RadiationSim.Obstacles;
using RadiationSim.Rendering;

namespace RadiationSim.Interaction
{
    [Serializable]
    public class ScenarioPreset
    {
        public string ScenarioName;
        public GameObject ScenarioRoot;
        public EmitterMode DefaultEmitterMode = EmitterMode.Cone;
        public float DefaultIntensity = 30f;
        public float DefaultConeAngle = 20f;
    }

    public class SimulationSceneController : MonoBehaviour
    {
        [Header("Компоненты архитектуры")]
        [SerializeField] private Transform emitterTransform;
        [SerializeField] private InstancedParticleRenderer particleRenderer;
        [SerializeField] private ObjectSelectorDragger selectorDragger;

        [Header("Пресеты 3 обязательных тестовых сцен")]
        [SerializeField] private List<ScenarioPreset> scenarios = new List<ScenarioPreset>();

        private RadiationSimulationCore _core;
        private int _currentScenarioIndex;

        public RadiationSimulationCore Core => _core;
        public IReadOnlyList<ScenarioPreset> Scenarios => scenarios;
        public int CurrentScenarioIndex => _currentScenarioIndex;
        public ObjectSelectorDragger Selector => selectorDragger;

        public event Action<int> OnScenarioChanged;

        private void Awake()
        {
            _core = new RadiationSimulationCore();
        }

        private void Start()
        {
            if (scenarios.Count > 0)
                LoadScenario(0);
            else
                RegisterAllSceneObstacles();
        }

        private void Update()
        {
            if (emitterTransform != null)
            {
                _core.EmitterPosition = emitterTransform.position;
                _core.EmitterForward = emitterTransform.forward;
            }

            _core.Step(Time.deltaTime);

            if (particleRenderer != null)
                particleRenderer.RenderParticles(_core.Particles);
        }

        public void LoadScenario(int index)
        {
            if (index < 0 || index >= scenarios.Count) return;

            _currentScenarioIndex = index;
            for (int i = 0; i < scenarios.Count; i++)
            {
                if (scenarios[i].ScenarioRoot != null)
                    scenarios[i].ScenarioRoot.SetActive(i == index);
            }

            var preset = scenarios[index];
            _core.EmitterSettings.Mode = preset.DefaultEmitterMode;
            _core.EmitterSettings.BaseIntensity = preset.DefaultIntensity;
            _core.EmitterSettings.ConeAngleDegrees = preset.DefaultConeAngle;

            if (selectorDragger != null)
                selectorDragger.SelectObject(null);

            _core.ResetSimulation();
            RegisterAllSceneObstacles();
            OnScenarioChanged?.Invoke(index);
        }

        private void RegisterAllSceneObstacles()
        {
            var obstacles = FindObjectsOfType<BaseRadiationObstacle>(false);
            foreach (var obs in obstacles)
            {
                _core.RegisterInteractable(obs);
            }
        }
    }
}
