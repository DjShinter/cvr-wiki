---
title: "02: Click Counter"
description: A UI button that increments a counter shown in a TextMeshPro label, wired to the script in the button's On Click list.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
---

This example builds a world-space button that counts clicks and shows the total in a TextMeshPro label. It shows how a UI button, or any other UnityEvent, calls a method on your script: you pick the method in the button's On Click list, and the method has to be `public` and marked `[ExternallyVisible]`. It is written for a world, and it also works in a prop.

## Scene setup

1. Create a `Canvas` set to World Space rendering in your world.
2. Add a `Button` (`UnityEngine.UI.Button`) and a `TextMeshProUGUI` label as children. A second `Button` for reset is optional.
3. Create a GameObject, add the `ClickCounter` component and drag the label into `Display`.
4. In the button's On Click () list, add an entry, drag in the GameObject with `ClickCounter` and pick `ClickCounter > OnClicked`. Do the same on the reset button with `OnResetClicked`.

The script never holds a reference to the button. `UnityEngine.UI.Button` is not available to scripts, so you can't add listeners from code; the wiring lives in the inspector.

## Code

This script runs in a world or a prop.

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

You can also download it as [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs).

## How the click reaches your method

When you build, the CCK rewrites every UnityEvent entry that points at one of your scripts so that the game can call the method by name. The Unity console prints a `[RewireUnityEvents]` line for each entry it handled. In game, the click then runs your method like any other event.

Two rules decide whether that works. The method must be `public`, or Unity won't list it in the dropdown. And it must have `[ExternallyVisible]`: the CCK only makes methods with that attribute callable from events, and a click on an entry whose method lacks it simply does nothing.

| Method | How to bind it |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | No argument. Pick the method in the On Click () list. |
| `AddAmount(int)` | Pick it and type the number into the entry (a static argument), for example `5`. |
| `SetLabel(string)` | The same, with a static string argument. |

A method can take no argument or one argument of type `int`, `float`, `string`, `bool` or a `UnityEngine.Object`. Besides a static value typed into the entry, the argument can also come from the event itself, for example the `float` of a `Slider`'s On Value Changed or the `string` of an input field. [Events](../events.md#calling-your-methods-from-unity-events) has the full rules.

## Where it works

In a world, the label is part of the world's scene, so the script may write it. In a prop it works the same as long as the label is inside the prop. Writing `text` on a label that belongs to other content throws an exception that says the target is not your own content. On an avatar the label write throws in the current game build ([Avatar Context Examples](avatar/index.md)).

The count is per client: every player has their own, and nobody else sees your clicks. [06: Networked Counter](06-networked-counter.md) shares it.

## Test it

Use Build & Test in the CCK's builder. In game, click the button with the laser or your mouse and watch the label count up, then press reset. If clicking does nothing, check the On Click () entry still points at `ClickCounter` and that the method has `[ExternallyVisible]`, then look in the game log ([Game Logs](/logs/)) for an exception.

## Things to try

Add a second `TextMeshProUGUI` that shows the time since the last click, computed from `Time.time` in `Update`. Point a `Slider`'s On Value Changed (Single) at a new `public`, `[ExternallyVisible]` `void SetStep(float)` and pick the dynamic entry so the slider's value is passed in. To keep the count between sessions, combine this with [05: File Storage Notepad](05-file-storage-notepad.md).

[Unity Events Rewiring](../unity-events-rewiring.md) covers the build step in more depth.
