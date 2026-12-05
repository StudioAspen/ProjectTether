using System;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tiles
{
    public enum CubeCoordinateDirections
    {
       SE,
       S,
       SW,
       NW,
       N,
       NE
    }

    public static class CubeCoordinateDirectionsExtensions
    {
       public static Vector3Int Vector(this CubeCoordinateDirections cubeCoordinateDirections) => cubeCoordinateDirections switch
       {
          CubeCoordinateDirections.SE => new Vector3Int(0, -1, 1),
          CubeCoordinateDirections.S => new Vector3Int(-1, 0, 1),
          CubeCoordinateDirections.SW => new Vector3Int(-1, 1, 0),
          CubeCoordinateDirections.NW => new Vector3Int(0, 1, -1),
          CubeCoordinateDirections.N => new Vector3Int(1, 0, -1),
          CubeCoordinateDirections.NE => new Vector3Int(1, -1, 0),
          _ => throw new ArgumentOutOfRangeException(nameof(cubeCoordinateDirections), cubeCoordinateDirections, null)
       };

    }
}