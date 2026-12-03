using _Scripts.Runtime.Combat;
using Vector2 = UnityEngine.Vector2;
using UnityEngine;

namespace _Scripts.Runtime.Math
{
    public static class GenericMathClass
    {
        public static int HexGridDistance(this Vector3Int from, Vector3Int to)
        {
            return (Mathf.Abs(from.x - to.x) + Mathf.Abs(from.y - to.y) + Mathf.Abs(from.z - to.z)) / 2;
        }

        /// <summary>
        /// converts movement vector to a direction
        /// </summary>
        /// <param name="vector"></param>
        /// <returns></returns>

        public static CubeCoordDirections GetDirection(this Vector2 vector)
        {
            switch (vector.x, vector.y)
            {
                case (1f, 1f):
                    return CubeCoordDirections.NE;
                case (1f, -1f):
                    return CubeCoordDirections.SE;
                case (-1f, -1f):
                    return CubeCoordDirections.SW;
                case (-1f, 1f):
                    return CubeCoordDirections.NW;
                case (0f, 1f):
                    return CubeCoordDirections.N;
                case (0f, -1f):
                    return CubeCoordDirections.S;
                case (1f, 0f):
                    return CubeCoordDirections.NE;
                case (-1f, 0f):
                    return CubeCoordDirections.SW;
                default:
                    return CubeCoordDirections.N;
            }
        }

    }
}
