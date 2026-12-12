using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AtMycelia.Myceliarium;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Opens control panels and works their entries the way a user would: edits each field,
/// undoes, redoes, adds, deletes, saves and reloads. Temporary: delete it when done.
/// </summary>
[InitializeOnLoad]
public static class EntryCheck
{
    // Entry class names to check. With none (here or after -checkEntry on the command
    // line), every entry gets checked except the ones that ship with Myceliarium.
    private static readonly string[] EntriesToCheck = { };

    private static readonly string[] AddWords = { "add", "new", "create" };
    private static readonly string[] DeleteWords = { "delete", "remove" };

    // What gets backed up before saving, and put back at the end
    private static readonly string[] DataExtensions =
        { ".asset", ".json", ".txt", ".csv", ".tsv", ".xml", ".yaml", ".yml", ".bytes" };
    private const string WorkFolder = "Library/MyceliariumEntryCheck";
    private const string BackupFolder = WorkFolder + "/Backup";
    private const string ResultsPath = WorkFolder + "/results.txt";

    private const double SettleSeconds = 0.3;
    private const double SaveTimeoutSeconds = 8;
    // Entries with many fields take a while, so what counts is the time without any result
    private const double StuckAfterSeconds = 120;
    private const string RunningKey = "MyceliariumEntryCheck.Running";

    #region Running
    static EntryCheck()
    {
        // An assembly reload wipes a run in progress, so start it over
        if (SessionState.GetBool(RunningKey, false))
        {
            Start();
        }
    }

    [MenuItem("Window/Myceliarium Entry Check")]
    public static void Run()
    {
        if (Resources.FindObjectsOfTypeAll<ControlPanel>().Any(p => p.hasUnsavedChanges))
        {
            Debug.LogError("[EntryCheck] FAIL: an open panel has unsaved changes. " +
                "Save or discard them first.");
            return;
        }

        SessionState.SetBool(RunningKey, true);
        Start();
    }

    private static void Start()
    {
        _results.Clear();
        _failCount = 0;
        _lastResultTime = EditorApplication.timeSinceStartup;
        _routines.Clear();
        _routines.Push(CheckAll());
        Application.logMessageReceived += OnLog;
        EditorApplication.update += Tick;
    }

    private static readonly List<string> _results = new List<string>();
    private static int _failCount;
    private static double _lastResultTime;
    private static readonly Stack<IEnumerator> _routines = new Stack<IEnumerator>();

    private static void OnLog(string message, string stackTrace, LogType type)
    {
        bool isProblem = type == LogType.Error || type == LogType.Exception ||
            type == LogType.Assert;
        if (isProblem)
        {
            Report("FAIL", $"Unity logged an error: {message.Split('\n')[0]}");
        }
    }

    private static void Report(string kind, string what)
    {
        if (kind == "FAIL")
        {
            _failCount++;
        }

        _lastResultTime = EditorApplication.timeSinceStartup;
        string line = $"[EntryCheck] {kind} {_current}{what}";
        _results.Add(line);
        Debug.Log(line);
    }

    private static string _current = string.Empty;

