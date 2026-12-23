using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Status_Effects.Unit_Effects;
using _Scripts.Runtime.Combat.UI.Tooltip;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _Scripts.Runtime.Combat.UI
{
    public class UnitStatusEffectUI : MonoBehaviour, IHasTooltip
    {
        private StatusEffect<Unit> _statusEffect;
        
        [Header("References")]
        [SerializeField, Required] private Image _image;
        [SerializeField, Required] private TMP_Text _nameText;
        [SerializeField, Required] private GameObject _stacksContainer;
        [SerializeField, Required] private TMP_Text _stacksText;
        [SerializeField, Required] private GameObject _turnsContainer;
        [SerializeField, Required] private TMP_Text _turnsText;

        public void Init(StatusEffect<Unit> statusEffect)
        {
            _statusEffect = statusEffect;
            _image.sprite = _statusEffect.DisplayImage;
            _nameText.text = _statusEffect.DisplayName;
            _nameText.gameObject.SetActive(_statusEffect.DisplayImage == null);
            RefreshCounters();
        }

        private void RefreshCounters()
        {
            _stacksContainer.SetActive(_statusEffect.ShowStacks);
            _stacksText.text = $"{_statusEffect.StackCount}";

            if (_statusEffect is TurnDurationStatusEffect turnEffect)
            {
                _turnsContainer.SetActive(!turnEffect.IsInfinite);
                _turnsText.text = $"{turnEffect.RemainingTurns}";
            }
            else
            {
                _turnsContainer.SetActive(false);
            }
        }

        public string GetTooltipName()
        {
            if (_statusEffect == null)
                return null;

            return _statusEffect.DisplayName;
        }

        public string GetTooltipString()
        {
            if (_statusEffect == null)
                return null;

            return _statusEffect.GetTooltipString();
        }
    }
}
