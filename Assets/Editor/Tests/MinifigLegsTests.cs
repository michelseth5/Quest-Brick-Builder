using NUnit.Framework;
using LDrawImport;

namespace LDrawImport.Tests
{
    public class MinifigLegsTests
    {
        static void AssertPart(AssemblyExpansion expansion, string id, int colorCode, int quantity)
        {
            foreach (ExpandedPart part in expansion.Parts)
            {
                if (part.Id == id && part.ColorCode == colorCode && part.Quantity == quantity)
                    return;
            }
            Assert.Fail($"Missing expanded part {id} in color {colorCode} x{quantity}");
        }

        // The three lower assemblies in 21330-1 Home Alone.
        [TestCase("970c19", "3815c01", 70, 70)]
        [TestCase("970c03", "73200b-f1", 0, 0)]
        [TestCase("970c23", "3815c01", 84, 84)]
        public void HomeAloneLowerAssembliesExpand(string partNumber, string resolvedId, int hipColor, int legColor)
        {
            AssemblyExpansion expansion = MinifigLegs.Expand(partNumber, resolvedId, hipColor, 1);

            Assert.IsTrue(expansion.Expanded);
            Assert.AreEqual(3, expansion.Parts.Length);
            AssertPart(expansion, "3815", hipColor, 1);
            AssertPart(expansion, "3816", legColor, 1);
            AssertPart(expansion, "3817", legColor, 1);
            Assert.AreEqual(3, expansion.PieceCount);
            StringAssert.Contains($"hips 3815 ({hipColor})", expansion.Detail);
            StringAssert.Contains($"legs 3816/3817 ({legColor})", expansion.Detail);
        }

        // Real rows where the hip and leg colors differ.
        [TestCase("970c24pr0900", 70, 379)] // Reddish Brown hips, Sand Blue legs
        [TestCase("970c28pr2371", 4, 1)]    // Red hips, Blue legs
        public void HipAndLegColorsAreSeparate(string partNumber, int hipColor, int legColor)
        {
            AssemblyExpansion expansion = MinifigLegs.Expand(partNumber, "3815c01", hipColor, 1);

            Assert.IsTrue(expansion.Expanded);
            AssertPart(expansion, "3815", hipColor, 1);
            AssertPart(expansion, "3816", legColor, 1);
            AssertPart(expansion, "3817", legColor, 1);
        }

        // Medium legs (21330's "light tan and gray" lower bodies).
        [TestCase("37364c11", 28, 28)] // Dark Tan
        [TestCase("37364c12", 72, 72)] // Dark Bluish Gray
        [TestCase("37364c01", 14, 14)] // Yellow
        public void MediumLegsExpand(string partNumber, int hipColor, int legColor)
        {
            AssemblyExpansion expansion = MinifigLegs.Expand(partNumber, "37364", hipColor, 1);

            Assert.IsTrue(expansion.Expanded);
            Assert.AreEqual(3, expansion.Parts.Length);
            AssertPart(expansion, "3815", hipColor, 1);
            AssertPart(expansion, "37365", legColor, 1);
            AssertPart(expansion, "37366", legColor, 1);
            Assert.AreEqual(3, expansion.PieceCount);
            StringAssert.Contains("legs 37365/37366", expansion.Detail);
        }

        [Test]
        public void PrintedMediumLegsExpandToPlainParts()
        {
            AssemblyExpansion expansion = MinifigLegs.Expand("37364c11pr0001", "37364p01", 28, 1);

            Assert.IsTrue(expansion.Expanded);
            AssertPart(expansion, "3815", 28, 1);
            AssertPart(expansion, "37365", 28, 1);
            AssertPart(expansion, "37366", 28, 1);
        }

