---
title: Eksempler
description: Seks WASM-eksempler som bygger på hverandre, fra logging til nettverkssynkronisert tilstand, med egne eksempler for avatarer, rekvisitter og verdener samt porteringer fra UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Disse seks frittstående skriptene viser vanlige måter å bruke CVR WASM på, fra enkel logging til synkronisering av tilstand over nettverket. Du finner også egne eksempler for avatarer, rekvisitter og verdener, og [porteringer fra UdonSharp](/wasm/examples/ports/) hvis du kommer fra VRChat. Alle eksemplene er laget for CCK 4.0.3-Preview.2-WASM.

## Slik bruker du eksemplene

1. I Unity-prosjektet med pakken `CVR.CCK.Wasm` legger du en `CCKWasmProjectDescriptor` på innholdsroten (roten til verdenen eller rekvisitten).
2. Kopier eksemplets `.cs`-fil til mappen `Assets/` i prosjektet.
3. Legg komponenten til et GameObject i innholdet, eller legg skriptet til i lista `includedScripts` i prosjektbeskrivelsen.
4. Koble de serialiserte referansene i Inspector. Det kan være TMP-tekst, knapper, Transform-komponenter eller en tabell med kontrollpunkter.
5. Bygg med CCK. Bygget kompilerer alle de inkluderte skriptene til én modul for innholdet og binder den i kjøremiljøet.

## Eksemplene

Hvert eksempel bygger videre på det forrige. Hvis du er ny i WASM-skripting, kan du gå gjennom dem i rekkefølge.

| Nr. | Eksempel | Kontekst | Viser |
| --- | --- | --- | --- |
| 01 | [Hei, verden!](/wasm/examples/01-hello-world/) | verden, rekvisitt | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Klikkteller](/wasm/examples/02-click-counter/) | verden | Omkobling av `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Tidsstyrt animasjon](/wasm/examples/03-timed-animator/) | verden, rekvisitt | Animasjon av Transform med `Update`, metoder for å styre animasjonen mens skriptet kjører, skriving i tilgangsområdet `Self` |
| 04 | [Rundeløp med tidtaking](/wasm/examples/04-racing-system/) | verden | Oppsett med flere skript, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validering av runder, HUD |
| 05 | [Notisblokk med fillagring](/wasm/examples/05-file-storage-notepad/) | verden | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, videre drift med færre funksjoner |
| 06 | [Nettverkssynkronisert teller](/wasm/examples/06-networked-counter/) | verden | `Networking.SendMessage` og `OnReceiveMessage`, `BufferWriter` / `BufferReader`, autoritet til spilleren med lavest nettverks-ID, overføring av autoritet med `OnPlayerJoined` / `OnPlayerLeft` |

## Eksempler etter innholdstype

De mindre skriptene er gruppert etter innholdstypen de kjører på. Velg [avatar](/wasm/examples/avatar/), [rekvisitt](/wasm/examples/prop/) eller [verden](/wasm/examples/world/).

## Porteringer fra UdonSharp

Hvis du flytter et prosjekt fra VRChat, viser [oversikten over porteringer](/wasm/examples/ports/) fem pakker fra fellesskapet (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) og [seks kodebiter fra VRChat-dokumentasjonen](/wasm/examples/ports/snippets/) tilpasset CVR WASM. Der ser du hva som kunne beholdes og hva som måtte endres.

## Før du bygger

Sørg for at pakken `CVR.CCK.Wasm` er importert. Første gang du bygger, lastes byggeverktøyene ned og lagres i `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, så senere bygg går raskere.

Verdener og rekvisitter har ulike sett med bindinger. Avatarer bruker samme sett som rekvisitter. Verdener får i tillegg `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` og Unity-typer som bare er tilgjengelige i verdener (`Graphics`, `ComputeShader`, `Input` og flere). Hvis en rekvisitt- eller avatarmodul kaller noe som bare finnes i verdener, erstattes kallet med en tom stub som returnerer en standardverdi. I gjeldende spillbygg kaster dessuten alle medlemmer som kjører en tilgangskontroll, et unntak i avatarer. Dermed feiler de fleste Unity-kall der. [Eksempler for avatarer](/wasm/examples/avatar/) går gjennom detaljene.

Alle eksemplene følger [tillatelsesmodellen](/wasm/permissions/). Når du skriver, må målet ligge i ditt eget innhold. Noen kall krever også en bestemt eierkontekst.

## Relatert

[Skriptskriving](/wasm/authoring/) beskriver arbeidsflyten, [Hendelser](/wasm/events/) viser hvilke metodenavn byggeprosessen ser etter, og [API-oversikten](/wasm/api/) viser hvor du finner typene som brukes i eksemplene.
