---
title: "02: Klikkteller"
description: En knapp i brukergrensesnittet øker telleren i et TextMeshPro-tekstfelt via et vedvarende Unity-kall som CCK kobler om.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Eksemplet viser hvordan en knapp i brukergrensesnittet kaller en metode i et WASM-skript. I `UnityEngine.UI.Button.onClick` er det vedvarende kallet koblet til en `public` metode med attributtet `[ExternallyVisible]` på komponenten `ClickCounter`. Under bygging kobler CCK om kallet slik at et klikk når WASM-gjesten som `TriggerScriptEvent("OnClicked")`. Tellerverdien vises i et `TextMeshProUGUI`-tekstfelt.

## Sceneoppsett (verdenskontekst) [#scene-setup-world-context]

Opprett et `Canvas` som gjengis i verdenskoordinater, og legg til to underordnede objekter, en `Button` (`UnityEngine.UI.Button`) og et `TextMeshProUGUI`-tekstfelt for tellerverdien. Hvis du vil ha en knapp for nullstilling, legger du til en ekstra `Button`.

Legg til et GameObject med komponenten `ClickCounter` og dra tekstfeltet til `Display`. Velg `ClickCounter` som mål i knappens **OnClick ()**-liste, og velg deretter `OnClicked`. Velg `OnResetClicked` i den tilsvarende listen for nullstillingsknappen. Legg en `CCKWasmProjectDescriptor` på innholdets rotobjekt, altså på verdenens rotobjekt.

Hele koblingen ligger i systemet for vedvarende kall fordi `UnityEngine.UI.Button` mangler en Unity-binding. Skriptet har derfor ingen referanse til knappen.

## Kode [#code]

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

Kildekoden ligger i `examples/02_ClickCounter.cs`.

## Omkobling under bygging [#what-happens-at-build-time]

For hvert `PersistentCall` i `Button.onClick` med en `WasmBehaviour` som mål endrer CCK `m_Target` til å peke på `WasmRuntimeBehaviour`, som erstatter skriptkomponenten på samme GameObject. For callbacker uten returverdi setter CCK `m_MethodName` til `TriggerScriptEvent`. Med `OnClicked` som callback lagrer CCK det opprinnelige metodenavnet `"OnClicked"` i `m_StringArgument`.

Når spilleren klikker på knappen, sender `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")` metodenavnet til gjesteeksporten `scripting_call_trigger_script_event`. Den genererte koden slår så opp `OnClicked` på denne skriptkomponenten og kaller metoden. Koden gjør bare metoder med attributtet `[ExternallyVisible]` tilgjengelige, så merk alle metoder som skal kunne kalles fra en UnityEvent.

Siden om [omkobling av Unity-hendelser](../unity-events-rewiring.md) beskriver hele mekanismen, inkludert hvordan to kall overfører et argument av en bestemt type.

## Eksempler på argumenter med angitt type [#typed-argument-examples]

| Metode | Omkobling |
| --- | --- |
| `AddAmount(int)` | Angi et statisk heltallsargument i Inspector når du kobler til metoden. Under bygging setter CCK inn kallparet `set__InternalEventIntArg(42)` + `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Samme fremgangsmåte, med kallparet `set__InternalEventStringArg` + `TriggerScriptEventString`. |

Denne omkoblingen gjelder bare metoder med ett argument. Reglene står på siden om [hendelser](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Tillatelsesmodell [#permission-model]

Unity sender klikket fra inndatasystemet til `Button.onClick`. Derfra går kallet via det vedvarende kallet, `WasmRuntimeBehaviour` og gjesteeksporten før det når skriptmetoden. Skriving til `TextMeshProUGUI.text` krever at tekstfeltet ligger i samme innhold som skriptet (tilgangsområdet `Self`), slik tekstfeltet i denne verdenen gjør.

## Forslag til utprøving [#things-to-try]

Legg til et ekstra `TextMeshProUGUI`-tekstfelt som viser hvor lenge det er siden forrige klikk, og beregn tiden som differansen mellom verdiene fra `Time.time` i `Update`. Du kan også koble en glidebryters `onValueChanged(float)` til en `public` metode med attributtet `[ExternallyVisible]`, for eksempel `void SetStep(float)`, fordi omkoblingen støtter metoder med ett flyttallsargument. Vil du beholde tellerverdien mellom økter, kan du kombinere dette skriptet med [05. Notisblokk med fillagring](05-file-storage-notepad.md).

Siden om [hendelser](../events.md) lister opp argumenttypene en skriptmetode kan ta imot.
