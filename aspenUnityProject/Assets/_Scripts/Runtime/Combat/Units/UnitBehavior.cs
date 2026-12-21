using System;
using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Presentation;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.Combat.Tiles;
using Animancer;
using AYellowpaper.SerializedCollections;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Units
{
    public class UnitBehavior : MonoBehaviour
    {
        public Unit Unit { get; private set; }
        public CombatManagerBehavior CombatManagerBehavior { get; private set; }
        public TileBehavior TileBehavior { get; private set; }

        private bool _subscribedToEvents;

        [SerializeField, Required] private AnimancerComponent _animator;
        [SerializeField, Required] private Transform _bodyTransform;

        private enum AnimationState
        {
            Idle,
            Move,
            Dodge,
            OnHit,
            OnHeal,
            Death,
            Defend,
            CastAbility,
        }

        [SerializeField, ReadOnly] private AnimationState _currentAnimationState;
        [SerializeField, SerializedDictionary("Animation State", "Animation",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<AnimationState, ClipTransition> _animations = new();

        public void Init(Unit unit, CombatManagerBehavior combatManagerBehavior, TileBehavior tileBehavior)
        {
            Unit = unit;
            CombatManagerBehavior = combatManagerBehavior;
            TileBehavior = tileBehavior;
            
            SubscribeToUnitEvents();
        }
        
        private void Start()
        {
            ChangeAnimationState(AnimationState.Idle);
        }

        private void OnEnable()
        {
            SubscribeToUnitEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromUnitEvents();

            transform.DOKill();
        }

        private void SubscribeToUnitEvents()
        {
            if (_subscribedToEvents)
                return;
            
            if (Unit == null)
                return;
            
            Unit.CombatManager.OnTurnStart += OnTurnStart;
            Unit.CombatManager.OnTurnEnd += OnTurnEnd;
            Unit.CombatManager.StateMachine.OnStateChanged += OnCombatStateChanged;

            Unit.OnDamageAttempted += OnDamageAttempted;
            Unit.CombatManager.OnUnitHealed += OnUnitHealed;

            _subscribedToEvents = true;
        }

        private void UnsubscribeFromUnitEvents()
        {
            if (!_subscribedToEvents)
                return;
            
            if (Unit == null)
                return;
            
            Unit.CombatManager.OnTurnStart -= OnTurnStart;
            Unit.CombatManager.OnTurnEnd -= OnTurnEnd;
            Unit.CombatManager.StateMachine.OnStateChanged -= OnCombatStateChanged;
            
            Unit.OnDamageAttempted -= OnDamageAttempted;
            Unit.CombatManager.OnUnitHealed -= OnUnitHealed;
            
            _subscribedToEvents = false;
        }

        private void ChangeAnimationState(AnimationState state, Action onCompleteAction = null)
        {
            _currentAnimationState = state;
            PlayCurrentAnimation(() => onCompleteAction?.Invoke());
        }

        private void PlayCurrentAnimation(Action onCompleteAction = null)
        {
            if (!_animations.TryGetValue(_currentAnimationState, out ClipTransition clip))
            {
                Debug.LogWarning($"Animation for {_currentAnimationState} is missing on {name}, skipping animation", this);
                onCompleteAction?.Invoke();
                return;
            }
            
            AnimancerState state = _animator.Play(clip, 0.1f);
            AnimancerEvent.Sequence events = state.Events(this);
            // Restore authored events so replaying a clip cannot retain callbacks from an earlier action.
            events.CopyFrom(clip.Events);
            events.OnEnd = onCompleteAction;
        }
        
        private void OnTurnStart(Unit unit)
        {
            if (!ReferenceEquals(unit, Unit))
                return;

            ChangeAnimationState(AnimationState.Idle);
        }

        private void OnTurnEnd(Unit unit)
        {
            if (!ReferenceEquals(unit, Unit))
                return;

            ChangeAnimationState(AnimationState.Idle);
        }

        private void OnCombatStateChanged(State<CombatManager> state)
        {
            if (state is not UnitActionState action || !ReferenceEquals(action.Unit, Unit))
                return;

            if (!action.CanPerform())
            {
                Unit.CombatManager.CompleteState(action);
                return;
            }

            switch (action)
            {
                case UnitDeathState deathState:
                    PlayDeathAnimation(deathState);
                    break;
                case UnitDodgeState dodgeState:
                    PlayDodgeAnimation(dodgeState);
                    break;
                case UnitMoveState moveState:
                    PlayMoveAnimation(moveState.Tile, moveState.CompleteMovePresentation);
                    break;
                case ExecuteAbilityState abilityState:
                    PlayAbilityCast(abilityState);
                    break;
            }
        }
        
        private void PlayDeathAnimation(UnitDeathState deathState)
        {
            TileBehavior.FreeUnitFromSpawnPoint(this);
            ChangeAnimationState(AnimationState.Death, () =>
            {
                deathState.CompleteDeathPresentation();
                gameObject.SetActive(false);
            });
        }
        
        private void PlayDodgeAnimation(UnitDodgeState dodgeState)
        {
            ChangeAnimationState(AnimationState.Dodge, () =>
            {
                ChangeAnimationState(AnimationState.Idle);
                dodgeState.CompleteDodgePresentation();
            });
        }
        
        private void PlayMoveAnimation(Tile tile, Action onComplete)
        {
            transform.DOKill();
            ChangeAnimationState(AnimationState.Move);

            TileBehavior targetTileBehavior = CombatManagerBehavior.TileBehaviors[tile];
            Transform targetTileSpawnPoint = targetTileBehavior.GetAvailableUnitSpawnPoint();

            Vector3 destination = targetTileBehavior.transform.position;
            if (targetTileSpawnPoint != null)
            {
                destination = targetTileSpawnPoint.position;
                targetTileBehavior.FillUnitSpawnPoint(targetTileSpawnPoint, this);
            }

            TileBehavior.FreeUnitFromSpawnPoint(this);
            TileBehavior = targetTileBehavior;

            float moveDuration = CombatManagerBehavior.UnitMoveDuration;
            float rotateDuration = CombatManagerBehavior.UnitRotateDuration;

            transform.DORotateQuaternion(
                Quaternion.LookRotation(destination - transform.position, Vector3.up), rotateDuration);

            bool completed = false;
            void CompleteMovement()
            {
                if (completed)
                    return;

                completed = true;
                transform.position = destination;
                ChangeAnimationState(AnimationState.Idle);
                transform.SetParent(targetTileBehavior.transform);
                onComplete();
            }

            transform.DOMove(destination, moveDuration)
                .OnComplete(CompleteMovement)
                .OnKill(CompleteMovement);
        }
        
        private void PlayAbilityCast(ExecuteAbilityState abilityState)
        {
            if (abilityState.Tile != Unit.Tile)
                RotateTowards(abilityState.Tile);

            AnimationState animation = ReferenceEquals(abilityState.Cause.SourceAbility, Unit.Suit.EquippedClassData.DefendAbility.Object)
                    ? AnimationState.Defend
                    : AnimationState.CastAbility;

            ChangeAnimationState(animation,
                onCompleteAction: () =>
                {
                    ChangeAnimationState(AnimationState.Idle);
                    abilityState.CompleteCastPresentation();
                    
                    if (abilityState.Outcome != ExecuteAbilityState.CastOutcome.Hit)
                        return;

                    if (abilityState.ResolvedAbility.IsMovementAbility())
                        PlayMoveAnimation(abilityState.Tile, abilityState.CompleteAbilityPresentation);
                    else
                        PlayAbilityPresentation(abilityState);
                });
        }

        private void PlayAbilityPresentation(ExecuteAbilityState abilityState)
        {
            if (abilityState.ResolvedAbility.AbilityPresentationPrefab == null)
            {
                abilityState.CompleteAbilityPresentation();
                return;
            }

            if (!CombatManagerBehavior.TileBehaviors.TryGetValue(abilityState.Tile, out TileBehavior tileBehavior))
            {
                abilityState.CompleteAbilityPresentation();
                return;
            }

            AbilityPresentation spawnedAbility = Instantiate(abilityState.ResolvedAbility.AbilityPresentationPrefab, tileBehavior.transform.position, Quaternion.identity);
            spawnedAbility.Init(abilityState);
        }
        
        private void OnDamageAttempted(ResolvedDamageResult damageResult)
        {
            CombatManagerBehavior.ImpactPresentationConfig.PlayDamageImpact(damageResult, _bodyTransform.position, CombatManagerBehavior.CameraImpulseSource);
            ChangeAnimationState(AnimationState.OnHit, () => ChangeAnimationState(AnimationState.Idle));
        }

        private void OnUnitHealed((CombatCause cause, Unit healedUnit, int healAmount) data)
        {
            if (!ReferenceEquals(data.healedUnit, Unit))
                return;

            CombatManagerBehavior.ImpactPresentationConfig.PlayHealImpact(data.healAmount, _bodyTransform.position);
            ChangeAnimationState(AnimationState.OnHeal, () => ChangeAnimationState(AnimationState.Idle));
        }
        
        private void RotateTowards(Tile tile)
        {
            float rotateDuration = CombatManagerBehavior.UnitRotateDuration;
            transform.DOKill();
            transform.DORotateQuaternion(
                Quaternion.LookRotation(CombatManagerBehavior.TileBehaviors[tile].transform.position - transform.position, Vector3.up),
                rotateDuration);
        }
    }
}
