using System;
using System.Collections;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.UI;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _Scripts.Runtime.Combat.UI
{
    public class TileInfoUI : MonoBehaviour
    {
        private Tile _tile;
        
        [SerializeField, Required] private Menu _unitInfoMenu;
        [SerializeField, Required] private UnitInfoUI _unitInfoUI;
        
        [field: SerializeField, Required] public TMP_Text DebugText { get; private set; }
        [SerializeField, Required] private Transform _unitButtonsParent;
        [SerializeField, Required] private Button _unitButtonPrefab;
        
        public void SetData(Tile tile)
        {
            _tile = tile;
            
            DebugText.text = $"Terrain: {(_tile.Terrain != null ? $"{_tile.Terrain.DisplayName}" : "None")}\n";

            DebugText.text += $"Status Effects:\n";
            if (_tile.StatusEffects.Effects.Count == 0)
                DebugText.text += "None";
            else
            {
                for (int i = 0; i < _tile.StatusEffects.Effects.Count; i++)
                {
                    StatusEffect<Tile> statusEffect = _tile.StatusEffects.Effects[i];
                    DebugText.text += statusEffect.DisplayName;
                    if (statusEffect.StackCount > 1)
                        DebugText.text += $" x{statusEffect.StackCount}";
                    if(i !=  _tile.StatusEffects.Effects.Count - 1)
                        DebugText.text += ", ";
                }   
            }
            
            foreach(Transform child in _unitButtonsParent)
                Destroy(child.gameObject);

            foreach(Unit unit in _tile.Units)
            {
                Button unitButton = Instantiate(_unitButtonPrefab, _unitButtonsParent);
                TMP_Text buttonText = unitButton.GetComponentInChildren<TMP_Text>();

                buttonText.text = $"{unit.Data.DisplayName}";
                unitButton.onClick.AddListener(() =>
                {
                    _unitInfoUI.SetData(unit);
                    Menu.Focus(_unitInfoMenu);
                });
            }
        }

        public void OnFocus()
        {
            if (_unitButtonsParent.childCount > 0)
                StartCoroutine(SelectFirstButtonNextFrame());
        }
        
        private IEnumerator SelectFirstButtonNextFrame()
        {
            yield return null; // Wait one frame before selecting first unit or it will insta click it
            Menu.ChangeCurrentSelectedObject(_unitButtonsParent.GetChild(0).GetComponent<Selectable>());
        }
    }
}
