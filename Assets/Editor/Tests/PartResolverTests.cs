using System;
using System.Collections.Generic;
using NUnit.Framework;
using LDrawImport;

namespace LDrawImport.Tests
{
    public class PartResolverTests
    {
        const string Moved = "0 ~Moved to something";

        static PartIdentity Part(string partNumber, string[] ldrawIds, string[] brickLinkIds = null)
            => new PartIdentity(partNumber, partNumber, ldrawIds, brickLinkIds);

        // A fake LDraw library: firstLine returns the stored first line, or null when the file doesn't exist.
        static Func<string, string> Library(params (string id, string firstLine)[] files)
        {
            var lines = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach ((string id, string firstLine) in files)
                lines[id] = firstLine;
            return id => lines.TryGetValue(id, out string line) ? line : null;
        }

        // 1.
        [Test]
        public void ExactWinsOverPlainAndBrickLink()
        {
            PartMatch match = PartResolver.Resolve(
                Part("3010pr9970", new[] { "3010pr9970" }, new[] { "3010p15" }),
                Library(("3010pr9970", "0 Printed brick"), ("3010", "0 Brick 1 x 4"), ("3010p15", "0 Patterned brick")));

            Assert.AreEqual(PartMatchKind.Exact, match.Kind);
            Assert.AreEqual("3010pr9970", match.Id);
            Assert.AreEqual("3010pr9970", match.SourceId);
            Assert.IsFalse(match.Review);
        }

        // 2.
        [Test]
        public void PlainWinsOverBrickLink()
        {
            PartMatch match = PartResolver.Resolve(
                Part("3010pr9970", null, new[] { "3010p15" }),
                Library(("3010", "0 Brick 1 x 4"), ("3010p15", "0 Patterned brick")));

            Assert.AreEqual(PartMatchKind.Plain, match.Kind);
            Assert.AreEqual("3010", match.Id);
            Assert.IsFalse(match.Review);
        }

        // 3.
        [Test]
        public void BrickLinkUsedWhenNoExactOrPlainExists()
        {
            PartMatch match = PartResolver.Resolve(
                Part("35336", null, new[] { "4176" }),
                Library(("4176", "0 Windscreen 2 x 6 x 2")));

            Assert.AreEqual(PartMatchKind.BrickLink, match.Kind);
            Assert.AreEqual("4176", match.Id);
            Assert.AreEqual("4176", match.SourceId);
            Assert.IsTrue(match.Review);
        }

        // 4.
        [Test]
        public void BrickLinkMissingFileIsSkipped()
        {
            PartMatch match = PartResolver.Resolve(
                Part("35336", null, new[] { "4176", "18892" }),
                Library(("18892", "0 Brick 2 x 4 with Cutout")));

            Assert.AreEqual(PartMatchKind.BrickLink, match.Kind);
            Assert.AreEqual("18892", match.Id);
        }

        // 5.
        [Test]
        public void MovedStubExactCandidateIsSkipped()
        {
            PartMatch match = PartResolver.Resolve(
                Part("print1", new[] { "moved1", "live1" }),
                Library(("moved1", Moved), ("live1", "0 Live part")));

            Assert.AreEqual(PartMatchKind.Exact, match.Kind);
            Assert.AreEqual("live1", match.Id);
        }

        // 6.
        [Test]
        public void MovedOnlyCandidateReturnsMissingOnlyMoved()
        {
            PartMatch match = PartResolver.Resolve(
                Part("970c00", new[] { "970c00" }),
                Library(("970c00", Moved)));

            Assert.AreEqual(PartMatchKind.Missing, match.Kind);
            Assert.IsNull(match.Id);
            Assert.AreEqual(PartMissingReason.OnlyMoved, match.MissingReason);
            Assert.AreEqual("970c00", match.SourceId);
            Assert.IsFalse(match.Review);
        }

        // 6b. When every usable candidate is a moved stub, the report names the stub that actually exists.
        [Test]
        public void OnlyMovedNamesTheFirstCandidateThatHasAFile()
        {
            PartMatch match = PartResolver.Resolve(
                Part("print1", new[] { "absent", "moved" }),
                Library(("moved", Moved)));

            Assert.AreEqual(PartMatchKind.Missing, match.Kind);
            Assert.IsNull(match.Id);
            Assert.AreEqual(PartMissingReason.OnlyMoved, match.MissingReason);
            Assert.AreEqual("moved", match.SourceId);
        }

        // 7.
        [Test]
        public void NoFileAnywhereReturnsMissingNoFile()
        {
            PartMatch match = PartResolver.Resolve(
                Part("78834", null, new[] { "21330stk01" }),
                Library());

            Assert.AreEqual(PartMatchKind.Missing, match.Kind);
            Assert.IsNull(match.Id);
            Assert.AreEqual(PartMissingReason.NoFile, match.MissingReason);
            Assert.AreEqual("78834", match.SourceId);
        }

