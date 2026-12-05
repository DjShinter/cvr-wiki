---
title: "01: Hei, verden!"
description: "Et minimalt WASM-skript som skriver til loggen i Start, teller bilder i Update og skriver til loggen igjen i OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Bygg dette skriptet først for å sjekke at verktøykjeden fungerer før du skriver ditt eget. Det arver fra `WasmBehaviour`, skriver til loggen med `Debug.Log`, leser `Time.time` og serialiserer ett privat `int`-felt. Alt dette er tillatt for verdens- og rekvisittskript.

## Sceneoppsett

Du trenger ett GameObject under innholdsroten og en `CCKWasmProjectDescriptor` på selve innholdsroten. Legg `HelloWorld`-skriptet på objektet, eller legg det til i `includedScripts` på prosjektbeskrivelsen.

## Kode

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

Kildefilen er `examples/01_HelloWorld.cs`.

## Dette skal du se

Når innholdet er lastet inn, viser konsollen `HelloWorld: script started.`. Deretter får du en logglinje med så mange bilders mellomrom som `logEveryNFrames` angir. Standardverdien er 60, som gir omtrent én linje i sekundet ved 60 bilder per sekund. Sett feltet til `0` eller lavere for å slå av den jevnlige loggføringen. Når instansen ryddes opp, for eksempel når du teleporterer bort eller verdenen lastes ut, får du `HelloWorld: script stopped.`.

## Gjennomgang

`public int logEveryNFrames = 60;` er et offentlig felt, så det serialiseres som standard og kan redigeres i Inspector i Unity.

`[WasmSerialized] private int frames;` er privat og serialiseres bare på grunn av attributtet. Verdien feltet har når du bygger, lagres i modulen. Når du laster inn innholdet på nytt, starter feltet med den verdien.

`Debug.Log` er en håndskrevet binding i spillet (`DebugLinks`) som skriver til spilloggen. `Time.time` er en skrivebeskyttet egenskap med en binding som gir antall sekunder siden scenen ble lastet inn.

## Tillatelsesmodell

`Debug.Log` gjør ingen tilgangskontroll. `Time.time` har en kontroll som godtar alle eiere og mål, så `HelloWorld` fungerer i verdener og på rekvisitter. Siden om [avatarkontekst](avatar/index.md) beskriver hva som gjelder for avatarskript nå.

## Dette kan du prøve

Når skriptet kjører, kan du endre `logEveryNFrames` i Inspector og sjekke at verdien blir med når du bygger på nytt. Du kan også legge til `void OnEnable() => Debug.Log("Enabled");` og `void OnDisable() => Debug.Log("Disabled");` for å se når skriptet blir aktivert og deaktivert. Hvis du deretter merker `logEveryNFrames` med `[NonWasmSerialized]`, blir endringer i Inspector ikke lenger med i kjøremiljøet.

[Hendelser](../events.md) viser hvilke andre Unity-hendelser du kan legge til, og [serialisering](../serialization.md) forklarer reglene for attributtene.
