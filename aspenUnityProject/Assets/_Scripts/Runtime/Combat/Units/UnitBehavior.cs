using System;
using _Scripts.Runtime.Combat.Tiles;
using Animancer;
using AYellowpaper.SerializedCollections;
using DG.Tweening;
using Sirenix.OdinInspector;
using Unity.VisualScripting;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Units
{
    public class UnitBehavior : MonoBehaviour
    {
        public Unit Unit { get; private set; }
        public TileBehavior TileBehavior { get; private set; }

        private bool _subscribedToUnitActions;

        [SerializeField, Required] private AnimancerComponent _animator;

        private enum AnimationState
        {
            TurnStart,
            Idle,
            Move,
            Attack,
            GetHit,
            TurnEnd,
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
            
            SubscribeToUnitActions();
        }
        
        private void Start()
        {
            ChangeAnimationState(AnimationState.Idle);
        }

        private void OnEnable()
        {
            SubscribeToUnitActions();
        }

        private void OnDisable()
        {
            UnsubscribeFromUnitActions();
        }

        private void SubscribeToUnitActions()
        {
            if (_subscribedToUnitActions)
                return;
            
            if (Unit == null)
                return;
            
            Unit.OnTurnStart += OnTurnStart;
            Unit.OnTurnEnd += OnTurnEnd;
            Unit.OnMove += OnMove;

            _subscribedToUnitActions = true;
        }

        private void UnsubscribeFromUnitActions()
        {
            if (!_subscribedToUnitActions)
                return;
            
            if (Unit == null)
                return;
            
            Unit.OnTurnStart -= OnTurnStart;
            Unit.OnTurnEnd -= OnTurnEnd;
            Unit.OnMove -= OnMove;
            
            _subscribedToUnitActions = false;
        }

        private void ChangeAnimationState(AnimationState state, AnimationState? onCompleteState = null)
        {
            _currentAnimationState = state;
            PlayCurrentAnimation(onCompleteState);
        }

        private void PlayCurrentAnimation(AnimationState? onCompleteState = null)
        {
            ClipTransition transition = _animations[_currentAnimationState];
            if (transition == null)
            {
                Debug.LogWarning($"Animation for {_currentAnimationState} is missing on {name}, skipping animation");
                return;
            }

            if (onCompleteState.HasValue)
            {
                transition.Events.OnEnd = delegate { };
                transition.Events.OnEnd += () => ChangeAnimationState(onCompleteState.Value);
            }
            _animator.Play(transition, 0.1f);
        }
        
        private void OnTurnStart()
        {
            ChangeAnimationState(AnimationState.TurnStart, AnimationState.Idle);
        }

        private void OnTurnEnd()
        {
            ChangeAnimationState(AnimationState.TurnEnd, AnimationState.Idle);
        }
        
        private void OnMove(Tile previousTile, Tile newTile)
        {
            ChangeAnimationState(AnimationState.Move);

            if (!CubeTileCoordinates.TryGetTileIndex(newTile.CubeCoordinates, out int tileIndex))
                return;
            
            TileBehavior targetTileBehavior = TileBehavior.CombatManagerBehavior.TileBehaviors[tileIndex];
            Transform targetTileSpawnPoint = targetTileBehavior.GetAvailableUnitSpawnPoint();
            if (targetTileSpawnPoint == null)
                return;
            
            targetTileBehavior.FillUnitSpawnPoint(targetTileSpawnPoint, this);
            TileBehavior.FreeUnitFromSpawnPoint(this);
            TileBehavior = targetTileBehavior;

            float moveDuration = TileBehavior.CombatManagerBehavior.UnitMoveDuration;
            float rotateDuration = TileBehavior.CombatManagerBehavior.UnitRotateDuration;
            
            transform.DOKill();
            transform.DORotateQuaternion(
                Quaternion.LookRotation(targetTileSpawnPoint.position - transform.position, Vector3.up), 
                rotateDuration);
            transform.DOMove(targetTileSpawnPoint.position, moveDuration).OnComplete(() =>
            {
                transform.DORotateQuaternion(Quaternion.LookRotation(-transform.position, Vector3.up), rotateDuration);
                transform.SetParent(targetTileBehavior.transform);
                ChangeAnimationState(AnimationState.Idle);
            });
        }
    }
}