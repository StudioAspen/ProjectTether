using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Runtime.Utilities
{
    public static class CustomUtils
    {
        /// <summary>
        /// Rolls a probability from 0 to 1 (for example, 0.25f is a 25% chance).
        /// Values at or below 0 always fail; values at or above 1 always succeed.
        /// </summary>
        public static bool RollChance(float chance)
        {
            if (chance <= 0f)
                return false;
            if (chance >= 1f)
                return true;

            return Random.value < chance;
        }
        
        /// <summary>
        /// Gets a random float between the x and y of a Vector2
        /// </summary>
        public static float GetRandomBetweenComponents(this Vector2 vector) => Random.Range(vector.x, vector.y);

        /// <summary>
        /// Returns a new Vector3 with one component (x, y, or z) set to a new value.
        /// Vector3.x = x does not work as expected in Unity, so this is a workaround.
        /// </summary>
        public static Vector3 WithX(this Vector3 vector, float x) => new Vector3(x, vector.y, vector.z);
        /// <summary>
        /// Returns a new Vector3 with one component (x, y, or z) set to a new value.
        /// Vector3.z = z does not work as expected in Unity, so this is a workaround.
        /// </summary>
        public static Vector3 WithY(this Vector3 vector, float y) => new Vector3(vector.x, y, vector.z);
        /// <summary>
        /// Returns a new Vector3 with one component (x, y, or z) set to a new value.
        /// Vector3.z = z does not work as expected in Unity, so this is a workaround.
        /// </summary>
        public static Vector3 WithZ(this Vector3 vector, float z) => new Vector3(vector.x, vector.y, z);

        /// <summary>
        /// Sets the x component of a Vector3 to a new value.
        /// Vector3.x = x does not work as expected in Unity, so this is a workaround.
        /// </summary>
        public static void SetX(this ref Vector3 vector, float x) => vector = vector.WithX(x);
        /// <summary>
        /// Sets the y component of a Vector3 to a new value.
        /// Vector3.y = y does not work as expected in Unity, so this is a workaround.
        /// </summary>
        public static void SetY(this ref Vector3 vector, float y) => vector = vector.WithY(y);
        /// <summary>
        /// Sets the z component of a Vector3 to a new value.
        /// Vector3.z = z does not work as expected in Unity, so this is a workaround.
        /// </summary>
        public static void SetZ(this ref Vector3 vector, float z) => vector = vector.WithZ(z);
        
        public static bool TryGet<T>(this IReadOnlyList<T> list, int index, out T value)
        {
            if (index >= 0 && index < list.Count)
            {
                value = list[index];
                return true;
            }

            value = default!;
            return false;
        }
    }
}
