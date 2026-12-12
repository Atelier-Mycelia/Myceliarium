using System;
using UnityEngine.UIElements;

namespace AtMycelia.Myceliarium
{
    /// <summary>
    /// Lets the user pick where the skills go, and install or remove each. Only shows
    /// things and reports clicks; the entry does the actual work.
    /// </summary>
    public sealed class MyceliariumSkillsSubwindow : ControlPanelSubwindow
    {
        public override string PathToUxml => "Editor/Uxml/MyceliariumSkillsSubwindow";

        protected override void RegisterVisualElements()
        {
            _agentDropdown = Root.Q<DropdownField>("AgentDropdown");
            _baseFolderLabel = Root.Q<Label>("BaseFolderLabel");
            _chooseButton = Root.Q<Button>("ChooseFolderButton");
            _resetButton = Root.Q<Button>("ResetFolderButton");
            _destinationLabel = Root.Q<Label>("DestinationLabel");
            _warningLabel = Root.Q<Label>("WarningLabel");
            _skillHolder = Root.Q<VisualElement>("SkillHolder");
        }

        private DropdownField _agentDropdown;
        private Label _baseFolderLabel, _destinationLabel, _warningLabel;
        private Button _chooseButton, _resetButton;
        private VisualElement _skillHolder;

        protected override void ConfigureVisualElements()
        {
            _agentDropdown.choices = AgentSkillDestination.PresetLabels;
        }

        protected override void SetSubs(bool wantsSubsActive)
        {
            base.SetSubs(wantsSubsActive);
            if (wantsSubsActive)
            {
                _agentDropdown.RegisterValueChangedCallback(OnAgentPicked);
                _chooseButton.clicked += OnChooseClicked;
                _resetButton.clicked += OnResetClicked;
            }
            else
            {
                _agentDropdown.UnregisterValueChangedCallback(OnAgentPicked);
                _chooseButton.clicked -= OnChooseClicked;
                _resetButton.clicked -= OnResetClicked;
            }
        }

        private void OnAgentPicked(ChangeEvent<string> evt)
        {
            AgentPicked(evt.newValue);
        }

        public event Action<string> AgentPicked = delegate { };

        private void OnChooseClicked()
        {
            ChooseFolderRequested();
        }

        public event Action ChooseFolderRequested = delegate { };

        private void OnResetClicked()
        {
            ResetFolderRequested();
        }

        public event Action ResetFolderRequested = delegate { };

        public void ShowDestination(AgentSkillDestination destination)
        {
            _agentDropdown.SetValueWithoutNotify(destination.PresetLabel);
            _baseFolderLabel.text = destination.BaseFolder;
            _destinationLabel.text = $"Skills go to: {destination.FullPath}";

            bool canInstall = !destination.IsImportedByUnity;
            _warningLabel.style.display = canInstall ?
                DisplayStyle.None :
                DisplayStyle.Flex;
            _skillHolder.SetEnabled(canInstall);
        }

        public void ClearSkills()
        {
            _skillHolder.Clear();
        }

        public void AddSkill(AgentSkill skill, AgentSkillStatus status)
        {
            var row = new AgentSkillRow(skill, status);
            row.InstallClicked += toInstall => InstallRequested(toInstall);
            row.RemoveClicked += toRemove => RemoveRequested(toRemove);
            _skillHolder.Add(row);
        }

        public event Action<AgentSkill> InstallRequested = delegate { };
        public event Action<AgentSkill> RemoveRequested = delegate { };
    }
}
