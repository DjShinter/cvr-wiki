---
title: Voorbeelden
description: Zes WASM-voorbeelden die op elkaar voortbouwen, van logregels tot gesynchroniseerde toestand, met voorbeelden voor avatars, props en werelden en ports van UdonSharp-pakketten.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Deze zes zelfstandige scripts laten zien wat je met CVR WASM kunt bouwen, van een script dat logregels schrijft tot een teller die zijn toestand via het netwerk deelt. Er zijn ook voorbeelden voor avatars, props en werelden, en [UdonSharp-ports](/wasm/examples/ports/) voor makers die uit VRChat komen. Alle voorbeelden zijn bedoeld voor CCK 4.0.3-Preview.2-WASM.

## Aan de slag

1. Voeg in je Unity-project met het pakket `CVR.CCK.Wasm` een `CCKWasmProjectDescriptor` toe aan het hoofdobject van je wereld of prop.
2. Kopieer het `.cs`-bestand van het voorbeeld naar de map `Assets/` van je project.
3. Voeg de component toe aan een GameObject in je content of zet het script in de lijst `includedScripts` van de descriptor.
4. Koppel de geserialiseerde referenties in de Inspector (TMP-tekst, knoppen, transforms en de array met checkpoints).
5. Bouw via de CCK. De build compileert alle opgenomen scripts tot één module voor de content en koppelt die module tijdens het uitvoeren.

## De voorbeelden

Elk voorbeeld bouwt voort op het vorige. Als je voor het eerst WASM-scripts schrijft, doorloop je ze het best in deze volgorde.

| Nr. | Voorbeeld | Context | Wat je leert |
| --- | --- | --- | --- |
| 01 | [Hallo wereld](/wasm/examples/01-hello-world/) | wereld, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Klikteller](/wasm/examples/02-click-counter/) | wereld | `Button.onClick` omleiden, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animeren op basis van tijd](/wasm/examples/03-timed-animator/) | wereld, prop | Een transform animeren via `Update`, methoden voor aansturing tijdens het uitvoeren, schrijven binnen de scope `Self` |
| 04 | [Racesysteem met rondes](/wasm/examples/04-racing-system/) | wereld | Samenwerkende scripts, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, rondes valideren, HUD |
| 05 | [Kladblok met bestandsopslag](/wasm/examples/05-file-storage-notepad/) | wereld | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, blijven werken met beperkte functionaliteit |
| 06 | [Gesynchroniseerde teller](/wasm/examples/06-networked-counter/) | wereld | `Networking.SendMessage` + `OnReceiveMessage`, `BufferWriter` / `BufferReader`, beheer door de speler met het laagste netwerk-ID, overdracht via `OnPlayerJoined` / `OnPlayerLeft` |

## Voorbeelden per context

Deze kortere scripts zijn ingedeeld naar het contenttype waarop ze draaien. Kies [Avatar](/wasm/examples/avatar/), [Prop](/wasm/examples/prop/) of [Wereld](/wasm/examples/world/).

## UdonSharp-ports

Als je een project uit VRChat overzet, vind je in het [overzicht van de ports](/wasm/examples/ports/) vijf pakketten uit de community (AAChair, OpenFlight, HnFClimbing, PlayerPicker en UdonChat) en [zes codefragmenten uit de VRChat-documentatie](/wasm/examples/ports/snippets/) die naar CVR WASM zijn overgezet. Bij elk voorbeeld staat wat je kunt overnemen en wat je moet aanpassen.

## Voordat je bouwt

Controleer of het pakket `CVR.CCK.Wasm` is geïmporteerd. Bij de eerste build worden de bouwtools gedownload en in `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` opgeslagen. Daardoor gaan volgende builds sneller.

Werelden en props hebben verschillende bindings. Avatars gebruiken dezelfde bindings als props. Voor werelden komen daar `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` en Unity-typen voor werelden bij (`Graphics`, `ComputeShader`, `Input`, ...). Roept een prop- of avatarmodule iets aan dat alleen voor werelden beschikbaar is, dan neemt een lege stub de aanroep over en geeft die een standaardwaarde terug. Bij avatars komt daar in de huidige build nog bij dat elk lid dat een toegangscontrole uitvoert een uitzondering geeft. Daardoor mislukken de meeste Unity-aanroepen. Zie [Voorbeelden voor avatars](/wasm/examples/avatar/) voor de details.

Hetzelfde [rechtenmodel](/wasm/permissions/) geldt voor alle voorbeelden. Bij schrijfacties moet het doelobject binnen je eigen content vallen. Sommige aanroepen vereisen ook een specifieke eigenaarscontext.

## Zie ook

[Een WASM-script schrijven](/wasm/authoring/) behandelt de werkwijze. In [Gebeurtenissen](/wasm/events/) staan de methodenamen waar het buildproces naar zoekt. In de [API-naslag](/wasm/api/) vind je de typen die elk voorbeeld gebruikt.
