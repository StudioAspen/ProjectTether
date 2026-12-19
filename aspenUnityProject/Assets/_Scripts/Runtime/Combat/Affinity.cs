namespace _Scripts.Runtime.Combat
{
    public enum Affinity
    {
        Neutral,
        Weak,
        Tolerant,
        Immune,
        Absorbent
    }
    
    public interface IAffinityOverride
    {
        bool TryGetAffinityOverride(Element element, out Affinity affinity);
    }
}