namespace _Scripts.Runtime.Combat
{
    public enum Element
    {
        Blunt,
        Slash,
        Pierce,
        Blast,
        Water,
        Earth,
        Wind,
        Fire
    }
    
    public interface IBasicAttackElementOverride
    {
        Element GetElementOverride();
    }
}