---
title: "01: Hallo wereld"
description: "Een minimaal WASM-script met logmeldingen bij Start en OnDestroy en een frameteller in Update."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

Maak eerst een build van dit script om te controleren of de configuratie werkt voordat de ontwikkeling van eigen scripts begint. Het script schrijft bij het starten een regel naar het logbestand van het spel, vervolgens om de 60 frames en nog eenmaal bij het vernietigen van het object. Het werkt in een wereld of prop.

## Scèneconfiguratie [#scene-setup]

1. Maak een leeg GameObject aan in de wereld of prop (plaats het bij een prop onder het object met de `CVR Spawnable`).
2. Voeg de component `HelloWorld` toe.
3. Laat `Log Every N Frames` op `60` staan of pas de waarde aan.

## Code [#code]

Dit script werkt in een wereld of prop.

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

Het script is ook te downloaden als [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs).

## Logmeldingen [#what-you-should-see]

Zodra de content is geladen, verschijnt `HelloWorld: script started.` in het logbestand van het spel. Daarna volgt om de `logEveryNFrames` frames een logregel, bij 60 fps ongeveer eenmaal per seconde. Stel het veld in op `0` of lager om de periodieke melding uit te schakelen. Bij het vernietigen van het object, bijvoorbeeld wanneer het spel de wereld uit het geheugen haalt of de speler de prop verwijdert, verschijnt `HelloWorld: script stopped.`

## Test [#test-it]

Gebruik Build & Test in de CCK-builder voor een wereld. ChilloutVR laadt de wereld dan op de lokale client. In de huidige build van het spel spawnt Build & Test geen props (ChilloutVR toont "Loading local test prop", waarna er niets verschijnt). Upload en spawn de prop daarom om het script daarin te testen. Open vervolgens het logbestand van het spel zoals beschreven bij [Logbestanden van het spel](/logs/) en zoek naar `HelloWorld`. WASM-logregels hebben geen eigen tag, vandaar dat de meldingen met de naam van het script beginnen.

Als er niets verschijnt, controleer dan of het spel op een scriptingbranch draait (public-scripting of public-nightly). Zoek in het logbestand naar een uitzondering rond het tijdstip waarop de content werd geladen.

## Werking van het script [#walkthrough]

`public int logEveryNFrames = 60;` is een openbaar veld. De CCK slaat de in de Inspector ingestelde waarde tijdens de build op en het script begint met die waarde.

`[WasmSerialized] private int frames;` is een privéveld en wordt alleen dankzij het attribuut opgeslagen. Telkens wanneer de content wordt geladen, begint het veld met de waarde uit de build. Tussen sessies blijft niets bewaard.

`Debug.Log` schrijft naar het logbestand van het spel. `Time.time` is de eigenschap `Time.time` van Unity en geeft het aantal seconden sinds het starten van het spel terug. De waarde is dus niet nul wanneer de content wordt geladen.

## Beschikbaarheid [#where-it-works]

Het script werkt in werelden en props zonder aanpassingen. Op een avatar werkt `Debug.Log`, maar leidt `Time.time` in de huidige build van het spel tot een uitzondering, waardoor de periodieke logmelding mislukt. [Voorbeelden voor avatars](avatar/index.md) legt uit waarom.

## Mogelijke varianten [#things-to-try]

Wijzig `logEveryNFrames` in de Inspector, maak een nieuwe build en controleer of het script de nieuwe waarde gebruikt. Voeg `void OnEnable() => Debug.Log("Enabled");` en `void OnDisable() => Debug.Log("Disabled");` toe en schakel het GameObject aan en uit om de aanroepen te volgen. Als het veld `logEveryNFrames` het attribuut `[NonWasmSerialized]` krijgt, wordt de waarde uit de Inspector niet meer opgeslagen en gebruikt het script de standaardwaarde uit de code.

[Gebeurtenissen](../events.md) beschrijft de overige Unity-gebeurtenissen die het script kan afhandelen. De regels voor attributen staan bij [Serialisatie](../serialization.md).
