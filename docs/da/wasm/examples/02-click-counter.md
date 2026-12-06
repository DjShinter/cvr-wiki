---
title: "02: Kliktæller"
description: En knap, der opdaterer en kliktæller i et TextMeshPro-tekstfelt via Unitys faste hændelseslyttere.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Eksemplet bruger en knap i brugerfladen til at kalde et WASM-script. Kaldet til den faste hændelseslytter for `UnityEngine.UI.Button.onClick` peger på en `public` metode med `[ExternallyVisible]` på scriptkomponenten `ClickCounter`. CCK omlægger kaldet under build, så klikket når frem til WASM-gæsten som `TriggerScriptEvent("OnClicked")`. Scriptet opdaterer tælleren og viser antallet af klik i et tekstfelt af typen `TextMeshProUGUI`.

## Sceneopsætning (verdenskontekst) [#scene-setup-world-context]

Opret et `Canvas` i World Space med to underobjekter, ét med en `Button` (`UnityEngine.UI.Button`) til at registrere klik og ét med en `TextMeshProUGUI` til at vise antallet. Tilføj eventuelt endnu en `Button` til nulstilling.

Tilføj et GameObject med komponenten `ClickCounter`, og træk tekstfeltet til `Display`. Vælg `ClickCounter` som mål i knappens liste **OnClick ()**, og vælg derefter `OnClicked`. Hvis du har tilføjet en nulstillingsknap, så vælg `OnResetClicked` i dens liste. Placér en `CCKWasmProjectDescriptor` på indholdets rodobjekt, som her er verdenens rodobjekt.

Hele tilknytningen går gennem de faste hændelseslyttere, fordi `UnityEngine.UI.Button` ikke har nogen binding i Unity-grænsefladen. Scriptet har derfor ingen reference til knappen.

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

## Omlægning af kald under build [#what-happens-at-build-time]

For hvert `PersistentCall` på `Button.onClick`, der har en `WasmBehaviour` som mål, sætter CCK `m_Target` til den `WasmRuntimeBehaviour`, der overtager på samme GameObject. CCK sætter `m_MethodName` til `TriggerScriptEvent` for callbacks uden returværdi som `OnClicked` og gemmer det oprindelige metodenavn `"OnClicked"` i `m_StringArgument`.

Når spilleren klikker på knappen, sender `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")` metodenavnet videre til den eksporterede gæstefunktion `scripting_call_trigger_script_event`. Den genererede hændelsesfordeler bruger navnet til at finde og kalde `OnClicked` på scriptkomponenten. Da fordeleren kun gør metoder med `[ExternallyVisible]` tilgængelige, skal attributten sidde på hver metode, der skal kunne kaldes via en UnityEvent.

[Omlægning af Unity-hændelser](../unity-events-rewiring.md) beskriver hele forløbet, herunder hvordan to kald overfører et argument af en bestemt type.

## Eksempler på kald med argument [#typed-argument-examples]

| Metode | Omlægning |
| --- | --- |
| `AddAmount(int)` | Vælg et fast argument af typen int i Inspector, så buildprocessoren indsætter de to kald `set__InternalEventIntArg(42)` og `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Brug samme fremgangsmåde med de to kald `set__InternalEventStringArg` og `TriggerScriptEventString`. |

Ved kald med argument understøtter omlægningen kun metoder, der tager ét argument. Reglerne er beskrevet under [Hændelser](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Tilladelsesmodel [#permission-model]

Unitys input udløser `Button.onClick`, hvorefter kaldet når frem til din metode via den faste hændelseslytter, `WasmRuntimeBehaviour` og den eksporterede gæstefunktion. Skriveadgang til `TextMeshProUGUI.text` kræver, at tekstfeltet ligger i dit eget indhold (adgangsområdet `Self`), som her omfatter tekstfeltet i samme verden.

## Forslag til afprøvning [#things-to-try]

Tilføj eventuelt en ekstra `TextMeshProUGUI`, der viser tiden siden sidste klik, ved at beregne forskellen mellem værdier af `Time.time` i `Update`. Du kan også knytte en skyders `onValueChanged(float)` til en `public` metode med `[ExternallyVisible]` og signaturen `void SetStep(float)`, fordi omlægningen understøtter ét argument af typen float. Hvis tælleren skal bevare værdien mellem sessioner, kan du kombinere eksemplet med [05: Notesblok med fillager](05-file-storage-notepad.md).

Argumenttyperne for scriptmetoder står under [Hændelser](../events.md).
