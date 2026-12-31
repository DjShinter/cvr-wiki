---
title: UdonSharp-porteringer
description: Fem UdonSharp-pakker fra VRChat-fællesskabet porteret til CVR WASM med bemærkninger om, hvilke dele der kunne overføres, og hvad der måtte ændres i hver pakke.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

De fem UdonSharp-pakker fra VRChat-fællesskabet er porteret til CVR WASM. Hver pakke har kildekode og en gennemgang af, hvilke funktioner der kunne bevares, og hvilke der krævede ændringer. Hvis du kommer fra UdonSharp, så læs først [API-sammenligningen mellem UdonSharp og CVR WASM](/wasm/udonsharp-mapping/), og brug derefter disse sider til at se, hvordan løsningerne fungerer i praksis.

## Kodeeksempler [#snippets]

Hvis du skal overføre korte kodemønstre, viser [de porterede UdonSharp-eksempler](/wasm/examples/ports/snippets/) seks korte uddrag fra VRChat-dokumentationen side om side med deres CVR WASM-versioner (rotation af en terning, teleportering, opslag af spillere, kommunikation mellem scriptkomponenter m.m.).

## Pakkeoversigt [#the-packages]

| Pakke | Hovedfunktion | Omfang af porteringen |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Stol med automatisk tilpasning til avataren | Delvis. Stationen er fjernet, og knogleberegningen er erstattet af en beregning ud fra avatarens højde. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Flyvning med vinger og registrering af vingeslag | Kun grundlogikken, da flyvning med vingeslag kræver håndsporing. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Klatring ved at gribe fat i vægge | Delvis. Synspunktet bruges som tilnærmelse til håndens transform. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Gribning og flytning af andre spillere | Tilpasset. I CVR skal scriptet selv sende beskederne. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat med tastatur i en verden | Kun controlleren. Du kan selv lave tastaturets brugerflade. |

## Funktioner, der altid kræver tilpasning [#what-doesnt-translate-regardless-of-package]

Visse Udon-begreber har intet direkte modstykke i CVR WASM. Pakker, der bygger på dem, kræver egentlige ændringer i logikken ud over at udskifte navne i koden.

| Udon-funktion | Løsning i CVR WASM |
| --- | --- |
| VRChat-stationer | WASM har ingen API til stationer. Tilføj en CVR Interactable med handlingen Sit At Position, og knyt dens hændelser On Enter Seat og On Exit Seat til metoder med `[ExternallyVisible]` på scriptet. |
| Hændernes transformer og sporingsdata | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` har intet modstykke. Brug hovedets synspunkt fra `Player.GetViewPoint()`, eller styr bevægelsen med akserne fra `CVRInput`. |
| Knoglepositioner | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` har intet modstykke. Brug talværdien fra `Player.GetCurrentHeight()`, eller udelad funktionen. |
| Felter med `UdonSynced` | Scripts i WASM skal selv synkronisere alle værdier. Erstat felterne med `Networking.SendMessage` og `Networking.OnReceiveMessage`, og pak og læs data med `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Ingen tilsvarende funktioner. Send tilstanden til alle igen ved ændringer. |
| VRChats hjælpefunktioner til hentning af data | Der er ingen funktion til at hente strenge eller billeder. Verdenstilladelserne omfatter HTTPS Requests (`HttpApiAllowed` med `HttpAllowedDomains`), men det nuværende CCK-modul har ingen API til at foretage anmodningerne fra scripts. |

Den fulde oversigt findes på siden med API-sammenligningen.

## Afprøvning af porteringerne [#running-the-ports]

Kildekoden til alle porteringer ligger under `/assets/examples/ports/<package>/`. Kopiér pakkens scripts til `Assets/`-mappen i dit Unity-projekt, og tildel felterne som beskrevet på pakkens side. Alle fem pakker er beregnet til verdener.

Build & Test i CCK's byggeværktøj indlæser verdenen på din egen klient, hvilket er tilstrækkeligt for OpenFlight og HnFClimbing. AAChair, PlayerPicker og UdonChat sender beskeder mellem spillere, så upload verdenen, og afprøv dem med en anden klient i samme instans (en anden spiller eller konto). Hver side beskriver, hvad der skal kontrolleres.
