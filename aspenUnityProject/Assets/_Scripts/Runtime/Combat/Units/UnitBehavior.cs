using System;
using _Scripts.Runtime.Combat.Combat_States;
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
        private Action _interruptAnimation;

        [SerializeField, Required] private AnimancerComponent _animator;
        [SerializeField, Required] private Transform _bodyTransform;

        private enum AnimationState
        {
            Idle,
            Move,
            Attack,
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

            Action interrupt = _interruptAnimation;
            _interruptAnimation = null;
            interrupt?.Invoke();
            transform.DOKill();
        }

        private void SubscribeToUnitEvents()
        {
            if (_subscribedToEvents)
                return;
            
            if (Unit == null)
                return;
            
            Unit.OnTurnStart += OnTurnStart;
            Unit.OnTurnEnd += OnTurnEnd;
            Unit.CombatManager.StateMachine.OnStateChanged += OnCombatStateChanged;

            Unit.OnDamageTaken += OnDamageTaken;
            Unit.OnHealed += OnHealed;
            Unit.Health.OnDeath += OnDeath;

            _subscribedToEvents = true;
        }

        private void UnsubscribeFromUnitEvents()
        {
            if (!_subscribedToEvents)
                return;
            
            if (Unit == null)
                return;
            
            Unit.OnTurnStart -= OnTurnStart;
            Unit.OnTurnEnd -= OnTurnEnd;
            Unit.CombatManager.StateMachine.OnStateChanged -= OnCombatStateChanged;
            
            Unit.OnDamageTaken -= OnDamageTaken;
            Unit.OnHealed -= OnHealed;
            Unit.Health.OnDeath -= OnDeath;
            
            _subscribedToEvents = false;
        }

        private void ChangeAnimationState(AnimationState state, Action onCompleteAction = null,
            Action onInterruptedAction = null)
        {
            Action interruptPrevious = _interruptAnimation;
            bool finished = false;

            _interruptAnimation = () =>
            {
                if (finished)
                    return;

                finished = true;
                onInterruptedAction?.Invoke();
            };

            _currentAnimationState = state;
            PlayCurrentAnimation(() =>
            {
                if (finished)
                    return;

                finished = true;
                _interruptAnimation = null;
                onCompleteAction?.Invoke();
            });

            // Establish the replacement before releasing work from the previous animation.
            interruptPrevious?.Invoke();
        }

        private void PlayCurrentAnimation(Action onCompleteAction = null)
        {
            if (!isActiveAndEnabled || _animator == null ||
                !_animations.TryGetValue(_currentAnimationState, out ClipTransition clip) ||
                clip == null || clip.Clip == null)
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
        
        private void OnTurnStart()
        {
            ChangeAnimationState(AnimationState.Idle);
        }

        private void OnTurnEnd()
        {
            ChangeAnimationState(AnimationState.Idle);
        }
        
        private void PlayMoveAnimation(UnitMoveState moveState)
        {
            ChangeAnimationState(AnimationState.Move);

            TileBehavior targetTileBehavior = CombatManagerBehavior.TileBehaviors[moveState.Tile];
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

            transform.DOKill();
            transform.DORotateQuaternion(
                Quaternion.LookRotation(destination - transform.position, Vector3.up), rotateDuration);
            transform.DOMove(destination, moveDuration).OnComplete(() =>
            {
                ChangeAnimationState(AnimationState.Idle);
                transform.SetParent(targetTileBehavior.transform);
                moveState.CompleteMovePresentation(moveState);
            }).OnKill(() => moveState.CompleteMovePresentation(moveState));
        }
        
        private void RotateTowards(Tile tile)
        {
            float rotateDuration = CombatManagerBehavior.UnitRotateDuration;
            transform.DOKill();
            transform.DORotateQuaternion(
                Quaternion.LookRotation(CombatManagerBehavior.TileBehaviors[tile].transform.position - transform.position, Vector3.up),
                rotateDuration);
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
                case UnitMoveState move:
                    PlayMoveAnimation(move);
                    break;
                case ExecuteAbilityState ability:
                    PlayAbilityCast(ability);
                    break;
            }
        }
        
        private void PlayAbilityCast(ExecuteAbilityState execution)
        {
            if (execution.Tile != Unit.Tile)
                RotateTowards(execution.Tile);

            AnimationState animation = ReferenceEquals(execution.Ability, Unit.Suit.EquippedClassData.DefendAbility.Object)
                    ? AnimationState.Defend
                    : AnimationState.CastAbility;

            ChangeAnimationState(animation,
                onCompleteAction: () =>
                {
                    if (execution.State != ExecuteAbilityState.ExecutionState.Casting)
                        return;

                    ChangeAnimationState(AnimationState.Idle);
                    execution.CompleteCastPresentation();
                },
                onInterruptedAction: execution.CompleteCastPresentation);
        }
        
        private void OnDamageTaken(ResolvedDamageResult damageResult)
        {
            CombatManagerBehavior.ImpactPresentationConfig.PlayDamageImpact(damageResult, _bodyTransform.position, CombatManagerBehavior.CameraImpulseSource);
            ChangeAnimationState(AnimationState.OnHit, () => ChangeAnimationState(AnimationState.Idle));
        }

        private void OnHealed((int healAmount, IStatusEffectSource source) data)
        {
            CombatManagerBehavior.ImpactPresentationConfig.PlayHealImpact(data.healAmount, _bodyTransform.position);
            ChangeAnimationState(AnimationState.OnHeal, () => ChangeAnimationState(AnimationState.Idle));
        }

        private void PlayUnitAnimation(UnitActionState state, AnimationState animation)
        {
            Action complete = () => Unit.CombatManager.CompleteState(state);
            ChangeAnimationState(animation, () =>
            {
                ChangeAnimationState(AnimationState.Idle);
                complete.Invoke();
            }, onInterruptedAction: complete);
        }

        private void OnDeath()
        {
            TileBehavior.FreeUnitFromSpawnPoint(this);
            
            ChangeAnimationState(AnimationState.Death, () =>
            {
                gameObject.SetActive(false);
            });
        }
    }
}
