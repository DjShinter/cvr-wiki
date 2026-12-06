---
title: "02: Napsautuslaskuri"
description: Painike kasvattaa TextMeshProlla näytettävää laskuria, kun Unityn pysyvä kutsu kytketään WASM-skriptiin.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Esimerkissä käyttöliittymän painike kutsuu WASM-skriptiä ja kasvattaa laskurin arvoa. Tapahtuman `UnityEngine.UI.Button.onClick` pysyvän kutsun kohteena on `ClickCounter`-komponentin `public`-metodi, joka on merkitty attribuutilla `[ExternallyVisible]`. CCK kytkee kutsun koonnissa uudelleen, jotta painikkeen napsautus välittyy WASM-vierasmoduuliin kutsuna `TriggerScriptEvent("OnClicked")`. Laskurin lukema näkyy `TextMeshProUGUI`-komponentissa.

## Maailman skenen valmistelu [#scene-setup-world-context]

Luo maailmakoordinaatistossa renderöitävä `Canvas` ja lisää sen alle kaksi lapsiobjektia. Lisää toiseen `Button` (`UnityEngine.UI.Button`) ja toiseen laskurin lukeman näyttävä `TextMeshProUGUI`. Lisää halutessasi toinen `Button` laskurin nollaamista varten.

Lisää GameObject, jossa on `ClickCounter`-komponentti, ja vedä lukeman näyttävä tekstikomponentti `Display`-kenttään. Aseta painikkeen **OnClick ()** -luettelossa kutsun kohteeksi `ClickCounter` ja valitse metodiksi `OnClicked`. Jos skenessä on myös nollauspainike, valitse sen vastaavassa luettelossa saman komponentin metodi `OnResetClicked`. Lisää `CCKWasmProjectDescriptor` sisällön juuriobjektiin eli maailman juuriobjektiin.

Skripti ei missään vaiheessa säilytä viitettä painikkeeseen, sillä `UnityEngine.UI.Button` ei kuulu WASMille sidottuun Unity-rajapintaan. Kytkentä perustuu kokonaan Unityn pysyviin kutsuihin.

## Koodi [#code]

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

Esimerkin koodi on tiedostossa `examples/02_ClickCounter.cs`.

## Kutsun uudelleenkytkentä koonnissa [#what-happens-at-build-time]

Kun `Button.onClick`-tapahtuman `PersistentCall` kohdistuu `WasmBehaviour`-komponenttiin, CCK vaihtaa kentän `m_Target` kohteeksi samalla GameObjectilla olevan korvaavan `WasmRuntimeBehaviour`-komponentin. Jos takaisinkutsu ei palauta arvoa, CCK asettaa kentän `m_MethodName` arvoksi `TriggerScriptEvent`. Esimerkiksi takaisinkutsun `OnClicked` nimi tallennetaan merkkijonona `"OnClicked"` kenttään `m_StringArgument`.

Ajon aikana painikkeen napsautus käynnistää kutsun `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, joka välittää metodin nimen vierasmoduulin vientiin `scripting_call_trigger_script_event`. Koonnissa luotu kutsunvälittäjä hakee sitten kyseiseltä käyttäytymiskomponentilta metodin `OnClicked` ja kutsuu sitä. Lisää attribuutti `[ExternallyVisible]` jokaiseen UnityEventin kohdemetodiin, sillä kutsunvälittäjä voi kutsua vain sillä merkittyjä metodeja.

Koko kytkentä kuvataan sivulla [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md), jossa käsitellään myös tyypitetyn argumentin välittäminen kahdella kutsulla.

## Tyypitettyjen argumenttien esimerkit [#typed-argument-examples]

| Metodi | Uudelleenkytkentä |
| --- | --- |
| `AddAmount(int)` | Anna Inspectorissa kiinteä int-argumentti. Koonti lisää kutsuparin `set__InternalEventIntArg(42)` ja `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Käytä samaa tapaa. Kutsupari on `set__InternalEventStringArg` ja `TriggerScriptEventString`. |

Uudelleenkytkentä tukee argumentillisia metodeja, kunhan metodille välitetään vain yksi argumentti. Tarkat säännöt ovat kohdassa [Skriptin omat tapahtumat käyttöliittymän UnityEvent-kytkennöissä](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Käyttöoikeusmalli [#permission-model]

Unity välittää syötteen ensin tapahtumaksi `Button.onClick`, josta kutsu etenee kohdemetodiin pysyvän kutsun, `WasmRuntimeBehaviour`-komponentin ja vierasmoduulin viennin kautta. Arvon asettaminen ominaisuuteen `TextMeshProUGUI.text` edellyttää, että tekstikomponentti kuuluu skriptin omaan sisältöön (käyttöalue `Self`). Samassa maailmassa oleva tekstikomponentti täyttää ehdon.

## Lisäkokeilut [#things-to-try]

Lisää halutessasi toinen `TextMeshProUGUI`-komponentti näyttämään viimeisimmästä napsautuksesta kulunutta aikaa ja laske aika `Time.time`-arvojen erotuksena metodissa `Update`. Kokeile myös liukusäädintä kytkemällä sen tapahtuma `onValueChanged(float)` `public`-metodiin, jolla on attribuutti `[ExternallyVisible]` ja allekirjoitus `void SetStep(float)`. Kytkentä toimii, koska metodille välitetään yksi liukulukuargumentti. Säilytä laskurin lukema istuntojen välillä yhdistämällä tähän esimerkki [05: Tiedostoon tallentava muistio](05-file-storage-notepad.md).

Skriptin metodille voi välittää sivulla [Tapahtumat](../events.md) lueteltujen tyyppien argumentteja.
