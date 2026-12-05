using Animancer;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Units
{
    public class UnitBehavior : MonoBehaviour
    {
        public Unit Unit { get; private set; }

        [SerializeField, Required] private AnimancerComponent _animator;
        [SerializeField, Required] private AnimationClip _idleAnimation;

        public void Init(Unit unit)
        {
            Unit = unit;
        }

        private void Start()
        {
            _animator.Play(_idleAnimation, 0.1f);
        }
    }
}