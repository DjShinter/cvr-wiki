---
title: "02: Counter para sa mga pag-click"
description: Button sa UI na nagdaragdag sa bilang na ipinapakita sa label ng TextMeshPro gamit ang pag-redirect ng mga persistent call ng Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Ipinapakita ng halimbawa kung paano nakakatawag sa WASM script ang isang button sa UI. Nakaturo ang persistent call na `UnityEngine.UI.Button.onClick` sa isang `public` na method na may `[ExternallyVisible]` sa behaviour na `ClickCounter`. Sa pag-build, nire-redirect ng CCK ang tawag para makarating sa WASM guest bilang `TriggerScriptEvent("OnClicked")` kapag na-click ang button. Sa label na `TextMeshProUGUI` lumalabas ang bilang.

## Pag-set up ng scene para sa world [#scene-setup-world-context]

Gumawa ng `Canvas` na nagre-render sa world space at lagyan ito ng dalawang child, isang `Button` (`UnityEngine.UI.Button`) at isang `TextMeshProUGUI` na magpapakita ng bilang. Opsyonal ang pangalawang `Button` para i-reset ang bilang.

Magdagdag ng GameObject na may component na `ClickCounter` at i-drag ang text na magpapakita ng bilang sa field na `Display`. Sa listahang **OnClick ()** ng button, itakda ang component na `ClickCounter` bilang target at piliin ang `OnClicked`. Sa listahan naman ng button para sa pag-reset, piliin ang `OnResetClicked`. Ilagay ang `CCKWasmProjectDescriptor` sa root ng content (ang world).

Dahil wala sa saklaw ng mga binding ng Unity ang `UnityEngine.UI.Button`, ang sistema ng mga persistent call ang nag-uugnay sa button at script. Walang reference ang script sa mismong button.

## Code ng script [#code]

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

Ang source file ay `examples/02_ClickCounter.cs`.

## Pag-redirect ng tawag sa build [#what-happens-at-build-time]

Sa bawat `PersistentCall` sa `Button.onClick` na nakaturo sa isang `WasmBehaviour`, inililipat ng build ang `m_Target` sa kapalit na `WasmRuntimeBehaviour` sa mismong GameObject. Itinatakda nito ang `m_MethodName` sa `TriggerScriptEvent` para sa mga void na callback gaya ng `OnClicked`, at iniimbak ang orihinal na pangalan ng method na `"OnClicked"` bilang `m_StringArgument`.

Kapag na-click ang button sa runtime, tinatawag ang `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, na nagpapasa ng pangalan ng method sa guest export na `scripting_call_trigger_script_event`. Doon makukuha ng nabuong dispatcher ang pangalan para hanapin at tawagin ang `OnClicked` sa behaviour. Mga method na may `[ExternallyVisible]` lamang ang inilalantad ng dispatcher, kaya lagyan ng attribute na iyon ang bawat target ng UnityEvent.

Inilalarawan sa [Pag-redirect ng mga Event ng Unity](../unity-events-rewiring.md) ang buong proseso, pati ang paggamit ng dalawang tawag para sa argument na may tiyak na type.

## Mga halimbawa ng argument na may tiyak na type [#typed-argument-examples]

| Method | Pag-redirect ng tawag |
| --- | --- |
| `AddAmount(int)` | I-bind ang method sa Inspector gamit ang static na int bilang argument. Magdaragdag ang processor ng dalawang magkasunod na tawag, `set__InternalEventIntArg(42)` at `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Ganoon din ang proseso, gamit naman ang `set__InternalEventStringArg` at `TriggerScriptEventString`. |

Mga method na may iisang argument lamang ang puwedeng i-redirect. Nakasaad ang mga tuntunin sa [Mga Event](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Mga pahintulot [#permission-model]

Nagsisimula ang tawag sa input ng Unity at dumaraan sa `Button.onClick`, sa persistent call, sa `WasmRuntimeBehaviour` at sa guest export bago makarating sa method ng script. Para makapagsulat sa `TextMeshProUGUI.text`, kailangang nasa loob ng content ng script ang label (saklaw na `Self`), gaya ng label sa parehong world.

## Mga pagsubok sa script [#things-to-try]

Para ipakita kung gaano na katagal mula sa huling pag-click, magdagdag ng pangalawang `TextMeshProUGUI` at gamitin ang mga value ng `Time.time` para kuwentahin ang diperensiya sa `Update`. Puwede ring gumamit ng slider. Itakda ang `onValueChanged(float)` nito na tumawag sa isang `public` na method na may `[ExternallyVisible]`, gaya ng `void SetStep(float)`, dahil puwedeng i-redirect ang tawag na may iisang float na argument. Para mapanatili ang bilang sa pagitan ng mga session, isama ang [05: Notepad na may storage ng file](05-file-storage-notepad.md).

Nakalista sa [Mga Event](../events.md) ang mga type ng argument na maaaring tanggapin ng method ng script.
