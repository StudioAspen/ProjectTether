using UnityEngine;
using UnityEngine.VFX;

namespace _Scripts.Runtime.VFX
{
    public static class VfxSpawner
    {
        /// <summary>
        /// Plays a VFX prefab at a world position and destroys the instance after its lifetime.
        /// Set the lifetime long enough to include the graph's emission delay and particle lifetime.
        /// </summary>
        public static void PlayOneShotVfx(VisualEffect visualEffectPrefab, Vector3 position, float lifetime = 5f)
        {
            if (visualEffectPrefab == null)
                return;

            if (float.IsNaN(lifetime) || float.IsInfinity(lifetime) || lifetime <= 0f)
                throw new System.ArgumentOutOfRangeException(nameof(lifetime), "VFX lifetime must be finite and greater than zero.");
            
            VisualEffect effect = Object.Instantiate(visualEffectPrefab, position, Quaternion.identity);
            effect.Play();
            Object.Destroy(effect.gameObject, lifetime);
        }
    }
}
