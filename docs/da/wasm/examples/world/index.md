---
title: Eksempler i verdenskontekst
description: "Hvad et WASM-script i en verden kan ud over det, et prop-script kan, hvilke begrænsninger der stadig gælder, og hvilke spileksempler du kan bruge."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Verdensscripts har det fulde sæt bindinger. De har alle bindingerne til props samt `FileStorage` (med tilladelse), `WorldPermissions`, `WorldSettings`, `World` og de Unity-typer, der kun virker i verdener. Adgangskontrollen tillader skrivning til sceneobjekter i den indlæste verdensscene. De fleste spil hører hjemme i en verden, fordi de har brug for vedvarende lagring og en fælles tilstand, som én spiller styrer.

## Hvad verdensscripts kan gøre

Et verdensscript kan alt det samme som et prop-script. Det kan også flytte den lokale spiller og ændre spillerens bevægelsesindstillinger via `LocalPlayer.CharacterController`, f.eks. med `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` og `IgnoreCollision`. `LocalPlayer.Respawn()` får spilleren til at respawne.

Brug `FileStorage` til at gemme data for den enkelte verden. Det kræver `FileStorageApiAllowed` og i det aktuelle klientbuild også `FileStorageReadRawFiles` for at oprette filer. Med `WorldPermissions.Request(...)` kan du bede brugeren om adgang til identitet, HTTP eller fillager. `WorldSettings.SetPropVisibility` og `WorldSettings.SetPlayerVisibility` virker. De øvrige `WorldSettings`-metoder i CCK's stubber (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) har endnu ingen værtsbinding og gør ingenting. Et verdensscript kan også læse `World.GetCurrentWorld().Name` og `ContentId`.

Scriptet kan læse og skrive transformer i verdensscenen (adgangsområdet `Self`), flytte portaler med `Portal.SetPosition` / `SetRotation` og bruge `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` og `RenderParams`.

Du kan skrive input med `CVRInput.Set*` i en `OnInputReady()`-metode. Verdens virtuelle maskine kopierer værdierne tilbage til spillet lige efter hændelsen. Uden metoden bliver værdierne ikke kopieret.

## Hvad verdensscripts stadig ikke kan gøre

Et verdensscript kan ikke ændre hierarkiet i en anden spillers avatar, fordi avatarer er eksternt indhold, som adgangskontrollen afviser. Hver klient kan kun flytte sin egen lokale spiller. Hvis du vil flytte en anden spiller, så send en besked og lad spillerens egen klient udføre flytningen.

Scriptet kan ikke oprette portaler eller spawne props. Det har kun adgang til filsystem og netværk via `FileStorage`, `Networking` og HTTP-tilladelsen. Du kan heller ikke ændre, hvornår dine scripts kører i forhold til Unitys eller CVR's systemer, fordi `[DefaultExecutionOrder]` kun styrer rækkefølgen af scriptkomponenter i samme virtuelle maskine.

## Fremgangsmåder, der virker

Bed om tilladelser én gang i `Start`, og tjek dem igen i `OnWorldPermissionsChanged`.

Lad én spiller styre fælles tilstand som point, tur eller spilfase. `Networking.GetInstanceOwner()` returnerer ingen spiller i det aktuelle klientbuild. Lad i stedet hver klient vælge spilleren med det laveste netværks-id fra `Player.GetAllPlayers()`. Så vælger alle samme spiller. Siden om [netværk](/wasm/networking#authority-patterns) har en hjælpefunktion til det. Kontrollér for hver besked, du modtager, at afsenderen er den spiller, der skal styre tilstanden, uanset om det er den spiller, klienterne har valgt, eller en bestemt anden spiller. Pak beskeder med `BufferWriter`, og læs dem med `BufferReader`. En mærkebyte og nogle få primitive værdier fylder mindre end JSON og giver et entydigt binært format.

`FileStorage.WriteFile` skriver hele filen om. Gem ved relevante hændelser, eller brug en timer, der først gemmer efter en kort pause i ændringerne. Opdatér også kun HUD'ens TMP-tekst, når tilstanden ændrer sig. Når spillet slutter, kan du nulstille det, du har ændret på spilleren, med `LocalPlayer.CharacterController.Reset()` eller `ResetOverrideGravity()`.

## Almindelige fejl

Undgå arbejde for hvert billede, hvis omfanget kan vokse frit, f.eks. søgning i spillerlister eller oprettelse af midlertidige objekter. Hvert kald fra vært til gæst har et epokebudget (50 ms for virtuelle maskiner til verdener i det aktuelle klientbuild). Overskrider kaldet budgettet, stopper den virtuelle maskine med en WASM-trap. Siden om [ydeevne](/wasm/performance/) viser, hvordan du holder dig inden for budgettet.

`OnApplicationQuit` og de øvrige hændelser, der ikke er tilladt, bliver aldrig sendt til scriptet. Unitys `[RuntimeInitializeOnLoadMethod]` kører heller ikke din kode. Brug `Start` eller CCK's `[WasmRuntimeInitializeOnLoadMethod]`.

`Time.time` nulstilles, når scenen skifter. Brug `DateTimeOffset.UtcNow` til at måle faktisk forløbet tid på tværs af sessioner.

## Eksempler i denne vejledning

| Eksempel | Det viser eksemplet |
|---------|---------------|
| [Klikspil](/wasm/examples/world/clicker/) | Spil med én knap, hvor flere klik låser objekter op ved bestemte grænser. |
| [Passivt spil](/wasm/examples/world/idle/) | Ressourcer optjenes over tid, også når du er offline. |
| [Visuel roman](/wasm/examples/world/visual-novel/) | Forgrenet dialog, hvor teksten vises gradvist. |
| [Turbaseret spil](/wasm/examples/world/turn-based/) | Spil på et gitter for to spillere, hvor den styrende spiller godkender hvert træk. |
| [Rollespil](/wasm/examples/world/rpg/) | Spillerstatistik, niveaustigning samt lagring og indlæsning for én spiller. |
| [Rollespil over netværket](/wasm/examples/world/networked-rpg/) | Flerspillerversion, hvor én spiller styrer gruppen. |

## Relaterede sider

Se [tilladelser](/wasm/permissions/) for adgangsmodellen og [verdenstilladelser](/wasm/world-permissions/) for de funktioner, brugeren kan godkende. Se [fillager](/wasm/file-storage/) for lagring af spildata og [netværk](/wasm/networking/) for beskeder mellem klienter.