        // 8.
        [Test]
        public void EmptyLdrawIdsFallsBackToPartNumber()
        {
            PartMatch match = PartResolver.Resolve(
                Part("3062b", null, new[] { "3062" }),
                Library(("3062b", "0 Brick 1 x 1 Round with Hollow Stud")));

            Assert.AreEqual(PartMatchKind.Exact, match.Kind);
            Assert.AreEqual("3062b", match.Id);
        }

        // 9.
        [Test]
        public void HipsAndLegsUsePlain3815c01()
        {
            PartMatch match = PartResolver.Resolve(
                Part("970c20", null),
                Library(("3815c01", "0 ~Minifig Hips and Legs (Obsolete)")));

            Assert.AreEqual(PartMatchKind.Plain, match.Kind);
            Assert.AreEqual("3815c01", match.Id);
        }

        // 10.
        [Test]
        public void TorsoUsesPlain973()
        {
            PartMatch match = PartResolver.Resolve(
                Part("973c10h02pr0001", null, new[] { "973pb4461c01" }),
                Library(("973", "0 Minifig Torso")));

            Assert.AreEqual(PartMatchKind.Plain, match.Kind);
            Assert.AreEqual("973", match.Id);
        }

        // 11.
        [Test]
        public void DuplicateCandidatesDoNotChangeResult()
        {
            PartMatch match = PartResolver.Resolve(
                Part("3062b", new[] { "30068", "30068", "30068" }, new[] { "4176", "4176" }),
                Library(("30068", "0 =Brick 1 x 1 Round with Hollow Stud"), ("4176", "0 Windscreen 2 x 6 x 2")));

            Assert.AreEqual(PartMatchKind.Exact, match.Kind);
            Assert.AreEqual("30068", match.Id);
        }

        // Real-data fixture: 35336 has no LDraw id but its BrickLink id 4176 is in LDraw.
        [Test]
        public void Fixture35336UsesBrickLink4176()
        {
            PartMatch match = PartResolver.Resolve(
                Part("35336", null, new[] { "4176" }),
                Library(("4176", "0 Windscreen 2 x 6 x 2")));

            Assert.AreEqual(PartMatchKind.BrickLink, match.Kind);
            Assert.AreEqual("4176", match.Id);
            Assert.IsTrue(match.Review);
        }

        // Real-data fixture: 42947 has no LDraw id but its BrickLink id 18892 is in LDraw.
        [Test]
        public void Fixture42947UsesBrickLink18892()
        {
            PartMatch match = PartResolver.Resolve(
                Part("42947", null, new[] { "18892" }),
                Library(("18892", "0 Brick 2 x 4 with 2 x 2 x 0.667 Cutout and 2 Wheel Pins")));

            Assert.AreEqual(PartMatchKind.BrickLink, match.Kind);
            Assert.AreEqual("18892", match.Id);
            Assert.IsTrue(match.Review);
        }

        // Real-data fixture: 3010pr9970 has BrickLink 3010p15, but the plain 3010 wins.
        [Test]
        public void Fixture3010pr9970UsesPlain3010()
        {
            PartMatch match = PartResolver.Resolve(
                Part("3010pr9970", null, new[] { "3010p15" }),
                Library(("3010", "0 Brick 1 x 4"), ("3010p15", "0 Printed brick")));

            Assert.AreEqual(PartMatchKind.Plain, match.Kind);
            Assert.AreEqual("3010", match.Id);
        }

        // Real-data fixture: 3062b lists the alias 30068 first, so that is the exact match.
        [Test]
        public void Fixture3062bUsesFirstUsableLdrawId30068()
        {
            PartMatch match = PartResolver.Resolve(
                Part("3062b", new[] { "30068", "3062b" }, new[] { "3062" }),
                Library(("30068", "0 =Brick 1 x 1 Round with Hollow Stud"), ("3062b", "0 Brick 1 x 1 Round with Hollow Stud")));

            Assert.AreEqual(PartMatchKind.Exact, match.Kind);
            Assert.AreEqual("30068", match.Id);
        }

        // Real-data fixture: 970c20's BrickLink ids include the moved stub 970c00;
        // the plain hips-and-legs part must be used instead.
        [Test]
        public void Fixture970c20UsesPlain3815c01NotMoved970c00()
        {
            PartMatch match = PartResolver.Resolve(
                Part("970c20", null, new[] { "970c00", "970c155" }),
                Library(("970c00", Moved), ("3815c01", "0 ~Minifig Hips and Legs (Obsolete)")));

            Assert.AreEqual(PartMatchKind.Plain, match.Kind);
            Assert.AreEqual("3815c01", match.Id);
            Assert.AreNotEqual("970c00", match.Id);
        }
    }
}
