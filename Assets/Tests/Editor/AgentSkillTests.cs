using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace AtMycelia.Myceliarium.Tests
{
    public class AgentSkillTests
    {
        private const int MaxDescriptionLength = 1024; // From the Agent Skills format

        [SetUp]
        public void SetUp()
        {
            _tempFolder = Path.Combine(Path.GetTempPath(), "MyceliariumTests",
                Guid.NewGuid().ToString("N"));
            string source = Path.Combine(_tempFolder, "package", "some-skill");
            Directory.CreateDirectory(Path.Combine(source, "assets"));
            File.WriteAllText(Path.Combine(source, "SKILL.md"),
                "---\nname: some-skill\nmetadata:\n  summary: Does things.\n---\nsummary: no\n");
            File.WriteAllText(Path.Combine(source, "assets", "a.cs"), "one\ntwo\n");

            _skill = AgentSkillCatalog.FindIn(Path.Combine(_tempFolder, "package"))[0];
            _installer = new AgentSkillInstaller(Path.Combine(_tempFolder, "project", "skills"));
        }

        private string _tempFolder;
        private AgentSkill _skill;
        private AgentSkillInstaller _installer;

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_tempFolder, recursive: true);
        }

        [Test]
        public void Catalog_ReadsNameAndSummary()
        {
            Assert.That(_skill.Name, Is.EqualTo("some-skill"));
            Assert.That(_skill.Summary, Is.EqualTo("Does things."));
        }

        [Test]
        public void Catalog_NoSummaryInFrontmatter_IsEmpty()
        {
            string[] lines = { "---", "name: x", "---", "summary: in the body" };
            Assert.That(AgentSkillCatalog.ReadSummary(lines), Is.Empty);
        }

        [Test]
        public void ShippedSkills_FollowTheFormat()
        {
            var shipped = AgentSkillCatalog.FindShipped();

            Assert.That(shipped, Is.Not.Empty);
            foreach (var skill in shipped)
            {
                string[] lines = File.ReadAllLines(Path.Combine(skill.SourceFolder, "SKILL.md"));
                string description = Array.Find(lines, l => l.StartsWith("description: "));

                Assert.That(lines, Has.Member($"name: {skill.Name}"));
                Assert.That(skill.Name, Does.StartWith("myceliarium-"));
                Assert.That(skill.Summary, Is.Not.Empty);
                Assert.That(description, Is.Not.Null);
                Assert.That(description.Length - "description: ".Length,
                    Is.InRange(1, MaxDescriptionLength));
            }
        }

        /// <summary>
        /// Each skill can be installed without the others, so they can't refer to each
        /// other's files. What they share is duplicated, and has to be changed in both.
        /// </summary>
        [Test]
        public void ShippedSkills_KeepSharedReferencesIdentical()
        {
            var firstTexts = new Dictionary<string, string>();
            foreach (var skill in AgentSkillCatalog.FindShipped())
            {
                string references = Path.Combine(skill.SourceFolder, "references");
                if (!Directory.Exists(references))
                {
                    continue;
                }

                foreach (string file in Directory.GetFiles(references))
                {
                    string name = Path.GetFileName(file);
                    string text = File.ReadAllText(file).Replace("\r", string.Empty);
                    if (firstTexts.TryGetValue(name, out string firstText))
                    {
                        Assert.That(text, Is.EqualTo(firstText), $"{name} in {skill.Name}");
                    }
                    else
                    {
                        firstTexts[name] = text;
                    }
                }
            }
        }

        [Test]
        public void Status_BeforeInstalling_IsNotInstalled()
        {
            Assert.That(_installer.GetStatus(_skill), Is.EqualTo(AgentSkillStatus.NotInstalled));
        }

        [Test]
        public void Install_CopiesEverythingAndIsUpToDate()
        {
            _installer.Install(_skill);

            Assert.That(File.ReadAllText(Installed("assets/a.cs")), Is.EqualTo("one\ntwo\n"));
            Assert.That(_installer.GetStatus(_skill), Is.EqualTo(AgentSkillStatus.UpToDate));
        }

        private string Installed(string relativePath)
        {
            return Path.Combine(_installer.GetFolderOf(_skill), relativePath);
        }

        [Test]
        public void Install_FromReadOnlyFiles_CanStillBeRemoved()
        {
            string source = Path.Combine(_skill.SourceFolder, "SKILL.md");
            File.SetAttributes(source, FileAttributes.ReadOnly);
            try
            {
                _installer.Install(_skill);
                _installer.Remove(_skill);
            }
            finally
            {
                File.SetAttributes(source, FileAttributes.Normal);
            }

            Assert.That(_installer.GetStatus(_skill), Is.EqualTo(AgentSkillStatus.NotInstalled));
        }

        [Test]
        public void Status_AfterPackageChanges_IsUpdateAvailable()
        {
            _installer.Install(_skill);
            File.WriteAllText(Path.Combine(_skill.SourceFolder, "new.md"), "new");

            Assert.That(_installer.GetStatus(_skill), Is.EqualTo(AgentSkillStatus.UpdateAvailable));

            _installer.Install(_skill);
            Assert.That(_installer.GetStatus(_skill), Is.EqualTo(AgentSkillStatus.UpToDate));
        }

        [Test]
        public void Update_DropsFilesThePackageNoLongerHas()
        {
            _installer.Install(_skill);
            File.Delete(Path.Combine(_skill.SourceFolder, "assets", "a.cs"));
            _installer.Install(_skill);

            Assert.That(File.Exists(Installed("assets/a.cs")), Is.False);
        }

        [TestCase("SKILL.md")]
        [TestCase("extra.md")]
        public void Status_AfterUserWritesFile_IsModified(string relativePath)
        {
            _installer.Install(_skill);
            File.WriteAllText(Installed(relativePath), "mine");

            Assert.That(_installer.GetStatus(_skill), Is.EqualTo(AgentSkillStatus.Modified));
        }

        [Test]
        public void Status_AfterLineEndingsChange_IsStillUpToDate()
        {
            _installer.Install(_skill);
            foreach (string path in new[] { "assets/a.cs", AgentSkillInstaller.ManifestName })
            {
                string text = File.ReadAllText(Installed(path));
                File.WriteAllText(Installed(path), text.Replace("\r", "").Replace("\n", "\r\n"));
            }

            Assert.That(_installer.GetStatus(_skill), Is.EqualTo(AgentSkillStatus.UpToDate));
        }

        [Test]
        public void Status_FolderWeDidNotInstall_IsModified()
        {
            Directory.CreateDirectory(_installer.GetFolderOf(_skill));
            File.WriteAllText(Installed("SKILL.md"), "someone else's");

            Assert.That(_installer.GetStatus(_skill), Is.EqualTo(AgentSkillStatus.Modified));
        }

        [Test]
        public void Remove_LeavesOtherSkillsAlone()
        {
            _installer.Install(_skill);
            string other = Path.Combine(_installer.GetFolderOf(_skill), "..", "other");
            Directory.CreateDirectory(other);

            _installer.Remove(_skill);

            Assert.That(Directory.Exists(_installer.GetFolderOf(_skill)), Is.False);
            Assert.That(Directory.Exists(other), Is.True);
        }

        [Test]
        public void Destination_DefaultsToSharedFolderInProject()
        {
            var destination = MakeDestination();

            Assert.That(destination.FullPath, Does.EndWith("/Project/.agents/skills"));
            Assert.That(destination.IsImportedByUnity, Is.False);
        }

        private AgentSkillDestination MakeDestination()
        {
            var stored = new Dictionary<string, string>();
            return new AgentSkillDestination(ProjectFolder,
                key => stored.TryGetValue(key, out string value) ? 
                    value : 
                    null,
                (key, value) => stored[key] = value);
        }

        private string ProjectFolder => Path.Combine(_tempFolder, "Project");

        [Test]
        public void Destination_LabelsHaveNoSlashes()
        {
            // Dropdowns would turn them into submenus
            Assert.That(AgentSkillDestination.PresetLabels, Has.None.Contains("/"));
        }

        [Test]
        public void Destination_RemembersChoicesUntilReset()
        {
            var destination = MakeDestination();
            destination.PresetLabel = AgentSkillDestination.PresetLabels[1];
            destination.BaseFolder = _tempFolder;
            Assert.That(destination.FullPath, Does.EndWith("/.claude/skills"));
            Assert.That(destination.FullPath, Does.Not.Contain("/Project/"));

            destination.ResetBaseFolder();
            Assert.That(destination.FullPath, Does.EndWith("/Project/.claude/skills"));
        }

        [TestCase("Assets/Skills", true)]
        [TestCase("Packages/Skills", true)]
        [TestCase("Assets/Skills~", false)]
        [TestCase("Assets/.skills", false)]
        [TestCase("Docs", false)]
        [TestCase("", false)]
        public void Destination_KnowsWhatUnityImports(string subfolder, bool expected)
        {
            var destination = MakeDestination();
            destination.PresetLabel = AgentSkillDestination.PresetLabels[2];
            destination.BaseFolder = Path.Combine(ProjectFolder, subfolder);

            Assert.That(destination.IsImportedByUnity, Is.EqualTo(expected));
        }
    }
}
