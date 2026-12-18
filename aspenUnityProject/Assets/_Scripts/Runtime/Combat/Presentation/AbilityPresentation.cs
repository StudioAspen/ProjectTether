using _Scripts.Runtime.Combat.Combat_States;
using Animancer;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Presentation
{
    public class AbilityPresentation : MonoBehaviour
    {
        private ExecuteAbilityState _abilityState;
        
        public void Init(ExecuteAbilityState abilityState)
        {
            _abilityState = abilityState;
        }

        public void TriggerImpact(int index)
        {
            _abilityState.ResolveImpact(index);
        }

        public void Complete()
        {
            _abilityState.CompleteAbilityPresentation();
            Destroy(gameObject);
        }
    }
}