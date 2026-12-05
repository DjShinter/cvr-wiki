---
title: "02: Kliktæller"
description: En knap i brugerfladen, der tæller klik i et TextMeshPro-tekstfelt ved hjælp af omlægning af Unity-hændelser.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Eksemplet viser, hvordan en knap i brugerfladen kalder et WASM-script. Kaldet til den faste hændelseslytter fra `UnityEngine.UI.Button.onClick` peger på en `public` metode med `[ExternallyVisible]` på scriptkomponenten `ClickCounter`. Under build omskriver CCK kaldet, så klikket når frem til WASM-gæsten som `TriggerScriptEvent("OnClicked")`. Antallet vises i et tekstfelt af typen `TextMeshProUGUI`.

## Opsætning af scenen (verdenskontekst)

Opret et `Canvas` i World Space med to underobjekter, en `Button` (`UnityEngine.UI.Button`) og en `TextMeshProUGUI` til visning af antallet. Du kan tilføje endnu en `Button` til at nulstille tælleren.

Tilføj et GameObject med komponenten `ClickCounter`, og træk visningsteksten over i feltet `Display`. Tilføj et kald i knappens liste **OnClick ()**, vælg komponenten `ClickCounter` som mål, og vælg `OnClicked`. Vælg `OnResetClicked` på nulstillingsknappen. Tilføj en `CCKWasmProjectDescriptor` på verdens rodobjekt.

Scriptet har ingen reference til knappen. `UnityEngine.UI.Button` har ingen binding i Unity-grænsefladen, så hele forbindelsen går gennem de faste hændelseslyttere.

## Kode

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

Kildefilen er `examples/02_ClickCounter.cs`.

## Hvad der sker under build

For hvert `PersistentCall` på `Button.onClick`, der peger på en `WasmBehaviour`, ændres `m_Target` til den `WasmRuntimeBehaviour`, der erstatter scriptkomponenten på samme GameObject. `m_MethodName` erstattes med `TriggerScriptEvent` for tilbagekald uden returværdi som `OnClicked`, og det oprindelige metodenavn `"OnClicked"` gemmes som `m_StringArgument`.

Under kørsel kalder et klik `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, som sender metodenavnet videre til gæstens eksport `scripting_call_trigger_script_event`. Den genererede hændelsesfordeler finder `OnClicked` på scriptkomponenten og kalder metoden. Fordeleren giver kun adgang til metoder med `[ExternallyVisible]`, så sæt attributten på hver metode, du vil kalde via en UnityEvent.

[Omlægning af Unity-hændelser](../unity-events-rewiring.md) gennemgår hele forløbet, også hvordan argumenter med en bestemt type sendes med to kald.

## Eksempler på argumenttyper

| Metode | Omlægning |
| --- | --- |
| `AddAmount(int)` | Tilknyt metoden med et statisk argument af typen int i Inspector. Buildprocessoren indsætter de to kald `set__InternalEventIntArg(42)` og `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Samme fremgangsmåde med `set__InternalEventStringArg` og `TriggerScriptEventString`. |

Omlægningen understøtter kun ét argument pr. metode (se reglerne under [Hændelser](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)).

## Tilladelsesmodel

Fra Unitys input går kaldet til `Button.onClick`, videre gennem kaldet til den faste hændelseslytter, `WasmRuntimeBehaviour` og gæstens eksport, før det når din metode. For at skrive til `TextMeshProUGUI.text` skal tekstfeltet ligge i dit eget indhold (adgangsområdet `Self`), hvilket et tekstfelt i samme verden gør.

## Prøv selv

Tilføj en ekstra `TextMeshProUGUI`, der viser tiden siden sidste klik, ved at beregne forskellen mellem værdierne fra `Time.time` i `Update`. Du kan også bruge en skyder. Sæt dens `onValueChanged(float)` til at kalde en `public` metode med `[ExternallyVisible]`, f.eks. `void SetStep(float)`, da omlægningen virker med ét argument af typen float. Hvis du vil gemme antallet mellem sessioner, kan du kombinere eksemplet med [05: Notesblok med fillager](05-file-storage-notepad.md).

Under [Hændelser](../events.md) finder du de argumenttyper, en scriptmetode kan tage imod.
