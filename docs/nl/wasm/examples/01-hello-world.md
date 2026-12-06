---
title: "01: Hallo wereld"
description: "Een kort WASM-script met logmeldingen bij Start en OnDestroy en een frameteller in Update."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Begin met een build van dit voorbeeld om te controleren of de toolchain klaar is voor de ontwikkeling van een eigen script. Het script erft van `WasmBehaviour`, schrijft via `Debug.Log` naar het logbestand, leest `Time.time` uit en serialiseert één privéveld van het type `int`. Voor deze handelingen gelden geen toegangsbeperkingen voor wereldscripts of propscripts.

## Scèneconfiguratie [#scene-setup]

Maak onder het hoofdobject van de content één GameObject aan en voeg aan het hoofdobject een `CCKWasmProjectDescriptor` toe. Koppel het script `HelloWorld` aan het GameObject of voeg het bij de descriptor toe aan `includedScripts`.

## Code [#code]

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

## Logmeldingen [#what-to-look-for]

Zodra de content is geladen, toont de console `HelloWorld: script started.`. Daarna verschijnt er om de `logEveryNFrames` frames een logregel. Standaard zijn dat 60 frames, wat bij 60 fps neerkomt op ongeveer één melding per seconde. Schakel de periodieke melding uit door de waarde op `0` of lager in te stellen. Bij het opruimen van de scriptinstantie, bijvoorbeeld als de speler wegteleporteert of het spel de wereld uit het geheugen haalt, verschijnt `HelloWorld: script stopped.`.

## Werking van het script [#walkthrough]

`public int logEveryNFrames = 60;` declareert een openbaar veld dat standaard wordt geserialiseerd en in de Inspector kan worden aangepast.

`[WasmSerialized] private int frames;` declareert een privéveld dat alleen dankzij het attribuut wordt geserialiseerd. De CCK legt de waarde tijdens de build vast in de module, zodat het script bij het herladen van de content weer met die waarde begint.

`Debug.Log` schrijft via een handgeschreven binding in het spel (`DebugLinks`) naar het CVR-logbestand. De binding voor `Time.time` geeft alleen leestoegang tot het aantal seconden sinds het laden van de scène.

## Rechtenmodel [#permission-model]

`Debug.Log` voert geen toegangscontrole uit en de controle bij `Time.time` laat elke eigenaar en elk doelobject toe, waardoor `HelloWorld` zowel in werelden als in props werkt. De pagina [Avatarcontext](avatar/index.md) beschrijft de huidige stand van zaken voor avatarscripts.

## Varianten en controles [#things-to-try]

Wijzig zodra het script werkt `logEveryNFrames` in de Inspector en controleer na een nieuwe build of de wijziging doorwerkt. Voeg desgewenst `void OnEnable() => Debug.Log("Enabled");` en `void OnDisable() => Debug.Log("Disabled");` toe om het in- en uitschakelen van het script in het logbestand te volgen. Zodra `logEveryNFrames` het attribuut `[NonWasmSerialized]` krijgt, bereiken wijzigingen uit de Inspector de runtime niet meer.

De overige Unity-gebeurtenissen die het script kan afhandelen staan bij [Gebeurtenissen](../events.md). De regels voor attributen staan bij [Serialisatie](../serialization.md).
