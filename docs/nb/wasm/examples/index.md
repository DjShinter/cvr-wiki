---
title: WASM-eksempler
description: Seks WASM-eksempler fra enkel logging til nettverkssynkronisert tilstand, med egne eksempler for avatarer, propper og verdener og porteringer fra UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

De seks frittstående skriptene viser vanlige bruksområder for CVR WASM, fra enkel logging til synkronisering av tilstand over nettverket. I tillegg finnes det egne eksempler for avatarer, propper og verdener, og [porteringer fra UdonSharp](/wasm/examples/ports/) for deg som kommer fra VRChat. Alle eksemplene er laget for CCK 4.0.3-Preview.2-WASM.

## Oppsett av eksemplene [#how-to-use]

1. Åpne Unity-prosjektet med pakken `CVR.CCK.Wasm`, og legg til en `CCKWasmProjectDescriptor` på rotobjektet til verdenen eller proppen.
2. Kopier `.cs`-filen for eksemplet til prosjektets `Assets/`-mappe.
3. Legg komponenten til et GameObject i innholdet, eller før opp skriptet i listen `includedScripts` i prosjektbeskrivelsen.
4. Koble de serialiserte referansene i Inspector, for eksempel TMP-tekst, knapper, Transform-komponenter eller en tabell med kontrollpunkter.
5. Bygg med CCK, som kompilerer alle inkluderte skript til én modul for innholdet og binder modulen under kjøring.

## Eksempeloversikt [#the-examples]

Hvert eksempel bygger videre på det forrige, så hvis WASM-skripting er nytt for deg, lønner det seg å gå gjennom dem i rekkefølge.

| Nr. | Eksempel | Kontekst | Innhold |
| --- | --- | --- | --- |
| 01 | [Hei, verden!](/wasm/examples/01-hello-world/) | verden, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Klikkteller](/wasm/examples/02-click-counter/) | verden | Omkobling av `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Tidsstyrt animasjon](/wasm/examples/03-timed-animator/) | verden, prop | Transform-animasjon styrt av `Update`, metoder som styrer animasjonen under kjøring, skriving i tilgangsområdet `Self` |
| 04 | [Løpssystem med runder](/wasm/examples/04-racing-system/) | verden | Oppsett med flere skript, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, kontroll av gyldige runder, HUD |
| 05 | [Notisblokk med fillagring](/wasm/examples/05-file-storage-notepad/) | verden | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, fortsatt bruk med færre funksjoner |
| 06 | [Nettverkssynkronisert teller](/wasm/examples/06-networked-counter/) | verden | `Networking.SendMessage` og `OnReceiveMessage`, `BufferWriter` / `BufferReader`, styringsrett til spilleren med lavest nettverks-ID, overføring av styringsrett ved `OnPlayerJoined` / `OnPlayerLeft` |

## Eksempler etter innholdstype [#context-packs]

De mindre skriptene er gruppert etter innholdstypen de kjører på, med egne sider for [avatarer](/wasm/examples/avatar/), [propper](/wasm/examples/prop/) og [verdener](/wasm/examples/world/).

## Porteringer fra UdonSharp [#udonsharp-ports]

Hvis du flytter et prosjekt fra VRChat, kan du se hvordan fem pakker fra fellesskapet (AAChair, OpenFlight, HnFClimbing, PlayerPicker og UdonChat) er tilpasset CVR WASM i [porteringsoversikten](/wasm/examples/ports/). Der finner du også [seks eksempler fra VRChat-dokumentasjonen](/wasm/examples/ports/snippets/) i en CVR WASM-utgave, med forklaringer på hva som lot seg overføre.

## Forutsetninger for bygging [#before-you-build]

Kontroller at pakken `CVR.CCK.Wasm` er importert. Første gang du bygger, laster CCK ned byggeverktøyene og lagrer dem i `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, slik at det går raskere neste gang.

Avatarer og propper bruker samme sett med bindinger. Verdenene har i tillegg bindinger for `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` og Unity-typer som er forbeholdt verdener (`Graphics`, `ComputeShader`, `Input` og flere). Hvis en prop- eller avatarmodul forsøker et kall som er forbeholdt verdener, går kallet til en tom stub som bare returnerer en standardverdi. På avatarer kaster dessuten alle medlemmer med tilgangskontroll unntak i gjeldende spillbuild. Det betyr at de fleste Unity-kall feiler der. [Eksempler for avatarer](/wasm/examples/avatar/) beskriver begrensningene nærmere.

Alle eksemplene følger [tillatelsesmodellen](/wasm/permissions/), som bare tillater skriving til mål i eget innhold. Enkelte kall krever dessuten en bestemt eierkontekst.

## Relaterte emner [#related]

[Skriptskriving](/wasm/authoring/) beskriver arbeidsflyten bak eksemplene, [Hendelser](/wasm/events/) viser hvilke metodenavn byggeprosessen ser etter, og [API-oversikten](/wasm/api/) viser hvor du finner typene eksemplene bruker.
