---
title: "01: Hej, verden"
description: "Et enkelt WASM-script, der skriver til loggen i Start, tæller billeder i Update og skriver til loggen igen i OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

Byg dette script først for at kontrollere, at opsætningen fungerer, inden du skriver dine egne scripts. Scriptet skriver en linje til spillets log ved start, en ny linje for hvert 60. billede og en sidste linje, når det destrueres. Det fungerer i en verden eller på en prop.

## Sceneopsætning [#scene-setup]

1. Opret et tomt GameObject i din verden eller prop (på en prop skal det ligge under objektet med komponenten `CVR Spawnable`).
2. Tilføj komponenten `HelloWorld` til objektet.
3. Lad `Log Every N Frames` stå på `60`, eller ændr værdien.

## Kode [#code]

Scriptet kører i en verden eller på en prop.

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

Du kan også hente scriptet som [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs).

## Forventede logbeskeder [#what-you-should-see]

Når indholdet er indlæst, viser spillets log beskeden `HelloWorld: script started.` og derefter en linje for hvert interval på `logEveryNFrames` billeder, cirka én gang i sekundet ved 60 billeder i sekundet. Sæt feltet til `0` eller derunder for at slå de periodiske logbeskeder fra. Når objektet destrueres, f.eks. når verdenen fjernes fra hukommelsen, eller du sletter proppen, viser loggen `HelloWorld: script stopped.`

## Afprøvning [#test-it]

Brug Build & Test i CCK's buildpanel for en verden. Det indlæser verdenen i ChilloutVR på din egen klient. I det aktuelle spilbuild spawner Build & Test ikke props (ChilloutVR viser "Loading local test prop", uden at der dukker noget op). Upload derfor proppen og spawn den for at afprøve scriptet. Åbn derefter spillets log som beskrevet under [Spillets log](/logs/), og søg efter `HelloWorld`. Loglinjer fra WASM har intet særligt mærke, og derfor starter beskederne med scriptets navn.

Hvis der ikke dukker noget op, skal du kontrollere, at du bruger en gren af spillet med scriptunderstøttelse (public-scripting eller public-nightly), og lede efter en undtagelse i loggen omkring det tidspunkt, hvor indholdet blev indlæst.

## Gennemgang [#walkthrough]

`public int logEveryNFrames = 60;` er et offentligt felt. Værdien, du angiver i Inspector, gemmes derfor under build, og scriptet starter med den.

`[WasmSerialized] private int frames;` er privat, så feltet gemmes kun på grund af attributten. Hver gang indholdet indlæses, starter feltet med værdien fra buildet. Der gemmes intet mellem sessioner.

`Debug.Log` skriver til spillets log. `Time.time` er Unitys `Time.time`, antallet af sekunder siden spillets start. Værdien er derfor ikke nul, når dit indhold indlæses.

## Understøttede indholdstyper [#where-it-works]

Scriptet kører uændret både i verdener og på props. På en avatar fungerer `Debug.Log`, men `Time.time` udløser en undtagelse i det aktuelle spilbuild, så den periodiske logbesked udebliver. Se [Eksempler på avatarscripts](avatar/index.md) for en forklaring.

## Forslag til afprøvning [#things-to-try]

Ændr `logEveryNFrames` i Inspector, byg igen, og kontrollér, at scriptet bruger den nye værdi. Tilføj `void OnEnable() => Debug.Log("Enabled");` og `void OnDisable() => Debug.Log("Disabled");`, og slå GameObject til og fra for at se metoderne køre. Hvis du markerer `logEveryNFrames` med `[NonWasmSerialized]`, gemmes værdien fra Inspector ikke længere, og scriptet bruger standardværdien fra koden.

[Hændelser](../events.md) viser, hvilke andre Unity-hændelser du kan tilføje, og [Serialisering](../serialization.md) gennemgår reglerne for attributterne.
