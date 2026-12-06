=== 3D-песочница симуляции радиации (Командная задача ТВР / НТО) ===
Версия Unity: 2022.3.20f1 (LTS)

СТРУКТУРА ПРОЕКТА:
- Assets/Scripts/Core/
  * RadiationParticle.cs - структура частицы (позиция, скорость, заряд, масса, интенсивность, динамическое время жизни).
  * RadiationEmitterSettings.cs - настройки излучателя (Всенаправленный, Конусообразный, Луч, интенсивность, частота).
  * RadiationSimulationCore.cs - математическое ядро симуляции (закон обратных квадратов, коллизии, очередь вторичной эмиссии).
- Assets/Scripts/Obstacles/
  * IRadiationInteractable.cs - базовый интерфейс физического объекта для легкого расширения.
  * BaseRadiationObstacle.cs - базовый компонент преграды с общими параметрами (плотность, толщина, сила магнита, обводка).
  * ObstacleTypes.cs - реализации всех 7 объектов ТЗ:
    1) SolidBlockerObstacle (глухая преграда)
    2) AttenuatingObstacle (настраиваемая преграда с экспоненциальным затуханием I = I0 * exp(-mu * rho * d))
    3) MirrorObstacle (зеркало отражения)
    4) ModeratorZoneObstacle (газовый замедлитель скорости частиц)
    5) MagnetObstacle (магнит с расчетом силы Лоренца F = q * (v x B))
    6) DosimeterSphereObstacle (сфера-дозиметр с плавным градиентом цвета)
    7) SecondaryEmitterObstacle (объект вторичной эмиссии при достижении критической дозы)
- Assets/Scripts/Rendering/
  * InstancedParticleRenderer.cs - GPU Instancing через Graphics.DrawMeshInstanced (до 1023 инстансов на батч, без ParticleSystem).
- Assets/Scripts/Interaction/
  * ObjectSelectorDragger.cs - выделение объектов мышью с обводкой и свободное перетаскивание в пространстве без паузы симуляции.
  * SimulationSceneController.cs - связующий контроллер сцены и переключение между 3 пресетами сцен из ТЗ.
- Assets/Scripts/UI/
  * DebugUIModule.cs - независимая дебаг-панель (FPS, нагрузка CPU/GPU, счетчики, настройки излучателя и выделенного объекта, список сцен). Общается с ядром строго через события.

ВАЖНО ПО ТЗ:
1. Стандартные примитивы Unity (Cube, Sphere, Capsule) для преград и оборудования запрещены - замените меши на собственные 3D-модели в единой стилистике.
2. Отключение GameObject с DebugUIModule не нарушает работу симуляции.
