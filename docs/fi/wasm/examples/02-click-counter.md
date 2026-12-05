---
title: "02: Napsautuslaskuri"
description: Käyttöliittymän painike kasvattaa TextMeshPro-tekstissä näkyvää laskuria Unityn pysyvän kutsun uudelleenkytkennän kautta.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Tässä esimerkissä käyttöliittymän painike kutsuu WASM-skriptiä. Tapahtuman `UnityEngine.UI.Button.onClick` pysyvä kutsu kohdistuu `ClickCounter`-käyttäytymiskomponentin `public`-metodiin, jolla on attribuutti `[ExternallyVisible]`. CCK kytkee kutsun koonnissa uudelleen, ja napsautus välittyy WASM-vierasmoduulille kutsuna `TriggerScriptEvent("OnClicked")`. Laskurin arvo näkyy `TextMeshProUGUI`-tekstissä.

## Skenen valmistelu (maailman konteksti)

Luo maailmakoordinaatistossa näkyvä `Canvas` ja lisää sen alle kaksi lapsiobjektia, joissa on komponentit `Button` (`UnityEngine.UI.Button`) ja lukeman näyttävä `TextMeshProUGUI`. Voit lisätä toisen `Button`-komponentin laskurin nollaamista varten.

Lisää GameObject, jossa on `ClickCounter`-komponentti, ja vedä lukeman tekstikomponentti `Display`-kenttään. Valitse painikkeen **OnClick ()** -luettelossa kohteeksi `ClickCounter`-komponentti ja metodiksi `OnClicked`. Jos lisäsit nollauspainikkeen, valitse sen luettelossa metodiksi `OnResetClicked`. Lisää `CCKWasmProjectDescriptor` sisältöjuureen eli maailman juuriobjektiin.

Skripti toimii ilman viitettä painikkeeseen. `UnityEngine.UI.Button` ei kuulu Unityn rajapinnan sidontoihin, joten kytkentä hoidetaan kokonaan pysyvillä kutsuilla.

## Koodi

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

Lähdetiedosto on `examples/02_ClickCounter.cs`.

## Mitä koonnissa tapahtuu

Kun `Button.onClick`-tapahtuman `PersistentCall`-kutsu kohdistuu `WasmBehaviour`-komponenttiin, `m_Target` ohjataan saman GameObjectin korvaavaan `WasmRuntimeBehaviour`-komponenttiin. Kentän `m_MethodName` arvoksi tulee `TriggerScriptEvent`, kun takaisinkutsu ei palauta arvoa, kuten `OnClicked`. Alkuperäinen metodinimi `"OnClicked"` tallennetaan kenttään `m_StringArgument`.

Ajon aikana napsautus kutsuu metodia `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, joka välittää metodin nimen vierasmoduulin vientiin `scripting_call_trigger_script_event`. Koonnissa luotu välityskoodi etsii tämän käyttäytymiskomponentin metodin `OnClicked` ja kutsuu sitä. Välityskoodi löytää vain attribuutilla `[ExternallyVisible]` merkityt metodit, joten lisää attribuutti jokaiseen UnityEventin kohdemetodiin.

[Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md) kuvaa koko mekanismin, myös tyypitetyn argumentin välittämiseen käytettävän kahden kutsun mallin.

## Esimerkkejä tyypitetyistä argumenteista

| Metodi | Uudelleenkytkentä |
| --- | --- |
| `AddAmount(int)` | Anna Inspectorissa kiinteä int-argumentti. Koonti lisää kutsuparin `set__InternalEventIntArg(42)` ja `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Käytä samaa tapaa. Kutsupari on `set__InternalEventStringArg` ja `TriggerScriptEventString`. |

Argumentillisen metodin voi kytkeä uudelleen vain, jos sillä on yksi argumentti. Katso tarkat säännöt kohdasta [Skriptin omat tapahtumat UnityEvent-kytkennöissä](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Käyttöoikeusmalli

Unityn syöte käynnistää tapahtuman `Button.onClick`. Kutsu etenee pysyvän kutsun, `WasmRuntimeBehaviour`-komponentin ja vierasmoduulin viennin kautta metodiisi. Kenttään `TextMeshProUGUI.text` kirjoittaminen edellyttää, että teksti kuuluu omaan sisältöösi (käyttöalue `Self`). Samassa maailmassa oleva teksti täyttää ehdon.

## Kokeile itse

Voit lisätä toisen `TextMeshProUGUI`-tekstin, joka näyttää viimeisestä napsautuksesta kuluneen ajan. Laske aika `Time.time`-arvojen erotuksesta metodissa `Update`. Voit käyttää myös liukusäädintä. Kytke sen `onValueChanged(float)` `public`-metodiin, jolla on attribuutti `[ExternallyVisible]` ja allekirjoitus `void SetStep(float)`. Uudelleenkytkentä toimii yksittäisellä liukulukuargumentilla. Jos haluat säilyttää lukeman istuntojen välillä, yhdistä tämä esimerkki ohjeeseen [05: Tiedostoon tallentava muistio](05-file-storage-notepad.md).

[Tapahtumat](../events.md) luettelee argumenttityypit, joita skriptin metodi voi ottaa vastaan.
