# CoreInspector expressions

Use one condition per serialized field. Conditions run in the Editor against the root component or ScriptableObject. They read applied values, so pending Inspector edits can take another repaint to appear. Use side-effect-free getters because layout and drawing may evaluate them multiple times.

```csharp
using CoreInspector;
using UnityEngine;

public sealed class AttackPreview : MonoBehaviour
{
    [SerializeField] private bool usePoison;
    [SerializeField] private int damage = 10;

    [ShowIf("@usePoison && this.damage > 0")]
    [SerializeField] private float duration = 2f;

    [DisableIf(nameof(usePoison))]
    [SerializeField] private bool instantHit;
}
```

For a manual check, attach the example in a temporary scene. Toggle usePoison, set damage to zero, then undo. Duration appears only with poison and positive damage. Instant Hit is disabled with poison. Select two objects with different poison settings and positive damage to check mixed conditions show disabled fields. A misspelled member should show an error and leave the field editable.

Editor code can call `CoreInspector.ExpressionResolver.Evaluate(target, "@damage > 0 ? damage : 0")` for a raw result or `EvaluateCondition` for a boolean.

Supported syntax includes instance fields and readable properties, dotted paths, this, true, false, null, double-quoted strings, integers, decimal numbers, float suffix f, parentheses, !, unary minus, + - * / %, comparisons, && || and ?: . Integer division truncates. Different numeric types promote to double. Expressions are limited to 512 characters. No method calls, assignments, indexing, static lookups or Odin-specific context variables. Use trusted project code only. Getters and overloaded operators execute normal C# code.

## Basic attributes

Apply these to serialized fields in scripts importing CoreInspector.

- [Title("Attack")] and [InfoBox("Base damage before modifiers")] add headings and hints.
- [Required("Select a target")] checks strings and references. It shows a warning without blocking saving.
- [GUIColor(0.5f, 1f, 0.5f)] tints fields or buttons.
- [ReadOnly] blocks Inspector edits.
- [ProgressBar(0, 100, "#3284BA")] supports clicking and dragging int and float fields.
- [EnumToggleButtons] selects one enum value.
- [Button("Test Attack")] goes on a parameterless void instance method. The fallback Inspector draws buttons below default fields. Existing custom editors take precedence. Undo records the selected objects. Methods changing other objects must record those separately.

Manual check: select a component with these fields. Verify label colors return to normal after tinted fields. Clear a required reference and assign it again. Drag a bar past either end and undo. Check enum selection persists after reselecting. Check a button increments a serialized counter once per selected object and undo restores it.

## Odin Serializer

Source from https://github.com/TeamSirenix/odin-serializer/tree/7ee60d869707b009bf68e8206ded5235d2e7bd88 is under Packages/com.coreinspector.tools/OdinSerializer with LICENSE.txt. The local asmdef enables unsafe code only for this library. Do not import a second copy of Odin Serializer.

Opt in per class. Existing gameplay types are unchanged.

```csharp
using System.Collections.Generic;
using CoreInspector;
using OdinSerializer;
using UnityEngine;

public sealed class AttackData : SerializedScriptableObject
{
    [SerializeField] private int level = 1;

    [OdinSerialize]
    private Dictionary<string, int> damage = new();

    [Button("Set fire damage")]
    private void SetFireDamage() => damage["Fire"] = level * 10;
}
```

Use SerializedMonoBehaviour for a component. Keep Unity-compatible fields under Unity serialization. For an explicitly Odin-only field that Unity would also serialize, pair [System.NonSerialized] with [OdinSerialize].

In the default CoreInspector, select one object to edit Dictionary<TKey, TValue> fields (20 entries per page). Custom editors take precedence. To check persistence, attach a component version of the example in a test scene, click Set fire damage, save and reopen the scene. Fire should still have value 10 at level 1. Check prefab overrides and the target IL2CPP build before migrating production data.


## Dictionary editing

Select a single SerializedMonoBehaviour or SerializedScriptableObject using the default Inspector. Use + Add or Edit, enter the key and value below the table, then Save or Cancel. The minus button removes a row immediately. Use Unity Undo to restore it. Duplicate and null keys are rejected. A null dictionary is initialized on the first successful save.

