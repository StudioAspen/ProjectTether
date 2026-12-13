using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    [System.Serializable]
    public class StatusEffectReference<TOwner> where TOwner : IStatusEffectOwner<TOwner>
    {
        [SerializeField] private bool _isAsset = false;
        [SerializeReference, ShowIf("@!_isAsset")] private StatusEffect<TOwner> _inlineEffect;
        [SerializeField, ShowIf("_isAsset")] private StatusEffectAssetSO<TOwner> _assetEffect;
        
        public StatusEffect<TOwner> Effect => _isAsset ? _assetEffect.Effect : _inlineEffect;
    }
}