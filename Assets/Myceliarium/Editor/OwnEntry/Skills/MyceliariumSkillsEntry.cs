using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AtMycelia.Myceliarium
{
    /// <summary>
    /// Installs the skills that teach AI agents how to use Myceliarium. What the user does
    /// here takes effect right away, so there's nothing to save or undo.
    /// </summary>
    public sealed class MyceliariumSkillsEntry : ControlPanelEntry, IAtMyceliaControlPanelEntry
    {
        public override int SortingOrder => 1;
        public override bool IsTopLevel => false;
        public override string SortingName => "AI Skills";

        protected override Type SidebarTabType => typeof(MyceliariumSkillsTab);
        protected override Type SubwindowType => typeof(MyceliariumSkillsSubwindow);

        private const string DialogTitle = "Myceliarium AI Skills";

        protected override void SetSubs(bool wantsSubsActive)
        {
            base.SetSubs(wantsSubsActive);
            if (SkillsSubwindow == null) // Never initted
            {
                return;
            }

            if (wantsSubsActive)
            {
                SkillsSubwindow.AgentPicked += OnAgentPicked;
                SkillsSubwindow.ChooseFolderRequested += OnChooseFolderRequested;
                SkillsSubwindow.ResetFolderRequested += OnResetFolderRequested;
                SkillsSubwindow.InstallRequested += OnInstallRequested;
                SkillsSubwindow.RemoveRequested += OnRemoveRequested;
            }
            else
            {
                SkillsSubwindow.AgentPicked -= OnAgentPicked;
                SkillsSubwindow.ChooseFolderRequested -= OnChooseFolderRequested;
                SkillsSubwindow.ResetFolderRequested -= OnResetFolderRequested;
                SkillsSubwindow.InstallRequested -= OnInstallRequested;
                SkillsSubwindow.RemoveRequested -= OnRemoveRequested;
            }
        }

        private MyceliariumSkillsSubwindow SkillsSubwindow =>
            _subwindow as MyceliariumSkillsSubwindow;

        private void OnAgentPicked(string presetLabel)
        {
            _destination.PresetLabel = presetLabel;
            ShowCurrentState();
        }

        // Kept per project and per user, as it's about the user's own AI agent
        private readonly AgentSkillDestination _destination = new AgentSkillDestination(
            Path.GetDirectoryName(Application.dataPath),
            EditorUserSettings.GetConfigValue,
            EditorUserSettings.SetConfigValue);

        private void ShowCurrentState()
        {
            SkillsSubwindow.ShowDestination(_destination);
            SkillsSubwindow.ClearSkills();

            var installer = new AgentSkillInstaller(_destination.FullPath);
            foreach (var skill in AgentSkillCatalog.FindShipped())
            {
                SkillsSubwindow.AddSkill(skill, installer.GetStatus(skill));
            }
        }

        private void OnChooseFolderRequested()
        {
            string chosen = EditorUtility.OpenFolderPanel("Folder your AI agent works in",
                _destination.BaseFolder, string.Empty);
            if (string.IsNullOrEmpty(chosen)) // Cancelled
            {
                return;
            }

            _destination.BaseFolder = chosen;
            ShowCurrentState();
        }

        private void OnResetFolderRequested()
        {
            _destination.ResetBaseFolder();
            ShowCurrentState();
        }

        private void OnInstallRequested(AgentSkill skill)
        {
            ChangeInstalled(skill, "Replace", installer => installer.Install(skill));
        }

        private void ChangeInstalled(AgentSkill skill, string actionName,
            Action<AgentSkillInstaller> change)
        {
            var installer = new AgentSkillInstaller(_destination.FullPath);
            try
            {
                // Checked now instead of relying on what's shown, since the files may have
                // changed in the meantime
                bool wouldLoseChanges = installer.GetStatus(skill) == AgentSkillStatus.Modified;
                if (!wouldLoseChanges || ConfirmLosingChanges(installer.GetFolderOf(skill), actionName))
                {
                    change(installer);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog(DialogTitle,
                    $"Couldn't finish changing {skill.Name}:\n\n{ex.Message}", "OK");
            }

            ShowCurrentState();
        }

        private static bool ConfirmLosingChanges(string folder, string actionName)
        {
            return EditorUtility.DisplayDialog(DialogTitle,
                $"This folder has changes that Myceliarium didn't make:\n\n{folder}\n\n" +
                $"Everything in it will be lost.", actionName, "Cancel");
        }

        private void OnRemoveRequested(AgentSkill skill)
        {
            ChangeInstalled(skill, "Remove", installer => installer.Remove(skill));
        }

        protected override void OnLoadingDone()
        {
            base.OnLoadingDone();
            ShowCurrentState();
        }
    }
}
