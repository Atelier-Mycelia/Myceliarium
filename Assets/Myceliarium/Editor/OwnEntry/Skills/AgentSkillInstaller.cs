using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace AtMycelia.Myceliarium
{
    /// <summary>
    /// Copies skills into a folder where AI agents look for them, and tells what state
    /// the copies are in. Never asks the user anything, so whoever calls this should
    /// check the status first: installing and removing both discard the user's changes.
    /// </summary>
    public sealed class AgentSkillInstaller
    {
        // Left in each installed skill's folder, listing what was installed there
        internal const string ManifestName = ".myceliarium-install";
        private const string ManifestHeader =
            "# Made by Myceliarium, to tell whether these files were changed since.";

        /// <param name="destination">The folder that holds the skills' own folders. Gets
        /// created when needed.</param>
        public AgentSkillInstaller(string destination)
        {
            if (string.IsNullOrWhiteSpace(destination))
            {
                throw new ArgumentException("Needs a folder.", nameof(destination));
            }
            _destination = destination;
        }

        private readonly string _destination;

        public AgentSkillStatus GetStatus(AgentSkill skill)
        {
            string folder = GetFolderOf(skill);
            if (!Directory.Exists(folder))
            {
                return AgentSkillStatus.NotInstalled;
            }

            var current = HashFilesIn(folder);
            if (current.Count == 0)
            {
                return AgentSkillStatus.NotInstalled;
            }

            string manifestPath = Path.Combine(folder, ManifestName);
            bool isAsInstalled = File.Exists(manifestPath) &&
                AreSame(current, ReadManifest(manifestPath));
            if (!isAsInstalled)
            {
                return AgentSkillStatus.Modified;
            }

            return AreSame(current, HashFilesIn(skill.SourceFolder)) ?
                AgentSkillStatus.UpToDate :
                AgentSkillStatus.UpdateAvailable;
        }

        public string GetFolderOf(AgentSkill skill)
        {
            return Path.Combine(_destination, skill.Name);
        }

        /// <returns>The hash of each file, by path relative to the folder. The manifest
        /// isn't included.</returns>
        private static Dictionary<string, string> HashFilesIn(string folder)
        {
            var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string file in GetFilesIn(folder))
            {
                string relativePath = GetRelativePath(folder, file);
                if (relativePath != ManifestName)
                {
                    hashes[relativePath] = Hash(file);
                }
            }
            return hashes;
        }

        private static string[] GetFilesIn(string folder)
        {
            return Directory.GetFiles(folder, "*", SearchOption.AllDirectories);
        }

        private static string GetRelativePath(string folder, string file)
        {
            return Path.GetRelativePath(folder, file).Replace('\\', '/');
        }

        /// <summary>
        /// Skips carriage returns, since Git may change the line endings when a team
        /// commits the skills, which shouldn't count as the user changing them.
        /// </summary>
        private static string Hash(string file)
        {
            byte[] withoutReturns = Array.FindAll(File.ReadAllBytes(file), b => b != '\r');
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(withoutReturns);
                return BitConverter.ToString(hash).Replace("-", string.Empty);
            }
        }

        private static Dictionary<string, string> ReadManifest(string path)
        {
            var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string line in File.ReadAllLines(path))
            {
                int separator = line.IndexOf(' ');
                bool isEntry = separator > 0 && !line.StartsWith("#", StringComparison.Ordinal);
                if (isEntry)
                {
                    hashes[line.Substring(separator + 1)] = line.Substring(0, separator);
                }
            }
            return hashes;
        }

        private static bool AreSame(Dictionary<string, string> first,
            Dictionary<string, string> second)
        {
            if (first.Count != second.Count)
            {
                return false;
            }

            foreach (var pair in first)
            {
                bool matches = second.TryGetValue(pair.Key, out string hash) &&
                    hash == pair.Value;
                if (!matches)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Also updates: whatever was in the skill's folder gets replaced.
        /// </summary>
        public void Install(AgentSkill skill)
        {
            Remove(skill);

            string folder = GetFolderOf(skill);
            foreach (string file in GetFilesIn(skill.SourceFolder))
            {
                string target = Path.Combine(folder, GetRelativePath(skill.SourceFolder, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                // Not File.Copy, since that would carry over a read-only flag, which
                // files in the package cache may have
                File.WriteAllBytes(target, File.ReadAllBytes(file));
            }

            // Last, so an install that got interrupted doesn't pass for a complete one
            WriteManifest(folder);
        }

        private static void WriteManifest(string folder)
        {
            var lines = new List<string> { ManifestHeader };
            foreach (var pair in HashFilesIn(folder))
            {
                lines.Add($"{pair.Value} {pair.Key}");
            }
            lines.Sort(StringComparer.Ordinal); // The header's # comes before any hash
            File.WriteAllLines(Path.Combine(folder, ManifestName), lines);
        }

        public void Remove(AgentSkill skill)
        {
            string folder = GetFolderOf(skill);
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }
}
