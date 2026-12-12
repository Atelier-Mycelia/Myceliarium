using System;
using System.Collections.Generic;
using AtMycelia.Myceliarium;

namespace ComplexExample
{
	public class CharaBioEntry : ControlPanelEntry, ICustomExampleEntry
	{
		public override string SortingName => "Chara Bios";
		public override bool IsTopLevel => true;

		// The entry makes an instance of each of these (and calls Init on it).
		protected override Type SidebarTabType => typeof(CharaBioTab);
		protected override Type SubwindowType => typeof(CharaBioSubwindow);
		protected override Type LoaderType => typeof(CharaBioLoader);
		protected override Type LogicType => typeof(CharaBioLogic);

		private CharaBioLogic BioLogic => Logic as CharaBioLogic;
		
		protected override void SetSubs(bool wantsSubsActive)
		{
			base.SetSubs(wantsSubsActive);
			if (wantsSubsActive)
			{
				CharaBioViewSignals.BioAddRequested += OnBioAddRequested;
				CharaBioViewSignals.BioDeletionRequested += OnDeleteBioRequested;
				CharaBioViewSignals.BioMoved += OnBioMoved;
				if (BioLogic != null)
				{
					BioLogic.MultiBiosChanged += OnMultiBiosChanged;
					BioLogic.BioChanged += OnBioChanged;
				}
			}
			else
			{
				CharaBioViewSignals.BioAddRequested -= OnBioAddRequested;
				CharaBioViewSignals.BioDeletionRequested -= OnDeleteBioRequested;
				CharaBioViewSignals.BioMoved -= OnBioMoved;
				if (BioLogic != null)
				{
					BioLogic.MultiBiosChanged -= OnMultiBiosChanged;
					BioLogic.BioChanged -= OnBioChanged;
				}
			}
		}

		// The signals are the UI asking for something; the logic does it and says what
		// changed, which gets shown through the events below.
		private void OnBioAddRequested()
		{
			BioLogic.AddBio();
		}

		private void OnDeleteBioRequested(CharaBio bio)
		{
			BioLogic.DeleteBio(bio);
		}

		private void OnBioMoved(int from, int to)
		{
			BioLogic.RecordMove(from, to);
		}

		private void OnMultiBiosChanged(CharaBio bioToShow)
		{
			BioSubwindow.ShowMultiBios(BioLogic.Bios, bioToShow);
		}

		private CharaBioSubwindow BioSubwindow => _subwindow as CharaBioSubwindow;

		private void OnBioChanged(CharaBio bio)
		{
			BioSubwindow.ShowBio(bio);
		}

		protected override void OnControlPanelOpened(IControlPanel panel)
		{
			base.OnControlPanelOpened(panel);
			if (!BioLogic.HasUnsavedChanges) // Otherwise loading would discard them
			{
				HandleLoading();
			}
		}

		protected override void OnLoadingDone()
		{
			var loadResult = Loader.GetLoadResult<CharaBioRegistry>();
			BioLogic.Load(loadResult);
			BioSubwindow.ShowMultiBios(BioLogic.Bios);

			// Loading also happens when the panel opens, when this may not be the
			// selected entry, and its subwindow shouldn't cover that of the one that is.
			if (_tab.IsSelected)
			{
				BioSubwindow.Show();
			}
		}

		/// <summary>
		/// Reference to the registry on disk.
		/// </summary>
		public CharaBioRegistry BioRegistry => BioLogic?.Registry;

		public IReadOnlyList<CharaBio> CharaBiosInUi => BioLogic.Bios;
	}

	public interface ICustomExampleEntry : IControlPanelEntry
	{

	}
}