Supported keys and values include string, int, long, float, double, bool, enum, Color, Vector2/3, Vector2Int/3Int and Unity object references. Class values and nested Dictionary values can be edited in a draft. Open a foldout to edit serialized fields, use Create for null values or Choose for abstract types and interfaces. Concrete classes need a parameterless constructor for creation. Use Set null to clear a reference. Nested changes including removal are applied only on Save. Editing a shared object changes all references to it. Unsupported collections, complex keys and nodes beyond the depth limit (12) are read-only. ReadOnly fields and prefab instances are protected. Edit the original prefab in Prefab Mode. Custom inspectors and multiple selection do not show this table.

Manual check with AttackData above: add Fire and Ice, try renaming Ice to Fire, then rename Ice to Water and change its value. Verify Cancel, remove and Undo. Save and reopen the asset and confirm the entries persist.


### Nested example

Add these members inside AttackData above.

```csharp
[System.Serializable]
public sealed class Skill
{
    public int power = 1;
    public Dictionary<string, float> costs = new();
}

[OdinSerialize]
private Dictionary<string, Skill> skills = new();
```

Choose + Add, enter Fireball, create Skill and expand Costs. Add Mana with value 4 and save. Edit Power and Mana, cancel and verify both original values. Repeat with Save and Undo, then save and reopen the asset.

### Nested lists

In a CoreInspector Odin field, choose Edit and expand the list. For a null list, use Create list. Add element appends a default value. For a null class element choose Create or select a concrete implementation. Drag the index handle onto another index in the same list, or use the up and down buttons. The minus button removes the element from the draft. Save commits the entire outer edit and Cancel discards it. List identity is preserved when changing order or contents.

Example members for AttackData (with the Skill class above):

```csharp
[OdinSerialize]
private Dictionary<string, List<Skill>> waves = new();

[System.Serializable]
public sealed class Combo
{
    public List<int> hits = new() { 1, 2, 3 };
}

[OdinSerialize]
private Dictionary<string, Combo> combos = new();
```

Check in the Inspector: create a wave with two skills of different power. Drag the second handle onto the first and cancel. Verify the previous data is intact. Repeat and save. Check Undo, Redo, then save and reopen the asset. In a combo, remove the last hit and add a replacement. Verify that dragging across two different lists has no effect. Only concrete List<T> fields use this drawer. Arrays and other collection types retain their existing handling.

## Layout and reference fields

Use these attributes on top-level fields of a component or ScriptableObject with the CoreInspector fallback editor. Namespace names differ from Sirenix. Dedicated custom inspectors continue to own their layout.

```csharp
using System.Collections.Generic;
using CoreInspector;
using UnityEngine;

public sealed class SkillPreview : MonoBehaviour
{
    [BoxGroup("Combat"), FoldoutGroup("Combat/Stats", true)]
    public int damage = 10;

    [FoldoutGroup("Combat/Stats")]
    public float cooldown = 1;

    [HorizontalGroup("Columns"), VerticalGroup("Columns/Left")]
    public bool enabledSkill = true;

    [VerticalGroup("Columns/Right")]
    public float range = 5;

    private static string[] Elements => new[] { "Fire", "Ice", "Poison" };

    [TabGroup("Details", "Setup"), ValueDropdown(nameof(Elements))]
    public string element = "Fire";

    [TabGroup("Details", "Art"), PreviewField(72)]
    public Sprite icon;

    [TabGroup("Details", "Setup"), InlineEditor(Expanded = true)]
    public ScriptableObject settings;

    [ListDrawerSettings(NumberOfItemsPerPage = 5, ShowItemCount = true)]
    public List<int> hits = new();
}
```

- Use slash-separated group paths. Declare parent styles once. The first declaration determines a group's style. Use a consistent path for each tab set. TabGroup("Art") uses the default Tabs set.
- ValueDropdown reads an enumerable field, property, zero-argument method or supported @ expression on the inspected root. Use finite sources without side effects, with values matching the field type. Use a single selection when sources differ between objects.
- PreviewField displays the asset preview or mini thumbnail. Click the image to ping the object. InlineEditor edits the referenced object itself, including shared assets. Cycles are blocked. Inline editing requires single selection.
- ListDrawerSettings supports Expanded, ShowPaging, NumberOfItemsPerPage, ShowItemCount, DraggableItems, HideAddButton, HideRemoveButton and IsReadOnly. Native serialized lists use Unity property edits. Nested Odin list drafts keep Save and Cancel. Native list customization is for single selection.
- To check manually, attach the example in a temporary scene, expand Stats and compare both columns. Switch tabs twice. Change the element and undo. Assign a Sprite, then a disposable ScriptableObject to test inline editing and undo. Add six hits and move one across the page boundary using the arrows. Reopen the scene to check persistence.

