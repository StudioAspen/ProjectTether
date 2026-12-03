using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Terrain
{
    public class TestTerrainStatusEffect : StatusEffect<Tile>
    {
        [SerializeField] private float _testFloat;
        
        private protected override void OnApply()
        {
            
        }

        public override void OnRemove()
        {
            
        }
    }
}