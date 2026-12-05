using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LDrawImport
{
    /// <summary>
    /// Expands a Rebrickable hips-and-legs assembly (970cXX[prZZZZ]) into the separate LDraw
    /// parts 3815 (hips) and 3816/3817 (right/left leg). The inventory color is the hip color;
    /// cXX is the leg color, from the same Rebrickable minifig color table as arms and hands.
    /// </summary>
    public static class MinifigLegs
    {
        static readonly Regex LowerAssembly = new Regex(
            @"^970c([0-9a-z]{2})(?:pr[0-9a-z]+)?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        static readonly Regex MediumAssembly = new Regex(
            @"^37364c([0-9a-z]{2})(?:pr[0-9a-z]+)?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        static readonly HashSet<string> PlainAssemblies = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "3815c01",
            "73200b",
            "73200b-f1",
            "73200b-f2",
        };

        /// <summary>The leg (cXX) minifig color code, if this is a standard lower assembly.</summary>
        public static bool TryParse(string partNumber, out string legCode)
        {
            return TryParse(partNumber, LowerAssembly, out legCode);
        }

        /// <summary>The leg (cXX) minifig color code, if this is a medium-leg assembly.</summary>
        public static bool TryParseMedium(string partNumber, out string legCode)
        {
            return TryParse(partNumber, MediumAssembly, out legCode);
        }

        static bool TryParse(string partNumber, Regex pattern, out string legCode)
        {
            legCode = null;
            if (string.IsNullOrEmpty(partNumber))
                return false;
            Match match = pattern.Match(partNumber);
            if (!match.Success)
                return false;
            legCode = match.Groups[1].Value;
            return true;
        }

        /// <summary>
        /// Expands standard and medium lower assemblies into a hip plus two separate legs.
        /// Printed/current assemblies are left to ticket 09.
        /// </summary>
        public static AssemblyExpansion Expand(string partNumber, string resolvedId, int hipColorCode, int quantity)
        {
            if (string.IsNullOrEmpty(resolvedId))
                return new AssemblyExpansion();

            string legCode = null;
            bool standard = TryParse(partNumber, out legCode) && PlainAssemblies.Contains(resolvedId);
            bool medium = !standard &&
                          TryParseMedium(partNumber, out legCode) &&
                          (string.Equals(resolvedId, "37364", StringComparison.OrdinalIgnoreCase) ||
                           resolvedId.StartsWith("37364p", StringComparison.OrdinalIgnoreCase));
            if (!standard && !medium)
                return new AssemblyExpansion();

            string rightLeg = standard ? "3816" : "37365";
            string leftLeg = standard ? "3817" : "37366";
            string legsLabel = standard ? "legs 3816/3817" : "legs 37365/37366";
            bool legKnown = MinifigColors.TryGet(legCode, out int knownLeg);
            int legColor = legKnown ? knownLeg : hipColorCode;
            string legs = legKnown
                ? $"{legsLabel} ({legColor})"
                : $"{legsLabel} (hip color {hipColorCode}; code {legCode} has no LDraw match)";

            return new AssemblyExpansion
            {
                Expanded = true,
                Detail = $"hips 3815 ({hipColorCode}), {legs}",
                Parts = new[]
                {
                    new ExpandedPart("3815", hipColorCode, quantity),
                    new ExpandedPart(rightLeg, legColor, quantity),
                    new ExpandedPart(leftLeg, legColor, quantity),
                },
            };
        }
    }
}
