# Editing ScriptableObject assets that already exist

For when each item is its own asset, such as a folder of `WeaponData` files. Start from the
list shape, but leave out `__Item__.cs` and `__Entry__Asset.cs`, and use the user's
ScriptableObject type in place of `__Item__`. The rest of the changes are below.

The entry edits in-memory copies, so the assets stay untouched until the user saves. These
examples use `WeaponData` as the user's type and `Weapons` as the entry.

## Loader: find the assets

```csharp
protected override IEnumerator LoadProcess(IControlPanelEntry toLoadFor,
    Action onComplete = null)
{
    var assets = new List<WeaponData>();
    foreach (string guid in AssetDatabase.FindAssets("t:WeaponData"))
    {
        string path = AssetDatabase.GUIDToAssetPath(guid);
        var asset = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
        if (asset != null)
        {
            assets.Add(asset);
        }
    }
    assets.Sort((a, b) => EditorUtility.NaturalCompare(a.name, b.name));

    _loadResult = assets;
    onComplete?.Invoke();
    yield break;
}
```

`FindAssets` goes by class name without the namespace, so pass it the folder to look in if
other types share the name. `FindOrCreateAsset` isn't needed.

## Logic: copy them, and remember which is whose

```csharp
protected override void AdoptState(object loadResult)
{
    DestroyCopies();
    if (!(loadResult is IEnumerable<WeaponData> assets))
    {
        return;
    }

    foreach (var asset in assets)
    {
        var copy = UnityEngine.Object.Instantiate(asset);
        copy.name = asset.name; // Instantiate adds "(Clone)"
        copy.hideFlags = HideFlags.DontSave; // Or opening a scene could destroy it
        _items.Add(copy);
        _assets[copy] = asset;
    }
}

private void DestroyCopies()
{
    foreach (var copy in _items)
    {
        UnityEngine.Object.DestroyImmediate(copy);
    }
    _items.Clear();
    _assets.Clear();
}

private readonly Dictionary<WeaponData, WeaponData> _assets =
    new Dictionary<WeaponData, WeaponData>();

public void WriteToAssets()
{
    foreach (var copy in _items)
    {
        var asset = _assets[copy];
        copy.hideFlags = asset.hideFlags; // CopySerialized copies these too
        EditorUtility.CopySerialized(copy, asset);
        copy.hideFlags = HideFlags.DontSave;
        asset.MarkDirtyAndSave();
    }
}

public override void Dispose()
{
    DestroyCopies();
    base.Dispose();
}
```

`CopySerialized` keeps the asset's GUID, so references to it elsewhere stay intact.

## Saver

Have `SaveProcess` commit pending edits as before, then call a method on the entry that
passes the request on to the logic's `WriteToAssets`.

## Subwindow

In `ShowInFields`, don't make a blank item with `new`, which ScriptableObjects don't support.
With nothing to show, leave the fields disabled and skip setting their values.

## Adding and deleting

Leave the Add and Delete buttons (and the code behind them) out unless the user wants them,
and say so. They're riskier here: deleting an asset breaks every reference to it, and undoing
that after a save makes a new asset with a new GUID. If the user does want them:

- Add with `ScriptableObject.CreateInstance`, never `new`.
- Create and delete asset files only when saving, not when the buttons are clicked. A copy
  with no entry in `_assets` needs `AssetDatabase.CreateAsset`, with a path from
  `AssetDatabase.GenerateUniqueAssetPath`.
- Ask the user where new assets should go.
- Don't destroy a deleted copy while the undo history can still bring it back.

## Private fields

The user's type may keep its fields private, with no setters. Rather than opening it up, have
the accessors in the `Fields` class go through serialization:

```csharp
["DamageField"] = new Accessor(
    i => new SerializedObject(i).FindProperty("_damage").intValue,
    (i, v) =>
    {
        var serialized = new SerializedObject(i);
        serialized.FindProperty("_damage").intValue = (int)v;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }),
```

The `WithoutUndo` part matters: Myceliarium keeps its own history, so the change shouldn't
land on Unity's as well.
