namespace AtMycelia.Myceliarium
{
    /// <summary>
    /// A skill (instructions and templates for AI agents, in the open Agent Skills
    /// format) that ships with this package.
    /// </summary>
    public sealed class AgentSkill
    {
        public AgentSkill(string name, string summary, string sourceFolder)
        {
            Name = name;
            Summary = summary;
            SourceFolder = sourceFolder;
        }

        /// <summary>
        /// Also the name of its folder, which the format requires.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// For people to read, unlike the description in the skill's file, which is
        /// there to tell agents when to use it.
        /// </summary>
        public string Summary { get; }

        public string SourceFolder { get; }
    }

    public enum AgentSkillStatus
    {
        NotInstalled,
        UpToDate,
        UpdateAvailable,

        /// <summary>
        /// What's in the folder isn't what was installed there: the user changed it, or
        /// it was never installed by us to begin with.
        /// </summary>
        Modified,
    }
}
