using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AtMycelia.Myceliarium.Tests
{
    public class ControlPanelEntryLoaderTests
    {
        [SetUp]
        public void SetUp()
        {
            _loader = new TestLoader();
            _outcomes = new List<string>();
            _request = new EntryLoadRequest(null,
                onComplete: completed => _outcomes.Add($"complete: {completed.Result}"),
                onFail: _ => _outcomes.Add("fail"));
        }

        private TestLoader _loader;
        private List<string> _outcomes;
        private EntryLoadRequest _request;

        [Test]
        public void LoadProcessSequence_ReportsSuccessWithTheResult_WithoutTheProcessDoingSo()
        {
            _loader.Process = SetResult;
            IEnumerator SetResult(EntryLoadRequest request)
            {
                request.Result = "data";
                yield break;
            }

            RunToTheEnd();

            Assert.That(_outcomes, Is.EqualTo(new[] { "complete: data" }));
        }

        private void RunToTheEnd()
        {
            var sequence = _loader.LoadProcessSequence(_request);
            while (sequence.MoveNext())
            {
            }
        }

        [Test]
        public void LoadProcessSequence_OnlyReportsOnceTheProcessIsDone()
        {
            _loader.Process = WaitThenSetResult;
            IEnumerator WaitThenSetResult(EntryLoadRequest request)
            {
                yield return null;
                request.Result = "late";
            }

            var sequence = _loader.LoadProcessSequence(_request);
            sequence.MoveNext();
            Assert.That(_outcomes, Is.Empty);

            while (sequence.MoveNext())
            {
            }
            Assert.That(_outcomes, Is.EqualTo(new[] { "complete: late" }));
        }

        [Test]
        public void LoadProcessSequence_RunsNestedCoroutines()
        {
            _loader.Process = Outer;
            IEnumerator Outer(EntryLoadRequest request)
            {
                yield return Inner(request);
            }
            IEnumerator Inner(EntryLoadRequest request)
            {
                yield return null;
                request.Result = "nested";
            }

            RunToTheEnd();

            Assert.That(_outcomes, Is.EqualTo(new[] { "complete: nested" }));
        }

        [Test]
        public void LoadProcessSequence_ProcessThrowsAfterYielding_ReportsFailureOnly()
        {
            _loader.Process = WaitThenThrow;
            IEnumerator WaitThenThrow(EntryLoadRequest request)
            {
                yield return null;
                throw new InvalidOperationException("Late");
            }
            LogAssert.Expect(LogType.Exception, new Regex("Late"));

            RunToTheEnd();

            Assert.That(_outcomes, Is.EqualTo(new[] { "fail" }));
        }

        [Test]
        public void LoadProcessSequence_ProcessIsNotAnIteratorAndThrows_ReportsFailureOnly()
        {
            _loader.Process = _ => throw new InvalidOperationException("Right away");
            LogAssert.Expect(LogType.Exception, new Regex("Right away"));

            RunToTheEnd();

            Assert.That(_outcomes, Is.EqualTo(new[] { "fail" }));
        }

        [Test]
        public void Request_OnlyTheFirstReportCounts()
        {
            _request.ReportFailure();
            _request.ReportSuccess();
            _request.ReportFailure();

            Assert.That(_outcomes, Is.EqualTo(new[] { "fail" }));
            Assert.That(_request.IsReported, Is.True);
        }

        [Test]
        public void Request_ReportsWithoutCallbacks_DoNotThrow()
        {
            Assert.DoesNotThrow(() => new EntryLoadRequest(null).ReportSuccess());
            Assert.DoesNotThrow(() => new EntryLoadRequest(null).ReportFailure());
        }

        private class TestLoader : ControlPanelEntryLoader
        {
            // CpEntryLoaderReg finds this class and makes an instance of it
            public TestLoader() { }

            public Func<EntryLoadRequest, IEnumerator> Process;

            protected override IEnumerator LoadProcess(EntryLoadRequest request)
            {
                return Process(request);
            }
        }
    }
}
