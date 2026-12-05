using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LDrawImport
{
    public enum PartMatchKind
    {
        Exact,
        Plain,
        BrickLink,
        Missing,
    }

    public enum PartMissingReason
    {
        None,
        NoFile,       // none of the candidates has an LDraw file
        OnlyMoved,    // files exist but every usable candidate is a ~Moved stub
    }

    /// <summary>
    /// A Rebrickable part and the cross-references used to find an LDraw part for it.
    /// </summary>
    public readonly struct PartIdentity
    {
        public readonly string PartNumber;    // Rebrickable part_num
        public readonly string Name;          // Rebrickable part name (for the log)
        public readonly string[] LDrawIds;    // external_ids.LDraw, API order
        public readonly string[] BrickLinkIds;// external_ids.BrickLink, API order

        public PartIdentity(string partNumber, string name, string[] ldrawIds, string[] brickLinkIds)
        {
            PartNumber = partNumber;
            Name = name;
            LDrawIds = ldrawIds ?? Array.Empty<string>();
            BrickLinkIds = brickLinkIds ?? Array.Empty<string>();
        }
    }

    /// <summary>
    /// How a Rebrickable part was resolved to an LDraw part. Missing matches have a null Id and must not be built.
    /// </summary>
    public readonly struct PartMatch
    {
        public readonly PartMatchKind Kind;
        public readonly string Id;                     // resolved LDraw id; null when Missing
        public readonly string SourceId;               // candidate id that produced the match
        public readonly PartMissingReason MissingReason;

        public PartMatch(PartMatchKind kind, string id, string sourceId, PartMissingReason missingReason)
        {
            Kind = kind;
            Id = id;
            SourceId = sourceId;
            MissingReason = missingReason;
        }

        public bool Review => Kind == PartMatchKind.BrickLink;
    }

    /// <summary>
    /// Finds the LDraw part for a Rebrickable part: exact LDraw mapping, then a plain/unprinted version,
    /// then a BrickLink id that is also an LDraw part. Pure C# so both the headset and the editor can use it.
    /// </summary>
    public static class PartResolver
    {
        /// <summary>
        /// Resolves <paramref name="part"/>. <paramref name="firstLine"/> returns a candidate file's first
        /// line, or null when the file does not exist; empty files are usable.
        /// </summary>
        public static PartMatch Resolve(PartIdentity part, Func<string, string> firstLine)
        {
            string[] candidates = Distinct(part.LDrawIds != null && part.LDrawIds.Length > 0
                ? part.LDrawIds
                : new[] { part.PartNumber });

            // 1. exact LDraw match
            foreach (string id in candidates)
            {
                if (Usable(id, firstLine))
                    return new PartMatch(PartMatchKind.Exact, id, id, PartMissingReason.None);
            }

            // 2. plain / unprinted, including the Rebrickable part number itself
            var plainCandidates = new List<string>(candidates) { part.PartNumber };
            foreach (string id in Distinct(plainCandidates.ToArray()))
            {
                foreach (string plain in PlainVersions(id))
                {
                    if (Usable(plain, firstLine))
                        return new PartMatch(PartMatchKind.Plain, plain, id, PartMissingReason.None);
                }
            }

            // 3. BrickLink stand-in
            foreach (string id in Distinct(part.BrickLinkIds))
            {
                if (Usable(id, firstLine))
                    return new PartMatch(PartMatchKind.BrickLink, id, id, PartMissingReason.None);
            }

            // 4. missing: a moved stub still names the file that exists, for the report.
            string sourceId = candidates.Length > 0 ? candidates[0] : part.PartNumber;
            foreach (string id in candidates)
            {
                if (firstLine(id) != null)
                    return new PartMatch(PartMatchKind.Missing, null, id, PartMissingReason.OnlyMoved);
            }
            return new PartMatch(PartMatchKind.Missing, null, sourceId, PartMissingReason.NoFile);
        }

        static bool Usable(string id, Func<string, string> firstLine)
        {
            if (string.IsNullOrEmpty(id))
                return false;
            string line = firstLine(id);
            return line != null && !line.StartsWith("0 ~Moved");
        }

        // Deduplicates case-insensitively, keeping the first occurrence's order.
        static string[] Distinct(string[] ids)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result = new List<string>();
            foreach (string id in ids)
            {
                if (!string.IsNullOrEmpty(id) && seen.Add(id))
                    result.Add(id);
            }
            return result.ToArray();
        }

        // Unprinted stand-ins: "3023pr0007" -> "3023"; minifigure leg and torso assemblies -> the standard ones.
        static IEnumerable<string> PlainVersions(string id)
        {
            if (string.IsNullOrEmpty(id))
                yield break;
            string withoutPrint = Regex.Replace(id, "pr\\d+[a-z]?$", "");
            if (withoutPrint != id)
                yield return withoutPrint;
            if (id.StartsWith("970c"))
                yield return "3815c01"; // hips and legs
            if (id.StartsWith("973c"))
                yield return "973";     // torso
        }
    }
}
