---
title: "01: Hej verden"
description: "Et minimalt WASM-script, der skriver til loggen ved Start, tæller billeder i Update og skriver til loggen igen ved OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Byg dette script først for at tjekke, at værktøjskæden virker, inden du skriver dit eget. Scriptet nedarver fra `WasmBehaviour`, skriver til loggen med `Debug.Log`, læser `Time.time` og serialiserer ét privat `int`-felt. Alt det er tilladt for både verdensscripts og prop-scripts.

## Opsætning af scenen

Du skal bruge et GameObject under indholdets rodobjekt og en `CCKWasmProjectDescriptor` på selve rodobjektet. Tilføj scriptet `HelloWorld` til dit GameObject, eller føj det til `includedScripts` i projektbeskrivelsen.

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

## Hvad du skal se efter

Når indholdet er indlæst, viser konsollen `HelloWorld: script started.`. Derefter kommer en loglinje for hvert `logEveryNFrames` billeder. Standardværdien er 60, så ved 60 billeder i sekundet får du ca. én linje i sekundet. Sæt værdien til `0` eller derunder for at slå de løbende logbeskeder fra. Når instansen frigives, f.eks. når du teleporterer væk, eller når verdenen fjernes fra hukommelsen, får du `HelloWorld: script stopped.`.

## Gennemgang

`public int logEveryNFrames = 60;` er et offentligt felt, så det serialiseres som standard, og du kan redigere det i Unitys Inspector.

`[WasmSerialized] private int frames;` er privat, så det er kun attributten, der får feltet serialiseret. Værdien gemmes i modulet, når du bygger, og feltet starter igen med den værdi, når indholdet genindlæses.

`Debug.Log` er en håndskrevet binding i spillet (`DebugLinks`), der skriver til spillets log. `Time.time` er en skrivebeskyttet egenskab med en binding, og værdien er antallet af sekunder, siden scenen blev indlæst.

## Tilladelsesmodel

`Debug.Log` foretager ingen adgangskontrol. `Time.time` foretager en kontrol, som alle ejere og mål består, så `HelloWorld` virker i både verdener og props. For avatarscripts gælder der i øjeblikket andre vilkår, som du kan læse om under [Avatarkontekst](avatar/index.md).

## Prøv selv

Når scriptet kører, så skift `logEveryNFrames` i Inspector, byg igen, og tjek, at den nye værdi bliver brugt. Du kan også tilføje `void OnEnable() => Debug.Log("Enabled");` og `void OnDisable() => Debug.Log("Disabled");` for at se, hvornår scriptkomponenten aktiveres og deaktiveres. Hvis du derefter markerer `logEveryNFrames` med `[NonWasmSerialized]`, får scriptet ikke længere værdien fra Inspector under kørsel.

Under [Hændelser](../events.md) finder du de øvrige Unity-hændelser, du kan tilføje. Se [Serialisering](../serialization.md) for reglerne for attributter.
