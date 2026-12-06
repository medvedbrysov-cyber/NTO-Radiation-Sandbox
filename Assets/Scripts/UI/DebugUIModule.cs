using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RadiationSim.Core;
using RadiationSim.Interaction;
using RadiationSim.Obstacles;

namespace RadiationSim.UI
{
    /// <summary>
    /// Независимый UI-модуль дебаг-панели. Отключение объекта не нарушает работу ядра симуляции.
    /// </summary>
    public class DebugUIModule : MonoBehaviour
    {
        [Header("Связь с контроллером (через события и API)")]
        [SerializeField] private SimulationSceneController sceneController;

        [Header("Информационная панель")]
        [SerializeField] private Text telemetryText;

        [Header("Глобальное управление")]
        [SerializeField] private Dropdown scenarioDropdown;
        [SerializeField] private Button pauseToggleButton;
        [SerializeField] private Text pauseButtonLabel;
        [SerializeField] private Button restartButton;
        [SerializeField] private Slider simSpeedSlider;

        [Header("Настройки излучателя")]
        [SerializeField] private Dropdown emitterModeDropdown;
        [SerializeField] private Slider intensitySlider;
        [SerializeField] private Slider coneAngleSlider;
        [SerializeField] private Slider emissionRateSlider;

        [Header("Инспектор выделенного объекта")]
        [SerializeField] private GameObject inspectorPanel;
        [SerializeField] private Text selectedObjectTitle;
        [SerializeField] private Slider densitySlider;
        [SerializeField] private Slider magnetStrengthSlider;
        [SerializeField] private Slider scaleSlider;

        private BaseRadiationObstacle _currentSelected;
        private float _fpsTimer;
        private int _frameCount;
        private float _currentFps;

        private void OnEnable()
        {
            if (sceneController == null) return;

            if (sceneController.Selector != null)
                sceneController.Selector.OnObjectSelected += HandleObjectSelected;

            sceneController.OnScenarioChanged += HandleScenarioChanged;

            BindControls();
            PopulateDropdowns();
            HandleObjectSelected(sceneController.Selector != null ? sceneController.Selector.SelectedObject : null);
        }

        private void OnDisable()
        {
            if (sceneController == null) return;

            if (sceneController.Selector != null)
                sceneController.Selector.OnObjectSelected -= HandleObjectSelected;

            sceneController.OnScenarioChanged -= HandleScenarioChanged;
            UnbindControls();
        }

        private void Update()
        {
            if (sceneController == null || sceneController.Core == null) return;

            _frameCount++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer >= 0.5f)
            {
                _currentFps = _frameCount / _fpsTimer;
                _frameCount = 0;
                _fpsTimer = 0f;
            }

            if (telemetryText != null)
            {
                float cpuMs = Time.deltaTime * 1000f;
                var core = sceneController.Core;
                telemetryText.text =
                    $"FPS: {_currentFps:F1} | Кадр CPU: {cpuMs:F2} мс
" +
                    $"Активных частиц: {core.ActiveParticleCount}
" +
                    $"Просчитываемых объектов: {core.RegisteredObjectsCount}";
            }
        }

        private void PopulateDropdowns()
        {
            if (scenarioDropdown != null)
            {
                scenarioDropdown.ClearOptions();
                var opts = new List<string>();
                foreach (var s in sceneController.Scenarios)
                    opts.Add(s.ScenarioName);
                scenarioDropdown.AddOptions(opts);
                scenarioDropdown.SetValueWithoutNotify(sceneController.CurrentScenarioIndex);
            }

            if (emitterModeDropdown != null)
            {
                emitterModeDropdown.ClearOptions();
                emitterModeDropdown.AddOptions(new List<string> { "Всенаправленный", "Конусообразный", "Луч" });
                emitterModeDropdown.SetValueWithoutNotify((int)sceneController.Core.EmitterSettings.Mode);
            }

            SyncEmitterSliders();
        }

        private void SyncEmitterSliders()
        {
            var settings = sceneController.Core.EmitterSettings;
            if (intensitySlider != null) intensitySlider.SetValueWithoutNotify(settings.BaseIntensity);
            if (coneAngleSlider != null) coneAngleSlider.SetValueWithoutNotify(settings.ConeAngleDegrees);
            if (emissionRateSlider != null) emissionRateSlider.SetValueWithoutNotify(settings.EmissionRatePerSecond);
        }

