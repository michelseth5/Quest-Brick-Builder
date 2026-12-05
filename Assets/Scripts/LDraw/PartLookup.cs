using System;
using System.Collections.Generic;

namespace LDrawImport
{
    /// <summary>
    /// Reads LDraw part files for one import, remembering each part's first line and description so a part used
    /// in several colors is read once. The headset and the editor both resolve parts through this.
    /// </summary>
    public sealed class PartLookup
    {
        readonly string _libraryRoot;
        readonly Dictionary<string, string> _firstLines = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, string> _descriptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public PartLookup(string libraryRoot)
        {
            _libraryRoot = libraryRoot;
        }

        /// <summary>The part file's first line, null when there is no file, or "" for an empty file.</summary>
        public string FirstLine(string id)
        {
            // (A null id is not cached: the dictionary does not take a null key.)
            if (id == null)
                return null;
            if (_firstLines.TryGetValue(id, out string line))
                return line;
            string path = LDrawParser.FindPartFile(_libraryRoot, id);
            string[] lines = path != null ? LDrawParser.Files.ReadAllLines(path) : null;
            line = lines == null ? null : (lines.Length > 0 ? lines[0] : "");
            _firstLines[id] = line;
            return line;
        }

        /// <summary>The part's LDraw description, or null when there is no part file.</summary>
        public string Description(string id)
        {
            if (id == null)
                return null;
            if (_descriptions.TryGetValue(id, out string description))
                return description;
            description = ImportReportBuilder.DescriptionFromFirstLine(FirstLine(id));
            _descriptions[id] = description;
            return description;
        }

        /// <summary>Resolves a Rebrickable part through this lookup, so every candidate file is read at most once.</summary>
        public PartMatch Resolve(PartIdentity part) => PartResolver.Resolve(part, FirstLine);
    }
}
