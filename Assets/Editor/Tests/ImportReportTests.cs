using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using LDrawImport;

namespace LDrawImport.Tests
{
    public class ImportReportTests
    {
        static ImportReport Report(string set = "21330-1", string title = "Home Alone")
            => new ImportReport
            {
                SetNumber = set,
                SetTitle = title,
                StartedAt = new DateTime(2026, 11, 27, 15, 32, 10),
            };

        static PartMatch Match(PartMatchKind kind, string id, PartMissingReason reason = PartMissingReason.None)
            => new PartMatch(kind, id, id, reason);

        static ImportRow Row(string partNumber, string name, string colorName, int colorCode, int quantity,
                             PartMatch match, string description = null)
            => new ImportRow(partNumber, name, colorName, colorCode, quantity, match, description);

        static string TempPath()
            => Path.Combine(Path.GetTempPath(), "qbb-import-report-" + Guid.NewGuid().ToString("N") + ".log");

        [Test]
        public void FormatsSummaryStandInsAndError()
        {
            ImportReport report = Report();
            ImportReportBuilder.AddRow(report, Row("3062b", "Brick Round 1 x 1 Open Stud", "Black", 0, 3952,
                                                   Match(PartMatchKind.Exact, "30068")));
            ImportReportBuilder.AddRow(report, Row("3626cpr2623", "Minifig Head, Grey Eyebrows", "Light Nougat", 78, 1,
                                                   Match(PartMatchKind.Plain, "3626c"), "Minifig Head [Plain] [Hollow Stud]"));
            ImportReportBuilder.AddRow(report, Row("35336", "Windscreen 2 x 6 x 2, Thin Top", "Trans-Clear", 47, 1,
                                                   Match(PartMatchKind.BrickLink, "4176"), "Windscreen 2 x 6 x 2"));
            ImportReportBuilder.AddRow(report, Row("78834", "Sticker Sheet 1 for Set 21330-1", "[No Color/Any Color]", 9999, 1,
                                                   Match(PartMatchKind.Missing, null, PartMissingReason.NoFile)));

            Assert.AreEqual(3955, report.PieceCount);
            Assert.AreEqual(3952, report.ExactCount);
            Assert.AreEqual(1, report.PlainCount);
            Assert.AreEqual(1, report.BrickLinkCount);
            Assert.AreEqual(1, report.MissingCount);
            Assert.AreEqual(2, report.StandInCount);

            string[] lines = ImportReportText.FormatBlock(report).Split('\n');

            Assert.AreEqual("=== 2026-11-27 15:32:10 | 21330-1 | Home Alone ===", lines[0]);
            Assert.AreEqual("SUMMARY 3955 pieces | 2 stand-ins (1 BrickLink) | 1 missing", lines[1]);
            Assert.AreEqual("STAND-IN 3626cpr2623 | Minifig Head, Grey Eyebrows | x1 Light Nougat (78) -> 3626c | Minifig Head [Plain] [Hollow Stud] | plain", lines[2]);
            Assert.AreEqual("STAND-IN 35336 | Windscreen 2 x 6 x 2, Thin Top | x1 Trans-Clear (47) -> 4176 | Windscreen 2 x 6 x 2 | bricklink REVIEW", lines[3]);
            Assert.AreEqual("ERROR 78834 | Sticker Sheet 1 for Set 21330-1 | x1 [No Color/Any Color] (9999) | no LDraw file", lines[4]);
            Assert.AreEqual("", lines[5]);
        }

