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

        [SerializeField, Required] private AnimancerComponent _animator;

        private enum AnimationState
        {
            TurnStart,
            Idle,
            Move,
            Attack,
            GetHit,
            TurnEnd,
            Death,
            Defend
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

        private void ChangeAnimationState(AnimationState state, Action onCompleteAction = null)
        {
            _currentAnimationState = state;
            PlayCurrentAnimation(onCompleteAction);
        }

        private void PlayCurrentAnimation(Action onCompleteAction = null)
        {
            ClipTransition clip = _animations[_currentAnimationState];
            if (clip == null)
            {
                Debug.LogWarning($"Animation for {_currentAnimationState} is missing on {name}, skipping animation");
                onCompleteAction?.Invoke();
                return;
            }
            
            AnimancerState state = _animator.Play(clip, 0.1f);
            state.Events(this).OnEnd = onCompleteAction;
        }
        
        private void OnTurnStart()
        {
            ChangeAnimationState(AnimationState.TurnStart, () => ChangeAnimationState(AnimationState.Idle));
        }

        private void OnTurnEnd()
        {
            ChangeAnimationState(AnimationState.TurnEnd, () => ChangeAnimationState(AnimationState.Idle));
        }
        
        public void OnMoveActionStarted(MoveAction moveAction)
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
                Quaternion.LookRotation(destination - transform.position, Vector3.up), 
                rotateDuration);
            transform.DOMove(destination, moveDuration).OnComplete(() =>
            {
                ChangeAnimationState(AnimationState.Idle);
                
                Unit.CombatManager.CombatActionRunner.ResolvePendingAction(moveAction);
                
                transform.SetParent(targetTileBehavior.transform);
                
                Action reportCompleteAction = Unit.CombatManager.CombatActionRunner.CreatePendingActionCompletionCallback();
                transform.DORotateQuaternion(Quaternion.LookRotation(-transform.position, Vector3.up), rotateDuration)
                    .OnComplete(() => reportCompleteAction.Invoke());
                
            });
        }
        
        public void OnBasicAttackActionStarted(BasicAttackAction basicAttackAction)
        {
            float rotateDuration = TileBehavior.CombatManagerBehavior.UnitRotateDuration;
            
            ChangeAnimationState(AnimationState.Attack, () =>
            {
                transform.DORotateQuaternion(Quaternion.LookRotation(-transform.position, Vector3.up), rotateDuration);
                
                ChangeAnimationState(AnimationState.Idle);
                
                Unit.CombatManager.CombatActionRunner.ResolvePendingAction(basicAttackAction);
            });

            transform.DOKill();
            transform.DORotateQuaternion(
                Quaternion.LookRotation(TileBehavior.CombatManagerBehavior.TileBehaviors[basicAttackAction.Tile].transform.position - transform.position, Vector3.up), 
                rotateDuration);
        }

        public void OnDefendActionStarted(DefendAction defendAction)
        {
            ChangeAnimationState(AnimationState.Defend, () =>
            {
                ChangeAnimationState(AnimationState.Idle);
                
                Unit.CombatManager.CombatActionRunner.ResolvePendingAction(defendAction);
                Unit.CombatManager.CombatActionRunner.CreatePendingActionCompletionCallback().Invoke();
            });
        }

        public void OnDamageTaken(int damage, IStatusEffectSource source)
        {
            Action reportCompleteAction =
                Unit.CombatManager.CombatActionRunner.CreatePendingActionCompletionCallback();
            
            if (Unit.Health.IsDead)
            {
                OnDeath(reportCompleteAction);
                return;
            }
            
            ChangeAnimationState(AnimationState.GetHit, () =>
            {
                ChangeAnimationState(AnimationState.Idle);
                reportCompleteAction.Invoke();
            });
        }
        
        private void OnHeal(int amount, IStatusEffectSource source)
        {
            Action reportCompleteAction =
                Unit.CombatManager.CombatActionRunner.CreatePendingActionCompletionCallback();
            
            ChangeAnimationState(AnimationState.GetHit, () =>
            {
                ChangeAnimationState(AnimationState.Idle);
                reportCompleteAction.Invoke();
            });
        }

        private void OnDeath(Action onCompleteAction = null)
        {
            TileBehavior.FreeUnitFromSpawnPoint(this);
            
            ChangeAnimationState(AnimationState.Death, () =>
            {
                onCompleteAction?.Invoke();
                gameObject.SetActive(false);
            });
        }
    }
}