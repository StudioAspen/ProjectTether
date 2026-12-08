using System;
using _Scripts.Runtime.Combat.Tiles;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Units
{
    [RequireComponent(typeof(UnitBehavior))]
    public class UnitDebug : MonoBehaviour
    {
        private UnitBehavior _unitBehavior;
        
        [SerializeField, Required] private TMP_Text _debugText;

        private void Awake()
        {
            _unitBehavior = GetComponent<UnitBehavior>();
        }

        private void LateUpdate()
        {
            if (_unitBehavior == null || _unitBehavior.Unit == null)
                return;

            bool isCurrentTurn = _unitBehavior.Unit.CombatManager.CurrentTurnUnit == _unitBehavior.Unit;
            
            Faction faction = _unitBehavior.Unit.Data.Faction;
            Color textColor = Color.black;
            if (faction == Faction.Ally)
                textColor = Color.green;
            else if(faction == Faction.Enemy)
                textColor = Color.red;
            
            string displayName = _unitBehavior.Unit.Data.DisplayName;
            
            CubeTileCoordinates.TryGetTileIndex(_unitBehavior.TileBehavior.Tile.CubeCoordinates, out int tileIndex);
            
            int currentHealth = _unitBehavior.Unit.Health.CurrentValue;
            int maxHealth = _unitBehavior.Unit.Health.MaxValue.GetIntValue();

            string defendText = _unitBehavior.Unit.IsDefending ? "[DEFENDING]" : "";
            string stunnedText = _unitBehavior.Unit.IsStunned ? "[STUNNED]" : "";
            
            _debugText.text = $"{displayName}\nTile {tileIndex}\nHP: {currentHealth}/{maxHealth} {defendText} {stunnedText}";
            _debugText.color = textColor;
            _debugText.fontStyle = isCurrentTurn ? FontStyles.Bold : FontStyles.Normal;
        }
    }
}
