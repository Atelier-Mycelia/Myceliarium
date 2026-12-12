using System.Collections;
using AtMycelia;
using AtMycelia.Myceliarium;

namespace __Namespace__.Editor
{
    public class __Entry__Saver : ControlPanelEntrySaver, I__Panel__Saver
    {
        public override bool IsCompatibleWith(IControlPanelEntry toSaveFor)
        {
            return toSaveFor is __Entry__Entry;
        }

        protected override IEnumerator SaveProcess(EntrySaveRequest request)
        {
            var entry = (__Entry__Entry)request.Entry;
            entry.Logic.CommitPendingEdits(); // In case a field still has focus

            var asset = __Entry__Loader.FindOrCreateAsset();
            asset.ReplaceContent(entry.WorkingContent);
            asset.MarkDirtyAndSave();
            yield break;
        }
    }
}
