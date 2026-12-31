---
title: Clicker Game
description: A single-player clicker game for worlds where reaching a count threshold unlocks objects in the scene.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
---

This is a single-player clicker for a world. A button increments a counter, and each time the counter crosses a threshold you set, the matching `GameObject` becomes visible (a pedestal, a decoration, a door). Everything is local state with no networking, so every player has their own count. The tier table is set up in the inspector, the script's state lives in fields, and the HUD only updates when the state changes. The script uses nothing world-only, so it also runs in a prop.

## Scene setup

1. Build a world-space Canvas with two buttons, Click and Reset, and two `TextMeshProUGUI` labels for the count and the hint.
2. Put a `Clicker` component on a GameObject in the world and drag the labels into `Count Label` and `Hint Label`.
3. Wire the Click button's On Click () to `OnClicked` and the Reset button's to `OnResetClicked`.
4. Fill the `Tiers` array. Each tier has a `Threshold`, an `Unlock` GameObject to show and a `Label` for the hint text.
5. Make the tier GameObjects inactive. The script turns them on as the count crosses their thresholds.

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

You can also download it as [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs).

`Tier` is a `[Serializable]` struct, and the CCK generates the code that saves its inspector values, so declare such nested types `partial` like the behaviour itself. Without `partial` the script still compiles, but no saving code is generated for the struct, and as soon as `Tiers` has an entry the CCK build stops with an `InvalidCastException` while it saves the inspector values.

## Tips and common mistakes

`count` starts at `0` on every load. To pick a starting count in the inspector, declare it `[SerializeField] private int count;`, because Unity does not show a `[WasmSerialized]` private field. Set the tiers up in the inspector rather than building them from code at runtime, since being able to drag and drop them is the whole point of the table.

Only touch the scene when the tier changes. Looping over the tier array on every click is cheap, and the `SetActive` calls only run when `newUnlocked` differs from `unlockedIndex`, so there is one `SetActive(...)` per tier transition rather than per click. You don't need a `StringBuilder` per click either: string interpolation once per event is fine, and thousands of clicks per second still fit.

If you want persistence, don't write `count` to `FileStorage` on every click. Save on reset, on an unlock or on a short idle timer, as [Idle](idle.md) does. And unless you have a multi-player mode, don't sync the count over the network at all. Clicker games are usually personal progress, and networking brings ownership problems with it.

## Test it

Use Build & Test in the CCK's builder. Click until the count passes the first threshold and check that the first tier's object appears and the hint moves on to the next tier. Press Reset to hide everything again. The count starts from zero on every load, since nothing is saved.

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
