using NUnit.Framework;
using LDrawImport;

namespace LDrawImport.Tests
{
    public class MinifigTorsoTests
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

        // The five torso assemblies in 21330-1 Home Alone.
        [TestCase("973c03h02pr0002", 0, 0, 78)]
        [TestCase("973c10h02pr0001", 320, 320, 78)]
        [TestCase("973c12h02pr0001", 72, 72, 78)]
        [TestCase("973c19h02pr0001", 70, 70, 78)]
        [TestCase("973c23h02pr0001", 84, 84, 78)]
        public void HomeAloneTorsoExpands(string partNumber, int torsoColor, int armColor, int handColor)
        {
            AssemblyExpansion expansion = MinifigTorso.Expand(partNumber, "973", torsoColor, 1);

            Assert.IsTrue(expansion.Expanded);
            Assert.AreEqual(4, expansion.Parts.Length);
            AssertPart(expansion, "973", torsoColor, 1);
            AssertPart(expansion, "3818", armColor, 1);
            AssertPart(expansion, "3819", armColor, 1);
            AssertPart(expansion, "3820", handColor, 2);
            Assert.AreEqual(5, expansion.PieceCount);
            StringAssert.Contains($"arms 3818/3819 ({armColor})", expansion.Detail);
            StringAssert.Contains($"hands 3820 ({handColor})", expansion.Detail);
        }

        [Test]
        public void QuantityMultipliesEveryPart()
        {
            AssemblyExpansion expansion = MinifigTorso.Expand("973c03h02", "973", 0, 5);

            Assert.IsTrue(expansion.Expanded);
            AssertPart(expansion, "973", 0, 5);
            AssertPart(expansion, "3818", 0, 5);
            AssertPart(expansion, "3819", 0, 5);
            AssertPart(expansion, "3820", 78, 10);
            Assert.AreEqual(25, expansion.PieceCount);
        }

        [Test]
        public void PlainAssemblyWithoutPrintExpands()
        {
            AssemblyExpansion expansion = MinifigTorso.Expand("973c27h27", "973", 15, 1);

            Assert.IsTrue(expansion.Expanded);
            AssertPart(expansion, "973", 15, 1);
            AssertPart(expansion, "3818", 15, 1);
            AssertPart(expansion, "3819", 15, 1);
            AssertPart(expansion, "3820", 15, 2);
        }

        [TestCase("973")]
        [TestCase("970c19")]
        [TestCase("3626cpr2623")]
        [TestCase("973e136pr0001")]
        [TestCase("973g03c02h01")]
        public void NonTorsoPartsDoNotExpand(string partNumber)
        {
            Assert.IsFalse(MinifigTorso.Expand(partNumber, "973", 0, 1).Expanded);
        }

        [TestCase("973p01")]
        [TestCase("76382p00")]
        public void ResolvedPrintedTorsoDoesNotExpand(string resolvedId)
        {
            Assert.IsFalse(MinifigTorso.Expand("973c10h02pr0001", resolvedId, 320, 1).Expanded);
        }

        [Test]
        public void UnknownArmCodeFallsBackToTheTorsoColor()
        {
            AssemblyExpansion expansion = MinifigTorso.Expand("973c99h02", "973", 0, 1);

            Assert.IsTrue(expansion.Expanded);
            AssertPart(expansion, "3818", 0, 1);
            AssertPart(expansion, "3819", 0, 1);
            AssertPart(expansion, "3820", 78, 2);
            StringAssert.Contains("arms 3818/3819 (torso color 0; code 99 has no LDraw match)", expansion.Detail);
            StringAssert.Contains("hands 3820 (78)", expansion.Detail);
        }

        [Test]
        public void UnknownHandCodeFallsBackToTheTorsoColor()
        {
            AssemblyExpansion expansion = MinifigTorso.Expand("973c03h99", "973", 0, 1);

            Assert.IsTrue(expansion.Expanded);
            AssertPart(expansion, "3818", 0, 1);
            AssertPart(expansion, "3819", 0, 1);
            AssertPart(expansion, "3820", 0, 2);
            StringAssert.Contains("arms 3818/3819 (0)", expansion.Detail);
            StringAssert.Contains("hands 3820 (torso color 0; code 99 has no LDraw match)", expansion.Detail);
        }

        [TestCase("01", 14)]
        [TestCase("02", 78)]
        [TestCase("03", 0)]
        [TestCase("12", 72)]
        [TestCase("19", 70)]
        [TestCase("23", 84)]
        [TestCase("40", 326)]
        [TestCase("75", 87)]
        public void ColorTableSpotChecks(string code, int ldrawColor)
        {
            Assert.IsTrue(MinifigColors.TryGet(code, out int actual));
            Assert.AreEqual(ldrawColor, actual);
        }

        [Test]
        public void EveryOfficialCodeResolves()
        {
            for (int code = 1; code <= 83; code++)
            {
                string text = code.ToString("00");
                Assert.IsTrue(MinifigColors.TryGet(text, out _), $"Minifig color {text} is missing from the table");
            }
        }
    }
}
