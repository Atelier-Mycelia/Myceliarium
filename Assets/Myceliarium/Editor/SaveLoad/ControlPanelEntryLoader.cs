using System;
using System.Collections;
using UnityEngine;

namespace AtMycelia.Myceliarium
{
    /// <summary>
    /// For entries whose data takes a while to get. If yours is available right away (as
    /// with assets), ImmediateEntryLoader is simpler.
    /// </summary>
    public abstract class ControlPanelEntryLoader : IControlPanelEntryLoader
    {
        public virtual void Load(EntryLoadRequest request)
        {
            var coroutine = LoadProcessSequence(request);
            EditorCoroutineUtility.StartCoroutine(coroutine, this);
        }

        /// <summary>
        /// Ends by reporting the request as a success or a failure, whatever happens in
        /// the process.
        /// </summary>
        internal IEnumerator LoadProcessSequence(EntryLoadRequest request)
        {
            Exception error = null;
            void OnError(Exception thrown)
            {
                error = thrown;
            }

            var guarded = CoroutineGuard.Run(RunLoadProcess(request), OnError);
            while (guarded.MoveNext())
            {
                yield return guarded.Current;
            }

            if (error != null)
            {
                Debug.LogException(error);
                request.ReportFailure();
                yield break;
            }

            request.ReportSuccess();
        }

        // So that the guard also covers a LoadProcess that isn't an iterator, which would
        // throw as soon as it's called
        private IEnumerator RunLoadProcess(EntryLoadRequest request)
        {
            yield return LoadProcess(request);
        }

        /// <summary>
        /// The one method subclasses override: getting the data, and putting it in the
        /// request's Result. Raising an exception here counts as the loading failing.
        /// Reporting the outcome is taken care of afterwards, so don't do that here.
        ///
        /// Yield null to wait for the next editor update, or another coroutine to wait for
        /// that to finish.
        /// </summary>
        protected virtual IEnumerator LoadProcess(EntryLoadRequest request)
        {
            yield break;
        }
    }

    public interface IControlPanelEntryLoader
    {
        /// <summary>
        /// Loads the data for the request's entry. Exactly one of the request's outcome
        /// reports (ReportSuccess or ReportFailure) has to come out of this, sooner or
        /// later.
        /// </summary>
        void Load(EntryLoadRequest request);
    }

    /// <summary>
    /// One go at loading an entry's data: the result, and how the outcome gets reported
    /// back to whoever asked for it. Meant to be made per load (never reused), and reports
    /// at most once.
    /// </summary>
    public sealed class EntryLoadRequest
    {
        /// <param name="onComplete">Called if the data was loaded.</param>
        /// <param name="onFail">Called if it couldn't be.</param>
        public EntryLoadRequest(IControlPanelEntry entry,
            Action<EntryLoadRequest> onComplete = null,
            Action<EntryLoadRequest> onFail = null)
        {
            Entry = entry;
            _onComplete = onComplete;
            _onFail = onFail;
        }

        public IControlPanelEntry Entry { get; }

        private readonly Action<EntryLoadRequest> _onComplete;
        private readonly Action<EntryLoadRequest> _onFail;

        /// <summary>
        /// What was loaded, for the entry's logic to adopt. Set this before reporting a
        /// success. Can stay null if the entry has no data.
        /// </summary>
        public object Result { get; set; }

        public void ReportSuccess()
        {
            if (TryMarkReported())
            {
                _onComplete?.Invoke(this);
            }
        }

        private bool TryMarkReported()
        {
            if (IsReported)
            {
                return false;
            }

            IsReported = true;
            return true;
        }

        public bool IsReported { get; private set; }

        public void ReportFailure()
        {
            if (TryMarkReported())
            {
                _onFail?.Invoke(this);
            }
        }
    }

    public class DefaultControlPanelEntryLoader : ControlPanelEntryLoader
    {
    }

}
