---
name: myceliarium-create-entry
description: Creates a custom ControlPanelEntry (a sidebar tab plus its editing window, with undo, loading and saving) for a Myceliarium control panel in a Unity project. Use this whenever the user wants a new tab, page or database editor in a Myceliarium or RPG Maker-style control panel, or asks for an editor window for game data such as items, weapons, skills, enemies, characters or settings in a project that has the com.ateliermycelia.myceliarium package, even if they never say "entry" or "Myceliarium".
metadata:
  summary: Adds a new tab to a control panel, with an editing window, undo, loading and saving.
---

# Create a Myceliarium entry

An entry is one tab in a control panel's sidebar and the subwindow it opens. It's made of
small classes with one job each, and Myceliarium finds and connects them by reflection, so
nothing gets registered by hand. It also means that mistakes tend to show up as something
silently missing rather than as compile errors. The templates in `assets/` already avoid
the common ones, so start from them instead of writing the classes from scratch.

| Class | Job |
| --- | --- |
| Entry | Names the types of the others, and passes events between logic and subwindow |
| Tab | The sidebar button |
| Subwindow | Shows data and reports what the user did. Holds no data of its own |
| Logic | Owns the working copy of the data, and its undo history. Knows nothing about UI |
| Loader / Saver | Get the saved data / write the working copy back |

## 1. Look at the project

- **Package:** find `com.ateliermycelia.myceliarium` in `Packages/manifest.json`. If it isn't
  there, point the user to https://github.com/Atelier-Mycelia/Myceliarium/wiki instead of
  guessing at an install. The source is in `Library/PackageCache/com.ateliermycelia.myceliarium@*/`
  (or `Packages/`, or `Assets/Myceliarium` in its own repo). Read it when unsure about an API.
  If it has no `Editor/SaveLoad/ImmediateEntryLoader.cs`, it's too old for these templates, and
  the user needs to update it.
- **Panel:** search the project's own code for classes deriving from `ControlPanel`. Their
  `EntrySuperType` and `SaverSuperType` are the interfaces the new entry and saver have to
  implement. If there are several, pick the one that fits the request, and say which.
- **Existing entries:** if there are any, follow their folders, naming and code style over
  the templates'.
- **Data:** check whether classes for this data already exist. The user's data model wins
  over the template's.
- **Assemblies:** look for `.asmdef` files above where the code will go.

Ask the user only about what the project and the request leave open and would be costly to
get wrong, such as which fields the data has when nothing hints at it. Otherwise choose
sensible fields and list them at the end.

## 2. Pick a shape

| The user wants to edit | Use |
| --- | --- |
| Many of the same thing (weapons, enemies, quests) | `assets/list` |
| One set of values (game settings, balance, credits) | `assets/document` |
| ScriptableObject assets that already exist, one file per item | `assets/list`, changed as described in [references/existing-assets.md](references/existing-assets.md) |

For a page with nothing to edit, or a parent that only groups other entries, use the
package's own `Editor/OwnEntry` classes as the model. Those need no loader, logic or saver.

## 3. Copy the templates

Copy `assets/shared` and the shape's folder into one feature folder, such as
`Assets/Weapons`. If the project has no suitable panel, add `assets/panel` as well. Avoid
the `AtMyceliaControlPanel` that ships with the package, as it's for Atelier Mycelia's own
tools.

Replace these in both file names and contents:

| Placeholder | Meaning | Example |
| --- | --- | --- |
| `__Entry__` | The feature | `Weapons` |
| `__Item__` | One piece of data. Has to differ from `__Entry__` | `Weapon` |
| `__DisplayName__` | Text on the tab | `Weapons` |
| `__Namespace__` | The project's namespace | `MyGame` |
| `__Panel__` | The panel. For an existing one, put its real interface names in place of `I__Panel__Entry` and `I__Panel__Saver`, and add the `using` they need | `Game` |
| `__PanelDisplayName__` | Title and menu item of a new panel | `Game Database` |

Keep just one copy of `UitkFieldValues.cs` per project, since every entry can share it.

Don't write `.meta` files. Unity generates those, and made-up GUIDs cause broken or
clashing references.

### Where things go

- **Data classes** (`Runtime/`) belong to the game, so they can't be in an `Editor` folder or
  an Editor-only assembly. Everything that touches Myceliarium is the opposite: in a regular
  assembly, it breaks the player build.
