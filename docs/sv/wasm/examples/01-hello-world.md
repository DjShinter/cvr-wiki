---
title: "01: Hej världen"
description: "Ett enkelt WASM-skript som skriver till loggen i Start, räknar bildrutor i Update och skriver till loggen igen i OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Bygg det här skriptet först för att se att verktygskedjan fungerar innan du börjar skriva egna skript. Det ärver från `WasmBehaviour`, skriver till loggen med `Debug.Log`, läser `Time.time` och serialiserar ett privat `int`-fält. Både världsskript och propskript får göra allt detta.

## Förbered scenen

Du behöver ett GameObject i innehållsroten och en `CCKWasmProjectDescriptor` på själva rotobjektet. Lägg skriptet `HelloWorld` på GameObject eller lägg till det i `includedScripts` på projektbeskrivaren.

## Kod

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

Källfilen är `examples/01_HelloWorld.cs`.

## Det här ska du se

När innehållet laddas visar konsolen `HelloWorld: script started.`. Sedan kommer en loggrad var `logEveryNFrames`:e bildruta. Standardvärdet är 60, vilket ger ungefär en rad per sekund vid 60 bilder per sekund. Sätt värdet till `0` eller lägre för att stänga av den återkommande loggningen. När instansen städas bort, till exempel om du teleporterar därifrån eller om världen laddas ur, visas `HelloWorld: script stopped.`

## Så fungerar skriptet

`public int logEveryNFrames = 60;` är ett publikt fält. Det serialiseras som standard och går att redigera i Inspector.

`[WasmSerialized] private int frames;` är privat och serialiseras tack vare attributet. Värdet vid bygget bakas in i modulen. När innehållet laddas om börjar fältet på det värdet igen.

`Debug.Log` är en handskriven bindning i spelet (`DebugLinks`) som skriver till CVR:s logg. `Time.time` är en bunden skrivskyddad egenskap som ger antalet sekunder sedan scenen laddades.

## Behörighetsmodell

`Debug.Log` hoppar över åtkomstkontrollen, och för `Time.time` godkänns alla ägare och mål. Därför fungerar `HelloWorld` i världar och props. [Avatarkontext](avatar/index.md) beskriver vad som gäller för avatarskript i dag.

## Saker att prova

När skriptet körs kan du ändra `logEveryNFrames` i Inspector och kontrollera att det nya värdet kommer med när du bygger om. Du kan också lägga till `void OnEnable() => Debug.Log("Enabled");` och `void OnDisable() => Debug.Log("Disabled");` för att se när komponenten aktiveras och inaktiveras. Om du sedan märker `logEveryNFrames` med `[NonWasmSerialized]` slår ändringarna i Inspector inte längre igenom vid körtid.

I [Händelser](../events.md) finns fler Unity-händelser som du kan lägga till. [Serialisering](../serialization.md) beskriver reglerna för attributen.
