using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Status_Effects;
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

        private bool _subscribedToCombatActions;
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
            if (_subscribedToCombatActions)
                return;
            
            if (Unit == null)
                return;
            
            Unit.OnTurnStart += OnTurnStart;
            Unit.OnTurnEnd += OnTurnEnd;
            Unit.OnDamageTaken += OnDamageTaken;
            Unit.OnHeal += OnHeal;

            _subscribedToCombatActions = true;
        }

        private void UnsubscribeFromUnitEvents()
        {
            if (!_subscribedToCombatActions)
                return;
            
            if (Unit == null)
                return;
            
            Unit.OnTurnStart -= OnTurnStart;
            Unit.OnTurnEnd -= OnTurnEnd;
            Unit.OnDamageTaken -= OnDamageTaken;
            Unit.OnHeal -= OnHeal;
            
            _subscribedToCombatActions = false;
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
        
        public void OnMoveActionStarted(MoveAction moveAction)
        {
            moveAction.RegisterPresentation(completeAction =>
            {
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
            });
        }
        
        public void OnBasicAttackActionStarted(BasicAttackAction basicAttackAction)
        {
            basicAttackAction.RegisterPresentation(completeAction =>
            {
                float rotateDuration = TileBehavior.CombatManagerBehavior.UnitRotateDuration;
                transform.DOKill();
                transform.DORotateQuaternion(
                    Quaternion.LookRotation(TileBehavior.CombatManagerBehavior.TileBehaviors[basicAttackAction.Tile].transform.position - transform.position, Vector3.up),
                    rotateDuration);

                ChangeAnimationState(AnimationState.Attack, () =>
                {
                    ChangeAnimationState(AnimationState.Idle);
                    completeAction.Invoke();
                }, onInterruptedAction: completeAction);
            });
        }

        public void OnDefendActionStarted(DefendAction defendAction)
        {
            defendAction.RegisterPresentation(completeAction =>
            {
                ChangeAnimationState(AnimationState.Defend, () =>
                {
                    ChangeAnimationState(AnimationState.Idle);
                    completeAction.Invoke();
                }, onInterruptedAction: completeAction);
            });
        }
        
        public void OnAbilityActionStarted(AbilityAction abilityAction)
        {
            abilityAction.RegisterPresentation(completeAction =>
            {
                float rotateDuration = TileBehavior.CombatManagerBehavior.UnitRotateDuration;
                transform.DOKill();
                transform.DORotateQuaternion(
                    Quaternion.LookRotation(TileBehavior.CombatManagerBehavior.TileBehaviors[abilityAction.Tile].transform.position - transform.position, Vector3.up),
                    rotateDuration);

                ChangeAnimationState(AnimationState.CastAbility, () =>
                {
                    ChangeAnimationState(AnimationState.Idle);
                    completeAction.Invoke();
                }, onInterruptedAction: completeAction);
            });
        }

        public void OnDamageTaken(int damage, IStatusEffectSource source, ActionReactionGroup reactions)
        {
            PlayReaction(reactions, completeAction =>
            {
                if (Unit.Health.IsDead)
                {
                    OnDeath(completeAction);
                    return;
                }

                ChangeAnimationState(AnimationState.OnHit, () =>
                {
                    ChangeAnimationState(AnimationState.Idle);
                    completeAction?.Invoke();
                }, onInterruptedAction: completeAction);
            });
        }
        
        private void OnHeal(int amount, IStatusEffectSource source, ActionReactionGroup reactions)
        {
            PlayReaction(reactions, completeAction =>
            {
                ChangeAnimationState(AnimationState.OnHeal, () =>
                {
                    ChangeAnimationState(AnimationState.Idle);
                    completeAction?.Invoke();
                }, onInterruptedAction: completeAction);
            });
        }

        private static void PlayReaction(ActionReactionGroup reactions, Action<Action> startReactionAnimation)
        {
            if (reactions != null)
                reactions.Join(new CallbackCombatAction(startReactionAnimation));
            else
                startReactionAnimation.Invoke(null);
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
