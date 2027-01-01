---
title: WASM-eksempler
description: "Seks trinnvise WASM-eksempler fra logging til nettverkssynkronisert tilstand, egne eksempler for avatarer, propper og verdener og UdonSharp-porteringer."
tags: [wasm, examples]
sourceHash: "0af8a260db14"
---

De seks fullstendige skriptene viser vanlige bruksområder for CVR WASM, fra enkel logging til tilstand som deles av alle i en instans. I tillegg finnes det egne eksempler for avatarer, propper og verdener, og [porteringer fra UdonSharp](/wasm/examples/ports/) for skapere som kommer fra VRChat. Alle eksemplene er laget for CCK 4.0.3-Preview.2-WASM og er kontrollert mot spillbuilden public-scripting 27823568.

## Oppsett av eksemplene [#how-to-use-an-example]

1. Importer CCK med pakken `CVR.CCK.Wasm` i Unity-prosjektet.
2. Kopier skriptet for eksemplet til prosjektets `Assets/`-mappe. Alle skriptene er også tilgjengelige under `/assets/examples/` og kan lastes ned fra lenken på den aktuelle siden.
3. Legg komponenten til et GameObject i verdenen, proppen eller avataren som beskrevet i sceneoppsettet på siden.
4. Fyll ut feltene i Inspector (tekstfelt, knapper, Transform-komponenter, tabeller med kontrollpunkter) og koble eventuelle knapper til skriptets metoder.
5. Bygg med CCK og test i spillet som beskrevet i testavsnittet på siden.

Du trenger ingen `CCK Wasm Project Descriptor` til disse eksemplene. Under bygging kompilerer CCK alle `WasmBehaviour`-komponentene den finner i innholdet, til én modul. Legg bare til prosjektbeskrivelsen på innholdets rotobjekt hvis du vil kompilere ekstra skriptfiler, angi betingede kompileringssymboler for prosjektet eller slå på Enable Debugging eller Enable Reflection.

## Eksempeloversikt [#the-examples]

Hvert eksempel bygger litt videre på det foregående, så hvis WASM-skripting er nytt for deg, lønner det seg å gå gjennom dem i rekkefølge.

| Nr. | Eksempel | Innholdstype | Viser |
| --- | --- | --- | --- |
| 01 | [Hei, verden!](/wasm/examples/01-hello-world/) | verden, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Klikkteller](/wasm/examples/02-click-counter/) | verden | Kall til skriptmetoder fra en knapp i brukergrensesnittet, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Tidsstyrt animasjon](/wasm/examples/03-timed-animator/) | verden, prop | Transform-animasjon styrt av `Update`, metoder som kan kalles med knapper, skriving til objekter i eget innhold |
| 04 | [Løpssystem med runder](/wasm/examples/04-racing-system/) | verden | Samspill mellom to skript, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, kontroll av gyldige runder, HUD |
| 05 | [Notisblokk med fillagring](/wasm/examples/05-file-storage-notepad/) | verden | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, fortsatt bruk når spilleren avslår en forespørsel |
| 06 | [Nettverkssynkronisert teller](/wasm/examples/06-networked-counter/) | verden | `Networking.SendMessage` og `OnReceiveMessage`, `BufferWriter` og `BufferReader`, styringsrett til én spiller med lavest nettverks-ID, overføring av styringsrett i `OnPlayerJoined` og `OnPlayerLeft` |

## Eksempler etter innholdstype [#context-packs]

De mindre skriptene er gruppert etter hvilken innholdstype de kjører på, med egne sider for [avatarer](/wasm/examples/avatar/), [propper](/wasm/examples/prop/) og [verdener](/wasm/examples/world/).

## Porteringer fra UdonSharp [#udonsharp-ports]

Hvis du flytter et prosjekt fra VRChat, viser [porteringsoversikten](/wasm/examples/ports/) fem pakker fra fellesskapet (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) og [seks korte eksempler fra VRChat-dokumentasjonen](/wasm/examples/ports/snippets/) tilpasset CVR WASM, med forklaringer på hva som lot seg overføre og hva som måtte utelates.

## Forutsetninger for bygging [#before-you-build]

Når du bygger for første gang på en maskin, lastes byggeverktøyene ned til `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`. Det tar litt tid. Senere builds gjenbruker verktøyene.

Hvilke kall skriptet kan bruke, avhenger av hvor det kjører. Verdensskript har flest muligheter. `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`, oppretting av objekter (`Instantiate`, `AddComponent`, `new GameObject()`, `new Material()`) og Unity-typer som `Graphics`, `ComputeShader` og `Input` er forbeholdt verdener. På en prop eller avatar kompilerer kallene fortsatt, men de har ingen virkning og returnerer standardverdier. Det kan gjøre en feil vanskelig å oppdage. Avatarer har langt flere begrensninger i gjeldende spillbuild. [Eksempler for avatarer](/wasm/examples/avatar/) beskriver dem nærmere.

Skriving fungerer bare på objekter i eget innhold. Et verdensskript kan endre objekter i scenen til verdenen, og et propskript kan endre objekter under sin egen prop. Forsøk på å endre andre objekter kaster et unntak som oppgir årsaken. [Tillatelser](/wasm/permissions/) beskriver reglene.

## Testing [#testing]

Build & Test i byggeverktøyet til CCK bygger en verden eller avatar og åpner den i ChilloutVR på din egen maskin. Spillet startes om nødvendig. Dette er den raskeste måten å sjekke de fleste eksemplene på. Propper er unntaket. I gjeldende spillbuild setter Build & Test dem ikke ut (ChilloutVR viser "Loading local test prop", men ingenting dukker opp). Last derfor opp proppen og sett den ut i spillet. Eksempler med nettverkssynkronisering krever en annen klient i samme instans (en annen spiller eller en annen konto), så last opp innholdet og bli med i samme instans fra begge klientene. For propper må den andre spilleren være vennen din eller sette Scripts-filteret for propper til Show for at klienten skal kjøre proppens skript. Utdata fra `Debug.Log` og unntak fra skriptet havner i spilloggen. [Spillogger](/logs/) viser hvor du finner den.

## Relaterte emner [#related]

[Skriptskriving](/wasm/authoring/) beskriver arbeidsflyten, [Hendelser](/wasm/events/) viser hvilke metodenavn du kan definere i skriptet, og [API-oversikten](/wasm/api/) viser hvor du finner typene hvert eksempel bruker.
