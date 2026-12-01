---
title: "02: Click Counter"
description: A UI button that increments a counter shown in a TextMeshPro label, wired through Unity persistent event rewiring.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
---

This example shows how a UI button calls into a WASM script. The `UnityEngine.UI.Button.onClick` persistent call targets a `public`, `[ExternallyVisible]` method on the `ClickCounter` behaviour, and at CCK build time that call is rewritten so the click reaches the WASM guest as `TriggerScriptEvent("OnClicked")`. The count shows up in a `TextMeshProUGUI` label.

## Scene setup (World context)

Create a `Canvas` with world-space rendering and give it two children: a `Button` (`UnityEngine.UI.Button`) and a `TextMeshProUGUI` for the display. A second `Button` for reset is optional.

Add a GameObject with the `ClickCounter` component and drag the display text into the `Display` field. In the button's **OnClick ()** list, target the `ClickCounter` component and pick `OnClicked`, and in the reset button's list target `OnResetClicked`. Put a `CCKWasmProjectDescriptor` on the content (world) root.

Notice that the script never holds a reference to the button. `UnityEngine.UI.Button` is not in the bound Unity surface, so the wiring lives entirely in the persistent-call system.

## Code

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

Source file: `examples/02_ClickCounter.cs`.

## What happens at build time

For each `PersistentCall` on `Button.onClick` that targets a `WasmBehaviour`, the `m_Target` is redirected to the replacement `WasmRuntimeBehaviour` on the same GameObject. The `m_MethodName` is replaced with `TriggerScriptEvent` (for void callbacks like `OnClicked`), and the original method name `"OnClicked"` is stored as the `m_StringArgument`.

At runtime the click calls `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, which reaches the guest export `scripting_call_trigger_script_event` with the method name, and the generated dispatcher looks up `OnClicked` on this behaviour and invokes it. The dispatcher only exposes methods marked `[ExternallyVisible]`, so put that attribute on every UnityEvent target.

[Unity Events Rewiring](../unity-events-rewiring.md) covers the full mechanism, including the two-call form used for typed arguments.

## Typed argument examples

| Method | Rewiring |
| --- | --- |
| `AddAmount(int)` | Bind it with a static int argument in the inspector. The processor inserts a `set__InternalEventIntArg(42)` + `TriggerScriptEventInt("AddAmount")` pair. |
| `SetLabel(string)` | The same with `set__InternalEventStringArg` + `TriggerScriptEventString`. |

Only single-argument methods can be rewired ([Events](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) has the rules).

## Permission model

The call goes from Unity input to `Button.onClick`, then through the persistent call, `WasmRuntimeBehaviour` and the guest export before it reaches your method. Writing `TextMeshProUGUI.text` requires the label to be inside your own content (scope `Self`), which a label in the same world satisfies.

## Things to try

You could add a second `TextMeshProUGUI` that shows the time since the last click, computing `Time.time` deltas in `Update`. A slider also works: point its `onValueChanged(float)` at a `public`, `[ExternallyVisible]` `void SetStep(float)`, since a single float argument can be rewired. To keep the count across sessions, combine this with [05: File Storage Notepad](05-file-storage-notepad.md).

[Events](../events.md) lists the argument types a script method can take.
