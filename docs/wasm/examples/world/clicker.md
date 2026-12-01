---
title: Clicker Game
description: Simple single-player clicker game with threshold-based unlocks. World context.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
---

TL;DR: A button increments a counter; each time the counter crosses a configured threshold, the matching `GameObject` becomes visible (a pedestal, a decoration, a door). Pure local state with no networking, so every player has their own count. Demonstrates `[WasmSerialized]` state, an inspector-configured tier table and HUD updates gated on state change.

## Scene setup

Build a world Canvas with two buttons, "Click" (`onClick` → `OnClicked`) and "Reset" (`onClick` → `OnResetClicked`), plus two `TextMeshProUGUI`s named `countLabel` and `hintLabel`.

Put a `Clicker` component on the world root with the two TMP fields wired and a `tiers[]` array filled in the inspector. Each tier points at a `GameObject` to toggle and carries a threshold + human-readable label. Start the tier GameObjects inactive; the script enables them as the count crosses their thresholds.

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

## Dos

**Keep `count` `[WasmSerialized]`** so an inspector-set starting value carries into the runtime.

**Only touch the scene when the tier changes.** Looping the tier array on every click is cheap guest code; the `SetActive` calls only run when `newUnlocked` differs from `unlockedIndex`. **Use `SetActive(...)` once per tier transition**, not every click.

**Pre-configure tiers in the inspector** rather than building them from code at runtime. Drag-and-drop is the point.

## Don'ts

**Don't allocate a new `StringBuilder` per click.** String interpolation once per event is fine; thousands of clicks per second still fits.

**Don't write `count` to `FileStorage` on every click.** If you want persistence, save on reset, on an unlock, or on a short idle timer. See [Idle](idle.md) for the pattern.

**Don't sync the count over the network** unless you have a multi-player mode. Clicker games are typically personal progress; networking adds ownership complexity.

## Validator

Paste `Clicker.cs` into the [validator](../../validator.mdx) with the **World** context. It uses nothing world-only, so it would also run in a prop.

## Extensions

An auto-clicker that adds to the count over time leads into [Idle](idle.md). For an upgrade cost, subtract a cost from `count` when an upgrade unlocks and refund it on reset. For audio feedback, add an `AudioSource` child and play a clip in `OnClicked`; `AudioSource.Play()` is bound.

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
