---
title: Snel aan de slag
description: 'Schrijf, bouw en draai je eerste CVR WASM-script, dat "Hello, world!" logt.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

In deze handleiding laat je een CVR WASM-script draaien. Je installeert het WASM-pakket van de CCK, voegt een `CCKWasmProjectDescriptor` toe aan het hoofdobject van je content, schrijft een `WasmBehaviour` die "Hello, world!" logt en bouwt en uploadt je content. Als je al eens een Unity-script hebt geschreven, ben je binnen vijf minuten klaar.

## Wat je nodig hebt

Gebruik de Unity-versie die bij de CVR CCK hoort en importeer het pakket `CVR.CCK.Wasm` in je project. Voor de eerste build heb je ook een internetverbinding nodig. Het buildproces downloadt de previewversie van de .NET 10 SDK, WASI SDK 25 en de CCK WASM-module 0.0.86 naar `ChilloutVR/CVRBuildTools/` in je lokale map voor applicatiegegevens.

## Status

WASM-scripts draaien al in het spel op de branch public-scripting, die de stabiele release volgt, en op public-nightly. De WASM CCK die je nodig hebt om ze te bouwen, is nog in een besloten testfase waarvoor je een uitnodiging nodig hebt. Op termijn moet WASM het schrijven van Lua-scripts in CVR vervangen.

## Stap 1. Maak het script aan

Kies in Unity `Assets > Create > CVR Wasm Behavior (C#)` en noem het bestand `HelloWorld.cs`. Je krijgt dit sjabloon.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Drie onderdelen van het sjabloon zijn van belang.

| Onderdeel | Waarom het nodig is |
| --- | --- |
| `using WasmScripting;` | Deze naamruimte bevat `WasmBehaviour` en de serialisatieattributen. |
| `: WasmBehaviour` | Elk WASM-script erft van deze klasse. Als je vertrekt van een Unity-script dat rechtstreeks van `MonoBehaviour` erft, wijzig dan de basisklasse. |
| `partial` | Verplicht. De generator voor serialisatie genereert tijdens de build een aanvullend deel van de klasse. |

## Stap 2. Schrijf een begroeting naar het logbestand

Voeg in `Start()` een aanroep toe die een bericht logt.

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

`Debug.Log(string)` is gekoppeld aan het logsysteem van CVR. De tekenreeks verschijnt in Play Mode in de Unity Console en in het spel in het CVR-logbestand.

## Stap 3. Voeg het script toe aan een GameObject

1. Plaats een kubus in de scène via `GameObject > 3D Object > Cube`.
2. Selecteer de kubus.
3. Klik in de Inspector op Add Component, zoek naar `HelloWorld` en voeg het script toe.

## Stap 4. Voeg een projectdescriptor toe

Het hoofdobject van je avatar, prop of wereld heeft een `CCKWasmProjectDescriptor` nodig. Gebruik voor je eerste test een prop of een wereld. In de huidige client levert elke aanroep met een toegangscontrole in een avatarscript een uitzondering op. Dat geldt voor bijna alle Unity-aanroepen (zie [Rechten](permissions.md#layer-2-the-script-context)). `Debug.Log` heeft geen toegangscontrole. Dit voorbeeld werkt dus ook op een avatar, maar bij je volgende test loop je waarschijnlijk wel tegen die controle aan.

1. Selecteer het hoofdobject van de content.
2. Kies Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Laat de standaardinstellingen staan. De buildprocessor vindt je `WasmBehaviour`-componenten automatisch.

Hang je `HelloWorld`-GameObject onder het hoofdobject van de content als het daar nog niet onder hangt.

## Stap 5. Bouw de content

Volg de gebruikelijke stappen in de CCK. Selecteer bij een prop de `CVRSpawnable` en klik op Upload. Gebruik bij een avatar of wereld de bijbehorende uploadknop. Tijdens de eerste build zie je in de Unity Console voortgangsbalken met `Installing .NET SDK` en `Installing WASI SDK`. Die eenmalige installatie duurt een paar minuten. Daarna gebruikt het buildproces de cache en is een build binnen een paar seconden klaar.

De uitvoer staat in `Assets/WasmModule.wasm`. Op het hoofdobject van je content komt een `WasmVMAnchor` die naar dat bestand verwijst.

## Stap 6. Lees het logbestand

Wanneer je een instantie met de gebouwde content binnengaat, laadt CVR de WASM-module en roept het `Start` aan. In het logbestand van de client, of in de Unity Console als je in Play Mode test, hoort dit te staan.

```text
Hello, world!
```

## Verder lezen

[Een WASM-script schrijven](authoring.md) behandelt alle stappen, de serialisatieattributen en de velden van de projectdescriptor. In [Gebeurtenissen](events.md) lees je op welke andere gebeurtenissen je kunt reageren, zoals `Update`, `OnPlayerJoined` en triggergebeurtenissen. [Rechten](permissions.md) legt uit waarom bepaalde aanroepen een uitzondering opleveren en hoe je je code binnen de sandbox laat werken.

[Voorbeelden](/wasm/examples/) bouwt stap voor stap toe naar een compleet racesysteem. In [Prestaties](performance.md) lees je hoe je je script snel houdt als het groter wordt.

## Als er iets misgaat

[Problemen oplossen](troubleshooting.md) behandelt problemen die je bij je eerste script kunt tegenkomen. De download bij de eerste build blijft hangen, je krijgt `error CS0103` voor een type dat geïmporteerd lijkt, je loopt tegen een `WasmAccessDeniedException` aan of je script compileert maar doet zonder foutmelding niets.
