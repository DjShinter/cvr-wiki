---
title: UdonSharp-porteringer
description: Fem UdonSharp-pakker fra VRChat-fællesskabet overført til CVR WASM med forklaringer på, hvad der kunne genbruges, og hvad der måtte ændres.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Her finder du fem UdonSharp-pakker fra VRChat-fællesskabet, som er overført til CVR WASM. Hver pakke har kildekode og en gennemgang af, hvad der kunne genbruges, og hvad der måtte ændres. Hvis du kommer fra UdonSharp, kan du starte med [API-sammenligningen mellem UdonSharp og CVR WASM](/wasm/udonsharp-mapping/) og derefter bruge siderne her til at se, hvordan det virker i praksis.

## Kodeeksempler

Hvis du kun skal overføre et lille stykke kode, kan du bruge [de porterede UdonSharp-eksempler](/wasm/examples/ports/snippets/). Her står seks korte eksempler fra VRChat-dokumentationen side om side med deres CVR WASM-versioner. De viser bl.a., hvordan du roterer en terning, teleporterer, henter spillere og sender beskeder mellem scriptkomponenter.

## Pakkerne

| Pakke | Hovedfunktion | Kan overføres direkte? |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Stol, der tilpasser sig avataren | Delvist. Stationen er udeladt, og beregningen bruger avatarens højde frem for knoglepositioner. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Flyvning med vinger, der registrerer vingeslag | Kun grundfunktionerne. Flyvning med vingeslag kræver håndsporing. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Klatring ved at gribe fat i vægge | Delvist. Hovedets synspunkt bruges som erstatning for håndens transform. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Saml andre spillere op, og flyt dem | Tilpasset. I CVR skal scriptet selv sende beskederne. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat med tastatur i verdenen | Kun controlleren. Du kan selv lave tastaturets brugerflade. |

## Funktioner, der altid kræver tilpasning

Nogle Udon-funktioner har ingen direkte pendant i CVR WASM. Pakker, der bruger dem, kræver derfor ændringer i selve logikken.

| Udon-funktion | Sådan gør du i CVR WASM |
| --- | --- |
| VRChat-stationer | WASM har ingen API til stationer. Brug CCK-komponenten `CVRSeat` og dens UnityEvents `onEnterSeat` / `onExitSeat`. |
| Hændernes transformer og sporingsdata | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` har ingen pendant. Brug hovedets synspunkt fra `Player.GetViewPoint()`, eller styr bevægelsen med akser fra `CVRInput`. |
| Knoglepositioner | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` har ingen pendant. Brug højden fra `Player.GetCurrentHeight()`, eller udelad funktionen. |
| Felter med `UdonSynced` | I WASM står du selv for al synkronisering. Brug `Networking.SendMessage` og `Networking.OnReceiveMessage`, og pak data med `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Der er ingen tilsvarende funktioner. Send tilstanden til alle igen, når den ændrer sig. |
| VRChats funktioner til hentning af data | CVR har en HTTP-indstilling under verdenstilladelser (`HttpApiAllowed` med `HttpAllowedDomains`), som brugeren skal godkende. Der findes ingen komponent til at hente strenge eller billeder. |

Du finder hele oversigten på siden med API-sammenligningen.

## Sådan bruger du porteringerne

Alle porteringernes kildefiler ligger under `/assets/examples/ports/<package>/`. Læg de relevante `.cs`-filer i `Assets/`-mappen i dit Unity-projekt til CVR WASM, og tildel referencerne til GameObjects i de felter, pakkens side beskriver.
