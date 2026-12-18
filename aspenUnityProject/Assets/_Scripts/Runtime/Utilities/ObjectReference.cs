using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using System;
using System.Linq;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
#endif

namespace _Scripts.Runtime.Utilities
{
    [System.Serializable]
    public class ObjectReference<T, TAsset> where TAsset : ObjectAssetSO<T>
    {
        [SerializeField] private bool _isAsset = false;
        [SerializeReference, ShowIf("@!_isAsset")]
#if UNITY_EDITOR
        [OnValueChanged(nameof(NotifyInlineVersionChanged), InvokeOnInitialize = true, InvokeOnUndoRedo = false)]
#endif
        private T _inlineVersion;
        [SerializeField, ShowIf("_isAsset"), InlineEditor(InlineEditorObjectFieldModes.Foldout)] private TAsset _assetVersion;
        
        public T Object => _isAsset ? _assetVersion.Object : _inlineVersion;
        public bool HasValue => _isAsset ? _assetVersion != null : _inlineVersion is not null;

        public ObjectReference(T inlineVersion)
        {
            _isAsset = false;
            _inlineVersion = inlineVersion;
        }

        public ObjectReference(TAsset assetVersion)
        {
            _isAsset = true;
            _assetVersion = assetVersion;
        }

#if UNITY_EDITOR
        private void NotifyInlineVersionChanged(InspectorProperty property)
        {
            OnInlineVersionChanged(_inlineVersion, property);
        }

        protected virtual void OnInlineVersionChanged(T inlineVersion, InspectorProperty property)
        {
        }

        [Button("Extract Into Inline", ButtonSizes.Medium, DisplayParameters = false), ShowIf("_isAsset")]
        [EnableIf("@_assetVersion != null && _assetVersion.Object != null")]
        private void ExtractIntoInline(InspectorProperty property)
        {
            if (!_isAsset || _assetVersion == null || _assetVersion.Object == null)
                return;

            T inlineVersion = (T)Sirenix.Serialization.SerializationUtility.CreateCopy(_assetVersion.Object);
            property.RecordForUndo("Extract Into Inline", true);
            _inlineVersion = inlineVersion;
            _isAsset = false;
            NotifyInlineVersionChanged(property);
            MarkOwnersDirty(property);
        }

        [Button("Convert to Asset", ButtonSizes.Medium, DisplayParameters = false), ShowIf("@!_isAsset")]
        [EnableIf("@_inlineVersion != null")]
        private void ConvertToAsset(InspectorProperty property)
        {
            if (_isAsset || _inlineVersion == null)
                return;

            Type assetType = typeof(TAsset);
            if (!assetType.IsAbstract)
            {
                CreateAssetFromInline(assetType, property);
                return;
            }

            Type[] assetTypes = TypeCache.GetTypesDerivedFrom<TAsset>()
                .Where(type => !type.IsAbstract && !type.ContainsGenericParameters)
                .OrderBy(type => type.FullName)
                .ToArray();

            if (assetTypes.Length == 0)
            {
                EditorUtility.DisplayDialog("Convert to Asset",
                    $"No concrete asset type derives from {assetType.Name}.", "OK");
                return;
            }

            if (assetTypes.Length == 1)
            {
                CreateAssetFromInline(assetTypes[0], property);
                return;
            }

            GenericMenu menu = new();
            foreach (Type type in assetTypes)
                menu.AddItem(new GUIContent(type.FullName), false, () => CreateAssetFromInline(type, property));
            menu.ShowAsContext();
        }

        private void CreateAssetFromInline(Type assetType, InspectorProperty property)
        {
            if (_isAsset || _inlineVersion == null)
                return;

            string path = EditorUtility.SaveFilePanelInProject("Convert to Asset",
                ObjectNames.NicifyVariableName(_inlineVersion.GetType().Name), "asset",
                "Choose a file name and location for the new asset.");
            if (string.IsNullOrEmpty(path))
                return;

            if (System.IO.File.Exists(path))
            {
                EditorUtility.DisplayDialog("Convert to Asset",
                    "A file already exists at that location. Choose a new file name.", "OK");
                return;
            }

            TAsset asset = (TAsset)ScriptableObject.CreateInstance(assetType);
            try
            {
                asset.SetObject((T)Sirenix.Serialization.SerializationUtility.CreateCopy(_inlineVersion));
                AssetDatabase.CreateAsset(asset, path);
                if (!AssetDatabase.Contains(asset))
                    return;

                AssetDatabase.SaveAssetIfDirty(asset);
                property.RecordForUndo("Convert to Asset", true);
                _assetVersion = asset;
                _isAsset = true;

                MarkOwnersDirty(property);

                EditorGUIUtility.PingObject(asset);
            }
            finally
            {
                if (!AssetDatabase.Contains(asset))
                    UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        private static void MarkOwnersDirty(InspectorProperty property)
        {
            foreach (object target in property.Tree.WeakTargets)
            {
                if (target is UnityEngine.Object owner)
                {
                    EditorUtility.SetDirty(owner);
                    if (PrefabUtility.IsPartOfPrefabInstance(owner))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
                }
            }
        }
#endif
    }
}
