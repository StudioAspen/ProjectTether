namespace _Scripts.Runtime.Combat.Status_Effects
{
    public enum BuffType
    {
        Buff,
        Debuff
    }

    public interface IHasBuffType
    {
        BuffType BuffType { get; }
    }
}