    private static void Check(bool passed, string what)
    {
        Report(passed ? "PASS" : "FAIL", what);
    }

    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup - _lastResultTime > StuckAfterSeconds)
            {
                Report("FAIL", "got stuck");
                Finish();
                return;
            }

            if (_routines.Count == 0)
            {
                Finish();
                return;
            }

            var routine = _routines.Peek();
            if (!routine.MoveNext())
            {
                _routines.Pop();
            }
            else if (routine.Current is IEnumerator nested)
            {
                _routines.Push(nested);
            }
        }
        catch (Exception ex)
        {
            Report("FAIL", $"stopped by {ex}");
            Finish();
        }
    }

    private static void Finish()
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        SessionState.SetBool(RunningKey, false);
        _current = string.Empty;

        foreach (var panel in Resources.FindObjectsOfTypeAll<ControlPanel>())
        {
            panel.OnReinitConfirmed(); // Discards changes, so closing doesn't ask about them
            panel.Close();
        }
        RestoreData();

        Report("DONE", $"with {_failCount} failure(s)");
        Directory.CreateDirectory(WorkFolder);
        File.WriteAllLines(ResultsPath, _results);
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(_failCount == 0 ? 0 : 1);
        }
    }

    private static IEnumerator Wait(double seconds)
    {
        double end = EditorApplication.timeSinceStartup + seconds;
        while (EditorApplication.timeSinceStartup < end)
        {
            yield return null;
        }
    }
    #endregion

    #region Protecting the project's data
    private static void BackUpData()
    {
        RestoreData(); // In case an earlier run got interrupted

        Directory.CreateDirectory(BackupFolder);
        foreach (string file in FindDataFiles())
        {
            string backup = Path.Combine(BackupFolder, file);
            Directory.CreateDirectory(Path.GetDirectoryName(backup));
            File.Copy(file, backup);
        }
        // Last, since it's what says the backup is complete
        File.WriteAllLines(FolderListPath, FindFolders());
    }

    private static IEnumerable<string> FindDataFiles()
    {
        return Directory.GetFiles("Assets", "*", SearchOption.AllDirectories)
            .Where(f => DataExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .ToList();
    }

    private static readonly string FolderListPath = WorkFolder + "/folders.txt";

    private static string[] FindFolders()
    {
        return Directory.GetDirectories("Assets", "*", SearchOption.AllDirectories);
    }

    private static void RestoreData()
    {
        bool backupIsComplete = File.Exists(FolderListPath);
        if (backupIsComplete)
        {
            RestoreFiles();
            DeleteNewEmptyFolders();
            File.Delete(FolderListPath);
            AssetDatabase.Refresh();
        }

        if (Directory.Exists(BackupFolder))
        {
            Directory.Delete(BackupFolder, recursive: true);
        }
    }

    private static void RestoreFiles()
    {
        foreach (string file in FindDataFiles())
        {
            if (!File.Exists(Path.Combine(BackupFolder, file)))
            {
                Report("NOTE", $"removed {file}, which the check created");
                AssetDatabase.DeleteAsset(file.Replace('\\', '/'));
            }
        }

        foreach (string backup in Directory.GetFiles(BackupFolder, "*", SearchOption.AllDirectories))
        {
            string file = Path.GetRelativePath(BackupFolder, backup);
            bool isUnchanged = File.Exists(file) &&
                File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(backup));
            if (!isUnchanged)
            {
                Report("NOTE", $"restored {file}, which the check changed");
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.Copy(backup, file, overwrite: true);
            }
        }
    }

    private static void DeleteNewEmptyFolders()
    {
        var before = new HashSet<string>(File.ReadAllLines(FolderListPath));
        foreach (string folder in FindFolders().OrderByDescending(f => f.Length))
        {
            bool isEmpty = !Directory.EnumerateFileSystemEntries(folder).Any();
            if (isEmpty && !before.Contains(folder))
            {
                AssetDatabase.DeleteAsset(folder.Replace('\\', '/'));
            }
        }
    }
    #endregion

    #region Finding entries
    private static IEnumerator CheckAll()
    {
        BackUpData();

        double deadline = EditorApplication.timeSinceStartup + 30;
        bool isReady = false;
        ControlPanelEntryRegistry.WhenReady(() => isReady = true);
        while (!isReady && EditorApplication.timeSinceStartup < deadline)
        {
            yield return null;
        }

        var wanted = GetWantedNames();
        var found = new HashSet<string>();
        var panelTypes = TypeCache.GetTypesDerivedFrom<ControlPanel>().Where(t => !t.IsAbstract);
        foreach (var panelType in panelTypes)
        {
            var panel = (ControlPanel)EditorWindow.GetWindow(panelType);
            yield return Wait(1);

            foreach (var entry in FindEntriesIn(panel))
            {
                string name = entry.GetType().Name;
                bool isBuiltIn = entry.GetType().Assembly == typeof(ControlPanel).Assembly;
                bool isWanted = wanted.Count > 0 ?
                    wanted.Contains(name) :
                    !isBuiltIn;
                if (isWanted && entry.IsMeantToHaveSubwindow)
                {
                    found.Add(name);
                    _current = $"{name}: ";
                    Report("NOTE", $"is on {panelType.Name}");
                    yield return CheckEntry(panel, entry);
                    _current = string.Empty;
                }
            }

            panel.OnReinitConfirmed();
            panel.Close();
            yield return null;
        }

        foreach (string name in wanted.Where(n => !found.Contains(n)))
        {
            Report("FAIL", $"{name} isn't on any panel. Check IsTopLevel, the panel's entry " +
                $"interface, and that it has a public parameterless constructor.");
        }
        if (found.Count == 0 && wanted.Count == 0)
        {
            Report("FAIL", "no panel has any entries to check");
        }
    }

    private static List<string> GetWantedNames()
    {
        var names = new List<string>(EntriesToCheck);
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-checkEntry")
            {
                names.Add(args[i + 1]);
            }
        }
        return names;
    }

    private static List<IControlPanelEntry> FindEntriesIn(ControlPanel panel)
    {
        var entries = new List<IControlPanelEntry>();
        foreach (var entry in panel.TopLevelEntries)
        {
            entries.Add(entry);
            entries.AddRange(entry.GetSubentries(recursive: true));
        }
        return entries;
    }
    #endregion

    #region Checking an entry
    private static IEnumerator CheckEntry(ControlPanel panel, IControlPanelEntry entry)
    {
        yield return Open(entry);
        var root = entry.Subwindow.Root;
        Check(entry.IsLoaded && entry.Subwindow.IsVisible,
            "clicking the tab loads the entry and shows its subwindow");

        var list = FindList(root);
        if (list != null)
        {
            Check(list.resolvedStyle.height > 40,
                $"the list is tall enough to use ({list.resolvedStyle.height}px)");
            yield return CheckAddAndDelete(entry, root);
            yield return EnsureAnItemIsShown(entry);
            if (list.reorderable)
            {
                yield return CheckDragging(entry, root);
            }
        }
        yield return CheckInnerLists(entry, root);

        var keys = FindFieldKeys(root);
        if (keys.Count == 0)
        {
            Report("NOTE", "found no enabled fields, so editing and saving weren't checked");
            yield break;
        }

        var testable = new List<string>();
        foreach (string key in keys)
        {
            var field = FindField(root, key);
            if (TryGetTestValue(field, GetValue(field), out _))
            {
                testable.Add(key);
                yield return CheckField(entry, root, key);
            }
            else
            {
                Report("SKIP", $"{key}: no other value to try on it");
            }
        }

        yield return CheckSwitchingMidEdit(entry, root, testable);
        yield return CheckSaving(panel, entry, testable);
    }

    private static IEnumerator Open(IControlPanelEntry entry)
    {
        entry.Tab.InvokeClicked();
        yield return Wait(1);
    }

    private static ListView FindList(VisualElement root)
    {
        return root.Query<ListView>().ToList().FirstOrDefault(l => l.itemsSource != null);
    }

    private static IControlPanelEntryLogic GetLogic(IControlPanelEntry entry)
    {
        return ((IEntryLogicOwner)entry).Logic;
    }

    private static IEnumerator CheckAddAndDelete(IControlPanelEntry entry, VisualElement root)
    {
        var logic = GetLogic(entry);
        var add = FindButton(root, AddWords);
        if (add == null)
        {
            Report("NOTE", "has a list but no Add button");
        }
        else
        {
            yield return CheckListButton(logic, root, add, "adding");
        }

        yield return EnsureAnItemIsShown(entry);
        var delete = FindButton(root, DeleteWords);
        if (delete == null)
        {
            Report("NOTE", "has a list but no Delete button");
        }
        else if (CountItems(root) > 0)
        {
            yield return CheckListButton(logic, root, delete, "deleting");
        }
    }

    private static Button FindButton(VisualElement root, string[] words)
    {
        return root.Query<Button>().ToList().FirstOrDefault(button =>
        {
            string label = $"{button.text} {button.name}".ToLowerInvariant();
            return words.Any(label.Contains);
        });
    }

    private static IEnumerator CheckListButton(IControlPanelEntryLogic logic,
        VisualElement root, Button button, string action)
    {
        // The items rather than their count, as an entry may replace deleted ones with blanks
        var before = GetItems(root);
        Click(button);
        yield return Wait(SettleSeconds);
        var after = GetItems(root);
        Check(!after.SequenceEqual(before),
            $"{action} changes the list ({before.Count} to {after.Count} items)");
        if (!logic.CanUndo)
        {
            Report("FAIL", $"{action} can't be undone. Push a command to the logic's History.");
            yield break;
        }

        logic.Undo();
        yield return Wait(SettleSeconds);
        Check(GetItems(root).SequenceEqual(before), $"undo reverts {action}");
        logic.Redo();
        yield return Wait(SettleSeconds);
        Check(GetItems(root).SequenceEqual(after), $"redo repeats {action}");
        logic.Undo();
        yield return Wait(SettleSeconds);
    }

    /// <summary>
    /// Described by their contents, as an entry may show equal items with new objects.
    /// </summary>
    private static List<string> GetItems(VisualElement root)
    {
        var list = FindList(root);
        return list == null ?
            new List<string>() :
            list.itemsSource.Cast<object>().Select(Describe).ToList();
    }

    private static string Describe(object item)
    {
        bool isPlain = item == null || item is string || item.GetType().IsPrimitive;
        return isPlain ?
            $"{item}" :
            EditorJsonUtility.ToJson(item);
    }

    private static int CountItems(VisualElement root)
    {
        return FindList(root)?.itemsSource.Count ?? 0;
    }

    private static void Click(Button button)
    {
        using (var evt = NavigationSubmitEvent.GetPooled())
        {
            evt.target = button;
            button.SendEvent(evt);
        }
    }

    private static IEnumerator EnsureAnItemIsShown(IControlPanelEntry entry)
    {
        var root = entry.Subwindow.Root;
        var add = FindButton(root, AddWords);
        while (CountItems(root) < 2 && add != null)
        {
            int before = CountItems(root);
            Click(add);
            yield return Wait(SettleSeconds);
            if (CountItems(root) <= before)
            {
                break;
            }
        }

        if (CountItems(root) > 0)
        {
            FindList(root).SetSelection(0);
            yield return Wait(SettleSeconds);
        }
    }

    /// <summary>
    /// The ListView moves the item in its itemsSource by itself when the user drags one, so
    /// it's easy to miss that the history has to be told about it.
    /// </summary>
    private static IEnumerator CheckDragging(IControlPanelEntry entry, VisualElement root)
    {
        var logic = GetLogic(entry);
        var before = GetItems(root);
        int to = before.FindIndex(item => item != before[0]);
        if (to < 0)
        {
            Report("SKIP", "the list can be reordered by dragging, but has no two items that differ");
            yield break;
        }

        bool wasRecorded = false;
        Action onHistoryChanged = () => wasRecorded = true;
        logic.UnsavedChangesMayHaveChanged += onHistoryChanged;
        FindList(root).viewController.Move(0, to); // What dropping an item does
        yield return Wait(SettleSeconds);
        logic.UnsavedChangesMayHaveChanged -= onHistoryChanged;

        var after = GetItems(root);
        bool isMoved = after.Count == before.Count && after[to] == before[0];
        Check(isMoved, "dragging an item moves it");
        if (!wasRecorded || !logic.CanUndo)
        {
            Report("FAIL", "dragging an item isn't recorded, so it can't be undone or saved. " +
                "Handle the ListView's itemIndexChanged with the logic's History.Record, or " +
                "turn reorderable off.");
            yield break;
        }

        logic.Undo();
        yield return Wait(SettleSeconds);
        Check(GetItems(root).SequenceEqual(before), "undo reverts dragging");
        logic.Redo();
        yield return Wait(SettleSeconds);
        Check(GetItems(root).SequenceEqual(after), "redo repeats dragging");
        logic.Undo();
        yield return Wait(SettleSeconds);
        FindList(root).SetSelection(0);
        yield return Wait(SettleSeconds);
    }

    /// <summary>
    /// For lists inside what's being edited, like the bonuses of a weapon: those that have
    /// an Add button of their own and make a row of fields for each element. Leaves one
    /// element in, so that the fields in its row get checked with the others.
    /// </summary>
    private static IEnumerator CheckInnerLists(IControlPanelEntry entry, VisualElement root)
    {
        var mainAdd = FindList(root) != null ?
            FindButton(root, AddWords) :
            null;
        int buttonCount = FindInnerAddButtons(root, mainAdd).Count;
        for (int i = 0; i < buttonCount; i++)
        {
            var buttons = FindInnerAddButtons(root, mainAdd);
            if (i < buttons.Count)
            {
                yield return CheckInnerList(GetLogic(entry), root, buttons[i]);
            }
        }
    }

    private static List<Button> FindInnerAddButtons(VisualElement root, Button mainAdd)
    {
        return root.Query<Button>().ToList()
            .Where(b => b != mainAdd && b.enabledInHierarchy)
            .Where(b => $"{b.text} {b.name}".ToLowerInvariant().Contains("add"))
            .ToList();
    }

    private static IEnumerator CheckInnerList(IControlPanelEntryLogic logic, VisualElement root,
        Button add)
    {
        string what = $"'{add.text}' ({add.name})";
        var before = FindFields(root);
        Click(add);
        yield return Wait(SettleSeconds);
        int countAfter = FindFields(root).Count;
        if (countAfter <= before.Count)
        {
            Report("NOTE", $"{what} doesn't add any fields, so it wasn't checked");
            yield break;
        }

        if (!logic.CanUndo)
        {
            Report("FAIL", $"{what} can't be undone. Push a command to the logic's History.");
            yield break;
        }
        logic.Undo();
        yield return Wait(SettleSeconds);
        Check(FindFields(root).Count == before.Count, $"undo reverts {what}");
        logic.Redo();
        yield return Wait(SettleSeconds);
        Check(FindFields(root).Count == countAfter, $"redo repeats {what}");

        // A button right next to the new fields should be the one that removes them
        var remove = FindFields(root).LastOrDefault(IsInRowWithButton)?.parent.Children()
            .OfType<Button>().FirstOrDefault(b => !AddWords.Any(b.name.ToLowerInvariant().Contains));
        if (remove == null)
        {
            Report("NOTE", $"found no button to remove what {what} adds");
            yield break;
        }
        Click(remove);
        yield return Wait(SettleSeconds);
        bool isRemoved = FindFields(root).Count == before.Count;
        Check(isRemoved, $"the button in the row takes out what {what} added");
        if (isRemoved && logic.CanUndo)
        {
            logic.Undo();
            yield return Wait(SettleSeconds);
            Check(FindFields(root).Count == countAfter, $"undo brings back what {what} added");
        }
    }

    private static bool IsInRowWithButton(VisualElement field)
    {
        return field.parent.Children().OfType<Button>().Any();
    }

    private static IEnumerator CheckField(IControlPanelEntry entry, VisualElement root, string key)
    {
        var logic = GetLogic(entry);
        bool wasClean = !logic.HasUnsavedChanges;
        object original = GetValue(FindField(root, key));

        // Raised whenever the history changes
        bool wasRecorded = false;
        Action onHistoryChanged = () => wasRecorded = true;
        logic.UnsavedChangesMayHaveChanged += onHistoryChanged;
        yield return Edit(root, key);
        Blur(root);
        yield return Wait(SettleSeconds);
        logic.UnsavedChangesMayHaveChanged -= onHistoryChanged;

        object edited = GetValue(FindField(root, key));
        if (AreSame(original, edited))
        {
            Report("FAIL", $"{key}: an edit to it doesn't stick");
            yield break;
        }

        if (!wasRecorded || !logic.CanUndo)
        {
            Report("FAIL", $"{key}: an edit to it isn't recorded, so it can't be undone or " +
                $"saved. Check that a tracker covers {FindField(root, key).GetType().Name}, " +
                $"and that CreateEditCommand handles the field's name.");
            yield break;
        }

        logic.Undo();
        yield return Wait(SettleSeconds);
        bool isReverted = AreSame(GetValue(FindField(root, key)), original);
        bool isCleanAgain = !wasClean || !logic.HasUnsavedChanges;
        Check(isReverted && isCleanAgain, $"{key}: one undo reverts an edit");
        if (!isReverted || !logic.CanRedo)
        {
            yield break;
        }

        logic.Redo();
        yield return Wait(SettleSeconds);
        Check(AreSame(GetValue(FindField(root, key)), edited), $"{key}: redo repeats it");
        logic.Undo();
        yield return Wait(SettleSeconds);
    }

    /// <summary>
    /// Leaves the field focused, as it is while the user is still typing.
    /// </summary>
    private static IEnumerator Edit(VisualElement root, string key)
    {
        var field = FindField(root, key);
        if (!TryGetTestValue(field, GetValue(field), out object newValue))
        {
            yield break;
        }

        field.Focus();
        yield return null;
        if (field is Slider slider) // Dragging one goes through many values
        {
            slider.value = Mathf.Lerp(slider.lowValue, slider.highValue, 0.1f);
            slider.value = Mathf.Lerp(slider.lowValue, slider.highValue, 0.9f);
        }
        SetValue(field, newValue);
    }

    private static void Blur(VisualElement root)
    {
        (root.panel?.focusController?.focusedElement as VisualElement)?.Blur();
    }

    private static IEnumerator CheckSwitchingMidEdit(IControlPanelEntry entry,
        VisualElement root, List<string> keys)
    {
        string key = keys.FirstOrDefault(k => FindField(root, k) is TextField) ??
            keys.FirstOrDefault();
        var list = FindList(root);
        if (key == null || list == null || CountItems(root) < 2)
        {
            yield break;
        }

        list.SetSelection(1);
        yield return Wait(SettleSeconds);
        object otherValue = GetValue(FindField(root, key));
        list.SetSelection(0);
        yield return Wait(SettleSeconds);
        object original = GetValue(FindField(root, key));

        yield return Edit(root, key);
        object edited = GetValue(FindField(root, key));
        list.SetSelection(1);
        yield return Wait(SettleSeconds);
        bool otherIsUntouched = AreSame(GetValue(FindField(root, key)), otherValue);
        list.SetSelection(0);
        yield return Wait(SettleSeconds);
        bool editIsKept = AreSame(GetValue(FindField(root, key)), edited);
        Check(otherIsUntouched && editIsKept,
            "picking another item mid-edit keeps the edit on the right one");

        list.SetSelection(1);
        yield return Wait(SettleSeconds);
        var logic = GetLogic(entry);
        if (logic.CanUndo)
        {
            logic.Undo();
        }
        yield return Wait(SettleSeconds);
        list.SetSelection(0);
        yield return Wait(SettleSeconds);
        Check(AreSame(GetValue(FindField(root, key)), original),
            "undo reaches the right item after picking another");
    }

    private static IEnumerator CheckSaving(ControlPanel panel, IControlPanelEntry entry,
        List<string> keys)
    {
        var root = entry.Subwindow.Root;
        foreach (string key in keys)
        {
            yield return Edit(root, key);
        }
        // The last field still has focus here, as when the user presses Save right away
        var saved = keys.ToDictionary(key => key, key => GetValue(FindField(root, key)));
        int savedCount = CountItems(root);
        yield return Save(panel, entry);
        bool isClean = !entry.HasUnsavedChanges;
        Check(isClean, "saving leaves nothing unsaved");
        if (!isClean)
        {
            Report("NOTE", "saving didn't finish. Check the saver's interface, " +
                "IsCompatibleWith, and the log for exceptions.");
            yield break;
        }

        yield return Reload(panel, entry);
        root = entry.Subwindow.Root;
        if (FindList(root) != null)
        {
            Check(CountItems(root) == savedCount, "reloading brings back the saved items");
        }
        foreach (string key in keys)
        {
            object current = GetValue(FindField(root, key));
            bool isSame = AreSame(current, saved[key]);
            bool wasBeingEdited = key == keys.Last();
            string hint = !isSame && wasBeingEdited ?
                ". It still had focus when saving, so if only this one fails, check that " +
                    "CreateEditCommand puts the new value in the state right away" :
                string.Empty;
            Check(isSame, $"{key}: reloading brings back the saved value " +
                $"(saved {saved[key] ?? "nothing"}, got {current ?? "nothing"}){hint}");
        }

        yield return CheckDiscarding(panel, entry, keys);
    }

    /// <summary>
    /// Right after loading is when edits reach the saved data, if the logic works on the
    /// loaded objects themselves instead of on copies.
    /// </summary>
    private static IEnumerator CheckDiscarding(ControlPanel panel, IControlPanelEntry entry,
        List<string> keys)
    {
        var root = entry.Subwindow.Root;
        var saved = keys.ToDictionary(key => key, key => GetValue(FindField(root, key)));
        foreach (string key in keys)
        {
            yield return Edit(root, key);
        }
        Blur(root);
        yield return Wait(SettleSeconds);

        yield return Reload(panel, entry);
        root = entry.Subwindow.Root;
        var leaked = keys.Where(key => !AreSame(GetValue(FindField(root, key)), saved[key]));
        string leakedNames = string.Join(", ", leaked);
        Check(leakedNames.Length == 0, leakedNames.Length == 0 ?
            "discarded edits don't reach the saved data" :
            $"discarded edits reach the saved data, so AdoptState must not be copying: {leakedNames}");
    }

    private static IEnumerator Reload(ControlPanel panel, IControlPanelEntry entry)
    {
        panel.OnReinitConfirmed(); // Also discards anything unsaved
        yield return Wait(SettleSeconds);
        yield return Open(entry);
        if (CountItems(entry.Subwindow.Root) > 0)
        {
            FindList(entry.Subwindow.Root).SetSelection(0);
            yield return Wait(SettleSeconds);
        }
    }

    private static IEnumerator Save(ControlPanel panel, IControlPanelEntry entry)
    {
        ControlPanelSignals.SaveRequested(panel);
        double deadline = EditorApplication.timeSinceStartup + SaveTimeoutSeconds;
        yield return Wait(SettleSeconds);
        while (entry.HasUnsavedChanges && EditorApplication.timeSinceStartup < deadline)
        {
            yield return null;
        }
    }
    #endregion

    #region Fields
    /// <summary>
    /// Fields are looked up again by key every time, since showing changes may rebuild
    /// them. Where rows repeat a name, the key stands for the first.
    /// </summary>
    private static List<string> FindFieldKeys(VisualElement root)
    {
        return FindFields(root).Where(f => f.enabledInHierarchy).Select(GetKey).Distinct().ToList();
    }

    private static List<VisualElement> FindFields(VisualElement root)
    {
        return root.Query<VisualElement>().Where(elem => IsField(elem) && IsUsersOwn(elem, root))
            .ToList();
    }

    private static bool IsField(VisualElement elem)
    {
        for (var type = elem.GetType(); type != null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(BaseField<>))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// False for fields that are parts of other controls, such as scrollbars, foldout
    /// headers, and the X, Y and Z of a vector field.
    /// </summary>
    private static bool IsUsersOwn(VisualElement field, VisualElement root)
    {
        bool isReadOnly = field is TextField textField && textField.isReadOnly;
        if (isReadOnly || (field is Toggle && field.parent is Foldout))
        {
            return false;
        }

        for (var parent = field.parent; parent != null && parent != root; parent = parent.parent)
        {
            bool isHidden = parent.resolvedStyle.display == DisplayStyle.None;
            if (isHidden || parent is Scroller || IsField(parent))
            {
                return false;
            }
        }
        return field.resolvedStyle.display != DisplayStyle.None;
    }

    private static string GetKey(VisualElement field)
    {
        string label = field.Q<Label>(className: "unity-base-field__label")?.text;
        string name = string.IsNullOrEmpty(field.name) ?
            label :
            field.name;
        return $"{field.GetType().Name} '{name}'";
    }

    private static VisualElement FindField(VisualElement root, string key)
    {
        return FindFields(root).FirstOrDefault(field => GetKey(field) == key) ??
            throw new InvalidOperationException($"{key} went missing from the subwindow.");
    }

    private static object GetValue(VisualElement field)
    {
        return field.GetType().GetProperty("value").GetValue(field);
    }

    private static void SetValue(VisualElement field, object value)
    {
        field.GetType().GetProperty("value").SetValue(field, value);
    }

    private static bool AreSame(object first, object second)
    {
        if (first is float a && second is float b)
        {
            return Mathf.Abs(a - b) < 0.0001f;
        }

        // Cleared object fields and empty text can each come back in two forms
        bool firstIsEmpty = first == null || first.Equals(null) || first.Equals(string.Empty);
        bool secondIsEmpty = second == null || second.Equals(null) || second.Equals(string.Empty);
        return firstIsEmpty || secondIsEmpty ?
            firstIsEmpty == secondIsEmpty :
            first.Equals(second);
    }

    /// <summary>
    /// Gives a value that differs from the current one, if there is any to be had.
    /// </summary>
    private static bool TryGetTestValue(VisualElement field, object current, out object result)
    {
        result = GetCandidates(field, current).FirstOrDefault(c => !AreSame(c, current));
        return result != null;
    }

    private static IEnumerable<object> GetCandidates(VisualElement field, object current)
    {
        switch (field)
        {
            case DropdownField dropdown:
                return dropdown.choices;
            case TextField _:
                return new object[] { "Check A", "Check B" };
            case Slider slider:
                return new object[]
                {
                    Mathf.Lerp(slider.lowValue, slider.highValue, 0.25f),
                    Mathf.Lerp(slider.lowValue, slider.highValue, 0.75f),
                };
            case SliderInt slider:
                return new object[] { slider.lowValue, slider.highValue };
            case ObjectField objectField:
                return FindAssets(objectField.objectType);
        }

        switch (current)
        {
            case bool _:
                return new object[] { true, false };
            case int _:
                return new object[] { 1, 2 };
            case long _:
                return new object[] { 1L, 2L };
            case float _:
                return new object[] { 0.25f, 0.5f };
            case double _:
                return new object[] { 0.25, 0.5 };
            case Enum enumValue:
                return Enum.GetValues(enumValue.GetType()).Cast<object>();
            case Color _:
                return new object[] { Color.red, Color.blue };
            case Vector2 _:
                return new object[] { Vector2.one, Vector2.up };
            case Vector3 _:
                return new object[] { Vector3.one, Vector3.up };
            case Vector4 _:
                return new object[] { Vector4.one, Vector4.zero };
            case Vector2Int _:
                return new object[] { Vector2Int.one, Vector2Int.up };
            case Vector3Int _:
                return new object[] { Vector3Int.one, Vector3Int.up };
            case Rect _:
                return new object[] { new Rect(0, 0, 1, 1), new Rect(0, 0, 2, 2) };
            default:
                return Enumerable.Empty<object>();
        }
    }

    private static IEnumerable<object> FindAssets(Type type)
    {
        if (type == null)
        {
            yield break;
        }

        if (type == typeof(Sprite)) // Come with Unity, so they're there in any project
        {
            yield return AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            yield return AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        }

        foreach (string guid in AssetDatabase.FindAssets($"t:{type.Name}").Take(10))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath(path, type);
            if (asset != null)
            {
                yield return asset;
            }
        }
    }
    #endregion
}
