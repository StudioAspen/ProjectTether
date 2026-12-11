using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Threat_Tracker
{
    public class ThreatTracker
    {
        private readonly Unit _unit;
        private readonly GlobalThreatValuesSO _globalThreatValues;

        private readonly Dictionary<Unit, BuffableFloat> _dynamicUnitThreats = new();
        
        public ThreatTracker(Unit unit, GlobalThreatValuesSO globalThreatValues)
        {
            _unit = unit;
            _globalThreatValues = globalThreatValues;

            _unit.OnDamageTaken += OnDamageTaken;
            _unit.CombatManager.OnUnitHealed += OnUnitHealed;
            _unit.CombatManager.OnUnitDeath += OnUnitDeath;
        }

        public void Dispose()
        {
            _unit.OnDamageTaken -= OnDamageTaken;
            _unit.CombatManager.OnUnitHealed -= OnUnitHealed;
            _unit.CombatManager.OnUnitDeath -= OnUnitDeath;
        }

        public float GetThreat(Unit unit)
        {
            return GetGlobalUnitThreat(unit) + GetDynamicUnitThreat(unit);
        }

        private float GetGlobalUnitThreat(Unit unit)
        {
            float totalStatValue = 0f;
            foreach (BuffableFloat statValue in unit.Stats.Values)
                totalStatValue += statValue.GetIntValue();
            float statThreat = totalStatValue * _globalThreatValues.StatThreatValue;
            
            int maxHealth = unit.Health.MaxValue.GetIntValue();
            int currentHealth = unit.Health.CurrentValue;
            int missingHealth = Mathf.Max(0, maxHealth - currentHealth);
            float missingHealthThreat = missingHealth * _globalThreatValues.MissingHealthThreatValue;

            float lowHealthThreat = 0f;
            if (maxHealth > 0 && currentHealth < maxHealth * _globalThreatValues.LowHealthThresholdPercent)
                lowHealthThreat = _globalThreatValues.LowHealthThreatValue;

            float finalThreat = 
                statThreat + 
                missingHealthThreat + 
                lowHealthThreat;
            
            return finalThreat;
        }

        private float GetDynamicUnitThreat(Unit unit)
        {
            if (!_dynamicUnitThreats.TryGetValue(unit, out BuffableFloat threat))
                return 0f;
            
            return threat.GetFloatValue();
        }

        public void AddDynamicThreat(Unit unit, float amount, object source)
        {
            BuffableFloat threat = GetOrCreateSpecialUnitThreat(unit);
            threat.AddFlatAmount(amount, source);
        }

        public void RemoveDynamicThreatsFromSource(Unit unit, object source)
        {
            BuffableFloat threat = GetOrCreateSpecialUnitThreat(unit);
            threat.ClearBuffsFromSource(source);
        }
        
        private BuffableFloat GetOrCreateSpecialUnitThreat(Unit unit)
        {
            if (!_dynamicUnitThreats.TryGetValue(unit, out BuffableFloat threat))
            {
                threat = new BuffableFloat(0f);
                _dynamicUnitThreats.Add(unit, threat);
            }
            
            return threat;
        }

        private void OnDamageTaken(int actualDamage, IStatusEffectSource source, ActionReactionGroup reactions)
        {
            if (source is not Unit attacker)
                return;

            if (attacker.Data.Faction == _unit.Data.Faction)
                return;

            float threat = actualDamage * _globalThreatValues.DamageDealtThreatValue;
            AddDynamicThreat(attacker, threat, attacker);
        }

        private void OnUnitHealed(IStatusEffectSource source, Unit healedUnit, int actualHeal)
        {
            if (source is not Unit healer)
                return;
            
            if (healer.Data.Faction == _unit.Data.Faction)
                return;
            
            if (healer.Data.Faction != healedUnit.Data.Faction)
                return;

            float threat = actualHeal * _globalThreatValues.OutgoingHealDoneThreatValue;
            AddDynamicThreat(healer, threat, healer);
        }
        
        private void OnUnitDeath(Unit unit)
        {
            _dynamicUnitThreats.Remove(unit);
        }
        
        public static float GetThreatFromTile(Tile tile, Unit requester)
        {
            float totalThreat = 0f;
            foreach (Unit unit in tile.Units)
                totalThreat += requester.ThreatTracker.GetThreat(unit);

            return totalThreat;
        }
    }
}
