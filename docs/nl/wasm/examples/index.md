---
title: Voorbeelden
description: Zes WASM-voorbeelden die op elkaar voortbouwen, van logregistratie tot een gedeelde toestand via het netwerk, aangevuld met voorbeelden voor avatars, props en werelden en een reeks UdonSharp-ports.
tags: [wasm, examples]
sourceHash: "3527be6aa954"
---

Deze zes volledige scripts laten gangbare toepassingen van CVR WASM zien, van een eenvoudig script dat logberichten schrijft tot een toestand die alle spelers in een instantie delen. Daarnaast zijn er voorbeelden voor avatars, props en werelden en [UdonSharp-ports](/wasm/examples/ports/) voor makers die overstappen van VRChat. Alle voorbeelden zijn bedoeld voor CCK 4.0.3-Preview.2-WASM en zijn gecontroleerd met build public-scripting 27800895.

## Installatie en configuratie [#how-to-use-an-example]

1. Importeer de CCK met het pakket `CVR.CCK.Wasm` in het Unity-project.
2. Kopieer het script van het voorbeeld naar de map `Assets/` van het project. Elk script is ook beschikbaar onder `/assets/examples/` en is te downloaden via de link op de betreffende pagina.
3. Voeg de component toe aan een GameObject in de wereld, prop of avatar, zoals beschreven bij de scèneconfiguratie op de pagina.
4. Vul de velden in de Inspector in (tekstlabels, knoppen, Transforms en arrays met checkpoints) en koppel eventuele knoppen aan de methoden van het script.
5. Bouw de content met de CCK en test deze in het spel volgens de testinstructies op de pagina.

Voor deze voorbeelden is geen `CCK Wasm Project Descriptor` nodig. Bij het bouwen compileert de CCK alle `WasmBehaviour`-scripts op de content tot één module. Voeg de descriptor alleen aan het hoofdobject van de content toe om extra scriptbestanden te compileren, preprocessorsymbolen voor het project in te stellen of Enable Debugging of Enable Reflection in te schakelen.

## Voorbeeldscripts [#the-examples]

Elk voorbeeld gaat iets verder dan het vorige. Doorloop de voorbeelden daarom in volgorde bij een eerste kennismaking met WASM-scripts.

| Nr. | Voorbeeld | Contenttype | Onderwerpen |
| --- | --- | --- | --- |
| 01 | [Hallo wereld](/wasm/examples/01-hello-world/) | wereld, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Klikteller](/wasm/examples/02-click-counter/) | wereld | Aanroepen van scriptmethoden via een UI-knop, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Tijdgestuurde animatie](/wasm/examples/03-timed-animator/) | wereld, prop | Animatie van een Transform via `Update`, methoden die via knoppen aanroepbaar zijn, objecten binnen de eigen content wijzigen |
| 04 | [Racesysteem voor meerdere rondes](/wasm/examples/04-racing-system/) | wereld | Samenwerking tussen twee scripts, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validatie van rondes, een HUD |
| 05 | [Kladblok met bestandsopslag](/wasm/examples/05-file-storage-notepad/) | wereld | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, blijven werken als de speler een verzoek weigert |
| 06 | [Gesynchroniseerde teller](/wasm/examples/06-networked-counter/) | wereld | `Networking.SendMessage` en `OnReceiveMessage`, `BufferWriter` en `BufferReader`, de speler met het laagste netwerk-ID bepaalt de toestand, overdracht via `OnPlayerJoined` en `OnPlayerLeft` |

## Voorbeelden per context [#context-packs]

De kortere scripts zijn gegroepeerd op het contenttype waarop ze draaien: [Avatar](/wasm/examples/avatar/), [Prop](/wasm/examples/prop/) en [Wereld](/wasm/examples/world/).

## UdonSharp-ports [#udonsharp-ports]

Voor projecten die vanuit VRChat worden overgezet, behandelt het [overzicht van de ports](/wasm/examples/ports/) vijf communitypakketten (AAChair, OpenFlight, HnFClimbing, PlayerPicker en UdonChat) en [zes codefragmenten uit de VRChat-documentatie](/wasm/examples/ports/snippets/) die naar CVR WASM zijn overgezet, met een toelichting op de mogelijkheden en beperkingen van de ports.

## Vereisten voor de build [#before-you-build]

Bij de eerste build op een computer worden de buildhulpmiddelen gedownload naar `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`. Dat kost enige tijd. Bij volgende builds worden dezelfde hulpmiddelen opnieuw gebruikt.

Welke aanroepen een script kan doen, hangt af van de context waarin het draait. Wereldscripts hebben de meeste mogelijkheden. `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`, het aanmaken van objecten (`Instantiate`, `AddComponent`, `new GameObject()`, `new Material()`) en Unity-typen zoals `Graphics`, `ComputeShader` en `Input` zijn uitsluitend in werelden beschikbaar. Op een prop of avatar compileren deze aanroepen wel, maar ze doen niets en geven standaardwaarden terug. Daardoor kan een programmeerfout onopgemerkt blijven. Op avatars gelden in de huidige build van het spel nog veel meer beperkingen, zoals beschreven bij [Voorbeelden voor avatars](/wasm/examples/avatar/).

Schrijfacties werken alleen op objecten binnen de eigen content. Een wereldscript kan objecten in de scène van de wereld wijzigen, een propscript objecten onder de eigen prop. Bij wijzigingen aan andere objecten treedt een uitzondering op met een melding die dit aangeeft. [Rechten](/wasm/permissions/) beschrijft de regels.

## Testen [#testing]

Met Build & Test in de builder van de CCK wordt een wereld of avatar gebouwd en op de eigen computer in ChilloutVR geopend. Als het spel nog niet draait, wordt het gestart. Dit is de snelste manier om de meeste voorbeelden te controleren. Props vormen een uitzondering: in de huidige build van het spel spawnt Build & Test geen props (ChilloutVR toont "Loading local test prop" en er verschijnt niets). Upload en spawn de prop daarom. Voorbeelden met netwerksynchronisatie vereisen een tweede client in dezelfde instantie (een andere speler of een tweede account). Upload de content en ga met beide clients dezelfde instantie binnen. Bij een prop moet de tweede speler bevriend zijn met de speler die de prop heeft gespawnd of het filter Scripts voor props op Show hebben staan, anders draait het propscript niet op de tweede client. Meldingen van `Debug.Log` en uitzonderingen van scripts verschijnen in het logbestand van het spel. [Logbestanden van het spel](/logs/) beschrijft de locatie.

## Verwante onderwerpen [#related]

[Ontwikkeling van WASM-scripts](/wasm/authoring/) beschrijft de werkwijze, [Gebeurtenissen](/wasm/events/) vermeldt de methodenamen die een script kan definiëren en de [API-naslag](/wasm/api/) verwijst naar de typen uit elk voorbeeld.