        [Test]
        public void ParseFailureAndMissingSubpartsIncludeTheLdrawId()
        {
            var rows = new List<ImportRow>
            {
                Row("12345", "Some Part", "Black", 0, 2, Match(PartMatchKind.Exact, "12345")),
            };
            ImportReport report = Report();
            foreach (ImportRow row in rows)
                ImportReportBuilder.AddRow(report, row);

            ImportReportBuilder.AddParseFailure(report, rows, "12345", "bad line");
            ImportReportBuilder.AddMissingSubparts(report, rows, "12345", null, new[] { "a.dat", "b.dat" });

            string[] lines = ImportReportText.FormatBlock(report).Split('\n');

            Assert.AreEqual("ERROR 12345 | Some Part | x2 Black (0) -> 12345 | parse failed: bad line", lines[2]);
            Assert.AreEqual("ERROR 12345 | Some Part | x2 Black (0) -> 12345 | missing subparts: a.dat, b.dat", lines[3]);
        }

        [Test]
        public void CollapsesNewlinesInNamesDescriptionsAndDetails()
        {
            ImportReport report = Report();
            report.AddIssue(new ImportIssue
            {
                Kind = ImportIssueKind.Error,
                Reason = ImportIssueReason.ParseFailed,
                PartNumber = "12345",
                PartName = "Line one\nLine two",
                ColorName = "Black",
                ColorCode = 0,
                Quantity = 2,
                LDrawId = "12345",
                LDrawDescription = "desc\nmore",
                Detail = "a\r\nb",
            });

            string block = ImportReportText.FormatBlock(report);

            Assert.IsFalse(block.Contains('\r'));
            StringAssert.Contains("Line one Line two", block);
            StringAssert.Contains("desc more", block);
            StringAssert.Contains("parse failed: a b", block);
            Assert.AreEqual(4, block.Split('\n').Length);
        }

        [Test]
        public void MissingOnlyMovedNamesTheMovedStub()
        {
            ImportReport report = Report();
            var row = new ImportRow("970c00", "Hips and Legs", "Black", 0, 2,
                                    new PartMatch(PartMatchKind.Missing, null, "970c00", PartMissingReason.OnlyMoved),
                                    "~Moved to 3815c01");
            ImportReportBuilder.AddRow(report, row);

            string[] lines = ImportReportText.FormatBlock(report).Split('\n');

            Assert.AreEqual("ERROR 970c00 | Hips and Legs | x2 Black (0) -> 970c00 | ~Moved to 3815c01 | no usable LDraw mapping", lines[2]);
        }

        [Test]
        public void ParseFailureFallsBackToTheLdrawDescription()
        {
            var rows = new List<ImportRow>
            {
                Row("12345", "Some Part", "Black", 0, 2, Match(PartMatchKind.Exact, "12345")),
            };
            ImportReport report = Report();
            foreach (ImportRow row in rows)
                ImportReportBuilder.AddRow(report, row);

            ImportReportBuilder.AddParseFailure(report, rows, "12345", "bad line", "Brick 2 x 4");
            ImportReportBuilder.AddParseFailure(report, rows, "67890", "bad line", "Plate 1 x 2");

            string[] lines = ImportReportText.FormatBlock(report).Split('\n');

            Assert.AreEqual("ERROR 12345 | Some Part | x2 Black (0) -> 12345 | Brick 2 x 4 | parse failed: bad line", lines[2]);
            StringAssert.Contains("-> 67890 | Plate 1 x 2 | parse failed: bad line", lines[3]);
        }

        [TestCase(0, 0, ". The import was exact")]
        [TestCase(15, 0, ". 15 stand-ins (2 BrickLink)")]
        [TestCase(0, 2, ". 2 missing")]
        [TestCase(15, 2, ". 15 stand-ins (2 BrickLink), 2 missing")]
        public void ProblemSummarySaysOnlyWhatHappened(int standIns, int missing, string expected)
        {
            ImportReport report = Report();
            if (standIns > 0)
            {
                report.BrickLinkCount = 2;
                report.PlainCount = standIns - 2;
            }
            report.MissingCount = missing;

            Assert.AreEqual(expected, ImportReportText.ProblemSummary(report));
        }

