using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace AtMycelia.Myceliarium
{
    /// <summary>
    /// Shows one skill and its status, with buttons to install and remove it.
    /// </summary>
    public sealed class AgentSkillRow : VisualElement
    {
        private const string PathToUxml = "Editor/Uxml/MyceliariumSkillRow";

        public AgentSkillRow(AgentSkill skill, AgentSkillStatus status)
        {
            Resources.Load<VisualTreeAsset>(PathToUxml).CloneTree(this);
            this.Q<Label>("NameLabel").text = skill.Name;
            this.Q<Label>("SummaryLabel").text = skill.Summary;
            this.Q<Label>("StatusLabel").text = GetStatusText(status);

            var installButton = this.Q<Button>("InstallButton");
            installButton.text = GetInstallText(status);
            installButton.SetEnabled(status != AgentSkillStatus.UpToDate);
            installButton.clicked += () => InstallClicked(skill);

            var removeButton = this.Q<Button>("RemoveButton");
            removeButton.SetEnabled(status != AgentSkillStatus.NotInstalled);
            removeButton.clicked += () => RemoveClicked(skill);
        }

        private static string GetStatusText(AgentSkillStatus status)
        {
            switch (status)
            {
                case AgentSkillStatus.NotInstalled:
                    return "Not installed";
                case AgentSkillStatus.UpToDate:
                    return "Installed, up to date";
                case AgentSkillStatus.UpdateAvailable:
                    return "Update available";
                default:
                    return "Installed, but has changes that aren't ours";
            }
        }

        private static string GetInstallText(AgentSkillStatus status)
        {
            switch (status)
            {
                case AgentSkillStatus.UpdateAvailable:
                    return "Update";
                case AgentSkillStatus.Modified:
                    return "Replace";
                default:
                    return "Install";
            }
        }

        public event Action<AgentSkill> InstallClicked = delegate { };
        public event Action<AgentSkill> RemoveClicked = delegate { };
    }
}
