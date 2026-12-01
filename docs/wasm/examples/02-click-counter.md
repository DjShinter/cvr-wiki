---
title: "02: Click Counter"
description: A UI button increments a counter displayed in a TextMeshPro label, via Unity persistent event rewiring.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
---

TL;DR: A `UnityEngine.UI.Button.onClick` persistent call targets a `public`, `[ExternallyVisible]` method on the `ClickCounter` behaviour. At CCK build time that call is rewritten so the click reaches the WASM guest as `TriggerScriptEvent("OnClicked")`, and the counter renders into a `TextMeshProUGUI` label.

## Scene setup (World context)

Create a `Canvas` with world-space rendering. Give it a `Button` (`UnityEngine.UI.Button`) as a child and a `TextMeshProUGUI` as another child for the display. A second `Button` for reset is optional.

Add a GameObject with the `ClickCounter` component and drag the display text into the `Display` field. In the button's **OnClick ()** list, target the `ClickCounter` component and pick `OnClicked`. In the reset button's **OnClick ()** list, target `OnResetClicked`. Put a `CCKWasmProjectDescriptor` on the content (world) root.

The script holds no reference to the button. `UnityEngine.UI.Button` is not in the bound Unity surface, so the wiring lives entirely in the persistent-call system.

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

At runtime the click calls `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, which reaches the guest export `scripting_call_trigger_script_event` with the method name. The generated dispatcher looks up `OnClicked` on this behaviour and invokes it. Mark every UnityEvent target `[ExternallyVisible]` so the generated dispatcher exposes it.

See [Unity Events Rewiring](../unity-events-rewiring.md) for the full mechanism, including the two-call form used for typed arguments.

## Typed argument examples

| Method | Rewiring |
| --- | --- |
| `AddAmount(int)` | Bind it with a static int argument in the inspector. The processor inserts a `set__InternalEventIntArg(42)` + `TriggerScriptEventInt("AddAmount")` pair. |
| `SetLabel(string)` | The same with `set__InternalEventStringArg` + `TriggerScriptEventString`. |

Only single-argument methods can be rewired. See [Events](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Permission model

The call chain is Unity input, then `Button.onClick`, the persistent call, `WasmRuntimeBehaviour`, the guest export, and finally your method. Writing `TextMeshProUGUI.text` requires the label to be inside your own content (scope `Self`), which a label in the same world satisfies.

## Extensions to try

Add a `TextMeshProUGUI` for time since last click, computing `Time.time` deltas in `Update`. Add a slider whose `onValueChanged(float)` calls a `public`, `[ExternallyVisible]` `void SetStep(float)`; a single float argument can be rewired.

To persist the count across sessions, combine this with [05: File Storage Notepad](05-file-storage-notepad.md).

## Related

See [Unity Events Rewiring](../unity-events-rewiring.md) for the full details and [Events](../events.md) for supported script-method argument types.
