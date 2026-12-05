---
title: Eksempler
description: Seks WASM-eksempler, der bygger videre på hinanden fra logning til netværkssynkronisering, samt eksempler til avatarer, props og verdener og en række UdonSharp-porteringer.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

De seks selvstændige scripts viser typiske måder at bruge WASM i ChilloutVR på, fra simpel logning til deling af tilstand over netværket. Du finder også eksempler til avatarer, props og verdener samt [UdonSharp-porteringer](/wasm/examples/ports/), hvis du kommer fra VRChat. Alle eksempler er skrevet til CCK 4.0.3-Preview.2-WASM.

## Sådan bruger du eksemplerne

1. Åbn dit Unity-projekt med pakken `CVR.CCK.Wasm`, og tilføj en `CCKWasmProjectDescriptor` til indholdets rodobjekt (verdenens eller proppens rodobjekt).
2. Kopiér eksemplets `.cs`-fil til projektets `Assets/`-mappe.
3. Tilføj komponenten til et GameObject i indholdet, eller føj scriptet til projektbeskrivelsens `includedScripts`-liste.
4. Tildel de serialiserede referencer (TMP-tekst, knapper, transformer og et array med kontrolpunkter) i Inspector.
5. Byg med CCK. Under build samles alle inkluderede scripts i ét modul til indholdet, og modulet bindes under kørsel.

## Eksemplerne

Hvert eksempel bygger videre på det forrige. Hvis WASM-scripting er nyt for dig, så gennemgå dem i rækkefølge.

| Nr. | Eksempel | Kontekst | Viser |
| --- | --- | --- | --- |
| 01 | [Hej verden](/wasm/examples/01-hello-world/) | verden, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Kliktæller](/wasm/examples/02-click-counter/) | verden | Omlægning af `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Tidsstyret animation](/wasm/examples/03-timed-animator/) | verden, prop | Animation af en transform via `Update`, metoder til styring under kørsel og skrivning inden for adgangsområdet `Self` |
| 04 | [Løb med omgange](/wasm/examples/04-racing-system/) | verden | Opsætning med flere scripts, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validering af omgange og HUD |
| 05 | [Notesblok med fillager](/wasm/examples/05-file-storage-notepad/) | verden | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField` og fortsat drift uden fillager |
| 06 | [Netværkssynkroniseret tæller](/wasm/examples/06-networked-counter/) | verden | `Networking.SendMessage` og `OnReceiveMessage`, `BufferWriter` / `BufferReader`, styring hos spilleren med det laveste netværks-id og overdragelse via `OnPlayerJoined` / `OnPlayerLeft` |

## Eksempler efter kontekst

De mindre scripts er grupperet efter den indholdstype, de kører på. Se eksemplerne til [avatarer](/wasm/examples/avatar/), [props](/wasm/examples/prop/) og [verdener](/wasm/examples/world/).

## UdonSharp-porteringer

Hvis du flytter et projekt fra VRChat, gennemgår [oversigten over porteringer](/wasm/examples/ports/) fem pakker fra fællesskabet (AAChair, OpenFlight, HnFClimbing, PlayerPicker og UdonChat) og [seks kodeeksempler fra VRChat-dokumentationen](/wasm/examples/ports/snippets/). De er tilpasset CVR WASM, og du kan læse, hvad der kunne overføres, og hvad der måtte ændres.

## Før du bygger

Sørg for, at pakken `CVR.CCK.Wasm` er importeret. Første gang du bygger, hentes byggeværktøjerne og gemmes under `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, så de næste builds går hurtigere.

Verdener og props bruger forskellige sæt bindinger. Avatarer og props bruger samme sæt, mens verdener også har `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` og de Unity-typer, der kun er tilgængelige i verdener (`Graphics`, `ComputeShader`, `Input` osv.). Kalder et modul på en prop eller avatar noget, der kun findes i verdener, erstattes kaldet af en tom stub, som returnerer en standardværdi. På avatarer kaster alle medlemmer med adgangskontrol desuden en undtagelse i det nuværende klientbuild. Derfor fejler de fleste Unity-kald der. Se [Eksempler til avatarer](/wasm/examples/avatar/) for detaljer.

Alle eksempler følger [tilladelsesmodellen](/wasm/permissions/). Du kan kun skrive til et mål i dit eget indhold, og nogle kald kræver også en bestemt ejerkontekst.

## Se også

[Udvikling af scripts](/wasm/authoring/) gennemgår arbejdsgangen, [Hændelser](/wasm/events/) viser, hvilke metodenavne buildprocessen leder efter, og [API-oversigten](/wasm/api/) viser, hvor du finder de typer, eksemplerne bruger.
