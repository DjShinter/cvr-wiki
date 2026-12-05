---
title: "01: Hallo wereld"
description: "Een minimaal WASM-script dat bij Start een logregel schrijft, in Update frames telt en bij OnDestroy opnieuw een logregel schrijft."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Bouw dit script als eerste om te controleren of je toolchain werkt voordat je je eigen script schrijft. Het erft van `WasmBehaviour`, schrijft logregels via `Debug.Log`, leest `Time.time` en serialiseert één privéveld van het type `int`. Dat mag zowel in een wereldscript als in een propscript.

## Scène instellen

Maak één GameObject onder het hoofdobject van je content en zet een `CCKWasmProjectDescriptor` op dat hoofdobject. Voeg het script `HelloWorld` toe aan het GameObject of zet het bij `includedScripts` op de descriptor.

## Code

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

Het bronbestand is `examples/01_HelloWorld.cs`.

## Wat je te zien krijgt

Zodra de content is geladen, toont de console `HelloWorld: script started.`. Daarna volgt elke `logEveryNFrames` frames een logregel. Standaard is dat om de 60 frames, dus ongeveer één keer per seconde bij 60 fps. Stel de waarde in op `0` of lager om die herhaalde logregels uit te zetten. Als de instantie wordt opgeruimd, bijvoorbeeld als je wegteleporteert of als het spel de wereld uit het geheugen haalt, verschijnt `HelloWorld: script stopped.`.

## Hoe het script werkt

`public int logEveryNFrames = 60;` declareert een openbaar veld. Unity serialiseert het standaard en je kunt het in de Inspector aanpassen.

`[WasmSerialized] private int frames;` declareert een privéveld. Door het attribuut wordt het toch geserialiseerd. De build neemt de waarde op in de module. Bij het herladen van de content begint het script weer met die waarde.

`Debug.Log` is een met de hand geschreven binding in het spel (`DebugLinks`) die naar het CVR-logbestand schrijft. `Time.time` is een gebonden eigenschap die je alleen kunt lezen en die het aantal seconden sinds het laden van de scène teruggeeft.

## Rechtenmodel

`Debug.Log` voert geen toegangscontrole uit. De controle bij `Time.time` laat elke eigenaar en elk doelobject toe. Daardoor werkt `HelloWorld` in werelden en props. Voor avatarscripts gelden momenteel andere voorwaarden, die je vindt bij [Avatarcontext](avatar/index.md).

## Zelf proberen

Als het script draait, wijzig dan `logEveryNFrames` in de Inspector en controleer na een nieuwe build of de wijziging is overgenomen. Voeg eventueel `void OnEnable() => Debug.Log("Enabled");` en `void OnDisable() => Debug.Log("Disabled");` toe om te zien wanneer het script wordt in- en uitgeschakeld. Geef je `logEveryNFrames` daarna het attribuut `[NonWasmSerialized]`, dan komen wijzigingen uit de Inspector niet meer in de runtime terecht.

Bij [Gebeurtenissen](../events.md) staan de andere Unity-gebeurtenissen die je kunt toevoegen. [Serialisatie](../serialization.md) legt de regels voor attributen uit.
