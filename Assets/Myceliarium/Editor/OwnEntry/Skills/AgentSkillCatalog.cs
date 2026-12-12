using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Compilation;

namespace AtMycelia.Myceliarium
{
    /// <summary>
    /// Finds the skills that ship with this package.
    /// </summary>
    public static class AgentSkillCatalog
    {
        // Relative to the package's root. The ~ keeps Unity from importing the folder, so
        // the templates in it don't get compiled.
        private const string SkillsFolder = "AgentSkills~/skills";
        private const string EditorAssemblyName = "AtMycelia.Myceliarium.Editor";
        private const string SkillFileName = "SKILL.md";
        private const string SummaryKey = "summary:";

        public static IReadOnlyList<AgentSkill> FindShipped()
        {
            // Works both for the installed package and for our own repo, where it's
            // under Assets instead
            string asmdefPath = CompilationPipeline
                .GetAssemblyDefinitionFilePathFromAssemblyName(EditorAssemblyName);
            string editorFolder = Path.GetDirectoryName(FileUtil.GetPhysicalPath(asmdefPath));
            string packageRoot = Path.GetDirectoryName(Path.GetFullPath(editorFolder));
            return FindIn(Path.Combine(packageRoot, SkillsFolder));
        }

        /// <summary>
        /// Every direct subfolder with a skill file counts as a skill.
        /// </summary>
        public static IReadOnlyList<AgentSkill> FindIn(string folder)
        {
            var found = new List<AgentSkill>();
            if (!Directory.Exists(folder))
            {
                return found;
            }

            string[] subfolders = Directory.GetDirectories(folder);
            Array.Sort(subfolders, StringComparer.Ordinal);
            foreach (string subfolder in subfolders)
            {
                string skillFile = Path.Combine(subfolder, SkillFileName);
                if (File.Exists(skillFile))
                {
                    string name = Path.GetFileName(subfolder);
                    string summary = ReadSummary(File.ReadLines(skillFile));
                    found.Add(new AgentSkill(name, summary, subfolder));
                }
            }
            return found;
        }

        /// <summary>
        /// Looks for the summary between the --- lines at the top of the skill file.
        /// Empty if there isn't one.
        /// </summary>
        internal static string ReadSummary(IEnumerable<string> lines)
        {
            int separatorsSeen = 0;
            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (trimmed == "---")
                {
                    separatorsSeen++;
                }
                else if (trimmed.StartsWith(SummaryKey, StringComparison.Ordinal))
                {
                    return trimmed.Substring(SummaryKey.Length).Trim();
                }

                if (separatorsSeen == 2)
                {
                    break;
                }
            }
            return string.Empty;
        }
    }
}
