using UnityEngine;
using UnityEngine.Events;

namespace _Scripts.Runtime.Confirmation
{
    public class ConfirmationMenuOpener : MonoBehaviour
    {
        [SerializeField] private string _confirmationText = "Confirm?";
        [SerializeField] private bool _noFirst = false;
        [SerializeField] private string _yesText = "Yes";
        [SerializeField] private string _noText = "No";
        [SerializeField] private UnityEvent _yesAction = new UnityEvent();
        [SerializeField] private UnityEvent _noAction = new UnityEvent();

        public void ShowConfirmation()
        {
            ConfirmationMenuManager.Instance.ShowConfirmation(_confirmationText, _yesText, _noText, _yesAction.Invoke, _noAction.Invoke, _noFirst);
        }
    }
}