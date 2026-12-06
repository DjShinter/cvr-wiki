---
title: "01. Hej, verden"
description: "Et enkelt WASM-script, der tæller billeder i Update og skriver til loggen i Start og OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Byg dette eksempel for at kontrollere, at værktøjskæden fungerer, inden du skriver dit eget WASM-script. Scriptet arver fra `WasmBehaviour`, skriver til loggen med `Debug.Log`, læser `Time.time` og serialiserer ét privat `int`-felt. Både verdensscripts og propscripts har altid adgang til de funktioner, eksemplet bruger.

## Opsætning af scenen [#scene-setup]

Scenen skal have et GameObject under indholdets rodobjekt og en `CCKWasmProjectDescriptor` på selve rodobjektet. Knyt scriptet `HelloWorld` til det pågældende GameObject, eller føj det til `includedScripts` i projektbeskrivelsen.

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

Eksemplet findes i `examples/01_HelloWorld.cs`.

## Forventede logbeskeder [#what-to-look-for]

Når indholdet er indlæst, viser konsollen `HelloWorld: script started.` og skriver derefter en loglinje med det interval i billeder, som `logEveryNFrames` angiver. Standardværdien er 60, hvilket svarer til omtrent én linje i sekundet ved 60 billeder i sekundet. Sæt værdien til `0` eller derunder for at slå de periodiske logbeskeder fra. Når scriptinstansen frigives, f.eks. når du teleporterer væk, eller når verdenen fjernes fra hukommelsen, skriver scriptet `HelloWorld: script stopped.` til loggen.

## Gennemgang [#walkthrough]

Deklarationen `public int logEveryNFrames = 60;` gør feltet offentligt, så det serialiseres som standard og kan redigeres i Inspector.

I deklarationen `[WasmSerialized] private int frames;` er feltet privat og serialiseres derfor kun på grund af attributten. Værdien fra buildet gemmes i modulet og bruges som startværdi igen, hver gang indholdet genindlæses.

`Debug.Log` skriver til spillets log via en håndskrevet binding i spillet (`DebugLinks`). `Time.time` er en skrivebeskyttet egenskab, der via sin binding returnerer antallet af sekunder, siden scenen blev indlæst.

## Tilladelsesmodel [#permission-model]

Spillet kontrollerer ikke adgangen til `Debug.Log`, og adgangskontrollen for `Time.time` godkender alle ejere og mål. Derfor fungerer `HelloWorld` både i verdener og på props. Siden om [avatarscripts](avatar/index.md) beskriver, hvad der gælder for avatarkonteksten i det aktuelle klientbuild.

## Forsøg med logning og serialisering [#things-to-try]

Når scriptet fungerer, kan du ændre `logEveryNFrames` i Inspector og bygge igen for at kontrollere, at det nye build bruger værdien. Tilføj eventuelt `void OnEnable() => Debug.Log("Enabled");` og `void OnDisable() => Debug.Log("Disabled");` for at følge aktiveringen og deaktiveringen af scriptkomponenten i loggen. Hvis du derefter markerer `logEveryNFrames` med `[NonWasmSerialized]`, slår ændringer i Inspector ikke længere igennem under kørsel.

Siden om [hændelser](../events.md) viser, hvilke andre Unity-hændelser scriptet kan håndtere, mens siden om [serialisering](../serialization.md) gennemgår reglerne for attributterne.
