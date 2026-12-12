using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AtMycelia.Myceliarium.Tests
{
    public class ImmediateEntryLoaderTests
    {
        [Test]
        public void Load_HasTheResultReady_ByTheTimeItCompletes_WithoutWaiting()
        {
            var loader = new TestLoader();
            object resultOnComplete = null;
            var request = new EntryLoadRequest(null, OnComplete);
            void OnComplete(EntryLoadRequest completed)
            {
                resultOnComplete = completed.Result;
            }

            loader.Load(request);

            Assert.That(resultOnComplete, Is.EqualTo(TestLoader.Data));
        }

        [Test]
        public void Load_ReadThrows_ReportsFailureOnly()
        {
            var loader = new TestLoader { ThrowWith = new InvalidOperationException("Nope") };
            var outcomes = new List<string>();
            var request = new EntryLoadRequest(null,
                onComplete: _ => outcomes.Add("complete"),
                onFail: _ => outcomes.Add("fail"));
            LogAssert.Expect(LogType.Exception, new Regex("Nope"));

            loader.Load(request);

            Assert.That(outcomes, Is.EqualTo(new[] { "fail" }));
        }

        private class TestLoader : ImmediateEntryLoader
        {
            public const string Data = "data";

            // CpEntryLoaderReg finds this class and makes an instance of it
            public TestLoader() { }

            public Exception ThrowWith;

            protected override object Read()
            {
                if (ThrowWith != null)
                {
                    throw ThrowWith;
                }
                return Data;
            }
        }
    }
}
