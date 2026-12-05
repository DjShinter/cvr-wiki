---
title: "02: Click Counter"
description: Button sa UI na nagdaragdag sa bilang na ipinapakita sa TextMeshPro label gamit ang pag-redirect ng persistent call ng Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Ipinapakita ng halimbawang ito kung paano tumatawag ang isang button sa UI sa WASM script. Ang target ng persistent call na `UnityEngine.UI.Button.onClick` ay isang `public` na method na may `[ExternallyVisible]` sa behaviour na `ClickCounter`. Nire-redirect ng CCK ang tawag sa build para makarating ang click sa WASM guest bilang `TriggerScriptEvent("OnClicked")`. Makikita ang bilang sa label na `TextMeshProUGUI`.

## Pag-set up ng scene (context ng world)

Gumawa ng `Canvas` na nagre-render sa world space. Lagyan ito ng dalawang child, isang `Button` (`UnityEngine.UI.Button`) at isang `TextMeshProUGUI` para ipakita ang bilang. Puwede kang magdagdag ng isa pang `Button` para sa pag-reset.

Gumawa ng GameObject na may component na `ClickCounter` at i-drag ang text na pagpapakitaan ng bilang papunta sa field na `Display`. Sa listahang **OnClick ()** ng button, gawing target ang component na `ClickCounter` at piliin ang `OnClicked`. Sa listahan ng reset button, piliin ang `OnResetClicked`. Maglagay ng `CCKWasmProjectDescriptor` sa root ng content (ang world).

Walang hawak na reference sa button ang script. Wala sa saklaw ng mga binding ng Unity ang `UnityEngine.UI.Button`, kaya nasa persistent call ang buong koneksiyon.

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

Nasa `examples/02_ClickCounter.cs` ang source file.

## Ano ang nangyayari sa build

Para sa bawat `PersistentCall` sa `Button.onClick` na naka-target sa isang `WasmBehaviour`, inililipat ang `m_Target` sa kapalit na `WasmRuntimeBehaviour` sa parehong GameObject. Pinapalitan ang `m_MethodName` ng `TriggerScriptEvent` para sa mga void na callback gaya ng `OnClicked`. Sine-save ang orihinal na pangalan ng method na `"OnClicked"` bilang `m_StringArgument`.

Sa runtime, tatawagin ng click ang `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, na nagpapasa ng pangalan ng method sa guest export na `scripting_call_trigger_script_event`. Hahanapin ng nabuong dispatcher ang `OnClicked` sa behaviour na ito at tatawagin ito. Mga method lang na may `[ExternallyVisible]` ang puwedeng tawagin ng dispatcher, kaya lagyan ng attribute na iyon ang bawat target ng UnityEvent.

Nasa [Pag-redirect ng mga Event ng Unity](../unity-events-rewiring.md) ang buong proseso, pati ang paraan na gumagamit ng dalawang tawag para sa mga argument na may type.

## Mga halimbawa ng argument na may type

| Method | Pag-redirect |
| --- | --- |
| `AddAmount(int)` | I-bind ito sa Inspector gamit ang static na int bilang argument. Ipinapasok ng processor ang pares na `set__InternalEventIntArg(42)` + `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Pareho ang proseso gamit ang `set__InternalEventStringArg` + `TriggerScriptEventString`. |

Mga method lang na may iisang argument ang puwedeng i-redirect. Nasa [Mga Event](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) ang mga tuntunin.

## Mga pahintulot

Mula sa input ng Unity, dumadaan ang tawag sa `Button.onClick`, sa persistent call, sa `WasmRuntimeBehaviour` at sa guest export bago makarating sa method mo. Para makapagsulat sa `TextMeshProUGUI.text`, dapat nasa sarili mong content ang label (saklaw na `Self`). Pasok dito ang label na nasa parehong world.

## Mga puwedeng subukan

Magdagdag ng isa pang `TextMeshProUGUI` na nagpapakita kung gaano na katagal mula noong huling click. Gamitin ang `Time.time` para kuwentahin ang diperensiya sa `Update`. Puwede ka ring gumamit ng slider. I-target ang `onValueChanged(float)` nito sa `public` na method na may `[ExternallyVisible]`, gaya ng `void SetStep(float)`, dahil puwedeng i-redirect ang iisang float na argument. Para ma-save ang bilang sa pagitan ng mga session, isama ang [05: Notepad na may Storage ng File](05-file-storage-notepad.md).

Nasa [Mga Event](../events.md) ang mga type ng argument na puwedeng tanggapin ng isang method sa script.
