---
title: Eksempler for verdener
description: "Hva et WASM-skript i en verden kan gjøre utover det et rekvisittskript kan, hvilke begrensninger som fortsatt gjelder, og alle spilleksemplene."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Verdensskript har tilgang til alle bindingene for rekvisitter, pluss `FileStorage` (med tillatelse), `WorldPermissions`, `WorldSettings`, `World` og Unity-typene som er forbeholdt verdener. Du får skrive til objekter som er en del av den innlastede verdensscenen. De fleste spill hører hjemme i en verden, fordi de trenger varig lagring og en felles tilstand som én klient har autoritet over.

## Hva verdensskript kan gjøre

Et verdensskript kan gjøre alt et rekvisittskript kan, og i tillegg flytte den lokale spilleren og justere hvordan spilleren beveger seg. Det gjør du gjennom `LocalPlayer.CharacterController` med blant annet `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` og `IgnoreCollision`. Med `LocalPlayer.Respawn()` gjenoppliver du spilleren.

Bruk `FileStorage` til å lagre data for hver verden. Du trenger `FileStorageApiAllowed`, og i gjeldende spillbygg også `FileStorageReadRawFiles` for å opprette filer. Med `WorldPermissions.Request(...)` kan du be brukeren om tilgang til brukeridentitet, HTTP eller fillagring. `WorldSettings.SetPropVisibility` og `WorldSettings.SetPlayerVisibility` fungerer. De andre `WorldSettings`-metodene i CCK-stubene (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) har ennå ingen vertsbinding og gjør ingenting. Et verdensskript kan også lese `World.GetCurrentWorld().Name` og `ContentId`.

Du kan lese og endre Transform-komponenter i verdensscenen (tilgangsområde `Self`), flytte portaler med `Portal.SetPosition` / `SetRotation` og bruke `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` og `RenderParams`.

Du kan skrive inndata med `CVRInput.Set*` i en `OnInputReady()`-metode. Verdensskriptets virtuelle maskin kopierer verdiene tilbake til spillet rett etter hendelsen. Uten metoden blir ingenting kopiert.

## Hva verdensskript fortsatt ikke kan gjøre

Et verdensskript kan ikke endre hierarkiet til en annen spillers avatar. Avataren er eksternt innhold, så sjekken av tilgangsområdet feiler. Hver klient kan bare flytte sin egen lokale spiller. Vil du flytte en annen spiller, sender du en melding og lar den spillerens klient stå for flyttingen.

Skriptet kan ikke opprette portaler eller sette ut rekvisitter. Tilgang til filsystemet og nettverket går gjennom `FileStorage`, `Networking` og HTTP-tillatelsen. Du kan heller ikke styre når skriptene dine kjører i forhold til systemene i Unity eller CVR. `[DefaultExecutionOrder]` styrer bare rekkefølgen på skriptkomponenter i samme virtuelle maskin.

## Slik jobber du med verdensskript

Be om tillatelsene én gang i `Start` og sjekk dem på nytt i `OnWorldPermissionsChanged`.

Gi én spiller autoritet over felles tilstand, som poeng, hvem sin tur det er, eller hvilken fase spillet er i. I gjeldende spillbygg returnerer `Networking.GetInstanceOwner()` ingen faktisk spiller. La derfor hver klient velge spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`. Da velger alle den samme spilleren ([Nettverk](/wasm/networking#authority-patterns) har en hjelpefunksjon for det). Sjekk avsenderen for hver melding mot spilleren som skal ha autoritet, enten det er spilleren de valgte, eller en bestemt spiller du har pekt ut. Pakk meldingene med `BufferWriter` og les dem med `BufferReader`. Med en meldingskode på én byte og noen verdier av primitive typer får du mindre meldinger og et mer forutsigbart format enn med JSON.

`FileStorage.WriteFile` skriver hele filen på nytt. Lagre ved viktige hendelser eller bruk et tidsur som starter på nytt hvis det kommer en ny endring. Unngå å skrive ved hvert bilde. Oppdater også TMP-teksten i HUD-en bare når tilstanden endres. Når spillet er over, tilbakestiller du det du endret på spilleren, med `LocalPlayer.CharacterController.Reset()` eller `ResetOverrideGravity()`.

## Vanlige feil

Unngå arbeid som kan vokse uten grenser for hvert bilde, som å søke gjennom spillerlister eller opprette midlertidige objekter. Hvert kall fra vert til gjest har et epokebudsjett (50 ms for virtuelle maskiner i verdener i gjeldende spillbygg). Den virtuelle maskinen avbryter kjøringen hvis budsjettet brukes opp. [Ytelse](/wasm/performance/) viser hvordan du holder deg innenfor budsjettet.

`OnApplicationQuit` og de andre hendelsene som ikke er tillatt, blir aldri sendt til skriptet. Unitys `[RuntimeInitializeOnLoadMethod]` kjører heller ikke koden din. Bruk `Start` eller CCKs `[WasmRuntimeInitializeOnLoadMethod]`.

`Time.time` nullstilles med scenen og kan derfor ikke brukes som klokketid. Bruk `DateTimeOffset.UtcNow` når du trenger å måle tid på tvers av økter.

## Eksempler

| Eksempel | Hva det viser |
|---------|---------------|
| [Klikkespill](/wasm/examples/world/clicker/) | Trykk på én knapp for å øke telleren og låse opp objekter ved bestemte terskler. |
| [Spill med passiv framdrift](/wasm/examples/world/idle/) | Ressurser samler seg over tid, også når spilleren er borte. |
| [Visuell roman](/wasm/examples/world/visual-novel/) | Forgrenet dialog der teksten vises gradvis. |
| [Turbasert spill](/wasm/examples/world/turn-based/) | Et rutenettspill for to spillere, der spilleren med autoritet validerer hvert trekk. |
| [Rollespill](/wasm/examples/world/rpg/) | Figurverdier, nivåøkning, lagring og innlasting for én spiller. |
| [Rollespill over nettverk](/wasm/examples/world/networked-rpg/) | En flerspillerversjon der spilleren med autoritet styrer gruppa. |

## Relatert

[Tillatelser](/wasm/permissions/) forklarer tilgangsmodellen, og [Verdenstillatelser](/wasm/world-permissions/) viser hvilke funksjoner brukeren må godkjenne. Se [Fillagring](/wasm/file-storage/) for lagring av spilldata og [Nettverk](/wasm/networking/) for meldinger mellom klienter.
