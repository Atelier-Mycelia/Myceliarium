using UnityEngine.UIElements;

namespace AtMycelia.Myceliarium
{
    public sealed class MyceliariumSkillsTab : ControlPanelTab
    {
        public override string DisplayName => "AI Skills";
        public override string PathToUxml => "Editor/Uxml/MyceliariumSkillsTab";
        protected override StyleLength OverrideSubtabHeight { get; set; } = 50f;
    }
}
