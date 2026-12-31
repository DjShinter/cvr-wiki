---
title: Eksempler for verdener
description: "Funksjonene WASM-skript har i verdener utover det propskript har, gjeldende begrensninger og en oversikt over alle spilleksemplene."
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

Verdensskript har flest muligheter. I tillegg til alt som er tilgjengelig for propskript, kan de bruke `FileStorage` med spillerens tillatelse, `WorldPermissions`, `WorldSettings` og Unity-typene som er forbeholdt verdener, samt opprette objekter under kjøring. De kan endre alle objekter i verdenens egen scene. De fleste spill hører hjemme i en verden fordi de trenger å lagre framdrift og ha en spilltilstand som alle deler.

## Tilgang og funksjoner for verdensskript [#what-world-scripts-can-do]

Et verdensskript kan gjøre alt et propskript kan, blant annet flytte den lokale spilleren og justere spillerens bevegelse via `LocalPlayer.CharacterController` (`TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` og flere), gjenopplive spilleren med `LocalPlayer.Respawn()` og flytte portaler med `Portal.SetPosition` og `SetRotation`. Funksjonene som bare er tilgjengelige i verdener, er beskrevet nedenfor.

Med `FileStorage` kan skript lagre data per spiller og per verden. Spilleren må gi tillatelsen `FileStorageApiAllowed`, og i gjeldende spillbuild også `FileStorageReadRawFiles` før skriptet kan opprette en ny fil. `WorldPermissions.Request(...)` ber spilleren om tilgang til brukeridentitet, fillagring eller HTTPS, og `OnWorldPermissionsChanged` gir beskjed om hva spilleren valgte. `WorldSettings.SetPropVisibility` og `WorldSettings.SetPlayerVisibility` fungerer. I CCKs utgave av `WorldSettings` står `SetPropUsability`, `SetPenVisibility` og `SetPenUsability` bare i en kommentar. De finnes derfor verken i Unity eller i skriptmodulen, og skript som kaller dem, kan ikke kompileres. `World.GetCurrentWorld()` finnes, men i gjeldende spillbuild kaster metoden et unntak (spilloggen viser `NotImplementedException`). Det samme gjelder `Name` og `ContentId`.

Et verdensskript kan lese og endre alle objekter i verdensscenen, opprette objekter med `Instantiate`, `AddComponent`, `new GameObject()` og `new Material(...)`, og bruke `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` og `RenderParams`.

Verdensskript kan også endre spillerens inndata. I en metode med navnet `OnInputReady()` erstatter verdiene du angir med `CVRInput.Set*`, spillerens inndata for det aktuelle bildet. Utenfor `OnInputReady` og i propper og avatarer har skrivingen ingen virkning.

## Begrensninger for verdensskript [#what-world-scripts-still-cannot-do]

