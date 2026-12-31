---
title: Porteringer fra UdonSharp
description: Fem UdonSharp-pakker fra VRChat-fellesskapet portert til CVR WASM, med forklaringer på hva som kunne beholdes og hva som måtte endres i hver pakke.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

De fem UdonSharp-pakkene fra VRChat-fellesskapet er portert til CVR WASM. For hver pakke følger kildekoden og en forklaring på hvilke funksjoner som kunne overføres, og hvilke som måtte tilpasses. Hvis du kommer fra UdonSharp, kan du først bruke [API-oversikten for UdonSharp og CVR WASM](/wasm/udonsharp-mapping/) som referanse for API-kall og deretter lese disse sidene for å se løsningene i praksis.

## Korte kodeeksempler [#snippets]

Når du bare skal portere et enkelt kodemønster, finner du i [porterte kodeeksempler fra UdonSharp](/wasm/examples/ports/snippets/) seks korte eksempler fra VRChat-dokumentasjonen side om side med CVR WASM-versjonene. De viser blant annet hvordan du roterer en kube, teleporterer en spiller, henter spillere og kommuniserer mellom skriptkomponenter.

## Pakkeoversikt [#the-packages]

| Pakke | Hovedfunksjon | Omfang av porteringen |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Stol som tilpasser seg avataren automatisk | Delvis. Stasjonen er fjernet, og beregningen bruker avatarhøyden i stedet for beinposisjoner. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Flyging med vinger og registrering av vingeslag | Bare grunnfunksjonene, siden flyging med vingeslag avhenger av håndsporing. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Klatring ved å gripe tak i vegger | Delvis. Synspunktet brukes som tilnærming til håndens Transform. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Løfting og flytting av andre spillere | Tilpasset CVR, som bruker eksplisitte meldinger til dette. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat i verdenen med tastatur | Bare chatkontrolleren. Tastaturets brukergrensesnitt kan du lage selv som en øvelse. |

## Felles begrensninger for porteringene [#what-doesnt-translate-regardless-of-package]

Noen Udon-funksjoner har ingen direkte motpart i CVR WASM. Pakker som avhenger av disse funksjonene, krever derfor mer omfattende endringer enn å bytte ut navn på API-kall.

| Funksjon i Udon | Tilpasning i CVR WASM |
| --- | --- |
| VRChat-stasjoner | WASM har ikke noe stasjons-API. Legg til en CVR Interactable med en Sit At Position-handling og koble hendelsene On Enter Seat og On Exit Seat til skriptmetoder merket med `[ExternallyVisible]`. |
| Hendenes Transform-komponenter og sporingsdata | Det finnes ingen motpart til `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`. Bruk synspunktet ved hodet fra `Player.GetViewPoint()` som erstatning, eller styr bevegelsen med aksene i `CVRInput`. |
| Beinposisjoner | Det finnes ingen motpart til `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`. Bruk høyden fra `Player.GetCurrentHeight()` som én tallverdi, eller utelat funksjonen. |
| Felt merket med `UdonSynced` | All synkronisering i WASM er eksplisitt. Erstatt feltene med `Networking.SendMessage` og `Networking.OnReceiveMessage`, og bruk `BufferWriter` / `BufferReader` til å pakke og lese dataene. |
| `OnDeserialization` / `RequestSerialization` | Det finnes ingen motpart. Send tilstanden på nytt til alle når den endres. |
| Nedlastingsfunksjoner i VRChat | Det finnes ingen funksjon for nedlasting av tekststrenger eller bilder. Verdenstillatelsene omfatter HTTPS Requests (`HttpApiAllowed` med `HttpAllowedDomains`), men gjeldende CCK-modul har ikke noe API som lar skript sende forespørslene. |

Den fullstendige tabellen finnes på siden med tilsvarende API-kall.

## Oppsett av porterte skript [#running-the-ports]

Kildekoden til pakkene er tilgjengelig under `/assets/examples/ports/<package>/`. Legg pakkens skript i `Assets/`-mappen i Unity-prosjektet og koble feltene som beskrevet på siden for pakken. Alle fem er laget for verdener.

Build & Test i byggeverktøyet til CCK laster inn verdenen på din egen klient, noe som holder for å teste OpenFlight og HnFClimbing. AAChair, PlayerPicker og UdonChat sender meldinger mellom spillere, så last opp verdenen og test med en annen klient i samme instans (en annen spiller eller en annen konto). På hver side står det hva du skal sjekke.
