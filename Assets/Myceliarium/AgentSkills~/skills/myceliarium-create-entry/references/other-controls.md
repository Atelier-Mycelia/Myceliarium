# Controls that aren't tracked by default

A subwindow's edit trackers turn what the user does into undoable edits. With no tracker for
a control's type, its edits never reach the logic.

## Contents
- One value per control: add a tracker
- Lists and other structural changes: push commands

## One value per control

This covers sliders, colors, vectors, curves and so on. Derive a tracker from one of two
bases, naming the control and its value type:

- `ImmediateChangeEditTracker<TField, TValue>`: every change is one edit. For controls where
  one action gives one change, such as a `LayerField`.
- `FocusSessionEditTracker<TField, TValue>`: everything between gaining and losing focus is
  one edit. For controls that raise many changes in a row, such as a `Slider` being dragged.
  The immediate kind would add an undo step for every pixel.

```csharp
public sealed class SliderEditTracker : FocusSessionEditTracker<Slider, float>
{
}
```

Add it in the subwindow, keeping the default ones:

```csharp
protected override IEnumerable<IFieldEditTracker> CreateEditTrackers()
{
    foreach (var tracker in base.CreateEditTrackers())
    {
        yield return tracker;
    }
    yield return new SliderEditTracker();
}
```

Then handle the control wherever the entry shows values and applies edits, like any other
field. With the `myceliarium-create-entry` templates, that's `UitkFieldValues.SetWithoutNotify`
and the `Fields` class.

Both bases need a control that derives from `BaseField<TValue>`. A control that opens its own
window, such as `ColorField`, can lose focus before the user is done, so test undo on those
by hand, and tell the user if you couldn't.

## Lists and other structural changes

Adding, removing and reordering aren't edits to a field, so each needs a command of its own.
Have the subwindow raise an event, and the logic push the command. For example, for moving an
item in a logic that keeps its items in `_items`:

```csharp
public void MoveItem(int from, int to)
{
    var moveCmd = new DelegateCommand(
        execute: () => Move(from, to),
        undo: () => Move(to, from));
    History.Push(moveCmd);
}

private void Move(int from, int to)
{
    var item = _items[from];
    _items.RemoveAt(from);
    _items.Insert(to, item);
    ItemsChanged(item);
}
```

`Push` runs the command right away. If the UI has already made the change by itself, use
`History.Record`, which doesn't. A `ListView` with `reorderable` on does so: it reorders its
`itemsSource`, which here is the logic's own list. Up and down buttons that call `MoveItem`
are simpler to get right.

Call `CommitPendingEdits()` in the subwindow before raising the event, so an unfinished edit
to a field comes before the structural change in the history.
