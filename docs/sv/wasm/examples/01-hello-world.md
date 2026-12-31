---
title: "01: Hej världen"
description: "Ett minimalt WASM-skript som loggar vid Start, räknar bildrutor i Update och loggar igen vid OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

Det här skriptet byggs först för att kontrollera att allt fungerar inför arbetet med egna skript. Det skriver en rad till spelloggen när det startar, ytterligare en rad var 60:e bildruta och en sista rad när det förstörs. Det fungerar i en värld eller prop.

## Scenkonfiguration [#scene-setup]

1. Skapa ett tomt GameObject i världen eller propen (i en prop ska det ligga under objektet med komponenten `CVR Spawnable`).
2. Lägg till komponenten `HelloWorld` på objektet.
3. Låt fältet `Log Every N Frames` stå kvar på `60` eller ändra värdet.

## Kod [#code]

Skriptet körs i en värld eller prop.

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

Skriptet kan även laddas ner som [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs).

## Förväntad loggutskrift [#what-you-should-see]

När innehållet har lästs in visas `HelloWorld: script started.` i spelloggen, följt av en rad med `logEveryNFrames` bildrutors mellanrum, ungefär en gång per sekund vid 60 bilder/s. Ett fältvärde på `0` eller lägre stänger av de återkommande loggutskrifterna. När objektet förstörs, exempelvis när världen tas ur minnet eller propen tas bort, visas `HelloWorld: script stopped.` i loggen.

## Testning [#test-it]

Med Build & Test i CCK:s byggverktyg läses en värld in i ChilloutVR på den egna klienten. I den aktuella spelbuilden spawnar Build & Test inga props (ChilloutVR visar "Loading local test prop" utan att något objekt dyker upp). För att testa skriptet i en prop behöver propen därför laddas upp och spawnas. Öppna sedan spelloggen enligt [Spelloggar](/logs/) och sök efter `HelloWorld`. WASM-loggrader har ingen egen tagg, vilket är anledningen till att meddelandena börjar med skriptets namn.

Om inga meddelanden visas, kontrollera att spelet körs på en gren med skriptstöd (public-scripting eller public-nightly) och sök i loggen efter undantag i samband med att innehållet lästes in.

## Genomgång av skriptet [#walkthrough]

`public int logEveryNFrames = 60;` är ett publikt fält. Värdet som anges i Inspector sparas vid bygget och används när skriptet startar.

`[WasmSerialized] private int frames;` är ett privat fält och sparas därför enbart tack vare attributet. Fältet utgår från sitt värde vid bygget varje gång innehållet läses in. Inget sparas mellan sessioner.

`Debug.Log` skriver till spelloggen. `Time.time` är Unitys `Time.time`, det vill säga antalet sekunder sedan spelet startade. Värdet är alltså inte noll när innehållet läses in.

## Innehållstyper [#where-it-works]

Skriptet fungerar utan ändringar i både världar och props. På en avatar fungerar `Debug.Log`, men `Time.time` kastar ett undantag i den aktuella spelbuilden, så den återkommande loggutskriften misslyckas. [WASM-exempel för avatarer](avatar/index.md) förklarar varför.

## Anpassningar av skriptet [#things-to-try]

Ändra `logEveryNFrames` i Inspector, bygg igen och kontrollera att det nya värdet används. Lägg till `void OnEnable() => Debug.Log("Enabled");` och `void OnDisable() => Debug.Log("Disabled");` och växla objektets aktiva tillstånd för att se när metoderna körs. Om `logEveryNFrames` märks med `[NonWasmSerialized]` sparas värdet från Inspector inte längre och skriptet använder standardvärdet från koden.

[Händelser](../events.md) listar övriga Unity-händelser som skriptet kan hantera, och [Serialisering](../serialization.md) beskriver reglerna för attributen.