        [Test]
        public void ReportWithNoIssuesWritesSummaryOnly()
        {
            ImportReport report = Report();
            report.PieceCount = 100;
            report.ExactCount = 100;
            string path = TempPath();
            try
            {
                ImportErrorLog.Write(report, path);

                string[] lines = File.ReadAllLines(path);
                Assert.AreEqual(2, lines.Length);
                Assert.AreEqual("=== 2026-11-27 15:32:10 | 21330-1 | Home Alone ===", lines[0]);
                Assert.AreEqual("SUMMARY 100 pieces | 0 stand-ins (0 BrickLink) | 0 missing", lines[1]);
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        [Test]
        public void CapKeepsWholeTailLinesUnder200Kb()
        {
            string path = TempPath();
            try
            {
                for (int i = 0; i < 400; i++)
                {
                    ImportReport report = Report(i.ToString(), new string('t', 400));
                    report.PieceCount = i;
                    report.AddIssue(new ImportIssue
                    {
                        Kind = ImportIssueKind.StandIn,
                        Reason = ImportIssueReason.PlainStandIn,
                        PartNumber = "p" + i,
                        PartName = new string('x', 600),
                        ColorName = "Black",
                        ColorCode = 0,
                        Quantity = 1,
                        LDrawId = "x",
                        LDrawDescription = new string('y', 200),
                    });
                    ImportErrorLog.Write(report, path);
                }

                Assert.LessOrEqual(new FileInfo(path).Length, ImportErrorLog.MaxBytes);

                string[] lines = File.ReadAllLines(path);
                Assert.Greater(lines.Length, 0);
                foreach (string line in lines)
                {
                    Assert.IsTrue(line.StartsWith("=== ") || line.StartsWith("SUMMARY ") || line.StartsWith("STAND-IN "),
                                  "Partial line after the cap: " + (line.Length > 40 ? line.Substring(0, 40) : line));
                }
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }
        [Test]
        public void CapKeepsAFileWithOneVeryLongLineUnder200Kb()
        {
            string path = TempPath();
            try
            {
                ImportReport report = Report();
                report.AddIssue(new ImportIssue
                {
                    Kind = ImportIssueKind.Error,
                    Reason = ImportIssueReason.NoLdrawFile,
                    PartNumber = "78834",
                    PartName = new string('x', 250 * 1024),
                    ColorName = "[No Color/Any Color]",
                    ColorCode = 9999,
                    Quantity = 1,
                });

                ImportErrorLog.Write(report, path);

                Assert.LessOrEqual(new FileInfo(path).Length, ImportErrorLog.MaxBytes);
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        [Test]
        public void PlainStandInDetailIsAppendedToTheReason()
        {
            ImportReport report = Report();
            ImportReportBuilder.AddRow(report,
                Row("973c03h02pr0002", "Torso assembly", "Black", 0, 1,
                    Match(PartMatchKind.Plain, "973"), "Minifig Torso"),
                "arms 3818/3819 (0), hands 3820 (78)", 5);

            string[] lines = ImportReportText.FormatBlock(report).Split('\n');

            Assert.AreEqual(5, report.PieceCount);
            Assert.AreEqual(1, report.Issues[0].Quantity);
            Assert.AreEqual("STAND-IN 973c03h02pr0002 | Torso assembly | x1 Black (0) -> 973 | Minifig Torso | plain: arms 3818/3819 (0), hands 3820 (78)", lines[2]);
        }

        [Test]
        public void BuildableQuantityDoesNotChangeTheIssueQuantity()
        {
            ImportReport report = Report();
            ImportReportBuilder.AddRow(report,
                Row("973c03h02pr0002", "Torso assembly", "Black", 0, 1,
                    Match(PartMatchKind.Plain, "973"), "Minifig Torso"),
                "arms 3818/3819 (0), hands 3820 (78)", 5);

            Assert.AreEqual(5, report.PieceCount);
            Assert.AreEqual(1, report.PlainCount);
            Assert.AreEqual(1, report.Issues[0].Quantity);
        }
    }
}