- **No asmdefs in the project:** the `Editor` folder is all it takes. Don't add any.
- **With asmdefs:** put the editor code in an Editor-only one that references
  `AtMycelia.Common.Core`, `AtMycelia.Common.Editor`, `AtMycelia.Myceliarium.Editor`, and the
  assembly with the data classes. An asmdef can't reference code that isn't in one, so if the
  user's data classes have none, keep the editor code out of asmdefs too.
- **UXML and USS** go in a `Resources` folder, and `PathToUxml` is relative to that, with no
  extension. Paths are shared by the whole project, hence the `__Entry__Editor` folder that
  keeps them unique. Keep the USS next to the UXML so the relative `<Style src>` works.

## 4. Fit the fields to the data

The template has a name, a description, a price and an icon. For each field you add or
remove, change all four of these, because a missed one fails quietly:

1. **`__Item__`:** the field itself, *and* its line in the copy constructor. Without the
   latter, the value resets on every load and save. Copy lists and nested classes deeply, or
   edits will reach the saved data before the user saves.
2. **`__Entry__Subwindow.uxml`:** the control, with a unique `name`.
3. **`__Entry__Fields`:** an accessor whose key is that `name`. Cast to exactly the type the
   control uses: `(int)v` for an `IntegerField`, `(float)v` for a `FloatField`.
4. **`ConfigureVisualElements` in the subwindow**, for controls that need it: an
   `ObjectField`'s `objectType`, an `EnumField`'s `Init(defaultValue)`, a `DropdownField`'s
   `choices` (with no `/` in them, since it turns the rest into a submenu).

If `displayName` is gone, update `BindListLabel` in the list shape too.

Undo works automatically for `TextField`, `IntegerField`, `LongField`, `FloatField`,
`DoubleField`, `ObjectField`, `Toggle`, `EnumField` and `DropdownField`. Prefer those. Any
other control isn't tracked, so with these templates its edits would be lost. If one is
needed (a slider, a color, a nested list), read
[references/other-controls.md](references/other-controls.md).

### If you change the logic

- Change data only through `History.Push` (which runs the command) or by returning a command
  from `CreateEditCommand` (for what the user already did in a field). Other changes can't be
  undone, and don't count as unsaved either.
- Show values with `SetValueWithoutNotify`. Otherwise an undo gets recorded as a new edit.
- Have `AdoptState` copy the loaded data, and the saver copy the working data.
- Don't mark things as saved or report success in a saver. The base class does that, and
  treats an exception as a failed save, so let errors through.

## 5. Check it

Compile first. Use whichever of these is available:

- **Unity MCP tools:** refresh, wait for the compilation, then read the console.
- **The editor is open, without MCP:** ask the user to focus Unity, then read the log
  (`%LOCALAPPDATA%\Unity\Editor\Editor.log`, `~/Library/Logs/Unity/Editor.log`, or
  `~/.config/unity3d/Editor.log`).
- **The editor is closed:** run the project's Unity version with
  `-batchmode -quit -projectPath <path> -logFile <file>`. Unity can't open a project twice, so
  this fails if the editor has it open.

Then look for leftover placeholders (search for `__`), and check that every key in
`__Entry__Fields` is a `name` in the UXML and the other way around.

Finally, test it. If you have the `myceliarium-test-entry` skill (a separate install), use it: it works the entry like a user would, and catches mistakes that still compile.
Otherwise, have the user try it: open the panel, pick the tab, add something, edit each field,
press Ctrl+Z and Ctrl+Shift+Z, save, then close and reopen the panel.

| Symptom | Likely cause |
| --- | --- |
| No tab | `IsTopLevel` isn't true, the entry doesn't implement the panel's entry interface, or it has no public parameterless constructor |
| "Failed to load ... UXML" | `PathToUxml` is wrong, or the file isn't under a `Resources` folder |
| Save does nothing | The saver doesn't implement the panel's saver interface, or `IsCompatibleWith` is false |
| A value resets after saving or reopening | It's missing from the copy constructor, or isn't serializable |
| An edit can't be undone | The control type isn't tracked, or its name isn't in `__Entry__Fields` |

## 6. Report back

Tell the user how to open the panel, which files were made, where the data gets saved
(`Assets/Resources/<Entry>/<Entry>Asset.asset` by default), and which fields you chose. Be
clear about what was checked and what wasn't: if nothing could compile the code, say so.
