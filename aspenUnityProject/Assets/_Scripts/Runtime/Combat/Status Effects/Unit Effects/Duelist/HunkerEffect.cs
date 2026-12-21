namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class HunkerEffect : StatBuffEffect
    {
        public override BuffType BuffType => BuffType.Buff;

        public HunkerEffect()
        {
            DisplayName = "Hunker";
        }
    }
}
