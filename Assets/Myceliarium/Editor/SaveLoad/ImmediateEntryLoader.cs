using AtMycelia.Myceliarium;
using System;
using UnityEngine;

namespace AtMycelia.Myceliarium
{
    /// <summary>
    /// For entries whose data comes from the AssetDatabase, which answers right away.
    /// The base loader runs its process as a coroutine, so the result would only arrive
    /// on the next editor update; with nothing to wait for, that would just leave the
    /// entry briefly unloaded.
    /// </summary>
    public abstract class ImmediateEntryLoader : ControlPanelEntryLoader
    {
        /// <summary>
        /// Returns the data. Raising an exception here counts as the loading failing.
        /// </summary>
        protected abstract object Read();

        public override void Load(EntryLoadRequest request)
        {
            try
            {
                request.Result = Read();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                request.ReportFailure();
                return;
            }

            // Outside of the try, since an exception in what the entry does with the data
            // isn't the loading failing
            request.ReportSuccess();
        }
    }
}
