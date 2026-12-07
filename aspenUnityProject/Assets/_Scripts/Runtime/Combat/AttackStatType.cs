using System;

namespace _Scripts.Runtime.Combat
{
    public enum AttackStatType
    {
        STR,
        TEC,
    }

    public static class AttackStatTypeExtensions
    {
        public static Stat ToAttackStat(this AttackStatType type) => type switch
        {
            AttackStatType.STR => Stat.STR,
            AttackStatType.TEC => Stat.TEC,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };

        public static Stat ToDefenseStat(this AttackStatType type) => type switch
        {
            AttackStatType.STR => Stat.DEF,
            AttackStatType.TEC => Stat.RES,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };
    }
}