using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Utilities
{
    [System.Serializable]
    public class ObjectReference<T, TAsset> where TAsset : ObjectAssetSO<T>
    {
        [SerializeField] private bool _isAsset = false;
        [SerializeReference, ShowIf("@!_isAsset")] private T _inlineVersion;
        [SerializeField, ShowIf("_isAsset")] private TAsset _assetVersion;
        
        public T Object => _isAsset ? _assetVersion.Object : _inlineVersion;
    }
}