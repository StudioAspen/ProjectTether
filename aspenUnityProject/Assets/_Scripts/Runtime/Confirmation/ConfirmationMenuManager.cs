using System;
using _Scripts.Consystently.Essentials;
using _Scripts.Runtime.UI;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace _Scripts.Runtime.Confirmation
{
    public class ConfirmationMenuManager : Singleton<ConfirmationMenuManager>
    {
        [SerializeField, Required] private Menu _confirmationMenu;
        [SerializeField, Required] private ContentSizeFitter _parentContentSizeFitter;
        [SerializeField, Required] private TMP_Text _confirmationText;
        [SerializeField, Required] private TMP_Text _yesButtonText;
        [SerializeField, Required] private TMP_Text _noButtonText;
        [SerializeField, Required] private Button _yesButton;
        [SerializeField, Required] private Button _noButton;

        [SerializeField] private UnityEvent _closeActions = new();

        public void ShowConfirmation(string confirmationText, string yesButtonText, string noButtonText,
            Action yesButtonAction, Action noButtonAction, bool noFirst = false)
        {
            _confirmationText.text = confirmationText;

            TMP_Text yesText = noFirst ? _noButtonText : _yesButtonText;
            TMP_Text noText = noFirst ? _yesButtonText : _noButtonText;
            Button yesButton = noFirst ? _noButton : _yesButton;
            Button noButton = noFirst ? _yesButton : _noButton;

            yesText.text = yesButtonText;
            noText.text = noButtonText;

            yesButton.onClick.RemoveAllListeners();
            yesButton.onClick.AddListener(() =>
            {
                _closeActions.Invoke();
                if (yesButtonAction != null)
                    yesButtonAction();
            });

            noButton.onClick.RemoveAllListeners();
            noButton.onClick.AddListener(() =>
            {
                _closeActions.Invoke();
                if (noButtonAction != null)
                    noButtonAction();
            });

            Menu.Focus(_confirmationMenu);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_parentContentSizeFitter.transform as RectTransform);
        }
    }
}