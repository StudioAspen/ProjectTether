using _Scripts.Runtime.Managers;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace _Scripts.Runtime.UI
{
    public class InputtedMenuBacker : MonoBehaviour
    {
        [SerializeField, Required] private Menu _menu;
        
        [Header("Custom Behavior")]
        [SerializeField] private bool _useCustomBehavior = false;
        [SerializeField, ShowIf("_useCustomBehavior")] private UnityEvent _onBackInput = new();

        private void OnEnable()
        {
            InputManager.Instance.Actions.UI.Cancel.performed += Input_Cancel;
        }

        private void OnDisable()
        {
            InputManager.Instance.Actions.UI.Cancel.performed -= Input_Cancel;
        }

        private void Input_Cancel(UnityEngine.InputSystem.InputAction.CallbackContext context)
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