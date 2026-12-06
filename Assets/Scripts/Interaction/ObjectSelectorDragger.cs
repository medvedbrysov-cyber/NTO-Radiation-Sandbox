using System;
using UnityEngine;
using UnityEngine.EventSystems;
using RadiationSim.Obstacles;

namespace RadiationSim.Interaction
{
    public class ObjectSelectorDragger : MonoBehaviour
    {
        [SerializeField] private Camera mainCamera;
        [SerializeField] private LayerMask selectableMask = ~0;

        private BaseRadiationObstacle _selectedObject;
        private bool _isDragging;
        private Plane _dragPlane;
        private Vector3 _dragOffset;

        public BaseRadiationObstacle SelectedObject => _selectedObject;
        public event Action<BaseRadiationObstacle> OnObjectSelected;

        private void Awake()
        {
            if (mainCamera == null)
                mainCamera = Camera.main;
        }

        private void Update()
        {
            if (mainCamera == null) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (Input.GetMouseButtonDown(0))
            {
                TrySelectOrStartDrag();
            }
            else if (Input.GetMouseButton(0) && _isDragging && _selectedObject != null)
            {
                ContinueDrag();
            }
            else if (Input.GetMouseButtonUp(0))
            {
                _isDragging = false;
            }
        }

        private void TrySelectOrStartDrag()
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f, selectableMask))
            {
                if (hit.collider.TryGetComponent<BaseRadiationObstacle>(out var obstacle))
                {
                    SelectObject(obstacle);
                    _isDragging = true;
                    _dragPlane = new Plane(Vector3.up, obstacle.transform.position);
                    if (_dragPlane.Raycast(ray, out float enter))
                    {
                        _dragOffset = obstacle.transform.position - ray.GetPoint(enter);
                    }
                    return;
                }
            }

            SelectObject(null);
        }

        private void ContinueDrag()
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (_dragPlane.Raycast(ray, out float enter))
            {
                Vector3 targetPos = ray.GetPoint(enter) + _dragOffset;
                _selectedObject.transform.position = targetPos;
            }
        }

        public void SelectObject(BaseRadiationObstacle obj)
        {
            if (_selectedObject == obj) return;

            if (_selectedObject != null)
                _selectedObject.SetHighlighted(false);

            _selectedObject = obj;

            if (_selectedObject != null)
                _selectedObject.SetHighlighted(true);

            OnObjectSelected?.Invoke(_selectedObject);
        }
    }
}
