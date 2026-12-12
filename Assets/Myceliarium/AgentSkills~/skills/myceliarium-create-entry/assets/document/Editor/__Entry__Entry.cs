using System;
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
            if (ContentLogic == null) // Never initted
            {
                return;
            }

            if (wantsSubsActive)
            {
                ContentLogic.ContentChangedByHistory += ShowWorkingContent;
            }
            else
            {
                ContentLogic.ContentChangedByHistory -= ShowWorkingContent;
            }
        }

        private __Entry__Logic ContentLogic => Logic as __Entry__Logic;

        private void ShowWorkingContent()
        {
            ContentSubwindow.ShowContent(WorkingContent);
        }

        private __Entry__Subwindow ContentSubwindow => _subwindow as __Entry__Subwindow;

        /// <summary>
        /// The content as the user has it right now, saved or not.
        /// </summary>
        public __Item__ WorkingContent => ContentLogic.Content;

        protected override void OnLoadingDone()
        {
            base.OnLoadingDone(); // Loads the logic and shows the subwindow
            ShowWorkingContent();
        }
    }
}
