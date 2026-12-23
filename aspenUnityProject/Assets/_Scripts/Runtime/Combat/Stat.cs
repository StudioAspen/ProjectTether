namespace _Scripts.Runtime.Combat
{
    public enum Stat
    {
        /// <summary>
        /// Max Health
        /// </summary>
        HP,
        /// <summary>
        /// Strength (Physical)
        /// </summary>
        STR,
        /// <summary>
        /// Tech (Magic)
        /// </summary>
        TEC,
        /// <summary>
        /// Defense against STR
        /// </summary>
        DEF,
        /// <summary>
        /// Resistance against TEC
        /// </summary>
        RES,
        /// <summary>
        /// Speed: Determines turn order
        /// </summary>
        SPE,
        Energy
    }

    public static class StatUtils
    {
        public static string GetDisplayName(this Stat stat) => stat switch
        {
            Stat.HP => "Health",
            Stat.STR => "Strength",
            Stat.TEC => "Tech",
            Stat.DEF => "Defense",
            Stat.RES => "Resistance",
            Stat.SPE => "Speed",
            Stat.Energy => "Energy",
            _ => stat.ToString()
        };
    }
}
