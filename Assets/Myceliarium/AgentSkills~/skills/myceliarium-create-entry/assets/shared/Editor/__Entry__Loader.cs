using System;
using System.Collections;
using AtMycelia;
using AtMycelia.Myceliarium;

namespace __Namespace__.Editor
{
    public class __Entry__Loader : ControlPanelEntryLoader
    {
        // Under Assets/Resources, so the game can load it at runtime too
        private const string ResourcesFolder = "__Entry__";
        private const string AssetName = "__Entry__Asset";

        protected override IEnumerator LoadProcess(IControlPanelEntry toLoadFor,
            Action onComplete = null)
        {
            _loadResult = FindOrCreateAsset();
            onComplete?.Invoke();
            yield break;
        }

        public static __Entry__Asset FindOrCreateAsset()
        {
            return SOUtils.EnsureSOExists<__Entry__Asset>(ResourcesFolder, AssetName);
        }
    }
}
