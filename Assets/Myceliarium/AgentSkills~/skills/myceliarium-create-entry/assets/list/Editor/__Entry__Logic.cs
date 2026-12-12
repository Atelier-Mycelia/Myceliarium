using System;
using System.Collections.Generic;
using AtMycelia.Myceliarium;

namespace __Namespace__.Editor
{
    /// <summary>
    /// Owns the items being edited (copies of the saved ones, until the user saves) and
    /// the undo history that goes with them. Knows nothing about the UI.
    /// </summary>
    public class __Entry__Logic : ControlPanelEntryLogic
    {
        protected override void AdoptState(object loadResult)
        {
            _items.Clear();
            if (loadResult is __Entry__Asset asset)
            {
                foreach (var item in asset.Items)
                {
                    var copy = new __Item__(item);
                    _items.Add(copy);
                }
            }
        }

        private readonly List<__Item__> _items = new List<__Item__>();
        public IReadOnlyList<__Item__> Items => _items;

        public void AddItem()
        {
            var newItem = new __Item__(); // Made out here so redoing brings back this same one
            var additionCmd = new DelegateCommand(ExecAddition, UndoAddition);

            void ExecAddition()
            {
                _items.Add(newItem);
                ItemsChanged(newItem);
            }

            void UndoAddition()
            {
                _items.Remove(newItem);
                ItemsChanged(null);
            }

            History.Push(additionCmd);
        }

        /// <summary>
        /// Raised when items were added or removed. The argument is the one worth showing
        /// afterwards, or null if there isn't one in particular.
        /// </summary>
        public event Action<__Item__> ItemsChanged = delegate { };

        public void DeleteItem(__Item__ item)
        {
            int index = _items.IndexOf(item);
            if (index < 0)
            {
                return;
            }

            var deletionCmd = new DelegateCommand(ExecDeletion, UndoDeletion);

            void ExecDeletion()
            {
                _items.RemoveAt(index);
                ItemsChanged(null);
            }

            void UndoDeletion()
            {
                _items.Insert(index, item);
                ItemsChanged(item);
            }

            History.Push(deletionCmd);
        }

        public override IUndoableCommand CreateEditCommand(FieldEdit edit)
        {
            bool isOurs = edit.Context is __Item__ item &&
                __Entry__Fields.TrySet(item, edit.Field.name, edit.NewValue);
            if (!isOurs)
            {
                return null;
            }

            // The UI already shows the new value, so this command gets recorded rather
            // than executed. It runs when undoing and redoing.
            IUndoableCommand editCmd = edit.ToCommand(ApplyEdit);
            ItemEdited();
            return editCmd;
        }

        /// <summary>
        /// Raised when the user edited one of the items' fields.
        /// </summary>
        public event Action ItemEdited = delegate { };

        private void ApplyEdit(FieldEdit edit, object value)
        {
            var item = (__Item__)edit.Context;
            __Entry__Fields.TrySet(item, edit.Field.name, value);
            ItemChangedByHistory(item);
        }

        /// <summary>
        /// Raised when undoing or redoing changed one of the item's fields.
        /// </summary>
        public event Action<__Item__> ItemChangedByHistory = delegate { };
    }
}
