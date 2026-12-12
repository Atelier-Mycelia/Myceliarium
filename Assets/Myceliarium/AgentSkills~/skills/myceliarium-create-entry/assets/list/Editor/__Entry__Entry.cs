using System;
using System.Collections.Generic;
using AtMycelia.Myceliarium;

namespace __Namespace__.Editor
{
    public class __Entry__Entry : ControlPanelEntry, I__Panel__Entry
    {
        public override string SortingName => "__DisplayName__";
        public override bool IsTopLevel => true;

        protected override Type SidebarTabType => typeof(__Entry__Tab);
        protected override Type SubwindowType => typeof(__Entry__Subwindow);
        protected override Type LoaderType => typeof(__Entry__Loader);
        protected override Type LogicType => typeof(__Entry__Logic);

        protected override void SetSubs(bool wantsSubsActive)
        {
            base.SetSubs(wantsSubsActive);
            bool neverInitted = ItemsLogic == null || ItemsSubwindow == null;
            if (neverInitted)
            {
                return;
            }

            if (wantsSubsActive)
            {
                ItemsSubwindow.AddRequested += ItemsLogic.AddItem;
                ItemsSubwindow.DeleteRequested += ItemsLogic.DeleteItem;
                ItemsLogic.ItemsChanged += OnItemsChanged;
                ItemsLogic.ItemEdited += ItemsSubwindow.RefreshList;
                ItemsLogic.ItemChangedByHistory += ItemsSubwindow.ShowItem;
            }
            else
            {
                ItemsSubwindow.AddRequested -= ItemsLogic.AddItem;
                ItemsSubwindow.DeleteRequested -= ItemsLogic.DeleteItem;
                ItemsLogic.ItemsChanged -= OnItemsChanged;
                ItemsLogic.ItemEdited -= ItemsSubwindow.RefreshList;
                ItemsLogic.ItemChangedByHistory -= ItemsSubwindow.ShowItem;
            }
        }

        private __Entry__Logic ItemsLogic => Logic as __Entry__Logic;
        private __Entry__Subwindow ItemsSubwindow => _subwindow as __Entry__Subwindow;

        private void OnItemsChanged(__Item__ toSelect)
        {
            ItemsSubwindow.ShowItems(ItemsLogic.Items, toSelect);
        }

        protected override void OnLoadingDone()
        {
            base.OnLoadingDone(); // Loads the logic and shows the subwindow
            ItemsSubwindow.ShowItems(ItemsLogic.Items);
        }

        /// <summary>
        /// The items as the user has them right now, saved or not.
        /// </summary>
        public IReadOnlyList<__Item__> WorkingItems => ItemsLogic.Items;
    }
}
