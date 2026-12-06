---
title: Eerste stappen
description: 'Een eerste CVR WASM-script schrijven, bouwen en uitvoeren om "Hello, world!" te loggen.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Deze handleiding laat zien hoe een eerste CVR WASM-script het bericht "Hello, world!" naar het logbestand schrijft. Installeer het WASM-pakket van de CCK, voeg een `CCKWasmProjectDescriptor` toe aan het hoofdobject van de content en schrijf een `WasmBehaviour`-script dat het bericht logt. Bouw en upload vervolgens de content. Met ervaring in het schrijven van Unity-scripts duurt dit minder dan vijf minuten.

## Benodigdheden [#what-you-need]

Gebruik de Unity-versie die bij de CVR CCK hoort en importeer het pakket `CVR.CCK.Wasm` in het Unity-project. Voor de eerste build is een internetverbinding nodig, omdat het buildproces de preview van de .NET 10 SDK, WASI SDK 25 en versie 0.0.86 van de WASM-module van de CCK downloadt naar `ChilloutVR/CVRBuildTools/` in de lokale map voor applicatiegegevens.

## Status [#status]

Het spel voert al WASM-scripts uit op public-scripting, dat de stabiele release volgt, en op public-nightly. De WASM-versie van de CCK is nodig om de scripts te bouwen en bevindt zich nog in een besloten testfase op uitnodiging. Op termijn moet WASM de ondersteuning voor Lua-scripts in CVR vervangen.

## Stap 1. Een nieuw script [#step-1-create-the-script]

Kies in Unity `Assets > Create > CVR Wasm Behavior (C#)` en geef het bestand de naam `HelloWorld.cs`. Unity maakt het script aan met het volgende sjabloon.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

De volgende drie onderdelen bepalen hoe het script aan WASM en de serialisatie is gekoppeld.

| Onderdeel | Functie |
| --- | --- |
| `using WasmScripting;` | Importeert de naamruimte met `WasmBehaviour` en de serialisatieattributen. |
| `: WasmBehaviour` | Geeft de basisklasse aan waarvan WASM-scripts erven. Ze erven dus niet rechtstreeks van `MonoBehaviour`. |
| `partial` | Is verplicht omdat de serialisatiegenerator tijdens de build een tweede deel van de klasse toevoegt. |

## Stap 2. Een bericht in het logbestand [#step-2-say-hello]

Voeg in `Start()` de aanroep toe die het bericht logt.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

Via `Debug.Log(string)` stuurt het logsysteem van CVR de tekenreeks in Play Mode naar de Unity Console en in het spel naar het CVR-logbestand.

## Stap 3. Het script op een GameObject [#step-3-attach-to-a-gameobject]

1. Voeg via `GameObject > 3D Object > Cube` een kubus toe als primitief object in de scène.
2. Selecteer de nieuwe kubus.
3. Klik in de Inspector op Add Component, zoek `HelloWorld` en voeg het script toe.

## Stap 4. De projectdescriptor op het hoofdobject [#step-4-wire-a-content-descriptor]

Het hoofdobject van de avatar, prop of wereld heeft een `CCKWasmProjectDescriptor` nodig. Gebruik voor de eerste test een prop of wereld. In de huidige client leidt elke aanroep met een toegangscontrole vanuit een avatarscript tot een uitzondering. Dat geldt voor bijna alle Unity-aanroepen (zie [Rechten](permissions.md#layer-2-the-script-context)). Dit voorbeeld werkt ook op een avatar doordat `Debug.Log` geen toegangscontrole uitvoert, maar bij een volgende test met andere aanroepen treedt waarschijnlijk wel een uitzondering op.

1. Selecteer het hoofdobject van de content.
2. Kies Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Behoud de standaardinstellingen. Het buildproces vindt de `WasmBehaviour`-componenten automatisch.

Maak het `HelloWorld`-GameObject zo nodig een onderliggend object van het hoofdobject van de content.

## Stap 5. De build [#step-5-build]

Volg de gebruikelijke procedure van de CCK. Selecteer voor een prop de `CVRSpawnable` en klik op Upload. Gebruik voor een avatar of wereld de bijbehorende uploadknop. Tijdens de eerste build verschijnen in de Unity Console voortgangsbalken voor `Installing .NET SDK` en `Installing WASI SDK`. Die eenmalige installatie duurt enkele minuten. Daarna gebruikt het buildproces de bestanden uit de cache en is een build binnen enkele seconden klaar.

Het buildproces schrijft de module naar `Assets/WasmModule.wasm` en voegt aan het hoofdobject van de content een `WasmVMAnchor` toe die naar dat bestand verwijst.

## Stap 6. Controle van het logbestand [#step-6-see-the-log]

Zodra een speler een instantie met de gebouwde content binnengaat, laadt CVR de WASM-module en roept het `Start` aan. Het volgende bericht hoort in het logbestand van de client te verschijnen of, bij een test in Play Mode, in de Unity Console.

```text
Hello, world!
```

## Verwante onderwerpen [#what-to-read-next]

[Ontwikkeling van WASM-scripts](authoring.md) beschrijft het volledige proces, inclusief de serialisatieattributen en de velden van de projectdescriptor. [Gebeurtenissen](events.md) geeft aan welke andere gebeurtenissen het script kan afhandelen, waaronder `Update`, `OnPlayerJoined` en triggergebeurtenissen. [Rechten](permissions.md) legt uit waarom bepaalde aanroepen een uitzondering opleveren en hoe scripts binnen de sandbox kunnen werken.

De [voorbeelden](/wasm/examples/) werken stapsgewijs toe naar een compleet racesysteem. [Prestaties](performance.md) beschrijft hoe een script efficiënt blijft naarmate het groeit.

## Problemen en oplossingen [#if-something-went-wrong]

[Problemen en oplossingen](troubleshooting.md) behandelt veelvoorkomende problemen bij een eerste script. De download tijdens de eerste build blijft hangen, de compiler meldt `error CS0103` voor een type dat geïmporteerd lijkt, een aanroep leidt tot `WasmAccessDeniedException` of het script compileert maar doet zonder foutmelding niets.
