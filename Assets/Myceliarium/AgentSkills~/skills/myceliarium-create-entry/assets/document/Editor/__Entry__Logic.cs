using System;
using AtMycelia.Myceliarium;

namespace __Namespace__.Editor
{
    /// <summary>
    /// Owns the content being edited (a copy of what's saved, until the user saves) and
    /// the undo history that goes with it. Knows nothing about the UI.
    /// </summary>
    public class __Entry__Logic : ControlPanelEntryLogic
    {
        protected override void AdoptState(object loadResult)
        {
            Content = loadResult is __Entry__Asset asset ?
                new __Item__(asset.Content) :
                new __Item__();
        }

        public __Item__ Content { get; private set; } = new __Item__();

        public override IUndoableCommand CreateEditCommand(FieldEdit edit)
        {
            if (!__Entry__Fields.TrySet(Content, edit.Field.name, edit.NewValue))
            {
                return null;
            }

            // The UI already shows the new value, so this command gets recorded rather
            // than executed. It runs when undoing and redoing.
            IUndoableCommand editCmd = edit.ToCommand(ApplyEdit);
            return editCmd;
        }

        private void ApplyEdit(FieldEdit edit, object value)
        {
            __Entry__Fields.TrySet(Content, edit.Field.name, value);
            ContentChangedByHistory();
        }

        public event Action ContentChangedByHistory = delegate { };
    }
}
