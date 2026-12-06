---
title: Porteringer fra UdonSharp
description: Fem UdonSharp-pakker fra VRChat-fellesskapet i CVR WASM, med forklaringer på hva som kunne beholdes og hva som måtte tilpasses i hver pakke.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

De fem UdonSharp-pakkene fra VRChat-fellesskapet er portert til CVR WASM. For hver pakke finner du kildekoden og en forklaring på hva som kunne beholdes og hva som måtte endres. Hvis du har erfaring med UdonSharp, kan du først slå opp de tilsvarende API-kallene i [API-oversikten for UdonSharp og CVR WASM](/wasm/udonsharp-mapping/) og deretter se hvordan de brukes i pakkene.

## Korte kodeeksempler [#snippets]

I [porterte kodeeksempler fra UdonSharp](/wasm/examples/ports/snippets/) står seks korte eksempler fra VRChat-dokumentasjonen side om side med CVR WASM-versjonene. De viser blant annet hvordan du roterer en kube, teleporterer en spiller, henter listen over spillere og sender meldinger mellom skriptkomponenter. Bruk dem som oppslag når du skal portere en enkelt løsning.

## Pakkeoversikt [#the-packages]

| Pakke | Hovedfunksjon | Omfang av porteringen |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Stol som automatisk tilpasser setet til avataren | Delvis. Stasjonen er fjernet, og beregningen bruker avatarhøyden der originalen bruker beinposisjoner. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Flyging med vinger og registrering av vingeslag | Bare grunnfunksjonene, siden flyging med vingeslag avhenger av håndsporing. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Klatring ved å gripe tak i vegger | Delvis. Synspunktet ved hodet brukes som en tilnærming til håndens Transform. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Løfting og flytting av andre spillere | Tilpasset CVR, som bruker eksplisitte nettverksmeldinger til dette. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat i verdenen med tastatur | Bare chatkontrolleren. Tastaturets brukergrensesnitt kan du lage selv som en øvelse. |

## Felles begrensninger for porteringene [#what-doesnt-translate-regardless-of-package]

Noen Udon-funksjoner har ingen direkte motpart i CVR WASM. Pakker som er avhengige av dem, må derfor endres utover å bytte ut navn på API-kall.

| Funksjon i Udon | Tilpasning i CVR WASM |
| --- | --- |
| VRChat-stasjoner | WASM har ikke noe stasjons-API. Bruk CCK-komponenten `CVRSeat` med UnityEvents `onEnterSeat` / `onExitSeat`. |
| Hendenes Transform-komponenter og sporingsdata | Det finnes ingen motpart til `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`. Bruk synspunktet ved hodet fra `Player.GetViewPoint()`, eller styr bevegelsen med aksene i `CVRInput`. |
| Beinposisjoner | Det finnes ingen motpart til `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`. Bruk høyden fra `Player.GetCurrentHeight()` som én tallverdi, eller utelat funksjonen. |
| Felt merket med `UdonSynced` | I WASM må skriptet synkronisere tilstanden eksplisitt. Bruk `Networking.SendMessage` og `Networking.OnReceiveMessage` til å sende og motta meldinger, og `BufferWriter` / `BufferReader` til å pakke og lese dataene. |
| `OnDeserialization` / `RequestSerialization` | Det finnes ingen motpart, så send tilstanden på nytt når den endres. |
| Nedlastingsfunksjoner i VRChat | Verdenstillatelsene i CVR har et HTTP-flagg (`HttpApiAllowed` med `HttpAllowedDomains`) som brukeren må godkjenne. Det finnes ingen egen komponent for nedlasting av tekststrenger eller bilder. |

Den fullstendige tabellen ligger på siden med tilsvarende API-kall.

## Oppsett av porterte skript [#running-the-ports]

Kildekoden til hver pakke er tilgjengelig under `/assets/examples/ports/<package>/`. Legg de aktuelle `.cs`-filene i `Assets/`-mappen i Unity-prosjektet for CVR WASM, og tilordne referansene i GameObject-feltene slik pakkesiden beskriver.