        [TestCase("41879a", "41879a")] // short legs: one piece, no separate parts
        [TestCase("16709p04", "16709p04")]
        [TestCase("99131", "99131")]   // long legs: one piece
        [TestCase("37364c11", "3815c01")]
        public void OtherLowerPartsDoNotExpand(string partNumber, string resolvedId)
        {
            Assert.IsFalse(MinifigLegs.Expand(partNumber, resolvedId, 0, 1).Expanded);
        }

        [Test]
        public void QuantityMultipliesEveryPart()
        {
            AssemblyExpansion expansion = MinifigLegs.Expand("970c19", "3815c01", 70, 5);

            AssertPart(expansion, "3815", 70, 5);
            AssertPart(expansion, "3816", 70, 5);
            AssertPart(expansion, "3817", 70, 5);
            Assert.AreEqual(15, expansion.PieceCount);
        }

        [TestCase("3815c01")]
        [TestCase("73200b")]
        [TestCase("73200b-f1")]
        [TestCase("73200b-f2")]
        public void PlainAssembliesExpand(string resolvedId)
        {
            Assert.IsTrue(MinifigLegs.Expand("970c19", resolvedId, 70, 1).Expanded);
        }

        [TestCase("73200bp00", "970c19")]
        [TestCase("3815c01", "970l01r27")]
        [TestCase("3815c01", "970c03pat01")]
        [TestCase("973", "973c03h02pr0002")]
        [TestCase("3626c", "3626cpr2623")]
        [TestCase("3815", "3815")]
        public void OtherPartsDoNotExpand(string resolvedId, string partNumber)
        {
            Assert.IsFalse(MinifigLegs.Expand(partNumber, resolvedId, 0, 1).Expanded);
        }

        [Test]
        public void PrintedLowerAssemblyExpandsToPlainParts()
        {
            AssemblyExpansion expansion = MinifigLegs.Expand("970c03pr0028", "3815c01", 0, 1);

            Assert.IsTrue(expansion.Expanded);
            AssertPart(expansion, "3815", 0, 1);
            AssertPart(expansion, "3816", 0, 1);
            AssertPart(expansion, "3817", 0, 1);
        }

        [Test]
        public void UnknownLegCodeFallsBackToTheHipColor()
        {
            AssemblyExpansion expansion = MinifigLegs.Expand("970c99", "3815c01", 0, 1);

            Assert.IsTrue(expansion.Expanded);
            AssertPart(expansion, "3815", 0, 1);
            AssertPart(expansion, "3816", 0, 1);
            AssertPart(expansion, "3817", 0, 1);
            StringAssert.Contains("legs 3816/3817 (hip color 0; code 99 has no LDraw match)", expansion.Detail);
        }

        [Test]
        public void DispatcherFindsTorsoAndLowerAssemblies()
        {
            Assert.AreEqual("973", MinifigAssemblies.Expand("973c03h02pr0002", "973", 0, 1).Parts[0].Id);
            Assert.AreEqual("3815", MinifigAssemblies.Expand("970c19", "3815c01", 70, 1).Parts[0].Id);
        }

        [Test]
        public void PlainStandInShowsTheExpandedLowerParts()
        {
            var expansion = MinifigLegs.Expand("970c24pr0900", "3815c01", 70, 1);
            var report = new ImportReport { SetNumber = "10305-1", SetTitle = "Lion Knights' Castle" };
            var row = new ImportRow("970c24pr0900", "Hips and Sand Blue Legs", "Reddish Brown", 70, 1,
                                    new PartMatch(PartMatchKind.Plain, "3815c01", "3815c01", PartMissingReason.None),
                                    "~Minifig Hips and Legs (Obsolete)");
            ImportReportBuilder.AddRow(report, row, expansion.Detail, expansion.PieceCount);

            Assert.AreEqual(3, report.PieceCount);
            Assert.AreEqual(1, report.Issues[0].Quantity);
            StringAssert.Contains("plain: hips 3815 (70), legs 3816/3817 (379)", ImportReportText.FormatBlock(report));
        }
    }
}
