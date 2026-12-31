---
title: "01: Hei, verden!"
description: "Et enkelt WASM-skript som skriver til loggen i Start, teller bilder i Update og skriver til loggen igjen i OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

Bygg dette skriptet først for å sjekke at oppsettet fungerer før du begynner å lage egne skript. Det skriver én linje til spilloggen ved oppstart, deretter én linje for hvert 60. bilde og en siste linje når objektet ødelegges. Det fungerer i en verden eller en prop.

## Sceneoppsett [#scene-setup]

1. Opprett et tomt GameObject i verdenen eller proppen (for en prop, plasser det under objektet med `CVR Spawnable`).
2. Legg til komponenten `HelloWorld` på objektet.
3. La feltet `Log Every N Frames` stå på `60`, eller endre verdien.

## Kode [#code]

Skriptet kjører i en verden eller en prop.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    public int logEveryNFrames = 60;

    [WasmSerialized] private int frames;

    void Start()
    {
        Debug.Log("HelloWorld: script started.");
    }

    void Update()
    {
        if (logEveryNFrames <= 0) return;
        frames++;
        if (frames % logEveryNFrames == 0)
        {
            Debug.Log($"HelloWorld: frame {frames}, t={Time.time:F2}s");
        }
    }

    void OnDestroy()
    {
        Debug.Log("HelloWorld: script stopped.");
    }
}
```

Du kan også laste ned skriptet som [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs).

## Forventede loggmeldinger [#what-you-should-see]

Når innholdet lastes inn, viser spilloggen `HelloWorld: script started.` og deretter en linje for hvert `logEveryNFrames` bilder, omtrent én gang i sekundet ved 60 bilder per sekund. Sett feltet til `0` eller mindre for å slå av de regelmessige loggmeldingene. Når objektet ødelegges, for eksempel når verdenen lastes ut eller du fjerner proppen, viser loggen `HelloWorld: script stopped.`

## Utprøving [#test-it]

Bruk Build & Test i byggepanelet til CCK på en verden. Da lastes verdenen inn i ChilloutVR på din egen klient. I gjeldende spillbuild setter Build & Test ikke ut propper (ChilloutVR viser «Loading local test prop», men ingen prop dukker opp). Last derfor opp proppen og sett den ut hvis du vil prøve skriptet i en prop. Åpne deretter spilloggen som beskrevet under [Spillogger](/logs/) og søk etter `HelloWorld`. Logglinjer fra WASM har ingen egen merking, og derfor begynner meldingene med skriptnavnet.

Hvis ingen meldinger vises, sjekk at du bruker en av spillgrenene med skriptstøtte (public-scripting eller public-nightly), og se etter et unntak i loggen rundt tidspunktet da innholdet ble lastet inn.

## Gjennomgang [#walkthrough]

`public int logEveryNFrames = 60;` er et offentlig felt. Verdien du angir i Inspector, lagres under bygging, og skriptet starter med denne verdien.

`[WasmSerialized] private int frames;` er privat, så feltet lagres bare på grunn av attributtet. Hver gang innholdet lastes inn, får feltet verdien det hadde under bygging. Ingen verdier beholdes mellom økter.

`Debug.Log` skriver til spilloggen. `Time.time` er Unitys `Time.time`, som angir antall sekunder siden spillet startet. Verdien er derfor ikke null når innholdet lastes inn.

## Støttede innholdstyper [#where-it-works]

Skriptet fungerer uten endringer i både verdener og propper. På en avatar fungerer `Debug.Log`, men `Time.time` kaster et unntak i gjeldende spillbuild, slik at de regelmessige loggmeldingene uteblir. [Eksempler for avatarer](avatar/index.md) forklarer hvorfor.

## Forslag til utprøving [#things-to-try]

Endre `logEveryNFrames` i Inspector, bygg på nytt og sjekk at skriptet bruker den nye verdien. Legg til `void OnEnable() => Debug.Log("Enabled");` og `void OnDisable() => Debug.Log("Disabled");`, og aktiver og deaktiver GameObject-et for å se når metodene kjøres. Hvis du merker `logEveryNFrames` med `[NonWasmSerialized]`, lagres ikke verdien fra Inspector, og skriptet bruker standardverdien fra koden.

[Hendelser](../events.md) lister opp de andre Unity-hendelsene du kan legge til, og [Serialisering](../serialization.md) beskriver reglene for attributtene.
