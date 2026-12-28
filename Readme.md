# CoreInspector

CoreInspector is a Unity Inspector extension for building editor layouts with C# attributes. Group fields into tabs and columns, show controls conditionally, run methods from buttons, and edit nested data without writing a custom editor. The package includes Odin Serializer for dictionaries, multidimensional arrays, and polymorphic data.

**Package** `com.coreinspector.tools` · **Version** `1.0.0` · **Minimum Unity version** `6000.3`

Tested with Unity 6000.3.19f1 and 6000.7.1f1 in Edit Mode and Windows x64 Mono builds. Verify IL2CPP and other target platforms separately.

[First Inspector](#first-inspector) · [24 attributes](#attributes) · [Serialization](#serialization) · [Editing collections](#collections) · [Troubleshooting](#troubleshooting)

## Installation

In a Unity project, open **Window → Package Manager → + → Install package from Git URL** and paste the following URL.

```text
https://github.com/PhongGT/CoreInspector.git?path=/Packages/com.coreinspector.tools
```

The `?path=` parameter points Unity to the package inside the repository. To pin a release, append a Git tag or commit after the path. For example, use `#v1.0.0` only if the repository has that tag.

You can also install the package locally. Choose one method per project.

- **Install package from disk** — Select [package.json](Packages/com.coreinspector.tools/package.json) in the package directory.
- **Install package from tarball** — Select `com.coreinspector.tools-1.0.0.tgz` from the repository root.

Avoid installing a second copy of CoreInspector or Odin Serializer. If you use assembly definitions, reference `CoreInspector.Runtime` and, where needed, `OdinSerializer`. Reference `CoreInspector.Editor` only from Editor assemblies.

## Run the included demo

1. In Unity Hub, choose **Add project from disk** and select the folder containing this README. Use Unity 6000.3.19f1 to match the repository.
2. Open [CoreInspectorDemo](Assets/Demo/Scenes/CoreInspectorDemo.unity) and select **CoreInspector - Layouts**. Try the groups, tabs, and buttons in Edit Mode.
3. Select [SkillLibrary](Assets/Demo/SkillLibrary.asset) to explore a table, a matrix, polymorphic effects, and a dictionary. The Quick Start sample is already in the demo project.

<a id="first-inspector"></a>
## Your first Inspector

Create `AttackPreview.cs` outside any `Editor` folder. Paste the following code, wait for Unity to compile, and attach the component to an empty GameObject in a test scene.

```csharp
using System.Collections.Generic;
using CoreInspector;
using UnityEngine;

public sealed class AttackPreview : MonoBehaviour
{
    public enum AttackKind { Melee, Ranged }

    [BoxGroup("Attack"), EnumToggleButtons]
    public AttackKind kind;

    [BoxGroup("Attack"), ProgressBar(0, 100, "#3284BA")]
    public int damage = 40;

    [FoldoutGroup("Attack/Critical Hits", true)]
    public bool canCrit = true;

    [FoldoutGroup("Attack/Critical Hits")]
    [ShowIf("@canCrit && damage > 0")]
    public float critChance = 0.25f;

    [HorizontalGroup("Stats"), VerticalGroup("Stats/Left")]
    public float range = 3f;

    [VerticalGroup("Stats/Right")]
    public float cooldown = 1f;

    private static string[] Elements => new[] { "Fire", "Ice", "Poison" };

    [TabGroup("Details", "Setup"), ValueDropdown(nameof(Elements))]
    public string element = "Fire";

    [TabGroup("Details", "Setup"), InlineEditor]
    public ScriptableObject settings;

    [TabGroup("Details", "Art"), PreviewField(72)]
    public Sprite icon;

    [ListDrawerSettings(NumberOfItemsPerPage = 5)]
    public List<int> hits = new() { 10, 20, 30 };

    [ReadOnly] public int totalDamage;

    [Button("Calculate Total Damage"), GUIColor(0.5f, 1f, 0.5f)]
    private void CalculateDamage()
    {
        totalDamage = 0;
        foreach (int hit in hits)
            totalDamage += hit;
    }
}
```

Try these steps in **Edit Mode**.

1. Clear **Can Crit** or drag **Damage** to zero. **Crit Chance** disappears. Enable **Can Crit** and raise **Damage** to show it again.
2. Select an element on the **Setup** tab. Switch to **Art** and drag a Sprite into **Icon**.
3. Click **Calculate Total Damage**. The three default **Hits** add up to `60`. The calculation uses only the list entries.
4. Add three more hits. The sixth entry appears on a second page.

> Inspector buttons can run outside Play Mode. When experimenting with `InlineEditor`, use a copy of the asset. Inline edits affect the referenced asset and every object that uses it.

<a id="attributes"></a>
## Attribute reference

### Display and actions

| Attribute | Behavior |
|---|---|
| `[Button("Recalculate")]` | Calls a parameterless instance method that returns `void` once per compatible selected object. |
| `[ReadOnly]` | Disables editing in the Inspector. Scripts can still change the value. |
| `[Title("Damage")]` | Adds a bold heading above the field. |
| `[InfoBox("Duration in seconds")]` | Displays a hint above the field. |
| `[GUIColor(1f, 0.8f, 0.4f)]` | Tints a field or button. An optional fourth argument sets the alpha channel. |
| `[Required("Select a target")]` | Flags missing strings or references. You can still save the object. |
| `[ProgressBar(0, 100, "green")]` | Lets you click or drag to edit an integer or float. The maximum must exceed the minimum. |
| `[EnumToggleButtons]` | Displays a row of buttons for selecting one enum value. |

### Conditions and expressions

| Attribute | When the condition is true |
|---|---|
| `[ShowIf(nameof(canCrit))]` | Shows the field. |
| `[HideIf("@damage <= 0")]` | Hides the field. |
| `[EnableIf("@damage >= 10")]` | Enables editing. |
| `[DisableIf(nameof(canCrit))]` | Disables editing. |

Use `nameof` for a Boolean field or property. Prefix an expression with `@` to combine checks. For example, `[ShowIf("@settings != null && settings.name == \"Fire\"")]` checks the reference before reading its name.

- Expressions read the inspected root object. They support `this`, dotted member access, arithmetic, comparisons, `&&`, `||`, `!`, and `?:`.
- Use one condition per field. Its result must be Boolean. Expressions are limited to 512 characters.
- Method calls, assignments, indexing, and context variables such as `$value` are unsupported. Keep getters free of side effects because the Inspector can evaluate them several times.
- When selected objects disagree on a condition, the field remains visible with editing disabled. Applied changes may take another repaint to appear.

### Layout

| Attribute | Behavior |
|---|---|
| `[BoxGroup("Combat")]` | Draws a box around related fields. Set `ShowLabel = false` to hide the heading. |
| `[FoldoutGroup("Combat/Stats", true)]` | Creates a collapsible subgroup. The second argument opens it by default. |
| `[HorizontalGroup("Row")]` | Arranges fields or groups side by side. |
| `[VerticalGroup("Row/Left")]` | Stacks fields in a column. |
| `[TabGroup("Details", "Art")]` | Adds an **Art** tab to **Details**. Use `[TabGroup("Art")]` for the default tab set. |

Reuse a path to place fields in the same group. Separate parent and child names with `/`, as in `Attack/Critical Hits`. Declare the parent style once. The first style declared for a path wins. Layout groups apply to top-level fields in the CoreInspector fallback editor.

### Field editors

| Attribute | Behavior |
|---|---|
| `[ValueDropdown(nameof(Elements))]` | Reads choices from a field, property, or parameterless method returning an enumerable of the field type. |
| `[PreviewField(72)]` | Displays an asset preview or thumbnail. Click it to locate the asset in the Project window. Height ranges from 24 to 256 pixels. |
| `[InlineEditor(Expanded = true)]` | Opens the referenced object's Inspector below the field. Select a single object to use it. |
| `[ListDrawerSettings(NumberOfItemsPerPage = 5)]` | Controls paging, item count, reordering, and editing. See [list settings](#list-settings). |

`ValueDropdown` also accepts an expression such as `"@Elements"`. Use a finite, inexpensive source without side effects. If the choices depend on the selected object, edit one object at a time.

### Tables, matrices, and polymorphism

| Attribute | Behavior |
|---|---|
| `[TableList(NumberOfItemsPerPage = 5)]` | Displays a Unity-serialized list or one-dimensional array as a table. Each visible field in a row becomes a column. Edit, reorder, add, or delete rows. Check new rows because Unity may copy the previous row. Set `IsReadOnly = true` to lock editing. |
| `[OdinSerialize, TableMatrix]` | Edits a two-dimensional array such as `int[,]` or `bool[,]` on an Odin base class. The first index is the row. Resize up to 256 rows and columns. Shrinking discards cells outside the new bounds. Set `Resizable = false` or `IsReadOnly = true` to limit edits. |
| `[SerializeReference, Polymorphic]` | Selects a concrete implementation for an interface or base class. Unity-managed types need `[Serializable]` and a parameterless constructor. Switching types creates a new instance. Use Undo to restore the old one. For Odin fields, use `[OdinSerialize, Polymorphic]` and choose **Edit**, change the type, then **Save**. |

<a id="serialization"></a>
## Serializing dictionaries and nested classes

Keep ordinary Unity fields on `MonoBehaviour` or `ScriptableObject`. Use `[SerializeField]` for private fields that Unity can serialize. For Odin data, derive from `SerializedMonoBehaviour` for components or `SerializedScriptableObject` for assets. These base classes provide the serialization callbacks that `[OdinSerialize]` needs.

Create `SkillBook.cs` outside any `Editor` folder.

```csharp
using System;
using System.Collections.Generic;
using CoreInspector;
using OdinSerializer;
using UnityEngine;

[CreateAssetMenu(menuName = "CoreInspector/Skill Book")]
public sealed class SkillBook : SerializedScriptableObject
{
    [Serializable]
    public sealed class Skill
    {
        public string skillName = "Fireball";
        public int power = 25;

        [ListDrawerSettings(NumberOfItemsPerPage = 4)]
        public List<int> hits = new() { 10, 15 };

        public Dictionary<string, float> costs = new() { ["Mana"] = 5f };
    }

    [OdinSerialize]
    private Dictionary<string, Skill> skills = new()
    {
        ["Fireball"] = new Skill()
    };

    [OdinSerialize]
    private Dictionary<string, List<Skill>> waves = new();
}
```

Choose **Assets → Create → CoreInspector → Skill Book** and select the new asset. Expand **Skills** and **Waves** in the Inspector. To try inline editing, assign the asset to **Settings** on the `AttackPreview` component.

If Odin should exclusively handle a field that Unity could also serialize, use `[System.NonSerialized, OdinSerialize]`. Back up existing data and check it after changing how a field is serialized.

<a id="collections"></a>
## Editing dictionaries and lists

### Try the Skill Book example

1. Under **Skills**, click **Edit** on the `Fireball` row. Expand **Skill**, set **Power** to `40`, then expand **Costs** and add `Stamina` with **+ Add entry**.
2. Expand **Hits**, click **+ Add element**, and enter `20`. Drag the `≡` handle onto another index in the same list or use **↑** and **↓**.
3. Click **Cancel** and reopen the row. **Power** should still be `25`. Repeat the changes and click **Save** to apply the full row.
4. Under **Waves**, click **+ Add** and enter `Wave01`. If the value is `null`, click **Create list**. Click **+ Add element**, then **Create Skill** to enter the details.
5. Click **Save**, save the project, and reopen the asset to check that the changes persist. Try Undo and Redo on the test asset.

### When edits take effect

| Action | Result |
|---|---|
| **+ Add** or **Edit** on a dictionary row | **Save** applies the draft. **Cancel** discards it. |
| **−** on the outer dictionary table | Removes the row immediately. Use Undo to restore it. |
| **−** inside a nested draft | Removes the item when you save the outer row. |
| Edit a regular Unity-serialized list | Unity applies the Inspector edit directly. |
| **Set null** | Clears the draft reference. Use **Create** to instantiate a supported type again. |

Dictionaries show 20 rows per page. Keys must be unique and non-null. If the data changes while you are editing, note any values you want to keep, click **Cancel**, and reopen the row.

<a id="list-settings"></a>
### ListDrawerSettings options

| Option | Default | Effect |
|---|---|---|
| `Expanded` | `true` | Opens the list initially. |
| `ShowPaging` | `true` | Splits the list into pages. |
| `NumberOfItemsPerPage` | `10` | Sets the page size, with a minimum of one. |
| `ShowItemCount` | `true` | Displays the total number of items. |
| `DraggableItems` | `true` | Enables drag handles and reorder arrows. |
| `HideAddButton` | `false` | Hides the add button. |
| `HideRemoveButton` | `false` | Hides the remove button. |
| `IsReadOnly` | `false` | Prevents list edits. |

### Supported types and limits

- Editable keys include `string`, `int`, `long`, `float`, `double`, `bool`, enums, `Color`, `Vector2`, `Vector3`, `Vector2Int`, `Vector3Int`, and Unity object references. Complex class keys have no dedicated editor.
- Values can include classes, `List<T>`, and nested `Dictionary<TKey, TValue>` instances. Use **Choose** for an interface or abstract class with an eligible implementation. Creating a class instance requires a parameterless constructor.
- Nested drawers edit serialized fields up to 12 levels deep. Changes to a shared object affect every reference to it.
- Select a single object to edit dictionaries, custom lists, and inline references. For Odin data on prefab instances, open the source prefab in Prefab Mode. Editing the source can affect multiple instances.

## Asset Browser

Open **Tools → CoreInspector → Asset Browser** to browse main ScriptableObject assets under `Assets`. Filter by path and select an asset to edit it directly.

To build a custom window, derive from `CoreMenuEditorWindow` in an `Editor` folder, override `BuildMenu()`, and call `Add("Skills/Fire", asset)` for each entry. Register the window with `[MenuItem]`.

<a id="troubleshooting"></a>
## Troubleshooting

| Symptom | What to check |
|---|---|
| Buttons or groups are missing | Check `using CoreInspector;` and the Console. A dedicated custom editor takes precedence over the fallback editor. |
| A condition reports an error | Check spelling, capitalization, return type, and null references. Try `nameof` with a simple Boolean property. |
| A dropdown is empty | Check that the source returns compatible values and any source method takes no arguments. |
| A dictionary is missing | Check the Odin base class, `[OdinSerialize]` on private fields, and the current selection. |
| A row is locked | Check `[ReadOnly]`, `IsReadOnly`, prefab instance status, and any open draft. |

## Running tests

The demo project already enables package tests. In another project, install Unity Test Framework and add `"testables": ["com.coreinspector.tools"]` to `Packages/manifest.json`. If `testables` already exists, append the package name to that array.

Open **Window → General → Test Runner**, choose **EditMode**, filter for `CoreInspector`, and run the matching tests.

## Source and license

Copyright (c) 2026 PhongGT. CoreInspector is licensed under the [Apache License 2.0](LICENSE). See the [third-party notices](Packages/com.coreinspector.tools/Third%20Party%20Notices.md).

- [Runtime attributes](Packages/com.coreinspector.tools/Runtime/) · [Editor code](Packages/com.coreinspector.tools/Editor/) · [Tests](Packages/com.coreinspector.tools/Tests/Editor/)
- [Bundled Odin Serializer](Packages/com.coreinspector.tools/OdinSerializer/) is based on [Sirenix's source](https://github.com/TeamSirenix/odin-serializer/tree/7ee60d869707b009bf68e8206ded5235d2e7bd88) and retains its [Apache 2.0 license](Packages/com.coreinspector.tools/OdinSerializer/LICENSE.txt).
- CoreInspector implements the Inspector UI in the `CoreInspector` namespace. The examples use this package's API. See the [additional examples](core-inspector.md).
