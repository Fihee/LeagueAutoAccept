using System;
using System.Collections.Generic;
using System.Linq;

namespace Leauge_Auto_Accept
{
    /// <summary>
    /// A custom rune page created by the rune maker. It is stored in the settings as a compact
    /// string ("primaryStyle-subStyle-perk1-...-perk9") so it survives the plain-text config file
    /// (no commas or colons are used).
    /// </summary>
    public sealed class RuneSpec
    {
        public const int PerkCount = 9;

        public int PrimaryStyleId { get; set; }
        public int SubStyleId { get; set; }

        /// <summary>Keystone, 3 primary runes, 2 secondary runes, 3 stat shards (in that order).</summary>
        public int[] PerkIds { get; set; } = new int[PerkCount];

        public string Encode()
        {
            var parts = new List<string> { PrimaryStyleId.ToString(), SubStyleId.ToString() };
            parts.AddRange(PerkIds.Select(p => p.ToString()));
            return string.Join("-", parts);
        }

        public static bool TryParse(string value, out RuneSpec spec)
        {
            spec = null;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var parts = value.Split('-');
            if (parts.Length != PerkCount + 2)
            {
                return false;
            }

            if (!int.TryParse(parts[0], out int primary) || primary <= 0)
            {
                return false;
            }
            if (!int.TryParse(parts[1], out int sub))
            {
                return false;
            }

            var perks = new int[PerkCount];
            for (int i = 0; i < PerkCount; i++)
            {
                if (!int.TryParse(parts[2 + i], out perks[i]) || perks[i] <= 0)
                {
                    return false;
                }
            }

            spec = new RuneSpec { PrimaryStyleId = primary, SubStyleId = sub, PerkIds = perks };
            return true;
        }

        /// <summary>LCU asset path of the primary tree icon, used as the page thumbnail.</summary>
        public static string PrimaryStyleIcon(string value)
        {
            return TryParse(value, out var spec) ? Data.runeStyleById(spec.PrimaryStyleId)?.iconPath : null;
        }
    }
}
