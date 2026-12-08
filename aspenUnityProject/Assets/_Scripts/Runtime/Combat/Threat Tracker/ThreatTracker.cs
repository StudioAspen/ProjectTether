using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Threat_Tracker
{
    public class ThreatTracker
    {
        private readonly GlobalThreatValuesSO _threatValues;
        
        private readonly HashSet<Unit> _registeredUnits = new();
        private readonly List<Action> _subscribedEvents = new();
        
        private readonly Dictionary<Unit, BuffableFloat> _threats = new();

        public ThreatTracker(GlobalThreatValuesSO threatValues)
        {
            _threatValues = threatValues;
        }
        
        public void RegisterUnit(Unit unit)
        {
            // Prevent counting the same event twice.
            if (unit == null || !_registeredUnits.Add(unit))
                return;

            void HandleDamage(int amount, IStatusEffectSource source)
            {
                if (source is Unit attacker)
                    RecordDamage(attacker, unit, amount);
            }

            void HandleHealing(int amount, IStatusEffectSource source)
            {
                if (source is Unit healer)
                    RecordHealing(healer, unit, amount);
            }

            unit.OnDamageTaken += HandleDamage;
            unit.OnHeal += HandleHealing;

            _subscribedEvents.Add(() =>
            {
                unit.OnDamageTaken -= HandleDamage;
                unit.OnHeal -= HandleHealing;
            });
        }
        
        public void Dispose()
        {
            foreach (Action unsubscribe in _subscribedEvents)
                unsubscribe();

            _subscribedEvents.Clear();
            _registeredUnits.Clear();
            _threats.Clear();
        }

        /// <summary>
        /// Adds to accumulated combat threat, independently of temporary contributions.
        /// </summary>
        public void AddThreat(Unit ally, float amount)
        {
            if (ally == null || ally.Data.Faction != Faction.Ally)
                return;

            BuffableFloat threat = GetOrCreateThreat(ally);
            threat.SetBaseValue(threat.BaseValue + amount);
        }

        /// <summary>
        /// Combines accumulated threat, source contributions, and current stats and health.
        /// Threat history is shared across enemies; enemy-specific modifiers can be added here.
        /// </summary>
        public float GetThreat(Unit enemy, Unit ally)
        {
            if (enemy == null || ally == null ||
                enemy.Health.IsDead || ally.Health.IsDead ||
                enemy.Data.Faction != Faction.Enemy || ally.Data.Faction != Faction.Ally)
                return 0f;

            float storedThreat = _threats.TryGetValue(ally, out BuffableFloat threat)
                ? threat.GetFloatValue()
                : 0f;

            return Mathf.Max(0f, storedThreat + GetCurrentStateThreat(ally));
        }

        /// <summary>
        /// Builds an inspector snapshot using the same per-enemy queries as the AI.
        /// Duplicate display names receive numbered suffixes so every unit is represented.
        /// </summary>
        public Dictionary<string, Dictionary<string, float>> GetDebugThreats(IReadOnlyList<Unit> activeUnits)
        {
            Dictionary<string, Dictionary<string, float>> debugThreats = new();
            if (activeUnits == null)
                return debugThreats;

            Dictionary<string, Unit> enemies = new();
            foreach (Unit unit in activeUnits)
            {
                if (unit == null || unit.Health.IsDead || unit.Data.Faction != Faction.Enemy)
                    continue;

                enemies.Add(GetUniqueDebugName(unit.Data.DisplayName, enemies), unit);
            }

            foreach (Unit ally in activeUnits)
            {
                if (ally == null || ally.Health.IsDead || ally.Data.Faction != Faction.Ally)
                    continue;

                Dictionary<string, float> enemyThreats = new();
                foreach (KeyValuePair<string, Unit> enemy in enemies)
                    enemyThreats.Add(enemy.Key, GetThreat(enemy.Value, ally));

                debugThreats.Add(GetUniqueDebugName(ally.Data.DisplayName, debugThreats), enemyThreats);
            }

            return debugThreats;
        }

        private static string GetUniqueDebugName<T>(string displayName, IDictionary<string, T> entries)
        {
            string baseName = string.IsNullOrWhiteSpace(displayName) ? "Unnamed Unit" : displayName;
            string name = baseName;
            int suffix = 2;
            while (entries.ContainsKey(name))
                name = $"{baseName} ({suffix++})";

            return name;
        }
        
        private BuffableFloat GetOrCreateThreat(Unit ally)
        {
            if (!_threats.TryGetValue(ally, out var threat))
            {
                threat = new BuffableFloat(0f);
                _threats.Add(ally, threat);
            }

            return threat;
        }
        
        /// <summary>
        /// Replaces a source's temporary flat contribution without changing combat history.
        /// Reuse the same source object when updating a mechanic's contribution.
        /// </summary>
        public void SetContribution(Unit ally, object source, float amount)
        {
            if (ally == null || ally.Data.Faction != Faction.Ally || source == null)
                return;

            BuffableFloat threat = GetOrCreateThreat(ally);

            // Replace this source's previous amount.
            threat.ClearFlatIncreaseFromSource(source);
            threat.AddFlatAmount(amount, source);
        }

        public void RemoveContribution(Unit ally, object source)
        {
            if (ally == null || source == null)
                return;

            if (_threats.TryGetValue(ally, out var threat))
                threat.ClearBuffsFromSource(source);
        }

        private float GetCurrentStateThreat(Unit ally)
        {
            float statTotal = 0f;
            foreach (BuffableFloat statValue in ally.Stats.Values)
                statTotal += statValue.GetIntValue();
            float statThreat = statTotal * _threatValues.StatThreatValue;
            
            int maxHealth = ally.Health.MaxValue.GetIntValue();
            int currentHealth = ally.Health.CurrentValue;
            int missingHealth = Mathf.Max(0, maxHealth - currentHealth);
            float missingHealthThreat = missingHealth * _threatValues.MissingHealthThreatValue;

            float lowHealthThreat = 0f;
            if (maxHealth > 0 && currentHealth < maxHealth * _threatValues.LowHealthThresholdPercent)
                lowHealthThreat = _threatValues.LowHealthThreatValue;

            float finalThreat = statThreat + missingHealthThreat + lowHealthThreat;
            return finalThreat;
        }
        
        private void RecordDamage(Unit attacker, Unit victim, int actualDamage)
        {
            if (attacker == null || victim == null || actualDamage <= 0)
                return;

            if (attacker.Data.Faction != Faction.Ally ||
                victim.Data.Faction != Faction.Enemy)
                return;

            AddThreat(attacker, actualDamage * _threatValues.DamageDealtThreatValue);
        }

        private void RecordHealing(Unit healer, Unit recipient, int actualHealing)
        {
            if (healer == null || recipient == null || actualHealing <= 0)
                return;

            if (healer == recipient ||
                healer.Data.Faction != Faction.Ally ||
                recipient.Data.Faction != Faction.Ally)
                return;

            AddThreat(healer, actualHealing * _threatValues.OutgoingHealDoneThreatValue);
        }
    }
}
