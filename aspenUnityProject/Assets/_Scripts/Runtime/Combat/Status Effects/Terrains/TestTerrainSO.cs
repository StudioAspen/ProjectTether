using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Terrains
{
    [CreateAssetMenu(fileName = "Test Terrain", menuName = "Scriptable Objects/Combat/Terrain/Test")]
    public class TestTerrainSO : TerrainSO
    {
        [SerializeField] private float _testFloat;
        
        private protected override void OnApply()
        {
            Debug.Log("TestTerrainSO Apply");
        }

        public override void OnRemove()
        {
            
        }
    }
}