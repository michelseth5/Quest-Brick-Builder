using System;
using System.Text.RegularExpressions;

namespace LDrawImport
{
    /// <summary>One LDraw piece produced by expanding a minifig torso assembly.</summary>
    public readonly struct ExpandedPart
    {
        public readonly string Id;
        public readonly int ColorCode;
        public readonly int Quantity;

        public ExpandedPart(string id, int colorCode, int quantity)
        {
            Id = id;
            ColorCode = colorCode;
            Quantity = quantity;
        }
    }

    /// <summary>The pieces and log detail for one 973cXXhYY… inventory row.</summary>
    public sealed class AssemblyExpansion
    {
        public bool Expanded;
        public ExpandedPart[] Parts = Array.Empty<ExpandedPart>();
        public string Detail;

        /// <summary>How many buildable pieces the row contributes (5 per figure for an assembly).</summary>
        public int PieceCount
        {
            get
            {
                int count = 0;
                foreach (ExpandedPart part in Parts)
                    count += part.Quantity;
                return count;
            }
        }
    }

    /// <summary>
    /// Turns a Rebrickable torso assembly (973cXXhYY[prZZZZ]) into its separate LDraw parts:
    /// the torso (in the inventory color), one right arm, one left arm and two hands.
    /// Printed torsos are left alone; ticket 09 owns that mapping.
    /// </summary>
    public static class MinifigTorso
    {
        static readonly Regex Assembly = new Regex(
            @"^973c([0-9a-z]{2})h([0-9a-z]{2})",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>The arm (cXX) and hand (hYY) minifig color codes, if this is a torso assembly.</summary>
        public static bool TryParse(string partNumber, out string armCode, out string handCode)
        {
            armCode = null;
            handCode = null;
            if (string.IsNullOrEmpty(partNumber))
                return false;
            Match match = Assembly.Match(partNumber);
            if (!match.Success)
                return false;
            armCode = match.Groups[1].Value;
            handCode = match.Groups[2].Value;
            return true;
        }

        /// <summary>
        /// Expands the row when it is a torso assembly and the resolver found the plain torso 973.
        /// Returns an empty expansion otherwise, so printed/composite torsos are left untouched.
        /// </summary>
        public static AssemblyExpansion Expand(string partNumber, string resolvedId, int torsoColorCode, int quantity)
        {
            if (!TryParse(partNumber, out string armCode, out string handCode) ||
                !string.Equals(resolvedId, "973", StringComparison.OrdinalIgnoreCase))
                return new AssemblyExpansion();

            bool armKnown = MinifigColors.TryGet(armCode, out int knownArm);
            bool handKnown = MinifigColors.TryGet(handCode, out int knownHand);
            int armColor = armKnown ? knownArm : torsoColorCode;
            int handColor = handKnown ? knownHand : torsoColorCode;

            string arms = armKnown
                ? $"arms 3818/3819 ({armColor})"
                : $"arms 3818/3819 (torso color {torsoColorCode}; code {armCode} has no LDraw match)";
            string hands = handKnown
                ? $"hands 3820 ({handColor})"
                : $"hands 3820 (torso color {torsoColorCode}; code {handCode} has no LDraw match)";

            return new AssemblyExpansion
            {
                Expanded = true,
                Detail = arms + ", " + hands,
                Parts = new[]
                {
                    new ExpandedPart("973", torsoColorCode, quantity),
                    new ExpandedPart("3818", armColor, quantity),
                    new ExpandedPart("3819", armColor, quantity),
                    new ExpandedPart("3820", handColor, quantity * 2),
                },
            };
        }
    }
}
