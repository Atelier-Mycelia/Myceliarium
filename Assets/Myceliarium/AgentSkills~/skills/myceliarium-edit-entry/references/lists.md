# Changing lists

The examples use `Weapon` as the item, and the names from the `myceliarium-create-entry` list
template: the logic's `_items` and `ItemsChanged`, and the subwindow's `_shownItem`. Use the
entry's own names instead.

## Contents
- How a list change works
- Duplicate an item
- Move an item up or down
- Sort
- A list inside each item

## How a list change works

1. A button in the subwindow calls `CommitPendingEdits()`, then raises an event. The commit
   comes first so an unfinished edit to a field lands in the history before the list change.
2. The entry has that event subscribed to a method in the logic (in `SetSubs`).
3. The logic pushes a command that changes the list and raises an event of its own, both when
   executed and when undone.
4. The entry passes that on to the subwindow, which shows the list again.

Check whether the item's class has an `Equals` that compares values. If so, `IndexOf`,
`Remove` and `Contains` can find another item with the same values, such as another blank one.
Look items up with `_items.FindIndex(i => ReferenceEquals(i, item))` then, and remove them by
index.

Make new objects outside of the command, so redoing brings back the same ones. Commands
further on in the history may refer to them.

## Duplicate an item

```csharp
public void DuplicateItem(Weapon item)
{
    int index = _items.IndexOf(item);
    if (index < 0)
    {
        return;
    }

    var duplicate = new Weapon(item);
    var duplicationCmd = new DelegateCommand(ExecDuplication, UndoDuplication);

    void ExecDuplication()
    {
        _items.Insert(index + 1, duplicate);
        ItemsChanged(duplicate);
    }

    void UndoDuplication()
    {
        _items.RemoveAt(index + 1);
        ItemsChanged(item);
    }

    History.Push(duplicationCmd);
}
```

If items have a unique ID, the duplicate needs a new one.

## Move an item up or down

```csharp
public void MoveItem(Weapon item, int offset)
{
    int from = _items.IndexOf(item);
    int to = from + offset;
    bool canMove = from >= 0 && to >= 0 && to < _items.Count;
    if (!canMove)
    {
        return;
    }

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

### By dragging

With `reorderable` on, the `ListView` moves the item in its `itemsSource` by itself, which here
is the logic's own list. The history doesn't know about that, so it has to be told. Use
`Record` instead of `Push`, or the item gets moved twice:

```csharp
public void RecordMove(int from, int to)
{
    var moveCmd = new DelegateCommand(
        execute: () => Move(from, to),
        undo: () => Move(to, from));
    History.Record(moveCmd);
    ItemsChanged(_items[to]);
}
```

In the subwindow, handle the `ListView`'s `itemIndexChanged` (in both branches of `SetSubs`).
Call `CommitPendingEdits()` there, then raise an event with the two indices for the entry to
pass on to `RecordMove`. If the list is turned into another one before being shown (sorted or
filtered, say), the indices won't match the logic's, so use buttons instead.

### Before adding either

Check whether the game refers to items by their position in the list. If
it does, reordering breaks those references, so tell the user.

## Sort

```csharp
public void SortByName()
{
    var before = new List<Weapon>(_items);
    var after = new List<Weapon>(_items);
    after.Sort(CompareNames);

    var sortCmd = new DelegateCommand(
        execute: () => ReplaceItems(after),
        undo: () => ReplaceItems(before));
    History.Push(sortCmd);
}

private static int CompareNames(Weapon first, Weapon second)
{
    return string.Compare(first.displayName, second.displayName,
        StringComparison.OrdinalIgnoreCase);
}

private void ReplaceItems(List<Weapon> newItems)
{
    // Keeps the same list object, since the subwindow's ListView shows that one
    _items.Clear();
    _items.AddRange(newItems);
    ItemsChanged(null);
}
```

## A list inside each item

Such as the bonuses of a weapon. Make each element a class of its own, even if it only holds
one value, and don't give it an `Equals` that compares values. Undo then has an object to refer to that stays the same when others get added or
removed. An index or a plain `string` wouldn't.

**Data.** The item's copy constructor has to copy the elements too. Copying just the list would
leave the working copy and the saved data sharing them.

```csharp
[Serializable]
public class WeaponBonus
{
    public string stat = string.Empty;
    public int amount;

    public WeaponBonus()
    {
    }

    public WeaponBonus(WeaponBonus other)
    {
        stat = other.stat;
        amount = other.amount;
    }
}
```

```csharp
// In Weapon
public List<WeaponBonus> bonuses = new List<WeaponBonus>();