Et verdensskript kan ikke endre propper eller avatarer selv om de befinner seg i verdenen. De tilhører andre, og forsøk på skriving kaster et unntak med en melding om at målet ikke er ditt eget innhold. Fjerning av propper er et unntak. `prop.Destroy()` sletter en prop som den lokale spilleren har satt ut. Hvis en annen spiller har satt ut proppen, skjuler kallet den bare på denne klienten, på samme måte som menyvalget Hide. Verdensskript kjører på alle klienter, så hvis alle utfører kallet, forsvinner proppen for alle ([CVR-API](/wasm/api/cvr-bindings/#prop)). Skriptet kan heller ikke flytte en annen spiller direkte. Hver klient kan bare flytte sin egen spiller, så send en melding og la mottakerens klient flytte spilleren.

Verdensskript kan verken opprette portaler, sette ut propper eller nå filsystemet og nettverket utenom `FileStorage` og `Networking`. Verdenstillatelsene omfatter HTTPS Requests, men gjeldende CCK-modul har ikke noe API som skript kan bruke til å sende slike forespørsler. Skript med `[DefaultExecutionOrder]` kan bygges, men attributtet har ingen virkning i gjeldende CCK, verken på dine egne skript eller andre funksjoner. Når rekkefølgen har betydning, kan du kalle ett skript fra et annet.

## Tillatelser, synkronisering og lagring [#patterns-that-work]

Be om tillatelser én gang i `Start` og reager på spillerens valg i `OnWorldPermissionsChanged`, som kjøres med de lagrede valgene når verdenen lastes inn og på nytt hver gang spilleren tar i bruk nye valg.

Gi én spiller styringsrett over delt tilstand, for eksempel poengsummen, hvem som har tur, eller hvilken fase spillet er i. `Networking.GetInstanceOwner()` kan ikke brukes til dette i gjeldende spillbuild fordi metoden ikke returnerer en faktisk spiller. La derfor hver klient velge spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`. Da velger alle samme spiller ([Nettverk](/wasm/networking#authority-patterns) viser hjelpefunksjonen). Kontroller at hver innkommende melding kommer fra spilleren som skal ha styringsrett. Pakk meldingene med `BufferWriter` og les dem med `BufferReader`. En meldingskode på én byte og noen få verdier gir et mindre og mer forutsigbart meldingsformat enn JSON.

`FileStorage.WriteFile` skriver hele filen på nytt. Lagre derfor ved hendelser som har betydning for spillet, eller bruk et tidsur. Unngå å lagre for hvert bilde. Det samme gjelder HUD-en. Oppdater teksten når tilstanden endres. Når spillet er over, tilbakestill det du endret på spilleren med `LocalPlayer.CharacterController.Reset()` eller `ResetOverrideGravity()`.

## Vanlige feil [#common-mistakes]

Unngå arbeid uten en fast øvre grense i én enkelt hendelse, for eksempel søk gjennom lange spillerlister eller oppretting av store midlertidige objekter for hvert bilde. Hvert kall til skriptet får et tidsbudsjett på mellom 10 og 200 ms i en verden. Hvis kallet overskrider budsjettet, avbrytes det med en feilmelding i spilloggen. [Grenser](/wasm/limits/) oppgir grenseverdiene, og [Ytelse](/wasm/performance/) forklarer hvordan du holder deg innenfor dem.

Spillet kaller aldri `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` eller `OnGUI`. Unitys `[RuntimeInitializeOnLoadMethod]` og CCKs `[WasmRuntimeInitializeOnLoadMethod]` er utilgjengelige for skript og fører til byggefeil. Legg derfor oppstartskoden i `Awake` eller `Start`.

`Time.time` teller sekunder siden spillet startet, og egner seg derfor ikke til tidsmåling på tvers av økter eller sammenligning av tid mellom klienter. Bruk `DateTimeOffset.UtcNow`, som gir faktisk UTC-tid i skript.

## Testing av verdensskript [#testing-world-scripts]

Build & Test i CCKs byggeverktøy laster verdenen på din egen klient. Det er nok til å teste enspillerlogikk, lagring og forespørselen om tillatelser. Når du skal teste nettverksfunksjoner, laster du opp verdenen og blir med i samme instans fra en annen klient (en annen spiller eller en ekstra konto). For å nullstille lagrede filer og valg av tillatelser for en verden, sletter du mappen for verdenen under `%LOCALAPPDATA%\ChilloutVR\WorldData\`, som beskrevet i [05: Notisblokk med fillagring](../05-file-storage-notepad.md). Build & Test bruker sin egen verdens-ID, så den har en egen mappe, adskilt fra mappen til den opplastede verdenen.

## Eksempler i denne delen [#examples-in-this-section]

| Eksempel | Tema |
|---------|---------------|
| [Klikkespill](/wasm/examples/world/clicker/) | Spill med én knapp som gir gradvis framdrift og har terskler for opplåsing. |
| [Spill med passiv framdrift](/wasm/examples/world/idle/) | Opptjening av ressurser over tid, også mens spilleren er borte. |
| [Visuell roman](/wasm/examples/world/visual-novel/) | Forgrenet dialogtre med gradvis visning av teksten. |
| [Turbasert spill](/wasm/examples/world/turn-based/) | Spill på et rutenett for to spillere, der én spiller har styringsrett og validerer hvert trekk. |
| [Rollespill](/wasm/examples/world/rpg/) | Figurverdier, nivåøkning, lagring og innlasting for én spiller. |
| [Rollespill over nettverk](/wasm/examples/world/networked-rpg/) | Flerspillerversjon der én spiller styrer gruppen. |

## Videre lesning [#related]

[Tillatelser](/wasm/permissions/) beskriver tilgangsmodellen, og [Verdenstillatelser](/wasm/world-permissions/) dekker valgene spilleren tar. Se [Fillagring](/wasm/file-storage/) for lagring av spilldata og [Nettverk](/wasm/networking/) for meldinger mellom klienter.
