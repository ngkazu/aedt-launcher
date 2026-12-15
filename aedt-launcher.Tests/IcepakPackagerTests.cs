using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SharpCompress.Readers.Tar;
using Xunit;

namespace aedt_launcher.Tests
{
    public class IcepakPackagerTests : IDisposable
    {
        private readonly string tempDir = Path.Combine(Path.GetTempPath(), "aedt-launcher-tests-" + Guid.NewGuid().ToString("N"));

        public IcepakPackagerTests()
        {
            Directory.CreateDirectory(tempDir);
        }

        public void Dispose()
        {
            Directory.Delete(tempDir, recursive: true);
        }

        [Fact]
        public void GetSolutionIds_ReturnsOnlyPairedModelsInNameOrder()
        {
            string dir = Path.Combine(tempDir, "project");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "model"), "main-model");
            File.WriteAllText(Path.Combine(dir, "z.model"), "z-model");
            File.WriteAllText(Path.Combine(dir, "z.problem"), "z-problem");
            File.WriteAllText(Path.Combine(dir, "a.model"), "a-model");
            File.WriteAllText(Path.Combine(dir, "a.problem"), "a-problem");
            File.WriteAllText(Path.Combine(dir, "unpaired.model"), "unpaired");

            Assert.Equal(new[] { "a", "z" }, IcepakPackager.GetSolutionIds(dir));
        }

        [Fact]
        public void Pack_SolutionPackfile_RenamesModelAndProblemWithoutChangingSources()
        {
            string dir = Path.Combine(tempDir, "project");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "model"), "main-model");
            File.WriteAllText(Path.Combine(dir, "problem"), "main-problem");
            File.WriteAllText(Path.Combine(dir, "solution.model"), "solution-model");
            File.WriteAllText(Path.Combine(dir, "solution.problem"), "solution-problem");
            File.WriteAllText(Path.Combine(dir, "job"), "job-data");
            File.WriteAllText(Path.Combine(dir, "mesh.bool"), "bool-data");
            File.WriteAllText(Path.Combine(dir, "notes.txt"), "excluded");

            string output = Assert.Single(IcepakPackager.Pack(dir, "solution"));

            Assert.Equal(Path.Combine(tempDir, "project_solution.tzr"), output);
            Assert.Equal("solution-model", File.ReadAllText(Path.Combine(dir, "solution.model")));
            Assert.Equal("solution-problem", File.ReadAllText(Path.Combine(dir, "solution.problem")));
            Dictionary<string, string> entries = ReadPackfileEntries(output);
            Assert.Equal("solution-model", entries["project_solution/model"]);
            Assert.Equal("solution-problem", entries["project_solution/problem"]);
            Assert.Equal("job-data", entries["project_solution/job"]);
            Assert.Equal("bool-data", entries["project_solution/mesh.bool"]);
            Assert.DoesNotContain("project_solution/notes.txt", entries.Keys);
        }

        [Fact]
        public void Pack_All_CreatesMainAndEachPairedSolution()
        {
            string dir = Path.Combine(tempDir, "project");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "model"), "main-model");
            File.WriteAllText(Path.Combine(dir, "problem"), "main-problem");
            File.WriteAllText(Path.Combine(dir, "a.model"), "a-model");
            File.WriteAllText(Path.Combine(dir, "a.problem"), "a-problem");
            File.WriteAllText(Path.Combine(dir, "b.model"), "b-model");
            File.WriteAllText(Path.Combine(dir, "b.problem"), "b-problem");

            string[] outputs = IcepakPackager.Pack(dir, IcepakPackager.All).ToArray();

            Assert.Equal(new[]
            {
                Path.Combine(tempDir, "project_main.tzr"),
                Path.Combine(tempDir, "project_a.tzr"),
                Path.Combine(tempDir, "project_b.tzr"),
            }, outputs);
            Assert.All(outputs, output => Assert.True(File.Exists(output)));
            Assert.Equal("main-model", ReadPackfileEntries(outputs[0])["project_main/model"]);
            Assert.Equal("a-model", ReadPackfileEntries(outputs[1])["project_a/model"]);
            Assert.Equal("b-model", ReadPackfileEntries(outputs[2])["project_b/model"]);
        }

        [Fact]
        public void Pack_MissingModel_ThrowsInvalidDataException()
        {
            string dir = Path.Combine(tempDir, "project");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "problem"), "main-problem");

            Assert.Throws<InvalidDataException>(() => IcepakPackager.Pack(dir, IcepakPackager.Main));
        }

        private static Dictionary<string, string> ReadPackfileEntries(string path)
        {
            var entries = new Dictionary<string, string>(StringComparer.Ordinal);
            using var fileStream = File.OpenRead(path);
            using var reader = TarReader.OpenReader(fileStream);
            while (reader.MoveToNextEntry())
            {
                using var entryStream = reader.OpenEntryStream();
                using var streamReader = new StreamReader(entryStream);
                entries[reader.Entry.Key ?? string.Empty] = streamReader.ReadToEnd();
            }
            return entries;
        }
    }
}
