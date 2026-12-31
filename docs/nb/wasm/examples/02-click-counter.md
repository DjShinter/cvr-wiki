---
title: "02: Klikkteller"
description: En knapp i brukergrensesnittet øker telleren i et TextMeshPro-tekstfelt og er koblet til skriptet i knappens On Click-liste.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

I dette eksemplet lager du en knapp i verdenskoordinater som teller klikk og viser summen i et TextMeshPro-tekstfelt. Eksemplet viser hvordan en knapp i brukergrensesnittet eller en annen UnityEvent kaller en metode i skriptet. Velg metoden i knappens On Click-liste. Metoden må være `public` og merket med `[ExternallyVisible]`. Eksemplet er laget for en verden, men fungerer også i en prop.

## Sceneoppsett [#scene-setup]

1. Opprett et `Canvas` i verdenen med gjengivelsesmodusen World Space.
2. Legg til en `Button` (`UnityEngine.UI.Button`) og et `TextMeshProUGUI`-tekstfelt som underordnede objekter. Legg eventuelt til en ekstra `Button` for nullstilling.
3. Opprett et GameObject, legg til komponenten `ClickCounter` og dra tekstfeltet til `Display`.
4. Legg til en oppføring i knappens On Click ()-liste, dra inn GameObject-et med `ClickCounter` og velg `ClickCounter > OnClicked`. Gjør det samme for nullstillingsknappen med `OnResetClicked`.

Skriptet har ingen referanse til knappen. `UnityEngine.UI.Button` er utilgjengelig for skript, så du kan ikke legge til hendelseslyttere fra kode. Koblingen ligger i Inspector.

## Kode [#code]

Skriptet kjører i en verden eller en prop.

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

Du kan også laste ned skriptet som [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs).

## Kobling mellom klikk og skriptmetode [#how-the-click-reaches-your-method]

Under bygging kobler CCK om alle UnityEvent-oppføringer som peker på et av skriptene dine, slik at spillet kan kalle metoden ved navn. Console i Unity viser en `[RewireUnityEvents]`-linje for hver oppføring CCK har behandlet. I spillet kjører et klikk deretter metoden på samme måte som en hvilken som helst annen hendelse.

To regler avgjør om dette fungerer. Metoden må være `public` for at Unity skal vise den i rullegardinmenyen. Den må også ha attributtet `[ExternallyVisible]`. CCK gjør bare metoder med dette attributtet tilgjengelige for hendelser, så et klikk på en knapp som er koblet til en metode uten attributtet, har ingen virkning.

| Metode | Kobling |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | Ingen argumenter. Velg metoden i On Click ()-listen. |
| `AddAmount(int)` | Velg metoden og skriv tallet i oppføringen (et statisk argument), for eksempel `5`. |
| `SetLabel(string)` | Samme fremgangsmåte, med et statisk strengargument. |

En metode kan være uten argumenter eller ta imot ett argument av typen `int`, `float`, `string`, `bool` eller `UnityEngine.Object`. Argumentet kan være en statisk verdi du skriver inn i oppføringen, eller komme fra selve hendelsen, for eksempel `float`-verdien fra On Value Changed på en `Slider` eller `string`-verdien i et inndatafelt. [Hendelser](../events.md#calling-your-methods-from-unity-events) beskriver alle reglene.

## Støttede innholdstyper [#where-it-works]

I en verden er tekstfeltet en del av verdensscenen, så skriptet kan skrive til det. Det samme gjelder i en prop så lenge tekstfeltet ligger i proppen. Hvis skriptet skriver til `text` på et tekstfelt som tilhører annet innhold, kastes et unntak med en melding om at målet ikke tilhører skriptets eget innhold. På en avatar kaster skriving til tekstfeltet et unntak i gjeldende spillbuild ([Eksempler for avatarer](avatar/index.md)).

Telleren er lokal for hver klient. Hver spiller har sin egen teller, og andre spillere ser ikke klikkene dine. [06: Nettverkssynkronisert teller](06-networked-counter.md) viser hvordan du deler tellerverdien.

## Utprøving [#test-it]

Bruk Build & Test i byggepanelet til CCK. Klikk på knappen i spillet med laserpekeren eller musen og se at telleren i tekstfeltet øker. Trykk deretter på nullstillingsknappen. Hvis klikket ikke har noen virkning, sjekk at oppføringen i On Click () fortsatt peker på `ClickCounter` og at metoden har attributtet `[ExternallyVisible]`. Se deretter etter et unntak i spilloggen ([Spillogger](/logs/)).

## Forslag til utprøving [#things-to-try]

Legg til et ekstra `TextMeshProUGUI` som viser tiden siden forrige klikk, beregnet ut fra `Time.time` i `Update`. Koble On Value Changed (Single) på en `Slider` til en ny `public` metode med attributtet `[ExternallyVisible]`, `void SetStep(float)`, og velg den dynamiske oppføringen slik at glidebryterens verdi overføres. Kombiner dette med [05: Notisblokk med fillagring](05-file-storage-notepad.md) for å beholde telleren mellom økter.

[Omkobling av Unity-hendelser](../unity-events-rewiring.md) beskriver hva som skjer under bygging mer detaljert.
