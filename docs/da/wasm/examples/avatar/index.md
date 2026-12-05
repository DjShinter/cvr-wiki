---
title: Eksempler til avatarer
description: "Se, hvad et WASM-script på en avatar kan gøre i det nuværende klientbuild, hvor det støder på begrænsninger, og hvordan du kan komme uden om dem."
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

Et avatarscript kører på alle klienter, der indlæser avataren, også hos de andre spillere. Avatarmoduler bruger samme sæt bindinger som props, så `FileStorage`, `WorldPermissions`, `WorldSettings` og `World` er tomme stubs. I det nuværende klientbuild får avatarens rodobjekt desuden slet ingen scriptkontekst, så alle kald med adgangskontrol kaster en undtagelse. Læs næste afsnit, før du bygger noget med et avatarscript.

## Status i 4.0.3-Preview.2-WASM

I det nuværende klientbuild tildeler `CVRScriptContext` kun kontekster til rodobjekter med `CVRSpawnable` (props) eller `CVRWorld` (verdener). Et avatarrodobjekt (`CVRAvatar`) får `None` som både objekt- og ejerkontekst. Alle bindinger med adgangskontrol kaster derfor `WasmAccessDeniedException`, fordi `None` ikke opfylder nogen af kravene til ejerkonteksten, heller ikke `Any`.

Det gælder alle Unity-medlemmer bortset fra `Debug.Log*`, `Object.ToString` og `Object.GetHashCode`. Det betyder, at `transform.position`, `Time.time` og `GetComponent` alle kaster en undtagelse. Det samme gælder CVR-kald med adgangskontrol som `Player.GetUsername`, `LocalPlayer.Respawn` og `Avatar.SetCollisionExcludeLayers`. Objekterne i avataren regnes ikke for at ligge inden for adgangsområdet `Self`. Spillet afviser derfor skrivninger som `GameObject.SetActive` på avatarens egne underobjekter, og `WasmUtils.GetOwnerContext()` returnerer `None`, hvor du ville forvente `Self` eller `Other`.

Kald uden adgangskontrol virker stadig. Det gælder `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, de øvrige læsemetoder på `Player`, `Avatar`, `AvatarPoint`, `Prop` og `Portal`, `LocalPlayer.PlayerObject`, læsemetoderne på `LocalPlayer.CharacterController` og læsning af `CVRInput`. Du kan se, om den lokale spiller bærer avataren, ved at sammenligne `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`. Begge kald kører uden adgangskontrol.

Kald til `Networking` kører, men beskederne når kun nogle af klienterne. Netværks-id'et kommer fra rodobjektets navn. Hos den spiller, der bærer avataren, hedder spillerobjektet `_PLAYERLOCAL`, mens det hos alle andre er opkaldt efter spillerens bruger-id. Spillerens egen kopi af avataren får derfor et andet id end alle de andre kopier. Beskeder fra spilleren når aldrig de andre kopier, og beskeder til spillerens kopi når heller aldrig frem. [Netværk](/wasm/networking/#batching-and-flushing) forklarer, hvordan id'et bruges.

Hver side i [typereferencen](/wasm/api/types/) viser, hvilke medlemmer der virker på avatarer. Test avatarscripts i den nuværende klient, før du bruger dem. Resten af siden og eksemplerne beskriver den tilsigtede brug, når avatarkontekster er på plads. Den nuværende klient har endnu ikke den understøttelse.

## Hvad avatarscripts er beregnet til

Nedenfor kan du se, hvad avatarscripts er beregnet til. I det nuværende klientbuild kaster hierarkikaldene en undtagelse, og `WasmUtils.GetOwnerContext()` returnerer `None` på alle klienter.

Et avatarscript læser og skriver i sit eget hierarki, dvs. `transform`, underobjekter af typen `GameObject` og deres komponenter. Det reagerer på Unitys livscyklushændelser (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) og på trigger- og kollisionshændelser på sine egne collidere. Det kan også lytte efter CVR-spilhændelser som `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (som udløses, når instansen skifter ejer, selvom `Networking.GetInstanceOwner()` ikke returnerer en rigtig spiller i det nuværende klientbuild) og `OnInputReady`.

