---
title: WASM-eksempler i verdenskontekst
description: "Oversigt over de ekstra muligheder og de resterende begrænsninger for WASM-scripts i verdener samt alle spileksemplerne."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Verdensscripts har adgang til alle de bindinger, som propscripts bruger, og desuden til `FileStorage` (med tilladelse), `WorldPermissions`, `WorldSettings`, `World` og de Unity-typer, der er forbeholdt verdener. Adgangskontrollen tillader skrivning til sceneobjekter, der hører til den indlæste verdensscene. Spil har som regel brug for vedvarende lagring og en fælles tilstand, som én spiller styrer, så de fleste hører hjemme i en verden.

## Muligheder for verdensscripts [#what-world-scripts-can-do]

Et verdensscript kan det samme som et propscript og kan desuden flytte den lokale spiller og ændre spillerens bevægelsesindstillinger via `LocalPlayer.CharacterController`. Metoderne omfatter blandt andet `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` og `IgnoreCollision`. Kaldet `LocalPlayer.Respawn()` får den lokale spiller til at respawne.

Verdensscriptet kan gemme data for den enkelte verden med `FileStorage`, som kræver `FileStorageApiAllowed` og i det aktuelle klientbuild også `FileStorageReadRawFiles` for at oprette filer. Med `WorldPermissions.Request(...)` kan scriptet bede brugeren om tilladelse til at læse identitetsoplysninger, bruge HTTP eller tilgå fillageret. `WorldSettings.SetPropVisibility` og `WorldSettings.SetPlayerVisibility` ændrer synligheden, mens de øvrige `WorldSettings`-metoder i CCK's stubbe (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) endnu ikke har værtsbindinger og derfor er uden virkning. Scriptet kan også læse verdens navn og indholds-id via `World.GetCurrentWorld().Name` og `ContentId`.

Scriptet kan læse og ændre transformer i verdensscenen (adgangsområdet `Self`), flytte portaler med `Portal.SetPosition` og `SetRotation` samt bruge `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` og `RenderParams`.

Et verdensscript kan skrive inputværdier med `CVRInput.Set*` i metoden `OnInputReady()`. Den virtuelle maskine kopierer værdierne tilbage til spillet umiddelbart efter hændelsen, og det sker kun, hvis scriptet har metoden.

## Begrænsninger for verdensscripts [#what-world-scripts-still-cannot-do]

Adgangskontrollen behandler avatarer som eksternt indhold, så verdensscriptet ikke kan ændre en anden spillers avatarhierarki. Da hver klient kun kan flytte sin egen lokale spiller, skal scriptet sende en besked til den anden spillers klient og lade den flytte spilleren.

Scriptet kan hverken oprette portaler eller spawne props, og adgangen til filsystem og netværk er begrænset til `FileStorage`, `Networking` og HTTP-tilladelsen. Attributten `[DefaultExecutionOrder]` styrer kun rækkefølgen af scriptkomponenter i samme virtuelle maskine, så den kan ikke ændre, hvornår de kører i forhold til Unitys eller CVR's systemer.

## Anbefalede fremgangsmåder [#patterns-that-work]

Bed om tilladelser én gang i `Start`, og kontrollér dem på ny i `OnWorldPermissionsChanged`.

Lad én spiller styre de fælles værdier for point, tur eller spilfase. Da `Networking.GetInstanceOwner()` ikke returnerer en egentlig spiller i det aktuelle klientbuild, vælger hver klient spilleren med det laveste netværks-id fra `Player.GetAllPlayers()`. Dermed når alle klienter frem til samme spiller. Siden om [netværk](/wasm/networking#authority-patterns) viser en hjælpefunktion til det. Kontrollér ved hver modtaget besked, at afsenderen er den spiller, der skal styre tilstanden, uanset om klienterne har valgt spilleren, eller scriptet angiver en bestemt spiller. Pak beskederne med `BufferWriter`, og læs dem med `BufferReader`. En mærkebyte efterfulgt af nogle få primitive værdier fylder mindre end JSON og giver et entydigt binært format.

Da `FileStorage.WriteFile` skriver hele filen om, bør scriptet kun gemme ved relevante hændelser eller bruge en timer, der først gemmer efter en periode uden ændringer. Lad på samme måde kun scriptet opdatere HUD'ens TMP-tekst, når tilstanden ændrer sig. Nulstil ændringerne på spilleren med `LocalPlayer.CharacterController.Reset()` eller `ResetOverrideGravity()`, når spillet slutter.

## Typiske fejl [#common-mistakes]

Undgå arbejde, der kan vokse uden en fast grænse for hvert billede, f.eks. søgning i spillerlister eller oprettelse af midlertidige objekter. Hvert kald fra vært til gæst har et epokebudget, som i det aktuelle klientbuild er 50 ms pr. kald for virtuelle maskiner til verdener. Hvis kaldet overskrider budgettet, afbryder den virtuelle maskine kørslen med en WASM-trap. Siden om [ydeevne](/wasm/performance/) viser, hvordan scriptet kan holde sig inden for budgettet.

Scriptet modtager aldrig `OnApplicationQuit` eller de øvrige hændelser, der ikke er tilladt, og Unitys attribut `[RuntimeInitializeOnLoadMethod]` får heller ikke koden til at køre. Brug `Start` eller CCK's `[WasmRuntimeInitializeOnLoadMethod]` til kode, der skal køre ved opstart.

Brug `DateTimeOffset.UtcNow` til at måle forløbet tid på tværs af sessioner, da `Time.time` nulstilles ved indlæsning af scenen.

## Spileksempler [#included-in-this-book]

| Eksempel | Indhold |
|---------|---------------|
| [Klikspil](/wasm/examples/world/clicker/) | Spil med én knap, hvor tælleren låser objekter op ved bestemte oplåsningsgrænser. |
| [Passivt spil](/wasm/examples/world/idle/) | Løbende optjening af ressourcer med fremskridt offline. |
| [Visuel roman](/wasm/examples/world/visual-novel/) | Forgrenet dialog med gradvis visning af teksten. |
| [Turbaseret spil](/wasm/examples/world/turn-based/) | Spil på et gitter for to spillere, hvor den styrende spiller kontrollerer hvert træk. |
| [Rollespil](/wasm/examples/world/rpg/) | Figurens egenskaber, niveaustigning samt lagring og indlæsning i et spil for én spiller. |
| [Rollespil over netværket](/wasm/examples/world/networked-rpg/) | Version til flere spillere, hvor én spiller styrer gruppen. |

## Relaterede sider [#related]

Siden om [tilladelser](/wasm/permissions/) beskriver adgangsmodellen, og siden om [verdenstilladelser](/wasm/world-permissions/) gennemgår de funktioner, brugeren kan give adgang til. Siden om [fillager](/wasm/file-storage/) dækker lagring af spildata, mens [netværk](/wasm/networking/) beskriver, hvordan klienterne sender beskeder til hinanden.
