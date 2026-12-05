using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Terrain
{
    [System.Serializable]
    public class TestTerrain : Terrain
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