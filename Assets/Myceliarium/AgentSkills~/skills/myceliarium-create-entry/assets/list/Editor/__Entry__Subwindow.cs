using System;
using System.Collections;
using System.Collections.Generic;
using AtMycelia.Myceliarium;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace __Namespace__.Editor
{
    /// <summary>
    /// A list of items to pick from, next to the fields of the picked one. Only shows
    /// what it's given and reports what the user did; the items belong to the logic.
    /// </summary>
    public class __Entry__Subwindow : ControlPanelSubwindow
    {
        public override string PathToUxml => "__Entry__Editor/__Entry__Subwindow";
        private const float ListItemHeight = 28f;

        protected override void RegisterVisualElements()
        {
            _listView = Root.Q<ListView>("ItemList");
            _detailHolder = Root.Q<VisualElement>("DetailHolder");
            _addButton = Root.Q<Button>("AddButton");
            _deleteButton = Root.Q<Button>("DeleteButton");
        }

        private ListView _listView;
        private VisualElement _detailHolder;
        private Button _addButton, _deleteButton;

        protected override void ConfigureVisualElements()
        {
            _listView.selectionType = SelectionType.Single;
            _listView.fixedItemHeight = ListItemHeight;
            _listView.makeItem = MakeListLabel;
            _listView.bindItem = BindListLabel;

            _detailHolder.Q<ObjectField>("IconField").objectType = typeof(Sprite);
        }

        private VisualElement MakeListLabel()
        {
            var label = new Label();
            label.AddToClassList("item-label");
            return label;
        }

        private void BindListLabel(VisualElement element, int index)
        {
            string itemName = _items[index].displayName;
            ((Label)element).text = string.IsNullOrWhiteSpace(itemName) ?
                "(Unnamed)" :
                itemName;
        }

        private IReadOnlyList<__Item__> _items = new List<__Item__>();

        protected override void SetSubs(bool wantsSubsActive)
        {
            base.SetSubs(wantsSubsActive);
            if (wantsSubsActive)
            {
                _listView.selectedIndicesChanged += OnListSelectionChanged;
                _addButton.clicked += OnAddClicked;
                _deleteButton.clicked += OnDeleteClicked;
            }
            else
            {
                _listView.selectedIndicesChanged -= OnListSelectionChanged;
                _addButton.clicked -= OnAddClicked;
                _deleteButton.clicked -= OnDeleteClicked;
            }
        }

        private void OnListSelectionChanged(IEnumerable<int> selectedIndices)
        {
            // A field may still be mid-edit. That has to be settled while the fields
            // still show the item it was made to.
            CommitPendingEdits();
            _lastIndex = Mathf.Max(_listView.selectedIndex, 0);
            ShowInFields(_listView.selectedIndex);
        }

        private int _lastIndex = 0;

        private void ShowInFields(int index)
        {
            bool isValid = index >= 0 && index < _items.Count;
            _shownItem = isValid ?
                _items[index] :
                null;

            _detailHolder.SetEnabled(isValid);
            _deleteButton.SetEnabled(isValid);

            var toShow = _shownItem ?? new __Item__();
            foreach (string fieldName in __Entry__Fields.Names)
            {
                var field = _detailHolder.Q(fieldName);
                var value = __Entry__Fields.Get(toShow, fieldName);
                UitkFieldValues.SetWithoutNotify(field, value);
            }
        }

        private __Item__ _shownItem;

        private void OnAddClicked()
        {
            CommitPendingEdits(); // So the edit comes before the add in the history
            AddRequested();
        }

        public event Action AddRequested = delegate { };

        private void OnDeleteClicked()
        {
            CommitPendingEdits();
            if (_shownItem != null)
            {
                DeleteRequested(_shownItem);
            }
        }

        public event Action<__Item__> DeleteRequested = delegate { };

        /// <summary>
        /// Tells undo which item a field was editing, even if another gets picked later.
        /// </summary>
        protected override object GetEditContext(VisualElement field)
        {
            return _shownItem;
        }

        /// <param name="toSelect">If null, whatever position was selected stays so.</param>
        public void ShowItems(IReadOnlyList<__Item__> items, __Item__ toSelect = null)
        {
            _items = items;
            _listView.itemsSource = (IList)items;

            int index = toSelect != null ?
                _listView.itemsSource.IndexOf(toSelect) :
                Mathf.Min(_lastIndex, items.Count - 1);
            Select(index);
        }

        private void Select(int index)
        {
            _lastIndex = Mathf.Max(index, 0);
            var selection = index >= 0 ?
                new[] { index } :
                Array.Empty<int>();
            _listView.SetSelectionWithoutNotify(selection);
            _listView.RefreshItems();
            ShowInFields(index);
        }

        /// <summary>
        /// Selects the item and shows its current values.
        /// </summary>
        public void ShowItem(__Item__ item)
        {
            int index = _listView.itemsSource.IndexOf(item);
            Select(index);
        }

        public void RefreshList()
        {
            _listView.RefreshItems();
        }
    }
}
