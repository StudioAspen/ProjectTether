using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.CombatStates;
using _Scripts.Runtime.Combat.CombatStates.Animations;
using _Scripts.Runtime.Combat.CombatStates.Damage;
using _Scripts.Runtime.Combat.CombatStates.Heal;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Status_Effects.Unit_Effects;
using _Scripts.Runtime.Combat.Threat_Tracker;
using _Scripts.Runtime.Combat.Tiles;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Units
{
    public class Unit : IStatusEffectOwner<Unit>, IStatusEffectSource
    {
        public readonly CombatManager CombatManager;
        public Tile Tile { get; private set; }
        
        public UnitDataSO Data { get; private set; }
        
        private Dictionary<Stat, BuffableFloat> _stats = new();
        public IReadOnlyDictionary<Stat, BuffableFloat> Stats => _stats;
        
        public Health Health { get; private set; }
        
        public StatusEffectContainer<Unit> StatusEffects { get; private set; }
        
        public Suit Suit { get; private set; }
        
        
        public readonly ThreatTracker ThreatTracker;
        
        /// <summary>
        /// Invoked when the unit is selected for its next turn, after resetting action availability.
        /// </summary>
        public event Action OnPrepareForTurn = delegate { };

        /// <summary>
        /// Invoked when the unit starts its turn.
        /// </summary>
        public event Action OnTurnStart = delegate { };
        /// <summary>
        /// Invoked when the unit is forced to skip its action choice.
        /// </summary>
        public event Action OnTurnSkipped = delegate { };

        /// <summary>
        /// Invoked when the unit ends its turn.
        /// </summary>
        public event Action OnTurnEnd = delegate { };
        
        public bool CanMove { get; private set; }
        public bool IsStunned => StatusEffects.HasEffect<StunEffect>();
        /// <summary>
        /// Invoked when the unit moves from its previous tile to a new tile.
        /// </summary>
        public event Action<(Tile previousTile, Tile newTile)> OnMove = delegate { };

        public bool IsDefending => StatusEffects.HasEffect<DefendEffect>();

        /// <summary>
        /// Invoked when the unit's basic attack resolves against another unit.
        /// Includes calculated damage and hit metadata before clamping to the target's remaining health.
        /// </summary>
        public event Action<(DamageResult result, Unit target)> OnBasicAttack = delegate { };

        /// <summary>
        /// Invoked when damage is applied to the unit, before death notifications.
        /// Includes actual health lost, hit metadata, and the damage source.
        /// </summary>
        public event Action<(DamageResult result, IStatusEffectSource source)> OnDamageTaken = delegate { };

        /// <summary>
        /// Invoked when healing is applied, with the actual health restored and its source.
        /// </summary>
        public event Action<(int healAmount, IStatusEffectSource source)> OnHeal = delegate { };
        
        public Unit(UnitDataSO data, CombatManager combatManager)
        {
            Data = data;
            CombatManager = combatManager;
            
            // Create runtime buffable stats copy from the data
            foreach (Stat stat in data.BaseStats.Keys)
            {
                int baseValue = data.BaseStats[stat];
                _stats[stat] = new BuffableFloat(baseValue);
            }
            
            StatusEffects = new StatusEffectContainer<Unit>(this);

            if (Data.IsPlayerControlled)
            {
                // All will be injected from GameSession for player controlled units
                Suit = new Suit(combatManager.Config.SuitConstants);
                Suit.UnlockClass(Data.DefaultClassData.Object);
                Suit.EquipClass(Data.DefaultClassData.Object);
                foreach (Ability ability in Data.DefaultClassData.Object.Abilities)
                    Suit.EquipAbility(Data.DefaultClassData.Object, ability);
            }
            else
            {
                Suit = new Suit(combatManager.Config.SuitConstants);
                Suit.UnlockClass(Data.DefaultClassData.Object);
                Suit.EquipClass(Data.DefaultClassData.Object);
                foreach (Ability ability in Data.DefaultClassData.Object.Abilities)
                    Suit.EquipAbility(Data.DefaultClassData.Object, ability);
            }
            Suit.RefillEnergyToMax();
            Suit.ApplyStatsToUnit(this);

            // Initialize health after the suit has applied its max HP modifiers.
            Health = new Health(_stats[Stat.HP]);
            Health.OnDeath += OnDeath;
            
            ThreatTracker = new ThreatTracker(this, CombatManager.Config.ThreatValues);
        }

        public void Dispose()
        {
            Health.OnDeath -= OnDeath;
            ThreatTracker.Dispose();
            Suit.RemoveFromUnit(this);
            StatusEffects.Dispose();
        }

        public void SetTile(Tile tile)
        {
            Tile = tile;
        }

        /// <summary>
        /// Resets action availability when selected, without running turn-start effects.
        /// </summary>
        public void PrepareForTurn()
        {
            SetMovePermission(true);
            OnPrepareForTurn?.Invoke();
        }

        /// <summary>
        /// Starts the turn when the first action or pass is committed.
        /// </summary>
        public void StartTurn()
        {
            OnTurnStart?.Invoke();
        }

        public void EndTurn()
        {
            OnTurnEnd?.Invoke();
        }

        public void SkipTurn()
        {
            OnTurnSkipped?.Invoke();
        }

        public bool CanMoveToTile(Tile destination)
        {
            if (IsStunned || !CanMove)
                return false;

            if (!Tile.CanTransferUnit(this, destination))
                return false;

            return true;
        }
        
        public void MoveToTile(Tile destination)
        {
            Tile previousTile = Tile;
            if (!CanMoveToTile(destination))
                return;
            
            Tile.TransferUnit(this, destination);

            SetMovePermission(false);
            OnMove?.Invoke((previousTile, destination));
        }

        public void SetMovePermission(bool isEnabled)
        {
            CanMove = isEnabled;
        }

        private void OnDeath()
        {
            CombatManager.RegisterUnitDeath(this);
        }
        
        public void PerformBasicAttack(Unit target, AttackStatType type, Element element)
        {
            AttackStatType attackStat = type;
            float damage = Stats[attackStat.ToAttackStat()].GetFloatValue();
            
            var state = new ResolveUnitDamageState(CombatManager.StateMachine, CombatManager, target, damage,
                attackStat, element, this);
            state.OnDamageResolved += resolvedDamage => OnBasicAttack?.Invoke((resolvedDamage, target));
            ResolveCombatState.Queue(state);
        }

        /// <summary>
        /// Queues raw damage for calculation and application, or resolves it immediately when no combat state is active.
        /// </summary>
        public void QueueDamage(float damage, IStatusEffectSource source, AttackStatType attackStat, Element element)
        {
            ResolveCombatState.Queue(new ResolveUnitDamageState(CombatManager.StateMachine, CombatManager,
                this, damage, attackStat, element, source));
        }

        /// <summary>
        /// Applies calculated damage immediately, raises damage events, and queues hit or death presentation.
        /// </summary>
        public void ApplyDamageImmediately(DamageResult result, IStatusEffectSource source)
        {
            if (result.Damage < 0)
            {
                QueueHealing(-result.Damage, source);
                return;
            }

            if (Health.IsDead)
                return;

            Health.TakeDamage(result.Damage, actualDamage =>
            {
                result.Damage = actualDamage;
                OnDamageTaken?.Invoke((result, source));
                CombatManager.OnUnitDamaged?.Invoke((source, this, result));
            });

            PlayUnitPresentationState presentation = Health.IsDead
                ? new PlayUnitDeathPresentationState(CombatManager.StateMachine, CombatManager, this)
                : new PlayUnitHitPresentationState(CombatManager.StateMachine, CombatManager, this);
            CompositeState.Queue(CombatManager, presentation);
        }

        /// <summary>
        /// Queues healing for application, or applies it immediately when no combat state is active.
        /// </summary>
        public void QueueHealing(int amount, IStatusEffectSource source)
        {
            if (Health.IsDead || amount < 0 || CombatManager.IsStopped)
                return;

            ResolveCombatState.Queue(new ResolveUnitHealState(CombatManager.StateMachine, CombatManager,
                this, amount, source));
        }

        /// <summary>
        /// Applies healing immediately, raises heal events, and queues heal presentation.
        /// </summary>
        public void ApplyHealingImmediately(int amount, IStatusEffectSource source)
        {
            if (Health.IsDead || amount < 0)
                return;
            
            int actualHeal = Health.Heal(amount);
            
            OnHeal?.Invoke((actualHeal, source));
            CombatManager.OnUnitHealed?.Invoke((source, this, actualHeal));

            CompositeState.Queue<PlayUnitPresentationState>(CombatManager,
                new PlayUnitHealPresentationState(CombatManager.StateMachine, CombatManager, this));
        }

        public string GetDisplayName()
        {
            return Data.DisplayName;
        }
    }
}
