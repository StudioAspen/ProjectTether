using _Scripts.Runtime.Combat.Status_Effects;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    [CreateAssetMenu(fileName = "NewUnit", menuName = "Scriptable Objects/Combat/Unit Data")]
    public class UnitDataSO : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; } = "Unnamed Unit";
    }
    
    public class Unit : IStatusEffectOwner, IStatusEffectSource
    {
        public UnitDataSO Data { get; private set; }
        public StatusEffectContainer StatusEffects { get; private set; }

        public Unit(UnitDataSO data)
        {
            Data = data;
            StatusEffects = new StatusEffectContainer(this);
        }
    }
}
