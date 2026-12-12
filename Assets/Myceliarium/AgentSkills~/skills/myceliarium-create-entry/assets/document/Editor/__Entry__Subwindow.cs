using AtMycelia.Myceliarium;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace __Namespace__.Editor
{
    /// <summary>
    /// Only shows the content it's given; the content itself belongs to the logic.
    /// Edits are reported by the base class's edit trackers.
    /// </summary>
    public class __Entry__Subwindow : ControlPanelSubwindow
    {
        public override string PathToUxml => "__Entry__Editor/__Entry__Subwindow";

        protected override void RegisterVisualElements()
        {
            _iconField = Root.Q<ObjectField>("IconField");
        }

        private ObjectField _iconField;

        protected override void ConfigureVisualElements()
        {
            _iconField.objectType = typeof(Sprite);
        }

        public void ShowContent(__Item__ content)
        {
            foreach (string fieldName in __Entry__Fields.Names)
            {
                var field = Root.Q(fieldName);
                var value = __Entry__Fields.Get(content, fieldName);
                UitkFieldValues.SetWithoutNotify(field, value);
            }
        }
    }
}
