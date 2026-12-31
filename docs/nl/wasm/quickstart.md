---
title: Eerste stappen
description: 'Een eerste ChilloutVR WASM-script schrijven, bouwen en uitvoeren, met een "Hello, world!"-bericht in het logbestand van het spel.'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

In deze handleiding ontstaat uit een leeg script een bericht in het logbestand van het spel. Maak een `WasmBehaviour`, voeg het toe aan een object in een wereld, bouw de wereld met Build & Test en zoek het bericht op in het logbestand. Met ervaring in Unity-scripts neemt dit enkele minuten in beslag, plus de eenmalige download van de hulpmiddelen.

## Benodigdheden [#what-you-need]

Gebruik ChilloutVR op de bètabranch public-scripting (public-nightly werkt ook). Op de standaardbranch verwijdert het spel WASM-scripts uit alle werelden, props en avatars tijdens het laden, waardoor de scripts nooit worden uitgevoerd. Gebruik in Unity een project met de ChilloutVR CCK en het bijbehorende WASM-scriptpakket, in een editorversie van 2021.3.19f1 tot en met 2022.3.61f1 op Windows of Linux, met Windows als doelplatform. De CCK weigert editorversies buiten dat bereik met de melding "Unity version '...' is not supported." Voeg op Linux Windows Build Support toe zoals beschreven op [Linux](/linux). De WASM-versie van de CCK bevindt zich nog in een besloten testfase en de API verandert nog tussen releases.

Bij de eerste build worden de compilerhulpmiddelen gedownload. Daarvoor zijn een internetverbinding en enkele minuten nodig. Daaropvolgende builds duren enkele seconden.

## Stap 1. Een nieuw script [#step-1-create-the-script]

Kies in het venster Project de optie Create > CVR Wasm Behavior (C#) en geef het bestand de naam `HelloWorld`. Open het bestand en voeg in `Start` een logregel toe.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Drie onderdelen van het sjabloon zijn van belang. `using WasmScripting;` importeert de naamruimte met `WasmBehaviour` en de attributen. `: WasmBehaviour` vervangt `MonoBehaviour`, waarvan WASM-scripts geen gebruik kunnen maken. `partial` is verplicht omdat het buildproces het andere deel van de klasse genereert. De tag `[HelloWorld]` aan het begin van het bericht maakt het gemakkelijk om de regel terug te vinden, aangezien het logbestand niet vermeldt welk script een regel heeft geschreven.

## Stap 2. Het script in de content [#step-2-put-it-in-your-content]

Gebruik een wereld voor de eerste test. In de huidige build van het spel spawnt Build & Test geen props (ChilloutVR toont "Loading local test prop", maar er verschijnt niets) en bij vrijwel elke aanroep vanuit een avatarscript treedt een uitzondering op (zie [Avatarscripts](permissions.md#avatar-scripts)). Upload en spawn een prop om een propscript uit te proberen.

1. Selecteer een object in de wereldscène. Een leeg object volstaat.
2. Kies in de Inspector Add Component, zoek `HelloWorld` en voeg het toe.

Verdere configuratie is overbodig. De CCK vindt het script tijdens de build.

## Stap 3. Build en test [#step-3-build-and-test]

1. Open het CCK-paneel en selecteer de wereld.
2. Zet de buildmodus op Local Test en klik op Build & Test.
3. Wacht bij de eerste build terwijl de voortgangsbalk "Installing .NET SDK", "Installing WASI SDK" en "Installing CCK Wasm Module" toont. Daarna volgt "Compiling Wasm" en start ChilloutVR met de content.

Bij een mislukte build geven de rode regels in de Unity Console de oorzaak aan. Op de pagina [Buildproces](build-pipeline.md#where-build-errors-appear) staat hoe deze meldingen te lezen zijn.

## Stap 4. Het bericht in het logbestand [#step-4-find-your-message]

Er hoeft geen instantie te worden betreden. ChilloutVR verlaat de huidige instantie en laadt de wereld in een lokale testinstantie waarin de speler alleen is, met de melding "Loading local test world". Het script voert `Start` uit zodra de wereld is geladen. Open het logbestand van het spel en zoek naar `[HelloWorld]`.

```text
[HelloWorld] Hello, world!
```

Op Windows is het logbestand `Player.log` in `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`. Onder Proton staat het in dezelfde map binnen het Proton-prefix van het spel, `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`. Open de map in het spel via Settings > Support > Open Logs Folder. Het spel maakt bij elke start een nieuw logbestand aan. Bekijk het daarom vóór een herstart. [Compileerfouten en foutopsporing](errors-and-debugging.md) geeft meer uitleg over het lezen ervan.

## Verwante onderwerpen [#what-to-read-next]

[Ontwikkeling van WASM-scripts](authoring.md) behandelt de regels voor scriptklassen en de samenwerking tussen scripts. [Gebeurtenissen](events.md) bevat alle gebeurtenissen waarop scripts kunnen reageren, zoals `Update`, `OnPlayerJoined` en triggers. [Toegang tot objecten vanuit scripts](permissions.md) legt uit waarom bepaalde aanroepen een uitzondering opleveren. [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) beschrijft wanneer scripts worden uitgevoerd en op welke clients.

De [voorbeelden](/wasm/examples/) werken vanaf hier stapsgewijs toe naar een compleet racesysteem. [Problemen en oplossingen](troubleshooting.md) behandelt veelvoorkomende problemen bij een eerste script, zoals een eerste build die lijkt vast te lopen, een type dat in Unity wel compileert maar tijdens de build niet, en een script dat compileert maar niets doet.
