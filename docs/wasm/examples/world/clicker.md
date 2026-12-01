---
title: Clicker Game
description: A single-player clicker game for worlds where reaching a count threshold unlocks objects in the scene.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
---

A button increments a counter, and each time the counter crosses a configured threshold the matching `GameObject` becomes visible (a pedestal, a decoration, a door). Everything is local state with no networking, so every player has their own count. The tier table is set up in the inspector, state lives in `[WasmSerialized]` fields, and the HUD only updates when the state changes.

## Scene setup

Build a world Canvas with two buttons, "Click" (`onClick` → `OnClicked`) and "Reset" (`onClick` → `OnResetClicked`), plus two `TextMeshProUGUI`s named `countLabel` and `hintLabel`.

Put a `Clicker` component on the world root, wire the two TMP fields and fill the `tiers[]` array in the inspector. Each tier points at a `GameObject` to toggle and carries a threshold and a human-readable label. Start the tier GameObjects inactive, and the script enables them as the count crosses their thresholds.

## Code

```csharp
public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    // Start, OnResetClicked, ApplyTiers and the label helpers are in the full source below.
}
```

Source file: `examples/world/Clicker.cs`.

`Tier` is a `[Serializable]` struct with a `GameObject` and a `string`, so the CCK source generator emits serialization code for it. Declare such nested types `partial` so the generated half can attach to them.

## Tips and common mistakes

Keep `count` `[WasmSerialized]` so an inspector-set starting value carries into the runtime. Set the tiers up in the inspector rather than building them from code at runtime, since being able to drag and drop them is the whole point of the table.

Only touch the scene when the tier changes. Looping over the tier array on every click is cheap guest code, and the `SetActive` calls only run when `newUnlocked` differs from `unlockedIndex`, so there is one `SetActive(...)` per tier transition rather than per click. You don't need a `StringBuilder` per click either: string interpolation once per event is fine, and thousands of clicks per second still fit.

If you want persistence, don't write `count` to `FileStorage` on every click. Save on reset, on an unlock or on a short idle timer, as [Idle](idle.md) does. And unless you have a multi-player mode, don't sync the count over the network at all. Clicker games are usually personal progress, and networking brings ownership problems with it.

## Validator

Paste `Clicker.cs` into the [validator](../../validator.mdx) with the **World** context. It uses nothing world-only, so it would also run in a prop.

## Extending it

An auto-clicker that adds to the count over time leads into [Idle](idle.md). For an upgrade cost, subtract a cost from `count` when an upgrade unlocks and refund it on reset. For audio feedback, add an `AudioSource` child and play a clip in `OnClicked` (`AudioSource.Play()` is bound).

## Full source

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    void Start()
    {
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        unlockedIndex = -1;
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    private void ApplyTiers(bool force = false)
    {
        if (tiers == null) return;
        int newUnlocked = unlockedIndex;
        for (int i = 0; i < tiers.Length; i++)
        {
            if (count >= tiers[i].threshold) newUnlocked = i;
        }
        if (newUnlocked == unlockedIndex && !force) return;

        for (int i = 0; i < tiers.Length; i++)
        {
            if (tiers[i].unlock == null) continue;
            tiers[i].unlock.SetActive(i <= newUnlocked);
        }
        unlockedIndex = newUnlocked;
        RefreshHintLabel();
    }

    private void RefreshCountLabel()
    {
        if (countLabel != null) countLabel.text = $"{count}";
    }

    private void RefreshHintLabel()
    {
        if (hintLabel == null || tiers == null) return;
        int next = unlockedIndex + 1;
        if (next >= tiers.Length)
        {
            hintLabel.text = "All unlocked!";
            return;
        }
        int need = tiers[next].threshold - count;
        hintLabel.text = need > 0
            ? $"{need} more for \"{tiers[next].label}\""
            : $"Next: {tiers[next].label}";
    }
}
```