// In Weapon's copy constructor
bonuses = other.bonuses.ConvertAll(bonus => new WeaponBonus(bonus));
```

**Logic.** Adding and removing are commands. Edits to the rows' fields arrive in
`CreateEditCommand` like any other, with the element as their context.

```csharp
public void AddBonus(Weapon weapon)
{
    var bonus = new WeaponBonus();
    var additionCmd = new DelegateCommand(ExecAddition, UndoAddition);

    void ExecAddition()
    {
        weapon.bonuses.Add(bonus);
        ItemChangedByHistory(weapon);
    }

    void UndoAddition()
    {
        weapon.bonuses.Remove(bonus);
        ItemChangedByHistory(weapon);
    }

    History.Push(additionCmd);
}

public void RemoveBonus(Weapon weapon, WeaponBonus bonus)
{
    int index = weapon.bonuses.IndexOf(bonus);
    if (index < 0)
    {
        return;
    }

    var removalCmd = new DelegateCommand(ExecRemoval, UndoRemoval);

    void ExecRemoval()
    {
        weapon.bonuses.RemoveAt(index);
        ItemChangedByHistory(weapon);
    }

    void UndoRemoval()
    {
        weapon.bonuses.Insert(index, bonus);
        ItemChangedByHistory(weapon);
    }

    History.Push(removalCmd);
}

private IUndoableCommand CreateBonusCommand(FieldEdit edit, WeaponBonus bonus)
{
    if (!TrySetBonus(bonus, edit.Field.name, edit.NewValue))
    {
        return null;
    }

    IUndoableCommand editCmd = edit.ToCommand(ApplyBonusEdit);

    void ApplyBonusEdit(FieldEdit sameEdit, object value)
    {
        TrySetBonus(bonus, sameEdit.Field.name, value);
        Weapon owner = _items.Find(weapon => weapon.bonuses.Contains(bonus));
        ItemChangedByHistory(owner);
    }

    return editCmd;
}

private static bool TrySetBonus(WeaponBonus bonus, string fieldName, object value)
{
    switch (fieldName)
    {
        case "BonusStatField":
            bonus.stat = (string)value;
            return true;
        case "BonusAmountField":
            bonus.amount = (int)value;
            return true;
        default:
            return false;
    }
}
```

```csharp
// At the top of CreateEditCommand
if (edit.Context is WeaponBonus bonus)
{
    return CreateBonusCommand(edit, bonus);
}
```

**Subwindow.** Give the UXML an empty `VisualElement` named `BonusHolder`, and a button named
`AddBonusButton` next to it. Each element gets a row with its own fields, and the row's
`userData` says which element they edit.

```csharp
private void ShowBonuses(Weapon weapon)
{
    _bonusHolder.Clear();
    if (weapon == null)
    {
        return;
    }

    foreach (var bonus in weapon.bonuses)
    {
        VisualElement row = MakeBonusRow(bonus);
        _bonusHolder.Add(row);
    }
}

private VisualElement MakeBonusRow(WeaponBonus bonus)
{
    var row = new VisualElement { userData = bonus };
    row.style.flexDirection = FlexDirection.Row;

    var statField = new TextField { name = "BonusStatField" };
    statField.style.flexGrow = 1;
    statField.SetValueWithoutNotify(bonus.stat);
    row.Add(statField);

    var amountField = new IntegerField { name = "BonusAmountField" };
    amountField.style.width = 80;
    amountField.SetValueWithoutNotify(bonus.amount);
    row.Add(amountField);

    var removeButton = new Button { text = "X", tooltip = "Take this bonus out" };
    removeButton.clicked += OnRemoveClicked;
    row.Add(removeButton);

    void OnRemoveClicked()
    {
        CommitPendingEdits();
        RemoveBonusRequested(_shownItem, bonus);
    }

    return row;
}

public event Action<Weapon, WeaponBonus> RemoveBonusRequested = delegate { };

private void OnAddBonusClicked()
{
    CommitPendingEdits();
    if (_shownItem != null)
    {
        AddBonusRequested(_shownItem);
    }
}

public event Action<Weapon> AddBonusRequested = delegate { };

protected override object GetEditContext(VisualElement field)
{
    for (var elem = field; elem != null && elem != Root; elem = elem.parent)
    {
        if (elem.userData is WeaponBonus bonus)
        {
            return bonus;
        }
    }
    return _shownItem;
}
```

Call `ShowBonuses(_shownItem)` at the end of wherever the subwindow shows an item's other
fields. Find `_bonusHolder` and the button in `RegisterVisualElements`, subscribe
`OnAddBonusClicked` in the subwindow's `SetSubs`, and subscribe the logic's `AddBonus` and
`RemoveBonus` to the two events in the entry's `SetSubs`.

The edit trackers watch the whole subwindow, so they cover fields in rows that are added later
without any extra work.
