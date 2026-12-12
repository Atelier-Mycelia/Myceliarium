using System;
using AtMycelia.Myceliarium;
using UnityEditor;

namespace __Namespace__.Editor
{
    public class __Panel__ControlPanel : ControlPanel
    {
        protected override string DisplayName => "__PanelDisplayName__";

        // The layout that ships with Myceliarium. To customize it, duplicate that uxml
        // into a Resources folder under another name, and point this to the copy.
        protected override string PathToUxml => "Editor/Uxml/ControlPanel";

        protected override Type EntrySuperType => typeof(I__Panel__Entry);
        protected override Type SaverSuperType => typeof(I__Panel__Saver);

        [MenuItem("Window/__PanelDisplayName__")]
        public static void BringUp()
        {
            GetWindow<__Panel__ControlPanel>();
        }
    }

    /// <summary>
    /// Marks the entries that belong to this panel.
    /// </summary>
    public interface I__Panel__Entry : IControlPanelEntry
    {
    }

    /// <summary>
    /// Marks the savers that belong to this panel.
    /// </summary>
    public interface I__Panel__Saver : IControlPanelEntrySaver
    {
    }
}
