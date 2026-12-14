using _Scripts.Runtime.Entities.Scripts.Combat;

namespace _Scripts.Runtime.Combat.Statuses.StatusEffects.OnTick
{
    [System.Serializable]
    public class GenericTickEffect : StatusEffect
    {
        public override void Execute(StatusContext sc)
        {
           CombatFormulas.StatusDamage(sc.StatusSOData.DamageTakenPerTurn, sc.StatusSOData.DamageTypes, sc.Applied); 
           //apply weaknesses and stuff here maybe  
        }

    }
}