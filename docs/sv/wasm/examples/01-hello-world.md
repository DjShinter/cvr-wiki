---
title: "01: Hej världen"
description: "Ett minimalt WASM-skript som loggar vid Start och OnDestroy och räknar bildrutor i Update."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Bygg det här skriptet först för att kontrollera att verktygskedjan fungerar innan arbetet med egna skript börjar. Skriptet ärver från `WasmBehaviour`, skriver till loggen med `Debug.Log`, läser `Time.time` och serialiserar ett privat fält av typen `int`. Alla fyra åtgärderna är alltid tillåtna i både världs- och propskript.

## Scenkonfiguration [#scene-setup]

Det behövs ett GameObject under innehållets rotobjekt och en `CCKWasmProjectDescriptor` på själva rotobjektet. Skriptet `HelloWorld` kan antingen läggas på detta GameObject eller läggas till i projektbeskrivarens fält `includedScripts`.

## Kod [#code]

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

Källfilen till exemplet är `examples/01_HelloWorld.cs`.

## Förväntad loggutskrift [#what-to-look-for]

När innehållet läses in visar konsolen `HelloWorld: script started.` och skriver sedan en loggrad var `logEveryNFrames`:e bildruta. Standardvärdet 60 motsvarar ungefär en loggrad per sekund vid 60 bilder per sekund. Med värdet `0` eller lägre upphör den återkommande loggningen. När skriptinstansen avvecklas visas `HelloWorld: script stopped.`, till exempel när spelaren teleporterar bort eller världen tas ur minnet.

## Genomgång av skriptet [#walkthrough]

Eftersom `public int logEveryNFrames = 60;` är ett publikt fält serialiseras det som standard och kan redigeras i Inspector.

I deklarationen `[WasmSerialized] private int frames;` är fältet privat och serialiseras därför bara om attributet finns. Fältets värde vid bygget lagras i modulen och används som startvärde varje gång innehållet läses in på nytt.

Anropet till `Debug.Log` skriver till CVR:s logg via en bindning som skrivits för hand i spelet (`DebugLinks`). Den skrivskyddade egenskapen `Time.time` är tillgänglig via en bindning och returnerar antalet sekunder sedan scenen lästes in.

## Behörighetsmodell [#permission-model]

Eftersom `Debug.Log` saknar åtkomstkontroll och kontrollen för `Time.time` godkänner alla ägare och mål fungerar `HelloWorld` både i världar och på props. [Avatarkontext](avatar/index.md) beskriver vilka andra villkor som gäller för avatarskript i den aktuella versionen.

## Anpassningar av skriptet [#things-to-try]

När skriptet fungerar går det att ändra `logEveryNFrames` i Inspector och bygga om innehållet för att kontrollera att det nya värdet följer med. Med `void OnEnable() => Debug.Log("Enabled");` och `void OnDisable() => Debug.Log("Disabled");` skrivs en loggrad när komponenten aktiveras respektive inaktiveras. Om `logEveryNFrames` sedan märks med `[NonWasmSerialized]` når ändringar i Inspector inte längre körmiljön.

[Händelser](../events.md) listar övriga Unity-händelser som skriptet kan hantera, och [Serialisering](../serialization.md) beskriver reglerna för attributen.
