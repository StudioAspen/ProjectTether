using _Scripts.Runtime.Managers;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace _Scripts.Runtime.Combat.UI.Tooltip
{
    public class TooltipManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField, Required] private RectTransform _tooltipTransform;
        [SerializeField, Required] private TMP_Text _nameText;
        [SerializeField, Required] private TMP_Text _tooltipText;

        private void Awake()
        {
            CloseTooltip();
        }

        private void LateUpdate()
        {
            UpdateTooltip();
        }

        private void UpdateTooltip()
        {
            bool usingGamepad = InputManager.Instance != null && InputManager.Instance.CurrentController == InputManager.Controller.Gamepad;
            Selectable selectable = GetTargetSelectable(usingGamepad);
            if (selectable == null || !selectable.TryGetComponent(out IHasTooltip tooltip))
            {
                CloseTooltip();
                return;
            }

            string tooltipString = tooltip.GetTooltipString();
            if (string.IsNullOrWhiteSpace(tooltipString))
            {
                CloseTooltip();
                return;
            }

            string tooltipName = tooltip.GetTooltipName();
            bool hasName = !string.IsNullOrWhiteSpace(tooltipName);
            if (hasName && _nameText.text != tooltipName)
                _nameText.text = tooltipName;

            if (_nameText.gameObject.activeSelf != hasName)
                _nameText.gameObject.SetActive(hasName);

            if (_tooltipText.text != tooltipString)
                _tooltipText.text = tooltipString;

            if (!_tooltipTransform.gameObject.activeSelf)
                _tooltipTransform.gameObject.SetActive(true);

            UpdateTooltipPosition(selectable, usingGamepad);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_tooltipTransform); // To fix content size fitter component layout
        }

        private void OnDisable()
        {
            CloseTooltip();
        }

        private Selectable GetTargetSelectable(bool usingGamepad)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return null;

            GameObject target;
            if (usingGamepad)
                target = eventSystem.currentSelectedGameObject;
            else
                target = GetHoveredObject(eventSystem);

            if (target == null)
                return null;

            Selectable selectable = target.GetComponentInParent<Selectable>();
            if (selectable == null || !selectable.isActiveAndEnabled)
                return null;

            return selectable;
        }

        private GameObject GetHoveredObject(EventSystem eventSystem)
        {
            if (Mouse.current == null || eventSystem.currentInputModule is not InputSystemUIInputModule inputModule)
                return null;

            RaycastResult hit = inputModule.GetLastRaycastResult(Mouse.current.deviceId);
            if (!hit.isValid)
                return null;

            return hit.gameObject;
        }

        private void UpdateTooltipPosition(Selectable selectable, bool usingGamepad)
        {
            Vector2 screenPosition;
            if (usingGamepad)
            {
                Vector3 center = selectable.transform is RectTransform selectedRect
                    ? selectedRect.TransformPoint(selectedRect.rect.center)
                    : selectable.transform.position;
                screenPosition = RectTransformUtility.WorldToScreenPoint(GetCanvasCamera(selectable), center);
            }
            else if (Mouse.current != null)
            {
                screenPosition = Mouse.current.position.ReadValue();
            }
            else
            {
                return;
            }

            if (_tooltipTransform.parent is not RectTransform parent ||
                !RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, screenPosition, GetCanvasCamera(_tooltipTransform), out Vector3 worldPosition))
                return;

            _tooltipTransform.pivot = new Vector2(
                screenPosition.x < Screen.width * 0.5f ? 0f : 1f,
                screenPosition.y < Screen.height * 0.5f ? 0f : 1f);
            _tooltipTransform.position = worldPosition;
        }

        private static UnityEngine.Camera GetCanvasCamera(Component component)
        {
            Canvas canvas = component.GetComponentInParent<Canvas>();
            if (canvas == null)
                return null;

            Canvas rootCanvas = canvas.rootCanvas;
            if (rootCanvas == null || rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;

            return rootCanvas.worldCamera;
        }

        private void CloseTooltip()
        {
            if (_tooltipTransform != null && _tooltipTransform.gameObject.activeSelf)
                _tooltipTransform.gameObject.SetActive(false);
        }
    }
}
