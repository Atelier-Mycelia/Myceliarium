---
name: myceliarium-test-entry
description: Tests a Myceliarium ControlPanelEntry (a tab in a control panel) by working it like a user would, covering editing, undo, redo, adding, deleting, saving and reloading, with a ready-made script. Use this after creating or changing an entry in a Unity project that has the com.ateliermycelia.myceliarium package, and whenever the user says that a control panel tab is missing or empty, doesn't save, loses edits, or that undo doesn't work in it, even if they don't ask for a test.
metadata:
  summary: Checks that your tabs can be edited, undone, saved and reloaded, and says what's wrong if not.
---

# Test a Myceliarium entry

Compiling says little about whether an entry works, since most mistakes show up as edits
that silently go missing. `assets/EntryCheck.cs` opens the real panel and checks for those.
It needs no changes to work with an entry: it finds the fields, list and buttons itself.

## 1. Protect the user's data

The check edits and saves through the real panel. It backs up the data files under `Assets`
first (`.asset`, `.json`, `.txt`, `.csv`, `.tsv`, `.xml`, `.yaml`, `.yml`, `.bytes`) and puts
them back at the end. If a run gets killed, the next one puts them back before starting.

Look at what the entry's saver writes to. If that's anything else (another file type, a
folder outside `Assets`, a database, a server), don't run the check without asking the user.

If the project uses Git, note what `git status` says now, to compare with afterwards.

## 2. Run it

Copy `assets/EntryCheck.cs` to `Assets/EntryCheckTemp/Editor/`. Don't put it under an
`.asmdef`: outside of one, it can see every panel.

- **The editor is closed:** run the project's Unity version with these, and *without*
  `-quit`, which would end the run early. It exits by itself, with 0 if all went well.

  ```
  -batchmode -projectPath <path> -executeMethod EntryCheck.Run -checkEntry <EntryClassName> -logFile <file>
  ```

  `-checkEntry` can be repeated. Without it, every entry gets checked except Myceliarium's
  own. Keep `-batchmode`, or windows will pop up on the user's screen. Allow a minute or two
  per entry, and more if it has many fields. The script ends by itself if it gets stuck.
- **The editor is open:** Unity can't open a project twice, so use the menu item
  **Window > Myceliarium Entry Check** (through Unity MCP tools if you have them, or by asking
  the user). To check only some entries, put their class names in `EntriesToCheck`, at the top
  of the script. Panels will open and close for a bit, and shouldn't be touched meanwhile.

The results go to `Library/MyceliariumEntryCheck/results.txt`, and the log. If there's no
`DONE` line, the run didn't finish: look for compile errors in the log.

## 3. Read the results

- **FAIL:** something's wrong. Fix the entry, not the check, and run it again.
- **SKIP:** there was no other value to try on a field, such as when the project has no asset
  of the type it takes. Tell the user that it wasn't tested.
- **NOTE:** worth knowing, not necessarily wrong. No Delete button may well be on purpose.

| Failure | Where to look |
| --- | --- |
| Isn't on any panel | `IsTopLevel`, the panel's entry interface, the constructor |
| An edit isn't recorded | The subwindow's `CreateEditTrackers`, then the logic's `CreateEditCommand` |
| Undo doesn't revert an edit | The logic's apply method, and whether the entry shows its result in the subwindow |
| One undo only reverts part of an edit | A tracker that reports every change. Use `FocusSessionEditTracker` |
| Picking another item mid-edit | Call `CommitPendingEdits()` before showing the other item, and check `GetEditContext` |
| Saving leaves something unsaved | The panel's saver interface, `IsCompatibleWith`, exceptions in the log |
| A saved value doesn't come back | The copy constructor, whether it's serializable, and the saver |
| Only the last field's value doesn't come back | `CreateEditCommand` has to put the new value in the state right away. If it does, the package may be from before savers committed edits in progress, so have the saver call `CommitPendingEdits()` on the entry's logic first |
| Discarded edits reach the saved data | `AdoptState` has to copy what it's given |
| Unity logged an error | May come from elsewhere in the project. Check the log before blaming the entry |

A failure can also mean that the check misread an unusual layout. If the entry's code looks
right, say so to the user instead of bending the entry to please the check.

## 4. Clean up and report

Delete `Assets/EntryCheckTemp` and its `.meta` file. If the project uses Git, compare
`git status` with what it was before, and tell the user about any difference.

Tell the user what passed, what failed and what you fixed. Mention what the check can't
cover: how the window looks, the actual Ctrl+Z shortcut, object picker windows, and controls
of types that Unity doesn't derive from `BaseField`. Those need a quick look by a person.
