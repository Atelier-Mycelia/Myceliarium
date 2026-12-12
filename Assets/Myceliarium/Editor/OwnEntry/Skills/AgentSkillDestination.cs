using System;
using System.Collections.Generic;
using System.IO;

namespace AtMycelia.Myceliarium
{
    /// <summary>
    /// Where the skills get installed: the folder a kind of AI agent looks in, within a
    /// base folder (the project's, unless the user picks another). Where the choice is
    /// kept comes in through the constructor, so this can be tested without the editor.
    /// </summary>
    public sealed class AgentSkillDestination
    {
        // To support an agent that looks elsewhere, add it here. The first is the default.
        // No slashes in the labels: dropdowns turn what comes after one into a submenu.
        private static readonly Preset[] _presets =
        {
            new Preset("Most AI agents", ".agents/skills"),
            new Preset("Claude Code", ".claude/skills"),
            new Preset("Other (right in the folder below)", string.Empty),
        };

        private const string PresetKey = "AtMycelia.Myceliarium.SkillPreset";
        private const string BaseFolderKey = "AtMycelia.Myceliarium.SkillBaseFolder";

        private sealed class Preset
        {
            public Preset(string label, string subfolder)
            {
                Label = label;
                Subfolder = subfolder;
            }

            public string Label { get; }
            public string Subfolder { get; }
        }

        /// <param name="projectFolder">The one with Assets in it.</param>
        /// <param name="read">Returns what was last written for the key (null or empty if
        /// nothing).</param>
        /// <param name="write">Stores the value for the key.</param>
        public AgentSkillDestination(string projectFolder, Func<string, string> read,
            Action<string, string> write)
        {
            _projectFolder = Normalize(projectFolder);
            _read = read ?? throw new ArgumentNullException(nameof(read));
            _write = write ?? throw new ArgumentNullException(nameof(write));
        }

        private static string Normalize(string path)
        {
            return Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');
        }

        private readonly string _projectFolder;
        private readonly Func<string, string> _read;
        private readonly Action<string, string> _write;

        public static List<string> PresetLabels
        {
            get
            {
                var labels = new List<string>();
                foreach (var preset in _presets)
                {
                    labels.Add(preset.Label);
                }
                return labels;
            }
        }

        public string PresetLabel
        {
            get => CurrentPreset.Label;
            set => _write(PresetKey, value);
        }

        private Preset CurrentPreset
        {
            get
            {
                string label = _read(PresetKey);
                return Array.Find(_presets, preset => preset.Label == label) ?? _presets[0];
            }
        }

        public string BaseFolder
        {
            get
            {
                string chosen = _read(BaseFolderKey);
                return string.IsNullOrEmpty(chosen) ?
                    _projectFolder :
                    chosen;
            }
            set => _write(BaseFolderKey, Normalize(value));
        }

        public void ResetBaseFolder()
        {
            _write(BaseFolderKey, string.Empty);
        }

        /// <summary>
        /// The folder to install to.
        /// </summary>
        public string FullPath => Normalize(Path.Combine(BaseFolder, CurrentPreset.Subfolder));

        /// <summary>
        /// Whether Unity would import what's put there. That would compile the skills'
        /// templates as if they were the project's own code.
        /// </summary>
        public bool IsImportedByUnity
        {
            get
            {
                string fullPath = FullPath;
                string projectPrefix = _projectFolder + "/";
                if (!fullPath.StartsWith(projectPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                string[] folders = fullPath.Substring(projectPrefix.Length).Split('/');
                bool inImportedRoot =
                    folders[0].Equals("Assets", StringComparison.OrdinalIgnoreCase) ||
                    folders[0].Equals("Packages", StringComparison.OrdinalIgnoreCase);
                return inImportedRoot && !Array.Exists(folders, IsIgnoredByUnity);
            }
        }

        private static bool IsIgnoredByUnity(string folderName)
        {
            return folderName.StartsWith(".", StringComparison.Ordinal) ||
                folderName.EndsWith("~", StringComparison.Ordinal);
        }
    }
}
