---
title: Porteringer fra UdonSharp
description: Fem UdonSharp-pakker fra VRChat-fellesskapet portert til CVR WASM, med forklaringer på hva som er beholdt og hva som måtte endres.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Her finner du fem UdonSharp-pakker fra VRChat-fellesskapet portert til CVR WASM, med kildekode og forklaringer på hva som kunne beholdes. Kommer du fra UdonSharp, kan du først slå opp kallene i [Oversikt over tilsvarende API-kall i UdonSharp og CVR WASM](/wasm/udonsharp-mapping/) og så se på disse pakkene for å finne ut hvordan du bruker dem i praksis.

## Kodebiter

I [Porterte kodebiter fra UdonSharp](/wasm/examples/ports/snippets/) ser du seks korte eksempler fra VRChat-dokumentasjonen ved siden av CVR WASM-versjonene. Der kan du blant annet se hvordan du roterer en kube, teleporterer en spiller, henter spillerlista og kommuniserer mellom skriptkomponenter.

## Pakkene

| Pakke | Hovedfunksjon | Hvor mye kan porteres? |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Stol som tilpasser seg avataren | Delvis. Stasjonen er fjernet, og setet justeres etter avatarhøyden. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Flyging med vinger som reagerer på vingeslag | Bare grunnfunksjonene. Flyging med vingeslag avhenger av håndsporing. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Klatring ved å gripe tak i vegger | Delvis. Synspunktet erstatter håndas Transform. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Løfte og flytte andre spillere | Tilpasset CVR med eksplisitte nettverksmeldinger. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat i verdenen med tastatur | Bare chatkontrolleren. Du kan selv lage brukergrensesnittet for tastaturet. |

## Begrensninger som gjelder alle pakkene

Noen Udon-funksjoner har ingen direkte motpart i CVR WASM. Hvis pakken din er avhengig av dem, må du endre hvordan funksjonen virker.

| Funksjon i Udon | Slik gjør du det i CVR WASM |
| --- | --- |
| VRChat-stasjoner | WASM har ikke noe stasjons-API. Bruk CCK-komponenten `CVRSeat` og Unity-hendelsene `onEnterSeat` / `onExitSeat`. |
| Hendenes Transform-komponenter og sporingsdata | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` har ingen motpart. Bruk synspunktet ved hodet fra `Player.GetViewPoint()`, eller styr bevegelsen med aksene i `CVRInput`. |
| Beinposisjoner | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` har ingen motpart. Bruk høyden fra `Player.GetCurrentHeight()` som én enkelt tallverdi, eller utelat funksjonen. |
| `UdonSynced`-felt | All synkronisering i WASM er eksplisitt. Bruk `Networking.SendMessage` og `Networking.OnReceiveMessage`, og pakk og les dataene med `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Disse har ingen motpart. Send tilstanden på nytt når den endres. |
| Nedlastingsfunksjoner i VRChat | Verdenstillatelsene i CVR har et HTTP-flagg (`HttpApiAllowed` med `HttpAllowedDomains`) som brukeren må godkjenne. Det finnes ingen komponent for nedlasting av tekststrenger eller bilder. |

Du finner hele tabellen på siden med tilsvarende API-kall.

## Bruk de porterte skriptene

Kildekoden til de porterte pakkene ligger under `/assets/examples/ports/<package>/`. Legg de relevante `.cs`-filene i mappen `Assets/` i CVR WASM-prosjektet ditt i Unity, og koble GameObject-feltene som beskrevet på siden for pakken.