Scriptet bruger `WasmUtils.GetOwnerContext()` til at genkende den spiller, der bærer avataren. Metoden skal returnere `Self` hos spilleren selv og `Other` hos de andre. Det sender og modtager netværksbeskeder med `WasmScripting.Networking`, som i det nuværende klientbuild ikke forbinder spillerens egen kopi med de andre. Det læser input med `CVR.CVRInput`. Værdierne stammer altid fra den lokale spiller, og skrivning via `CVRInput.Set*` virker kun i virtuelle maskiner til verdener.

## Hvad avatarscripts ikke kan

`FileStorage`, `WorldPermissions`, `WorldSettings` og `World` har ingen bindinger til avatarer, så kald til dem har ingen effekt og giver ingen fejl. De Unity-typer, der kun findes i verdener (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`), er heller ikke tilgængelige.

Et avatarscript kan heller ikke ændre objekter uden for avatarens eget rodobjekt, fordi kontrollen af adgangsområdet afviser ændringen. Det modtager aldrig `OnWorldPermissionsChanged`, som kun udløses i virtuelle maskiner til verdener.

## Sådan arbejder du med begrænsningerne

I det nuværende klientbuild returnerer `WasmUtils.GetOwnerContext()` værdien `None` på en avatar, så en betingelse med `== Self` er altid falsk. Sammenlign `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject` én gang i `Start`, og gem resultatet, så du ved, om den lokale spiller bærer avataren.

Brug en prop til synlige ændringer og netværkssynkronisering. En prop, der er fastgjort til avataren med `CVR Attachment`, kan kalde `SetActive` på sine egne underobjekter og synkronisere mellem klienterne. Til simple til- og fravalg kan du bruge avatarens Advanced Settings uden et script.

Kosmetisk kode kører på alle klienter. Brug kontrollen ovenfor til kun at køre krævende kode eller kode, der styrer fælles tilstand, hos den spiller, der bærer avataren. Gør det samme med input. `CVRInput` afspejler altid den lokale spillers input, så scriptet skal kun reagere på det hos den spiller, der bærer avataren.

Knyt brugerfladen til `public`-metoder med `[ExternallyVisible]` via faste UnityEvent-lyttere. Sæt `[WasmSerialized]` på private felter for tilstand, du angiver i Inspector, f.eks. en skiftetilstand eller et indeks for tilbehør.

## Typiske fejl

Et avatarscript kan ikke ændre verdens tilstand, fordi kontrollen af adgangsområdet afviser ændringen. Det samme gælder skrivning til transformer i andet indhold, selvom du har en reference til dem. Adgang til at læse dem afhænger også af den enkelte bindings maske for adgangsområdet.

Avatarer har ingen API til vedvarende lagring. Tilstanden bevares kun, så længe avataren er indlæst. Spillet videresender heller ikke `OnApplicationQuit`, `OnGUI` eller `OnApplicationFocus` til avatarscripts. [Hændelser](/wasm/events/) viser, hvilke hændelser du kan lytte efter på en avatar.

## Eksempel i denne samling

[Skift tilbehør](/wasm/examples/avatar/accessory-toggle/) viser, hvordan du skifter tilbehør i det nuværende klientbuild. Brug enten en Toggle i Advanced Settings uden et script eller en prop med et script, der fastgøres til avataren og holder alle klienter synkroniseret.

## Se også

[Tilladelser](/wasm/permissions/) beskriver adgangsmodellen, [Netværk](/wasm/networking/) forklarer, hvordan du når andre klienter, og [CVR Input](/wasm/api/cvr-input/) gennemgår reglerne for læsning og skrivning af input.
