using System;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tiles
{
    public enum CubeCoordinateDirections
    {
       SE,
       SW,
       W,
       NW,
       NE,
       E
    }

    public static class CubeCoordinateDirectionsUtils
    {
       public static Vector3Int Vector(this CubeCoordinateDirections cubeCoordinateDirections) => cubeCoordinateDirections switch
       {
          CubeCoordinateDirections.SE => new Vector3Int(0, -1, 1),
          CubeCoordinateDirections.SW => new Vector3Int(-1, 0, 1),
          CubeCoordinateDirections.W => new Vector3Int(-1, 1, 0),
          CubeCoordinateDirections.NW => new Vector3Int(0, 1, -1),
          CubeCoordinateDirections.NE => new Vector3Int(1, 0, -1),
          CubeCoordinateDirections.E => new Vector3Int(1, -1, 0),
          _ => throw new ArgumentOutOfRangeException(nameof(cubeCoordinateDirections), cubeCoordinateDirections, null)
       };

       public static CubeCoordinateDirections ToClosestCubeDirection(Vector2 vector)
       {
          float angle = Mathf.Atan2(vector.y, vector.x) * Mathf.Rad2Deg;
          int sector = Mathf.FloorToInt(Mathf.Repeat(angle + 30f, 360f) / 60f);

          return sector switch
          {
             0 => CubeCoordinateDirections.E,
             1 => CubeCoordinateDirections.NE,
             2 => CubeCoordinateDirections.NW,
             3 => CubeCoordinateDirections.W,
             4 => CubeCoordinateDirections.SW,
             _ => CubeCoordinateDirections.SE
          };
       }
    }
}