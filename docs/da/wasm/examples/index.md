---
title: Eksempler
description: Seks WASM-eksempler fra logning til netværkssynkronisering, suppleret med scripts til avatarer, props og verdener og porteringer fra UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

De seks selvstændige scripts viser almindelige måder at bruge WASM i ChilloutVR på, fra at skrive en besked til loggen til at synkronisere tilstand over netværket. Samlingen omfatter også eksempler til avatarer, props og verdener samt [UdonSharp-porteringer](/wasm/examples/ports/) til udviklere, der kommer fra VRChat. Alle eksempler er beregnet til CCK 4.0.3-Preview.2-WASM.

## Opsætning af eksemplerne [#how-to-use]

1. Find rodobjektet for verdenen eller proppen i dit Unity-projekt med pakken `CVR.CCK.Wasm`, og tilføj komponenten `CCKWasmProjectDescriptor` til rodobjektet.
2. Læg en kopi af eksemplets `.cs`-fil i projektets `Assets/`-mappe.
3. Sæt scriptkomponenten på et GameObject i indholdet, eller registrér scriptet på listen `includedScripts` i projektbeskrivelsen.
4. Tildel referencerne i de serialiserede felter i Inspector. Det kan være TMP-tekst, knapper, transformer eller et array med kontrolpunkter.
5. Byg indholdet med CCK, som kompilerer alle de inkluderede scripts til ét modul for indholdet og binder modulet under kørsel.

## Oversigt over eksempler [#the-examples]

Hvis du er ny i WASM-scriptudvikling, giver det mening at gennemgå eksemplerne i rækkefølge, fordi hvert eksempel bygger lidt videre på det forrige.

| Nr. | Eksempel | Kontekst | Emner |
| --- | --- | --- | --- |
| 01 | [Hej verden](/wasm/examples/01-hello-world/) | verden, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Kliktæller](/wasm/examples/02-click-counter/) | verden | Omlægning af hændelsen `Button.onClick`, `[ExternallyVisible]` og `TextMeshProUGUI` |
| 03 | [Tidsstyret animation](/wasm/examples/03-timed-animator/) | verden, prop | Animation af en transform med `Update`, styringsmetoder under kørsel og skriveadgang inden for `Self` |
| 04 | [Løb med omgange](/wasm/examples/04-racing-system/) | verden | Samspil mellem flere scripts, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, kontrol af gennemførte omgange og HUD |
| 05 | [Notesblok med fillager](/wasm/examples/05-file-storage-notepad/) | verden | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField` og håndtering af manglende adgang til fillageret |
| 06 | [Netværkssynkroniseret tæller](/wasm/examples/06-networked-counter/) | verden | `Networking.SendMessage` og `OnReceiveMessage`, `BufferWriter` / `BufferReader`, valg af spilleren med det laveste netværks-id og overdragelse af styring via `OnPlayerJoined` / `OnPlayerLeft` |

## Eksempler efter kontekst [#context-packs]

De kortere scripts er samlet efter den indholdstype, de kører på, med hver sin samling til [avatarer](/wasm/examples/avatar/), [props](/wasm/examples/prop/) og [verdener](/wasm/examples/world/).

## UdonSharp-porteringer [#udonsharp-ports]

Hvis du flytter et projekt fra VRChat, kan du bruge [oversigten over porteringer](/wasm/examples/ports/) til at se, hvilke dele der kan overføres til CVR WASM, og hvilke der skal tilpasses. Gennemgangen omfatter fem pakker fra VRChat-fællesskabet (AAChair, OpenFlight, HnFClimbing, PlayerPicker og UdonChat) og [seks kodeeksempler fra VRChat-dokumentationen](/wasm/examples/ports/snippets/), som alle er tilpasset CVR WASM.

## Forudsætninger for build [#before-you-build]

Importér pakken `CVR.CCK.Wasm` før første build. Ved det første build henter CCK de værktøjer, det skal bruge, og gemmer dem under `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, så efterfølgende builds går hurtigere.

Avatarer og props deler ét sæt bindinger, mens verdener har et andet sæt, der også omfatter `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` og de Unity-typer, der er forbeholdt verdener (`Graphics`, `ComputeShader`, `Input` osv.). Hvis et modul på en prop eller avatar foretager et kald, der er forbeholdt verdener, går kaldet til en tom stub, som blot returnerer en standardværdi. I det nuværende klientbuild kaster alle medlemmer med adgangskontrol desuden en undtagelse på avatarer, så de fleste Unity-kald fejler. Begrænsningerne er uddybet under [Eksempler til avatarer](/wasm/examples/avatar/).

Alle eksempler følger den samme [tilladelsesmodel](/wasm/permissions/), hvor et script kun må skrive til mål i det indhold, det selv er en del af. Nogle kald kræver desuden en bestemt ejerkontekst.

## Relaterede sider [#related]

Arbejdsgangen er beskrevet under [Udvikling af scripts](/wasm/authoring/). De metodenavne, som CCK leder efter under build, står under [Hændelser](/wasm/events/), og [API-oversigten](/wasm/api/) henviser til de typer, eksemplerne bruger.
