using _Scripts.Runtime.Managers;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace _Scripts.Runtime.UI
{
    public class InputtedMenuBacker : MonoBehaviour
    {
        [SerializeField, Required] private Menu _menu;
        [SerializeField, Required] private InputActionReference _backInputAction;
        
        [Header("Custom Behavior")]
        [SerializeField] private bool _useCustomBehavior = false;
        [SerializeField, ShowIf("_useCustomBehavior")] private UnityEvent _onBackInput = new();

        private void OnEnable()
        {
            InputManager.Instance.GetRuntimeAction(_backInputAction).performed += Input_Back;
        }

        private void OnDisable()
        {
            if(InputManager.Instance != null)
                InputManager.Instance.GetRuntimeAction(_backInputAction).performed -= Input_Back;
        }

        private void Input_Back(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (_useCustomBehavior)
            {
                _onBackInput?.Invoke();    
                return;
            }
            
            if(Menu.CurrentActiveMenu == _menu)
                _menu.BackOrClose();
        }
    }
}