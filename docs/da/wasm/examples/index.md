---
title: Eksempler
description: Seks WASM-eksempler, der bygger på hinanden fra logning til netværkssynkroniseret tilstand, samt samlinger til avatarer, props og verdener og en række UdonSharp-porteringer.
tags: [wasm, examples]
sourceHash: "3527be6aa954"
---

De seks komplette scripts viser almindelige måder at bruge WASM i ChilloutVR på, fra simpel logning til en tilstand, som alle i en instans deler. Dertil kommer samlinger til avatarer, props og verdener samt [UdonSharp-porteringer](/wasm/examples/ports/) til skabere, der kommer fra VRChat. Alle eksempler er beregnet til CCK 4.0.3-Preview.2-WASM og er kontrolleret mod klientbuild public-scripting 27800895.

## Opsætning af et eksempel [#how-to-use-an-example]

1. Importér CCK med pakken `CVR.CCK.Wasm` i dit Unity-projekt.
2. Kopiér eksemplets script til projektets `Assets/`-mappe. Alle scripts ligger også under `/assets/examples/`, så du kan hente dem via linket på den enkelte side.
3. Tilføj komponenten til et GameObject i din verden, prop eller avatar som beskrevet i sidens sceneopsætning.
4. Udfyld felterne i Inspector (tekstfelter til visning, knapper, transformer og arrays med kontrolpunkter), og knyt eventuelle knapper til scriptets metoder.
5. Byg med CCK, og afprøv eksemplet i spillet som beskrevet i sidens afsnit om afprøvning.

Eksemplerne kræver ingen `CCK Wasm Project Descriptor`. Under build kompilerer CCK alle de komponenter af typen `WasmBehaviour`, den finder i indholdet, til ét modul. Tilføj kun projektbeskrivelsen til indholdets rodobjekt, hvis du vil kompilere ekstra scriptfiler, angive præprocessorsymboler for projektet eller slå Enable Debugging eller Enable Reflection til.

## Oversigt over eksempler [#the-examples]

Hvert eksempel bygger lidt videre på det forrige, så det er værd at gennemgå dem i rækkefølge, hvis du er ny i WASM-scriptudvikling.

| Nr. | Eksempel | Indholdstype | Emner |
| --- | --- | --- | --- |
| 01 | [Hej, verden](/wasm/examples/01-hello-world/) | verden, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Kliktæller](/wasm/examples/02-click-counter/) | verden | Kald til scriptmetoder fra en knap i brugerfladen, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Tidsstyret animation](/wasm/examples/03-timed-animator/) | verden, prop | Animation af en transform via `Update`, metoder, der kan kaldes fra knapper, ændring af objekter i eget indhold |
| 04 | [Løb med omgange](/wasm/examples/04-racing-system/) | verden | Samarbejde mellem to scripts, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, kontrol af gennemførte omgange og et HUD |
| 05 | [Notesblok med fillager](/wasm/examples/05-file-storage-notepad/) | verden | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, fortsat drift, når spilleren siger nej |
| 06 | [Netværkssynkroniseret tæller](/wasm/examples/06-networked-counter/) | verden | `Networking.SendMessage` og `OnReceiveMessage`, `BufferWriter` og `BufferReader`, valg af én styrende spiller ud fra det laveste netværks-id, overdragelse af styringen i `OnPlayerJoined` og `OnPlayerLeft` |

## Eksempler efter indholdstype [#context-packs]

Samlingerne består af mindre scripts opdelt efter den indholdstype, de kører på: [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) og [verden](/wasm/examples/world/).

## UdonSharp-porteringer [#udonsharp-ports]

Hvis du flytter et projekt fra VRChat, gennemgår [porteringerne](/wasm/examples/ports/) fem pakker fra fællesskabet (AAChair, OpenFlight, HnFClimbing, PlayerPicker og UdonChat) samt [seks kodeeksempler fra VRChat-dokumentationen](/wasm/examples/ports/snippets/), der er overført til CVR WASM, med bemærkninger om, hvad der kan overføres, og hvad der ikke kan.

## Forudsætninger for build [#before-you-build]

Ved første build på en computer henter CCK buildværktøjerne til `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, så det tager lidt tid. Efterfølgende builds genbruger værktøjerne.

Hvilke kald et script kan foretage, afhænger af, hvor det kører. Verdensscripts har flest muligheder. `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`, oprettelse af objekter (`Instantiate`, `AddComponent`, `new GameObject()`, `new Material()`) og Unity-typer som `Graphics`, `ComputeShader` og `Input` er forbeholdt verdener. Kaldene kompilerer stadig på props og avatarer, men de gør intet og returnerer standardværdier, hvilket kan skjule en fejl. Avatarer har langt flere begrænsninger i det nuværende klientbuild. De er beskrevet under [Eksempler til avatarer](/wasm/examples/avatar/).

Skrivning virker kun på objekter i eget indhold. Et verdensscript kan ændre objekter i verdenens scene, og et propscript kan ændre objekter under sin egen prop. Forsøg på at ændre andre objekter kaster en undtagelse med en begrundelse. Reglerne er beskrevet under [Tilladelser](/wasm/permissions/).

## Afprøvning [#testing]

Med Build & Test i CCK's byggeværktøj kan du bygge en verden eller avatar og åbne den i ChilloutVR på din egen computer. Værktøjet starter spillet, hvis det ikke allerede kører. Det er den hurtigste måde at afprøve de fleste eksempler på. Undtagelsen er props, som Build & Test ikke spawner i det nuværende klientbuild (ChilloutVR viser "Loading local test prop", og intet dukker op). Upload derfor proppen, og spawn den. Eksempler med netværkskommunikation kræver en anden klient i samme instans (en anden spiller eller konto), så upload indholdet, og tilslut begge klienter til samme instans. For props gælder det, at den anden spiller skal være din ven eller sætte indholdsfilteret Scripts for props til Show, ellers kører spillerens klient ikke scriptet. Beskeder fra `Debug.Log` og undtagelser fra scripts skrives til spillets log, som du kan finde ved hjælp af [Spillets log](/logs/).

## Relaterede sider [#related]

[Udvikling af scripts](/wasm/authoring/) gennemgår arbejdsgangen, [Hændelser](/wasm/events/) viser de metodenavne, et script kan definere, og [API-oversigten](/wasm/api/) viser, hvor de typer, eksemplerne bruger, findes.
