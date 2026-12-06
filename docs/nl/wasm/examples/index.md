---
title: WASM-voorbeelden
description: Zes opeenvolgende WASM-voorbeelden, van logberichten tot een gedeelde toestand via het netwerk, aangevuld met voorbeelden voor avatars, props en werelden en met UdonSharp-ports.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

De zes zelfstandige scripts op deze pagina laten gangbare toepassingen van CVR WASM zien, van een eenvoudig script dat logberichten schrijft tot een teller met netwerksynchronisatie. Daarnaast zijn er voorbeelden voor avatars, props en werelden en [UdonSharp-ports](/wasm/examples/ports/) voor makers die eerder in VRChat werkten. Alle voorbeelden zijn bedoeld voor CCK 4.0.3-Preview.2-WASM.

## Installatie en configuratie [#how-to-use]

1. Open het Unity-project met het pakket `CVR.CCK.Wasm` en voeg een `CCKWasmProjectDescriptor` toe aan het hoofdobject van de wereld of prop.
2. Kopieer het `.cs`-bestand van het voorbeeld naar de map `Assets/` van het project.
3. Voeg de component toe aan een GameObject in de content of neem het script op in de lijst `includedScripts` van de descriptor.
4. Wijs in de Inspector de geserialiseerde referenties toe voor de TMP-tekst, de knoppen, de Transforms en de array met checkpoints.
5. Bouw de content via de CCK, die alle opgenomen scripts voor de content tot één module compileert. De module wordt tijdens het uitvoeren gebonden.

## Voorbeeldscripts [#the-examples]

De voorbeelden bouwen op elkaar voort. Doorloop ze in de aangegeven volgorde bij een eerste kennismaking met WASM-scripts.

| Nr. | Voorbeeld | Context | Onderwerpen |
| --- | --- | --- | --- |
| 01 | [Hallo wereld](/wasm/examples/01-hello-world/) | wereld, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Klikteller](/wasm/examples/02-click-counter/) | wereld | Omleiding van `Button.onClick`, `[ExternallyVisible]` en `TextMeshProUGUI` |
| 03 | [Tijdgestuurde animatie](/wasm/examples/03-timed-animator/) | wereld, prop | Animatie van een Transform via `Update`, aansturing tijdens het uitvoeren en schrijfacties binnen de scope `Self` |
| 04 | [Racesysteem voor meerdere rondes](/wasm/examples/04-racing-system/) | wereld | Samenwerking tussen scripts, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validatie van rondes en een HUD |
| 05 | [Kladblok met bestandsopslag](/wasm/examples/05-file-storage-notepad/) | wereld | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField` en werking met beperkte functionaliteit |
| 06 | [Gesynchroniseerde teller](/wasm/examples/06-networked-counter/) | wereld | `Networking.SendMessage` en `OnReceiveMessage`, `BufferWriter` en `BufferReader`, de speler met het laagste netwerk-ID als beheerder, en `OnPlayerJoined` en `OnPlayerLeft` voor synchronisatie bij aankomst en overdracht bij vertrek |

## Voorbeelden per context [#context-packs]

De kortere scripts zijn gegroepeerd op het contenttype waarop ze draaien. Ze staan bij [Avatar](/wasm/examples/avatar/), [Prop](/wasm/examples/prop/) en [Wereld](/wasm/examples/world/).

## UdonSharp-ports [#udonsharp-ports]

Voor projecten die uit VRChat worden overgezet, bevat het [overzicht van de ports](/wasm/examples/ports/) vijf communitypakketten (AAChair, OpenFlight, HnFClimbing, PlayerPicker en UdonChat) en [zes codefragmenten uit de VRChat-documentatie](/wasm/examples/ports/snippets/), allemaal overgezet naar CVR WASM. De toelichting vermeldt wat bij het overzetten behouden bleef en wat moest veranderen.

## Vereisten voor de build [#before-you-build]

Controleer of het pakket `CVR.CCK.Wasm` is geïmporteerd. Bij de eerste build downloadt de CCK de hulpmiddelen voor het bouwen en slaat die op onder `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, zodat volgende builds sneller verlopen.

Avatars en props gebruiken dezelfde bindings, terwijl werelden ook bindings hebben voor `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` en Unity-typen die alleen in werelden beschikbaar zijn (`Graphics`, `ComputeShader`, `Input`, enzovoort). Bij een aanroep die alleen in werelden beschikbaar is, krijgt een prop- of avatarmodule in plaats daarvan een lege stub die uitsluitend een standaardwaarde teruggeeft. Op avatars leidt in de huidige build bovendien elke aanroep van een API-element met een toegangscontrole tot een uitzondering, waardoor de meeste Unity-aanroepen mislukken. De beperkingen staan uitgewerkt in [Voorbeelden voor avatars](/wasm/examples/avatar/).

Voor alle voorbeelden geldt hetzelfde [rechtenmodel](/wasm/permissions/). Bij schrijfacties moet het doelobject tot dezelfde content behoren als het script en sommige aanroepen vereisen daarnaast een specifieke eigenaarscontext.

## Verwante onderwerpen [#related]

[Ontwikkeling van WASM-scripts](/wasm/authoring/) beschrijft de werkwijze, [Gebeurtenissen](/wasm/events/) vermeldt de methodenamen waarnaar het buildproces zoekt en de [API-naslag](/wasm/api/) verwijst naar de typen uit de voorbeelden.
