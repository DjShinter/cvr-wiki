---
title: Eksempler for verdener
description: "Hva WASM-skript kan gjøre i en verden utover det propskript kan, hvilke begrensninger som gjelder, og en oversikt over alle spilleksemplene."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Verdensskript har tilgang til hele bindingssettet. I tillegg til bindingene et propskript har, kan et verdensskript bruke `FileStorage` med tillatelse, `WorldPermissions`, `WorldSettings`, `World` og Unity-typene som er forbeholdt verdener. Kontrollen av tilgangsområdet tillater skriving til sceneobjekter så lenge de tilhører den innlastede verdensscenen. De fleste spill hører hjemme i en verden fordi de trenger varig lagring og delt tilstand som én spiller har styringsrett over.

## Tilgang og funksjoner for verdensskript [#what-world-scripts-can-do]

Et verdensskript kan gjøre alt et propskript kan. I tillegg kan det flytte den lokale spilleren og justere spillerens bevegelse via `LocalPlayer.CharacterController` med blant annet `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` og `IgnoreCollision`. Kallet `LocalPlayer.Respawn()` gjenoppliver spilleren.

Verdensskript kan lagre data per verden med `FileStorage`, som krever `FileStorageApiAllowed` og i gjeldende spillbuild også `FileStorageReadRawFiles` for å opprette filer. Med `WorldPermissions.Request(...)` ber skriptet brukeren om tilgang til brukeridentitet, HTTP eller fillagring. `WorldSettings.SetPropVisibility` og `WorldSettings.SetPlayerVisibility` virker. De øvrige `WorldSettings`-metodene i CCKs stuber (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) har foreløpig ingen vertsbinding og har derfor ingen virkning. Et verdensskript kan også lese `World.GetCurrentWorld().Name` og `ContentId`.

Skriptet kan lese og endre verdier i Transform-komponenter i verdensscenen (tilgangsområde `Self`), flytte portaler med `Portal.SetPosition` og `SetRotation`, og bruke `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` og `RenderParams`.

Et verdensskript kan skrive inndata med `CVRInput.Set*` i metoden `OnInputReady()`. Den virtuelle maskinen kopierer da verdiene tilbake til spillet rett etter hendelsen. Kopieringen skjer bare hvis skriptet har denne metoden.

## Begrensninger for verdensskript [#what-world-scripts-still-cannot-do]

Andre spilleres avatarer er eksternt innhold, så kontrollen av tilgangsområdet avviser endringer i disse avatarenes hierarki. Hver klient kan dessuten bare flytte sin egen spiller. Hvis en annen spiller skal flyttes, send en melding og la mottakerens klient flytte spilleren.

Verdensskript kan verken opprette portaler eller sette ut propper. Tilgang til filsystemet og nettverket er begrenset til `FileStorage`, `Networking` og HTTP-tillatelsen. `[DefaultExecutionOrder]` styrer bare rekkefølgen på skriptkomponentene i én virtuell maskin, så kjørerekkefølgen i forhold til systemene i Unity og CVR ligger utenfor skriptets kontroll.

## Tillatelser, synkronisering og lagring [#patterns-that-work]

Be om tillatelsene én gang i `Start` og kontroller dem på nytt i `OnWorldPermissionsChanged`.

Gi én spiller styringsrett over delt tilstand, for eksempel poengsummen, hvem som har tur, eller hvilken fase spillet er i. Siden `Networking.GetInstanceOwner()` ikke gir noen gyldig spiller i gjeldende spillbuild, lar du hver klient velge spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`. Slik velger alle klientene samme spiller. Hjelpefunksjonen står under [Nettverk](/wasm/networking#authority-patterns). Sjekk at hver innkommende melding kommer fra spilleren som skal ha styringsrett, enten det er spilleren klientene valgte, eller en spiller du har utpekt på forhånd. Pakk meldingene med `BufferWriter` og les dem med `BufferReader`. En meldingskode på én byte og noen verdier av primitive typer gir mindre meldinger og mer entydig koding enn JSON.

Siden `FileStorage.WriteFile` skriver hele filen på nytt, må lagring skje ved relevante hendelser eller med et tidsur som starter på nytt ved hver endring, aldri for hvert bilde. Oppdater også TMP-teksten i HUD-en bare når tilstanden endres. Når spillet er over, tilbakestill endringene på spilleren med `LocalPlayer.CharacterController.Reset()` eller `ResetOverrideGravity()`.

## Vanlige feil [#common-mistakes]

Unngå å gjøre arbeid som kan vokse uten en fast grense for hvert bilde, for eksempel å søke gjennom spillerlister eller opprette midlertidige objekter. Hvert kall fra vert til gjest har et epokebudsjett, som er 50 ms for virtuelle maskiner i verdener i gjeldende spillbuild. Den virtuelle maskinen avbryter kjøringen hvis kallet bruker opp budsjettet. Se [Ytelse](/wasm/performance/) for hvordan du holder deg innenfor budsjettet.

Spillet sender aldri `OnApplicationQuit` eller andre hendelser som er sperret, og Unity kjører heller ingen kode merket med `[RuntimeInitializeOnLoadMethod]` her. Bruk `Start` eller CCKs `[WasmRuntimeInitializeOnLoadMethod]`.

`Time.time` nullstilles når scenen lastes inn, så hent klokketiden fra `DateTimeOffset.UtcNow` når skriptet skal måle tid på tvers av økter.

## Eksempler [#included-in-this-book]

| Eksempel | Tema |
|---------|---------------|
| [Klikkespill](/wasm/examples/world/clicker/) | Én knapp øker telleren og låser opp objekter ved bestemte terskler. |
| [Spill med passiv framdrift](/wasm/examples/world/idle/) | Ressursmengden øker over tid, også mens spilleren er borte. |
| [Visuell roman](/wasm/examples/world/visual-novel/) | Forgrenet dialog med gradvis visning av teksten. |
| [Turbasert spill](/wasm/examples/world/turn-based/) | Spill på et rutenett for to spillere, der spilleren med styringsrett kontrollerer hvert trekk. |
| [Rollespill](/wasm/examples/world/rpg/) | Enspillerspill med figurverdier, nivåøkning, lagring og innlasting. |
| [Rollespill over nettverk](/wasm/examples/world/networked-rpg/) | Flerspillerversjon der én spiller har styringsrett over gruppen. |

## Videre lesning [#related]

[Tillatelser](/wasm/permissions/) beskriver tilgangsmodellen, og [Verdenstillatelser](/wasm/world-permissions/) dekker funksjonene brukeren kan gi tilgang til. Se [Fillagring](/wasm/file-storage/) for lagring av spilldata og [Nettverk](/wasm/networking/) for meldinger mellom klienter.
