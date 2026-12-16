using System;
using System.Collections.Generic;
using System.Linq;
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
        private Unit _unit => _unitBehavior.Unit;
        
        [SerializeField, Required] private TMP_Text _debugText;
        [SerializeField] private bool _isEnabled = true;
        [SerializeField] private bool _showThreats = false;

        private void Awake()
        {
            _unitBehavior = GetComponent<UnitBehavior>();
        }

        private void LateUpdate()
        {
            if (!_isEnabled)
            {
                _debugText.text = "";
                return;
            }
            
            if (_unitBehavior == null || _unit == null)
                return;

            Unit currentTurnUnit = _unit.CombatManager.CurrentTurnUnit;
            bool isCurrentTurn = currentTurnUnit == _unit;
            
            Faction faction = _unit.Data.Faction;
            Color textColor = Color.black;
            if (faction == Faction.Ally)
                textColor = Color.green;
            else if(faction == Faction.Enemy)
                textColor = Color.red;
            
            string displayName = _unit.Data.DisplayName;
            
            CombatHexGrid.TryGetTileIndex(_unitBehavior.TileBehavior.Tile.CubeCoordinates, out int tileIndex);
            
            int currentHealth = _unit.Health.CurrentValue;
            int maxHealth = _unit.Health.MaxValue.GetIntValue();
            int currentEnergy = _unit.Suit.CurrentEnergy;
            int maxEnergy = _unit.Suit.MaxEnergy.GetIntValue();

            string defendText = _unit.IsDefending ? "[DEFENDING]" : "";
            string stunnedText = _unit.IsStunned ? "[STUNNED]" : "";
            
            _debugText.text = $"{displayName}\nHP: {currentHealth}/{maxHealth} {defendText} {stunnedText}\nEnergy: {currentEnergy}/{maxEnergy}";
            if (!_unit.Data.IsPlayerControlled && _showThreats)
            {
                List<Unit> enemyTargets = _unit.CombatManager.GetAllActiveUnits(unit => unit.Data.Faction != _unit.Data.Faction);
                List<(Unit enemy, float threat)> enemyThreats = new();
                foreach (Unit enemy in enemyTargets)
                {
                    float threat = _unit.ThreatTracker.GetThreat(enemy);
                    enemyThreats.Add((enemy, threat));
                }

                enemyThreats = enemyThreats.OrderByDescending(enemyThreat => enemyThreat.threat).ToList();
                foreach ((Unit enemy, float threat) in enemyThreats)
                {
                    _debugText.text += $"\n{enemy.Data.DisplayName} Threat: {threat:0.##}";
                }
            }

            _debugText.color = textColor;
            _debugText.fontStyle = isCurrentTurn ? FontStyles.Bold : FontStyles.Normal;
        }
    }
}
