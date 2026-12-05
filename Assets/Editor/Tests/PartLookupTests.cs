using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using LDrawImport;

namespace LDrawImport.Tests
{
    public class PartLookupTests
    {
        sealed class FakeLibrary : ILibraryFiles
        {
            public readonly Dictionary<string, string[]> Files = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            public int Reads;

            public bool FileExists(string path) => Files.ContainsKey(path);
            public bool DirectoryExists(string path) => false;

            public string[] ReadAllLines(string path)
            {
                Reads++;
                return Files[path];
            }
        }

        const string Root = "/library/ldraw";

        static string PathFor(string id) => Path.Combine(Root, "parts", id + ".dat");

        [Test]
        public void FirstLineAndDescriptionAreReadOnceAndNullsAreCached()
        {
            var library = new FakeLibrary();
            library.Files[PathFor("3001")] = new[] { "0 Brick 2 x 4", "2 24 0 0 0 1 0 0" };
            library.Files[PathFor("empty")] = Array.Empty<string>();
            ILibraryFiles original = LDrawParser.Files;
            LDrawParser.Files = library;
            try
            {
                var lookup = new PartLookup(Root);

                Assert.AreEqual("0 Brick 2 x 4", lookup.FirstLine("3001"));
                Assert.AreEqual("Brick 2 x 4", lookup.Description("3001"));
                Assert.AreEqual("", lookup.FirstLine("empty"));
                Assert.IsNull(lookup.FirstLine("absent"));
                Assert.IsNull(lookup.FirstLine("absent"));
                Assert.IsNull(lookup.Description("absent"));
                Assert.AreEqual(2, library.Reads, "each part file should be read once, including missing ones");
            }
            finally
            {
                LDrawParser.Files = original;
            }
        }

        [Test]
        public void ResolveUsesTheCachedLookup()
        {
            var library = new FakeLibrary();
            library.Files[PathFor("30068")] = new[] { "0 =Brick 1 x 1 Round with Hollow Stud" };
            ILibraryFiles original = LDrawParser.Files;
            LDrawParser.Files = library;
            try
            {
                var lookup = new PartLookup(Root);
                var part = new PartIdentity("3062b", "Brick Round 1 x 1 Open Stud",
                                            new[] { "30068", "3062b" }, new[] { "3062" });

                PartMatch match = lookup.Resolve(part);

                Assert.AreEqual(PartMatchKind.Exact, match.Kind);
                Assert.AreEqual("30068", match.Id);
                Assert.AreEqual(1, library.Reads);
            }
            finally
            {
                LDrawParser.Files = original;
            }
        }
    }
}
