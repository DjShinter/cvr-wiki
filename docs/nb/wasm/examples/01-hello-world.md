---
title: "01: Hei, verden!"
description: "Et enkelt WASM-skript som skriver til loggen ved Start og OnDestroy og teller bilder i Update."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Bygg dette eksempelskriptet først for å kontrollere at verktøykjeden fungerer før du skriver et eget skript. Eksemplet arver fra `WasmBehaviour`, skriver til loggen med `Debug.Log`, leser `Time.time` og serialiserer ett privat `int`-felt. Alle disse operasjonene er tillatt i både verdensskript og propskript.

## Sceneoppsett [#scene-setup]

Opprett ett GameObject under innholdets rotobjekt, og legg en `CCKWasmProjectDescriptor` på selve rotobjektet. Knytt `HelloWorld` til GameObject-et eller legg skriptet til i `includedScripts` på prosjektbeskrivelsen.

## Kode [#code]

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

Kildekoden ligger i `examples/01_HelloWorld.cs`.

## Meldinger i konsollen [#what-to-look-for]

Når innholdet lastes inn, viser konsollen meldingen `HelloWorld: script started.` og deretter en ny logglinje hver gang det har gått så mange bilder som `logEveryNFrames` angir. Standardverdien på 60 gir omtrent én linje i sekundet ved 60 bilder per sekund. Sett feltet til `0` eller en lavere verdi for å slå av de periodiske meldingene. Når spillet avvikler skriptinstansen, for eksempel fordi du teleporterer bort eller verdenen lastes ut, viser konsollen meldingen `HelloWorld: script stopped.`

## Gjennomgang [#walkthrough]

Siden `public int logEveryNFrames = 60;` er et offentlig felt, serialiserer CCK det som standard, og det kan redigeres i Inspector i Unity.

Det private feltet `[WasmSerialized] private int frames;` blir serialisert bare fordi det har attributtet. Under bygging lagrer CCK feltverdien i selve modulen, slik at feltet får denne verdien hver gang innholdet lastes inn på nytt.

Bindingen for `Debug.Log` er skrevet for hånd i spillet (`DebugLinks`) og skriver til spilloggen. Den skrivebeskyttede egenskapen `Time.time` har en binding og returnerer antall sekunder siden scenen ble lastet inn.

## Tillatelsesmodell [#permission-model]

Verdener og propper kan kjøre `HelloWorld` fordi `Debug.Log` ikke kontrollerer tilgangen og tilgangskontrollen for `Time.time` godtar alle eiere og mål. Siden om [avatarkontekst](avatar/index.md) beskriver hva som foreløpig gjelder for avatarskript.

## Forslag til utprøving [#things-to-try]

Når du har fått skriptet til å kjøre, endrer du `logEveryNFrames` i Inspector og kontrollerer at den nye verdien blir med når du bygger på nytt. Legg gjerne til `void OnEnable() => Debug.Log("Enabled");` og `void OnDisable() => Debug.Log("Disabled");` for å se når skriptkomponenten aktiveres og deaktiveres. Merker du deretter `logEveryNFrames` med `[NonWasmSerialized]`, får endringene i Inspector ikke lenger virkning under kjøring.

Siden om [hendelser](../events.md) viser hvilke andre Unity-hendelser skriptet kan håndtere, mens siden om [serialisering](../serialization.md) forklarer reglene for attributtene.
