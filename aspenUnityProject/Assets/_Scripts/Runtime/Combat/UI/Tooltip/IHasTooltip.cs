namespace _Scripts.Runtime.Combat.UI.Tooltip
{
    public interface IHasTooltip
    {
        /// <summary>
        /// Returns null or an empty string when the tooltip has no name.
        /// </summary>
        public string GetTooltipName();
        public string GetTooltipString();
    }
}
