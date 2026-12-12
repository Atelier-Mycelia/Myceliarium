using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AtMycelia.Myceliarium.Tests
{
    /// <summary>
    /// What an entry does with the outcome of a load, especially one that takes long enough
    /// for other things to happen in the meantime.
    /// </summary>
    public class EntryLoadingTests
    {
        [SetUp]
        public void SetUp()
        {
            _requests.Clear();
            _entry = new SlowEntry();
            _entry.Init();
        }

        // In the order they were made, for the tests to finish whenever they want
        private static readonly List<EntryLoadRequest> _requests = new List<EntryLoadRequest>();
        private SlowEntry _entry;

        [TearDown]
        public void TearDown()
        {
            _entry.Dispose();
        }

        [Test]
        public void Select_ShowsTheSubwindow_OnceTheDataIsLoaded()
        {
            _entry.Select();
            Assert.That(_entry.IsLoaded, Is.False);
            Assert.That(_entry.Subwindow.IsVisible, Is.False);

            Succeed(_requests[0], "data");

            Assert.That(_entry.IsLoaded, Is.True);
            Assert.That(_entry.State, Is.EqualTo("data"));
            Assert.That(_entry.Subwindow.IsVisible, Is.True);
        }

        private static void Succeed(EntryLoadRequest request, object result)
        {
            request.Result = result;
            request.ReportSuccess();
        }

        [Test]
        public void DeselectedWhileLoading_LoadsButStaysHidden()
        {
            _entry.Select();
            _entry.Deselect();

            Succeed(_requests[0], "data");

            Assert.That(_entry.State, Is.EqualTo("data"));
            Assert.That(_entry.Subwindow.IsVisible, Is.False);
        }

        [Test]
        public void SelectedAgainWhileLoading_WaitsForTheSameLoad()
        {
            _entry.Select();
            _entry.Deselect();
            _entry.Select();
            Assert.That(_requests.Count, Is.EqualTo(1));

            Succeed(_requests[0], "data");

            Assert.That(_entry.Subwindow.IsVisible, Is.True);
        }

        [Test]
        public void SelectedAgainAfterLoading_LoadsAgain()
        {
            _entry.Select();
            Succeed(_requests[0], "old");
            _entry.Deselect();

            _entry.Select();
            Succeed(_requests[1], "new");

            Assert.That(_entry.State, Is.EqualTo("new"));
        }

        [Test]
        public void ReinittedWhileLoading_IgnoresTheOldLoad()
        {
            _entry.Select();
            _entry.Init(forceReinit: true);

            Succeed(_requests[0], "old");
            Assert.That(_entry.IsLoaded, Is.False);

            _entry.Select();
            Succeed(_requests[1], "new");
            Assert.That(_entry.State, Is.EqualTo("new"));
        }

        [Test]
        public void OldLoadFinishingDuringTheNewOne_DoesNotCutItShort()
        {
            _entry.Select();
            _entry.Init(forceReinit: true);
            _entry.Select();

            Succeed(_requests[0], "old");
            Assert.That(_entry.IsLoaded, Is.False);

            Succeed(_requests[1], "new");
            Assert.That(_entry.State, Is.EqualTo("new"));
        }

        [Test]
        public void DisposedWhileLoading_DoesNotThrow()
        {
            _entry.Select();
            _entry.Dispose();

            Assert.DoesNotThrow(() => Succeed(_requests[0], "data"));
            Assert.That(_entry.IsLoaded, Is.False);
        }

        [Test]
        public void EditedWhileLoading_KeepsTheEdits()
        {
            LoadThenStartAnotherLoad();
            _entry.Logic.History.Record(new DelegateCommand(() => { }, () => { }));

            Succeed(_requests[1], "new");

            Assert.That(_entry.State, Is.EqualTo("old"));
            Assert.That(_entry.HasUnsavedChanges, Is.True);
            Assert.That(_entry.Subwindow.IsVisible, Is.True);
        }

        private void LoadThenStartAnotherLoad()
        {
            _entry.Select();
            Succeed(_requests[0], "old");
            _entry.LoadAgain();
        }

        [Test]
        public void StillTypingWhenLoaded_KeepsTheEdit()
        {
            LoadThenStartAnotherLoad();
            _entry.SlowLogic.IsMidEdit = true;

            Succeed(_requests[1], "new");

            Assert.That(_entry.State, Is.EqualTo("old"));
            Assert.That(_entry.HasUnsavedChanges, Is.True);
        }

        [Test]
        public void LoadFails_StaysUnloadedAndHidden_AndCanBeTriedAgain()
        {
            _entry.Select();
            Fail(_requests[0]);
            Assert.That(_entry.IsLoaded, Is.False); // So savers leave its data alone
            Assert.That(_entry.Subwindow.IsVisible, Is.False);

            _entry.Deselect();
            _entry.Select();
            Succeed(_requests[1], "data");
            Assert.That(_entry.State, Is.EqualTo("data"));
        }

        private static void Fail(EntryLoadRequest request)
        {
            LogAssert.Expect(LogType.Warning, new Regex("SlowEntry couldn't be loaded"));
            request.ReportFailure();
        }

        [Test]
        public void LoadFails_AfterAnEarlierOneWorked_KeepsWhatItHad()
        {
            _entry.Select();
            Succeed(_requests[0], "old");
            _entry.Deselect();
            _entry.Select();

            Fail(_requests[1]);

            Assert.That(_entry.State, Is.EqualTo("old"));
            Assert.That(_entry.Subwindow.IsVisible, Is.True);
        }

        [Test]
        public void LoaderThrowsOutright_CountsAsFailed_AndCanBeTriedAgain()
        {
            SlowLoader.ThrowNext = true;
            LogAssert.Expect(LogType.Warning, new Regex("SlowEntry couldn't be loaded"));
            Assert.Throws<InvalidOperationException>(() => _entry.Select());

            _entry.Deselect();
            _entry.Select();
            Succeed(_requests[0], "data");

            Assert.That(_entry.State, Is.EqualTo("data"));
        }

        [Test]
        public void HandleLoadingOverridden_CanLoadWithoutTheLoader()
        {
            var entry = new SelfLoadingEntry();
            entry.Init();

            entry.Select();

            Assert.That(_requests, Is.Empty);
            Assert.That(entry.State, Is.EqualTo("own data"));
            Assert.That(entry.Subwindow.IsVisible, Is.True);
            entry.Dispose();
        }

        #region Test Doubles
        private class SelfLoadingEntry : SlowEntry
        {
            protected override void HandleLoading()
            {
                LoadResult = "own data";
                OnLoadingDone();
            }
        }

        private class SlowEntry : ControlPanelEntry
        {
            public override bool IsTestOnly => true;
            public override string SortingName => nameof(SlowEntry);

            protected override Type SidebarTabType => typeof(FakeTab);
            protected override Type SubwindowType => typeof(FakeSubwindow);
            protected override Type LoaderType => typeof(SlowLoader);
            protected override Type LogicType => typeof(SlowLogic);

            public SlowLogic SlowLogic => (SlowLogic)Logic;
            public object State => SlowLogic.State;

            // As an entry may do on its own, such as when the panel opens
            public void LoadAgain() => HandleLoading();
        }

        private class SlowLoader : IControlPanelEntryLoader
        {
            public SlowLoader() { }

            public static bool ThrowNext;

            public void Load(EntryLoadRequest request)
            {
                if (ThrowNext)
                {
                    ThrowNext = false;
                    throw new InvalidOperationException("Outright");
                }
                _requests.Add(request);
            }
        }

        private class SlowLogic : ControlPanelEntryLogic
        {
            public SlowLogic() { }

            public object State { get; private set; }
            public bool IsMidEdit;

            protected override void AdoptState(object loadResult) => State = loadResult;

            public override void CommitPendingEdits()
            {
                if (IsMidEdit)
                {
                    IsMidEdit = false;
                    History.Record(new DelegateCommand(() => { }, () => { }));
                }
            }
        }

        private class FakeTab : IControlPanelTab
        {
            public FakeTab() { }

            public VisualElement Root { get; } = new VisualElement();
            public string PathToUxml => string.Empty;
            public string DisplayName => "Fake";
            public string Text { get; set; }
            public bool IsSelected { get; set; }
            public IReadOnlyList<IControlPanelTab> Subtabs => Array.Empty<IControlPanelTab>();
            public event Action<IControlPanelTab> Clicked = delegate { };

            public void Init() { }
            public void InvokeClicked() => Clicked(this);
            public void Register(IControlPanelTab subtab) { }
            public void Dispose() { }
        }

        private class FakeSubwindow : IControlPanelSubwindow
        {
            public FakeSubwindow() { }

            public VisualElement Root { get; } = new VisualElement();
            public string PathToUxml => string.Empty;
            public bool IsVisible { get; private set; }

            public void Init() { }
            public void Bind() { }
            public void Unbind() { }
            public void Refresh() { }
            public void Show() => IsVisible = true;
            public void Hide() => IsVisible = false;
            public void Dispose() { }
        }
        #endregion
    }
}
