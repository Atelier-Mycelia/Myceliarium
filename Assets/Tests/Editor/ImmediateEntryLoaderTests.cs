using NUnit.Framework;

namespace AtMycelia.Myceliarium.Tests
{
    public class ImmediateEntryLoaderTests
    {
        [Test]
        public void Load_HasTheResultReady_ByTheTimeItCompletes_WithoutWaiting()
        {
            var loader = new TestLoader();
            object resultOnComplete = null;

            loader.Load(null, OnComplete);
            void OnComplete()
            {
                resultOnComplete = loader.GetLoadResult<object>();
            }

            Assert.That(resultOnComplete, Is.EqualTo(TestLoader.Data));
        }

        [Test]
        public void Load_WithoutACallback_DoesNotThrow()
        {
            var loader = new TestLoader();

            Assert.DoesNotThrow(() => loader.Load(null));
        }

        private class TestLoader : ImmediateEntryLoader
        {
            public const string Data = "data";

            // CpEntryLoaderReg finds this class and makes an instance of it
            public TestLoader() { }

            protected override object Read() => Data;
        }
    }
}
