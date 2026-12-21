namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class CrippleEffect : StatBuffEffect
    {
        public override BuffType BuffType => BuffType.Debuff;

        public CrippleEffect()
        {
            DisplayName = "Cripple";
        }
    }
}
