using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LDrawImport
{
    public enum ImportIssueKind
    {
        Error,
        StandIn,
    }

    public enum ImportIssueReason
    {
        NoLdrawFile,
        NoUsableMapping,
        ParseFailed,
        MissingSubparts,
        PlainStandIn,
        BrickLinkStandIn,
    }

    /// <summary>One problem or substitution from a set import, ready to be written to the import log.</summary>
    public sealed class ImportIssue
    {
        public ImportIssueKind Kind;
        public ImportIssueReason Reason;
        public string PartNumber;       // Rebrickable part_num
        public string PartName;         // Rebrickable part name
        public string LDrawId;          // resolved stand-in or the id that failed to build; null when none
        public string LDrawDescription; // resolved LDraw description, or null
        public string ColorName;        // Rebrickable color name
        public int ColorCode;           // LDraw color code (the Rebrickable color id when there is no LDraw code)
        public int Quantity;
        public bool Review;             // true for every BrickLink stand-in
        public string Detail;           // parse error message, missing sub-files, ...
    }

    /// <summary>What happened during one set import: the totals and every problem or stand-in.</summary>
    public sealed class ImportReport
    {
        public string SetNumber;
        public string SetTitle;
        public DateTime StartedAt;
        public int PieceCount;
        public int ExactCount;
        public int PlainCount;
        public int BrickLinkCount;
        public int MissingCount;
        public List<ImportIssue> Issues = new List<ImportIssue>();

        public int StandInCount => PlainCount + BrickLinkCount;

        public void AddIssue(ImportIssue issue)
        {
            Issues.Add(issue);
            switch (issue.Kind)
            {
                case ImportIssueKind.StandIn:
                    if (issue.Reason == ImportIssueReason.BrickLinkStandIn)
                        BrickLinkCount++;
                    else
                        PlainCount++;
                    break;
                case ImportIssueKind.Error:
                    MissingCount++;
                    break;
            }
        }
    }

    /// <summary>One Rebrickable inventory entry, kept alongside how it was resolved so the log can name it.</summary>
    public readonly struct ImportRow
    {
        public readonly string PartNumber;
        public readonly string PartName;
        public readonly string ColorName;
        public readonly int ColorCode;
        public readonly int Quantity;
        public readonly PartMatch Match;
        public readonly string LDrawDescription;

        public ImportRow(string partNumber, string partName, string colorName, int colorCode, int quantity,
                         PartMatch match, string ldrawDescription = null)
        {
            PartNumber = partNumber;
            PartName = partName;
            ColorName = colorName;
            ColorCode = colorCode;
            Quantity = quantity;
            Match = match;
            LDrawDescription = ldrawDescription;
        }
    }

    /// <summary>
    /// Turns resolved inventory rows into an <see cref="ImportReport"/>. Shared by the headset and the editor so
    /// both write the same log lines, including parse failures and missing sub-files mapped back to the
    /// Rebrickable identity that asked for them.
    /// </summary>
    public static class ImportReportBuilder
    {
        public static ImportReport CreateReport(string setNumber, string setTitle)
            => new ImportReport { SetNumber = setNumber, SetTitle = setTitle, StartedAt = DateTime.Now };

        public static void AddRow(ImportReport report, ImportRow row,
                                  string standInDetail = null, int buildableQuantity = -1)
        {
            report.PieceCount += buildableQuantity >= 0 ? buildableQuantity : row.Quantity;
            switch (row.Match.Kind)
            {
                case PartMatchKind.Exact:
                    report.ExactCount += row.Quantity;
                    break;

                case PartMatchKind.Plain:
                    report.AddIssue(new ImportIssue
                    {
                        Kind = ImportIssueKind.StandIn,
                        Reason = ImportIssueReason.PlainStandIn,
                        PartNumber = row.PartNumber,
                        PartName = row.PartName,
                        LDrawId = row.Match.Id,
                        LDrawDescription = row.LDrawDescription,
                        ColorName = row.ColorName,
                        ColorCode = row.ColorCode,
                        Quantity = row.Quantity,
                        Detail = standInDetail,
                    });
                    break;

                case PartMatchKind.BrickLink:
                    report.AddIssue(new ImportIssue
                    {
                        Kind = ImportIssueKind.StandIn,
                        Reason = ImportIssueReason.BrickLinkStandIn,
                        PartNumber = row.PartNumber,
                        PartName = row.PartName,
                        LDrawId = row.Match.Id,
                        LDrawDescription = row.LDrawDescription,
                        ColorName = row.ColorName,
                        ColorCode = row.ColorCode,
                        Quantity = row.Quantity,
                        Review = true,
                    });
                    break;

                case PartMatchKind.Missing:
                {
                    // A moved-only part names the stub that exists so the log says which file LDraw moved.
                    bool onlyMoved = row.Match.MissingReason == PartMissingReason.OnlyMoved;
                    report.AddIssue(new ImportIssue
                    {
                        Kind = ImportIssueKind.Error,
                        Reason = onlyMoved
                            ? ImportIssueReason.NoUsableMapping
                            : ImportIssueReason.NoLdrawFile,
                        PartNumber = row.PartNumber,
                        PartName = row.PartName,
                        LDrawId = onlyMoved ? row.Match.SourceId : null,
                        LDrawDescription = onlyMoved ? row.LDrawDescription : null,
                        ColorName = row.ColorName,
                        ColorCode = row.ColorCode,
                        Quantity = row.Quantity,
                    });
                    break;
                }
            }
        }

        /// <summary>Records an LDraw file that would not parse, against the inventory row(s) that resolved to it.</summary>
        public static void AddParseFailure(ImportReport report, IEnumerable<ImportRow> rows, string ldrawId, string message,
                                           string ldrawDescription = null)
        {
            bool mapped = false;
            foreach (ImportRow row in rows)
            {
                if (!IsResolvedTo(row, ldrawId))
                    continue;
                ImportIssue issue = ErrorFromRow(row, ImportIssueReason.ParseFailed, ldrawId, message);
                if (string.IsNullOrEmpty(issue.LDrawDescription))
                    issue.LDrawDescription = ldrawDescription;
                report.AddIssue(issue);
                mapped = true;
            }
            if (!mapped)
            {
                ImportIssue issue = UnmappedError(ldrawId, ImportIssueReason.ParseFailed, message);
                issue.LDrawDescription = ldrawDescription;
                report.AddIssue(issue);
            }
        }

        /// <summary>Records a part that built but was missing sub-files, against the inventory row(s) that resolved to it.</summary>
        public static void AddMissingSubparts(ImportReport report, IEnumerable<ImportRow> rows, string ldrawId,
                                              string ldrawDescription, IEnumerable<string> missingFiles)
        {
            string detail = string.Join(", ", missingFiles ?? Array.Empty<string>());
            bool mapped = false;
            foreach (ImportRow row in rows)
            {
                if (!IsResolvedTo(row, ldrawId))
                    continue;
                ImportIssue issue = ErrorFromRow(row, ImportIssueReason.MissingSubparts, ldrawId, detail);
                if (string.IsNullOrEmpty(issue.LDrawDescription))
                    issue.LDrawDescription = ldrawDescription;
                report.AddIssue(issue);
                mapped = true;
            }
            if (!mapped)
            {
                ImportIssue issue = UnmappedError(ldrawId, ImportIssueReason.MissingSubparts, detail);
                issue.LDrawDescription = ldrawDescription;
                report.AddIssue(issue);
            }
        }

        /// <summary>The LDraw description from a part file's first line (as the parser reads it), or null.</summary>
        public static string DescriptionFromFirstLine(string firstLine)
        {
            if (firstLine == null)
                return null;
            string line = firstLine.Trim();
            if (!line.StartsWith("0"))
                return null;
            string text = line.Substring(1).Trim();
            return string.Join(" ", text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        }

        static bool IsResolvedTo(ImportRow row, string ldrawId)
            => row.Match.Id != null && string.Equals(row.Match.Id, ldrawId, StringComparison.OrdinalIgnoreCase);

        static ImportIssue ErrorFromRow(ImportRow row, ImportIssueReason reason, string ldrawId, string detail)
            => new ImportIssue
            {
                Kind = ImportIssueKind.Error,
                Reason = reason,
                PartNumber = row.PartNumber,
                PartName = row.PartName,
                LDrawId = ldrawId,
                LDrawDescription = row.LDrawDescription,
                ColorName = row.ColorName,
                ColorCode = row.ColorCode,
                Quantity = row.Quantity,
                Detail = detail,
            };

        static ImportIssue UnmappedError(string ldrawId, ImportIssueReason reason, string detail)
            => new ImportIssue
            {
                Kind = ImportIssueKind.Error,
                Reason = reason,
                PartNumber = ldrawId,
                LDrawId = ldrawId,
                Quantity = 1,
                Detail = detail,
            };
    }

    /// <summary>The stable text format of one import block (see spec §6.3).</summary>
    public static class ImportReportText
    {
        public static string FormatBlock(ImportReport report)
        {
            var text = new StringBuilder();
            text.Append("=== ")
                .Append(report.StartedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))
                .Append(" | ").Append(OneLine(report.SetNumber))
                .Append(" | ").Append(OneLine(report.SetTitle))
                .Append(" ===\n");
            text.Append(FormatSummary(report)).Append('\n');
            foreach (ImportIssue issue in report.Issues)
                text.Append(FormatIssue(issue)).Append('\n');
            return text.ToString();
        }

        public static string FormatSummary(ImportReport report)
            => $"SUMMARY {report.PieceCount} pieces | {report.StandInCount} stand-ins ({report.BrickLinkCount} BrickLink) | {report.MissingCount} missing";

        /// <summary>
        /// The end of the headset message: only what needs saying. Compare the whole log, which always lists
        /// all three counts.
        /// </summary>
        public static string ProblemSummary(ImportReport report)
        {
            if (report.StandInCount == 0 && report.MissingCount == 0)
                return ". The import was exact";
            if (report.StandInCount == 0)
                return $". {report.MissingCount} missing";
            string summary = $". {report.StandInCount} stand-ins ({report.BrickLinkCount} BrickLink)";
            if (report.MissingCount > 0)
                summary += $", {report.MissingCount} missing";
            return summary;
        }

        public static string FormatIssue(ImportIssue issue)
        {
            var text = new StringBuilder();
            text.Append(issue.Kind == ImportIssueKind.StandIn ? "STAND-IN " : "ERROR ")
                .Append(OneLine(issue.PartNumber))
                .Append(" | ").Append(OneLine(issue.PartName))
                .Append(" | x").Append(issue.Quantity).Append(' ')
                .Append(OneLine(issue.ColorName)).Append(" (").Append(issue.ColorCode).Append(')');
            if (!string.IsNullOrEmpty(issue.LDrawId))
            {
                text.Append(" -> ").Append(OneLine(issue.LDrawId));
                if (!string.IsNullOrEmpty(issue.LDrawDescription))
                    text.Append(" | ").Append(OneLine(issue.LDrawDescription));
            }
            text.Append(" | ").Append(ReasonText(issue));
            return text.ToString();
        }

        static string ReasonText(ImportIssue issue)
        {
            switch (issue.Reason)
            {
                case ImportIssueReason.NoLdrawFile:
                    return "no LDraw file";
                case ImportIssueReason.NoUsableMapping:
                    return "no usable LDraw mapping";
                case ImportIssueReason.ParseFailed:
                    return "parse failed: " + OneLine(issue.Detail);
                case ImportIssueReason.MissingSubparts:
                    return "missing subparts: " + OneLine(issue.Detail);
                case ImportIssueReason.PlainStandIn:
                    return string.IsNullOrEmpty(issue.Detail)
                        ? "plain"
                        : "plain: " + OneLine(issue.Detail);
                case ImportIssueReason.BrickLinkStandIn:
                    return issue.Review ? "bricklink REVIEW" : "bricklink";
                default:
                    return "";
            }
        }

        // The log is one line per issue, so names, descriptions, and messages from the data can't break it.
        static string OneLine(string value)
            => string.IsNullOrEmpty(value) ? "" : value.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
    }
}
