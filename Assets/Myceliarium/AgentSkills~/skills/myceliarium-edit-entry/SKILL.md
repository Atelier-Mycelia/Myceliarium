---
name: myceliarium-edit-entry
description: Changes an existing Myceliarium ControlPanelEntry (a tab in a control panel) in a Unity project without losing saved data or breaking undo. Use this whenever the user wants to add, rename, remove or retype a field in a control panel tab, add things like reordering, duplicating, a slider, a color or a list inside each item, or change what a tab built on the com.ateliermycelia.myceliarium package shows or edits, even if they only say something like "weapons should also have a weight". For a tab that doesn't exist yet, use myceliarium-create-entry instead.
metadata:
  summary: Changes your existing tabs, such as adding fields, reordering or nested lists, while keeping saved data and undo intact.
---

# Change a Myceliarium entry

A value in an entry passes through several small classes, and nothing complains if one of
them gets skipped: the value just resets, or can't be undone. There's also saved data now,
which a careless rename can wipe. So trace the whole path before changing any of it.

## 1. Read the entry first

Find the class that derives from `ControlPanelEntry`. It names the others: `SidebarTabType`,
`SubwindowType`, `LoaderType` and `LogicType`. The saver isn't named there. Search for
`ControlPanelEntrySaver` classes whose `IsCompatibleWith` accepts the entry.

Entries aren't all built alike, so follow one existing field from end to end, and write down
every place that mentions it:

1. **Data class:** the field, and any copy constructor, `Equals` or clone method.
2. **Loading and saving:** `AdoptState` in the logic, and `SaveProcess` in the saver.
3. **UXML:** the control and its `name`.
4. **Showing it:** where the subwindow (or a view inside it) sets the control's value.
5. **Editing it:** what `CreateEditCommand` does with the control's `name`, and what it runs
   on undo. Entries made from the `myceliarium-create-entry` templates keep 4 and 5 together
   in a `...Fields` class. Others may have a `switch` in each.

Those places are your checklist for the new field. Keep to the way the entry is already
written, rather than restructuring it to look like something else.

Also look at who else uses the data class. It belongs to the game, so a rename or removal may
break runtime code.

If the project uses Git, check that the saved data (usually an `.asset`) is committed before a
rename, removal or type change. If it isn't, tell the user before going on.

## 2. Make the change

### Add a field

Go through the checklist. These are the parts that are easy to miss:

- The copy constructor. Without it, the value resets on every load and save.
- The initializer. Items that are already saved get it as their value, so
  `public float weight = 1f;` gives every existing weapon a weight of 1. Pick one that makes
  sense for them, and tell the user what it is.
- The control's setup in `ConfigureVisualElements`: an `ObjectField`'s `objectType`, an
  `EnumField`'s `Init(defaultValue)`, a `DropdownField`'s `choices` (without any `/`, as that
  makes submenus).
- The cast has to be to exactly the control's value type: `(int)v` for an `IntegerField`,
  `(float)v` for a `FloatField` or `Slider`.

`TextField`, `IntegerField`, `LongField`, `FloatField`, `DoubleField`, `ObjectField`,
`Toggle`, `EnumField` and `DropdownField` are undoable as they are. For anything else, such as
sliders and colors, read [references/other-controls.md](references/other-controls.md).

### Rename a field

- **Only the text the user sees:** change the control's `label`. Leave its `name` alone, as
  code looks it up by that.
- **In code:** Unity saves values by field name, so a plain rename loses them all. Keep them
  with an attribute that has the old name, and leave it there for good:

  ```csharp
  using UnityEngine.Serialization;

  [FormerlySerializedAs("price")] public int cost;
  ```

  This goes by the serialized field's name, so for a property with a private field behind it,
  that's the private one (`_price`).
- **The control's `name`:** change it in the UXML and everywhere in code at once.

### Change a field's type

Between number types, saved values carry over, though going from `float` to `int` drops the
decimals. Numbers also become text. For other changes, assume the values are lost: keep the
old field (with `[HideInInspector]`), add the new one, and fill it in from the old one when
loading. Ask the user first if you can't tell how old values should map to new ones.

For enums, Unity saves the number, not the name. Add new members at the end, or give every
member an explicit number. Inserting or reordering them changes what saved items mean.

### Remove a field

Remove it from every place on the checklist. Saved values stay in the file until the next
save, and are gone after that, so make sure that the user really wants the data gone and not
just hidden. To only hide it, remove the control and its showing and editing code, but keep
the field *and its line in the copy constructor*, or saving will wipe it anyway.

### Change what can be done with the list

For adding, deleting, duplicating, reordering and sorting items, and for lists inside each
item, read [references/lists.md](references/lists.md).

### Anything else

- Change data only through `History.Push` (which runs the command) or a command returned from
  `CreateEditCommand` (for what the user already did in a field). Other changes can't be
  undone, and don't count as unsaved either.
- Show values with `SetValueWithoutNotify`. Otherwise an undo gets recorded as a new edit.
- Keep UI out of the logic, and data out of the subwindow. They talk through events that the
  entry subscribes to in `SetSubs`, in both of its branches.
- When moving or renaming files or classes, move the `.meta` file along with each. For a
  ScriptableObject, losing it disconnects the saved asset from its class.

## 3. Check it

Compile with whichever of these is available: Unity MCP tools, the project's Unity version
with `-batchmode -quit -projectPath <path> -logFile <file>` if the editor is closed, or asking
the user to focus the open editor and then reading its log.

Then look through your checklist again, and confirm that the new field is in every place the
existing one is.

If you have the `myceliarium-test-entry` skill, use it. It catches fields that reset, edits
that can't be undone, and edits that leak into the saved data. Otherwise, have the user try
the changed parts: edit, undo, redo, save, then close and reopen the panel.

After a rename, removal or type change, also check that existing items still have their
values. The test skill can't tell, as it doesn't know what they were. Compare the saved file
with how it was before, or have the user look at a few items.

## 4. Report back

Tell the user what changed, what existing items got as the value of new fields, and anything
that happens to saved data. Say what you checked and what you couldn't.