        private void BindControls()
        {
            if (scenarioDropdown != null) scenarioDropdown.onValueChanged.AddListener(OnScenarioSelected);
            if (pauseToggleButton != null) pauseToggleButton.onClick.AddListener(OnPauseClicked);
            if (restartButton != null) restartButton.onClick.AddListener(OnRestartClicked);
            if (simSpeedSlider != null) simSpeedSlider.onValueChanged.AddListener(OnSimSpeedChanged);

            if (emitterModeDropdown != null) emitterModeDropdown.onValueChanged.AddListener(OnEmitterModeChanged);
            if (intensitySlider != null) intensitySlider.onValueChanged.AddListener(v => sceneController.Core.EmitterSettings.BaseIntensity = v);
            if (coneAngleSlider != null) coneAngleSlider.onValueChanged.AddListener(v => sceneController.Core.EmitterSettings.ConeAngleDegrees = v);
            if (emissionRateSlider != null) emissionRateSlider.onValueChanged.AddListener(v => sceneController.Core.EmitterSettings.EmissionRatePerSecond = Mathf.RoundToInt(v));

            if (densitySlider != null) densitySlider.onValueChanged.AddListener(v => { if (_currentSelected != null) _currentSelected.Density = v; });
            if (magnetStrengthSlider != null) magnetStrengthSlider.onValueChanged.AddListener(v => { if (_currentSelected != null) _currentSelected.MagneticStrength = v; });
            if (scaleSlider != null) scaleSlider.onValueChanged.AddListener(v => { if (_currentSelected != null) _currentSelected.ObjectScale = v; });
        }

        private void UnbindControls()
        {
            if (scenarioDropdown != null) scenarioDropdown.onValueChanged.RemoveAllListeners();
            if (pauseToggleButton != null) pauseToggleButton.onClick.RemoveAllListeners();
            if (restartButton != null) restartButton.onClick.RemoveAllListeners();
            if (simSpeedSlider != null) simSpeedSlider.onValueChanged.RemoveAllListeners();
            if (emitterModeDropdown != null) emitterModeDropdown.onValueChanged.RemoveAllListeners();
            if (intensitySlider != null) intensitySlider.onValueChanged.RemoveAllListeners();
            if (coneAngleSlider != null) coneAngleSlider.onValueChanged.RemoveAllListeners();
            if (emissionRateSlider != null) emissionRateSlider.onValueChanged.RemoveAllListeners();
            if (densitySlider != null) densitySlider.onValueChanged.RemoveAllListeners();
            if (magnetStrengthSlider != null) magnetStrengthSlider.onValueChanged.RemoveAllListeners();
            if (scaleSlider != null) scaleSlider.onValueChanged.RemoveAllListeners();
        }

        private void OnScenarioSelected(int idx) => sceneController.LoadScenario(idx);
        private void HandleScenarioChanged(int idx)
        {
            if (scenarioDropdown != null) scenarioDropdown.SetValueWithoutNotify(idx);
            SyncEmitterSliders();
        }

        private void OnPauseClicked()
        {
            var core = sceneController.Core;
            core.IsPaused = !core.IsPaused;
            if (pauseButtonLabel != null)
                pauseButtonLabel.text = core.IsPaused ? "Продолжить" : "Пауза";
        }

        private void OnRestartClicked() => sceneController.Core.ResetSimulation();
        private void OnSimSpeedChanged(float val) => sceneController.Core.SimulationSpeed = val;
        private void OnEmitterModeChanged(int val) => sceneController.Core.EmitterSettings.Mode = (EmitterMode)val;

        private void HandleObjectSelected(BaseRadiationObstacle obj)
        {
            _currentSelected = obj;
            if (inspectorPanel != null)
                inspectorPanel.SetActive(obj != null);

            if (obj == null) return;

            if (selectedObjectTitle != null) selectedObjectTitle.text = obj.DisplayName;
            if (densitySlider != null) densitySlider.SetValueWithoutNotify(obj.Density);
            if (magnetStrengthSlider != null) magnetStrengthSlider.SetValueWithoutNotify(obj.MagneticStrength);
            if (scaleSlider != null) scaleSlider.SetValueWithoutNotify(obj.ObjectScale);
        }
    }
}
