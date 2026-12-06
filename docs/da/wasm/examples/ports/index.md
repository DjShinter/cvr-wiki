---
title: UdonSharp-porteringer
description: Fem UdonSharp-pakker fra VRChat-fællesskabet med en gennemgang af, hvilke dele der kunne genbruges eller skulle tilpasses ved porteringen til CVR WASM.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Samlingen rummer fem UdonSharp-pakker fra VRChat-fællesskabet, som er porteret til CVR WASM. Hver pakke har kildekode og en gennemgang af, hvilke dele der kunne overføres direkte, og hvilke der skulle tilpasses. Hvis du kender UdonSharp, så start med [API-sammenligningen mellem UdonSharp og CVR WASM](/wasm/udonsharp-mapping/), og brug derefter pakkerne til at se, hvordan løsningerne fungerer i praksis.

## Kodeeksempler [#snippets]

Hvis du kun skal overføre et enkelt kodemønster, viser [de porterede UdonSharp-eksempler](/wasm/examples/ports/snippets/) seks korte uddrag fra VRChat-dokumentationen side om side med deres CVR WASM-versioner. Eksemplerne dækker bl.a. rotation af en terning, teleportering, opslag af spillere og kommunikation mellem scriptkomponenter.

## Pakkeoversigt [#the-packages]

| Pakke | Hovedfunktion | Omfang af porteringen |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Stol med automatisk tilpasning til avataren | Delvis portering. Stationen er udeladt, og sædehøjden beregnes ud fra avatarens højde i stedet for knoglepositionerne. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Flyvning med vinger og registrering af vingeslag | Kun grundlogikken er bevaret, fordi flyvning med vingeslag kræver håndsporing. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Klatring med greb om vægge | Delvis portering, hvor hovedets synspunkt bruges til at anslå håndens bevægelse. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Mulighed for at løfte og flytte andre spillere | Tilpasset til CVR, hvor scriptet selv skal sende beskederne. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat med tastatur i en verden | Kun controlleren er porteret. Tastaturets brugerflade er overladt til dig. |

## Funktioner, der altid kræver tilpasning [#what-doesnt-translate-regardless-of-package]

Når en pakke bygger på Udon-funktioner, som CVR WASM ikke har direkte alternativer til, er det nødvendigt at ændre selve logikken. Det er ikke nok at udskifte navnene i koden.

| Udon-funktion | Løsning i CVR WASM |
| --- | --- |
| VRChat-stationer | Brug CCK-komponenten `CVRSeat` og dens Unity-hændelser `onEnterSeat` / `onExitSeat`, da WASM ikke har en API til stationer. |
| Hændernes transformer og sporingsdata | CVR WASM har ingen funktion, der svarer til `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`. Brug hovedets synspunkt fra `Player.GetViewPoint()`, eller styr bevægelsen med akserne fra `CVRInput`. |
| Knoglepositioner | Der er ingen funktion, der svarer til `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`. Brug talværdien for højden fra `Player.GetCurrentHeight()`, eller udelad funktionen. |
| Felter med `UdonSynced` | Scripts i WASM skal selv synkronisere alle værdier. Send og modtag med `Networking.SendMessage` og `Networking.OnReceiveMessage`, og brug `BufferWriter` / `BufferReader` til at pakke og læse dataene. |
| `OnDeserialization` / `RequestSerialization` | WASM har ingen tilsvarende funktioner, så send den nye tilstand til alle, hver gang den ændrer sig. |
| VRChats hjælpefunktioner til hentning af data | Brugeren skal godkende HTTP-tilladelsen for verdenen (`HttpApiAllowed` med `HttpAllowedDomains`). CVR har ingen komponent til at hente tekststrenge eller billeder. |

API-sammenligningen indeholder den fulde oversigt.

## Opsætning af porteringerne [#running-the-ports]

Kildekoden til hver pakke ligger under `/assets/examples/ports/<package>/`. Kopiér de relevante `.cs`-filer til `Assets/`-mappen i dit Unity-projekt til CVR WASM, og tildel de GameObjects, som felterne på pakkens side henviser til.
