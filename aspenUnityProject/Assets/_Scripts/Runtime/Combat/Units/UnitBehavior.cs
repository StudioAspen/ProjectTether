using System;
using _Scripts.Runtime.Combat.CombatStates;
using _Scripts.Runtime.Combat.CombatStates.Ability;
using _Scripts.Runtime.Combat.CombatStates.Animations;
using _Scripts.Runtime.Combat.CombatStates.Basic_Attack;
using _Scripts.Runtime.Combat.CombatStates.Defend;
using _Scripts.Runtime.Combat.CombatStates.Move;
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
        public TileBehavior TileBehavior { get; private set; }

        private bool _subscribedToEvents;
        private Action _interruptAnimation;

        [SerializeField, Required] private AnimancerComponent _animator;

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

        public void Init(Unit unit, TileBehavior tileBehavior)
        {
            Unit = unit;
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
        
        private void PlayMoveAnimation(UnitMoveState moveAction)
        {
            Action completeAction = () => Unit.CombatManager.ChangeToNextState(moveAction);
            ChangeAnimationState(AnimationState.Move);

            TileBehavior targetTileBehavior = TileBehavior.CombatManagerBehavior.TileBehaviors[moveAction.Tile];
            Transform targetTileSpawnPoint = targetTileBehavior.GetAvailableUnitSpawnPoint();

            Vector3 destination = targetTileBehavior.transform.position;
            if (targetTileSpawnPoint != null)
            {
                destination = targetTileSpawnPoint.position;
                targetTileBehavior.FillUnitSpawnPoint(targetTileSpawnPoint, this);
            }

            TileBehavior.FreeUnitFromSpawnPoint(this);
            TileBehavior = targetTileBehavior;

            float moveDuration = TileBehavior.CombatManagerBehavior.UnitMoveDuration;
            float rotateDuration = TileBehavior.CombatManagerBehavior.UnitRotateDuration;

            transform.DOKill();
            transform.DORotateQuaternion(
                Quaternion.LookRotation(destination - transform.position, Vector3.up), rotateDuration);
            transform.DOMove(destination, moveDuration).OnComplete(() =>
            {
                ChangeAnimationState(AnimationState.Idle);
                transform.SetParent(targetTileBehavior.transform);
                completeAction.Invoke();
            }).OnKill(() => completeAction.Invoke());
        }
        
        private void RotateTowards(Tile tile)
        {
            float rotateDuration = TileBehavior.CombatManagerBehavior.UnitRotateDuration;
            transform.DOKill();
            transform.DORotateQuaternion(
                Quaternion.LookRotation(TileBehavior.CombatManagerBehavior.TileBehaviors[tile].transform.position - transform.position, Vector3.up),
                rotateDuration);
        }

        private void OnCombatStateChanged(State<CombatManager> state)
        {
            if (state is not UnitActionState action || !ReferenceEquals(action.Unit, Unit))
                return;

            if (!action.CanPerform())
            {
                Unit.CombatManager.ChangeToNextState(action);
                return;
            }

            switch (action)
            {
                case UnitMoveState move:
                    PlayMoveAnimation(move);
                    break;
                case UnitBasicAttackState attack:
                    RotateTowards(attack.Tile);
                    PlayUnitAnimation(attack, AnimationState.Attack);
                    break;
                case UnitDefendState defend:
                    PlayUnitAnimation(defend, AnimationState.Defend);
                    break;
                case UnitCastAbilityState ability:
                    RotateTowards(ability.Tile);
                    PlayUnitAnimation(ability, AnimationState.CastAbility);
                    break;
                case PlayUnitHitPresentationState hit:
                    PlayUnitAnimation(hit, AnimationState.OnHit);
                    break;
                case PlayUnitHealPresentationState heal:
                    PlayUnitAnimation(heal, AnimationState.OnHeal);
                    break;
                case PlayUnitDeathPresentationState death:
                    OnDeath(() => Unit.CombatManager.ChangeToNextState(death));
                    break;
            }
        }

        private void PlayUnitAnimation(UnitActionState state, AnimationState animation)
        {
            Action complete = () => Unit.CombatManager.ChangeToNextState(state);
            ChangeAnimationState(animation, () =>
            {
                ChangeAnimationState(AnimationState.Idle);
                complete.Invoke();
            }, onInterruptedAction: complete);
        }

        private void OnDeath(Action onCompleteAction = null)
        {
            TileBehavior.FreeUnitFromSpawnPoint(this);
            
            ChangeAnimationState(AnimationState.Death, () =>
            {
                gameObject.SetActive(false);
                onCompleteAction?.Invoke();
            }, onInterruptedAction: onCompleteAction);
        }
    }
}
