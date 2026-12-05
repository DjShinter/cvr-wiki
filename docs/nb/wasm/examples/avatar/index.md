---
title: Eksempler for avatarer
description: "Hva et WASM-skript på en avatar kan gjøre i gjeldende spillbygg, hvilke begrensninger som gjelder, og hvordan du kan jobbe rundt dem."
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

Et avatarskript kjører på alle klienter som laster inn avataren, også på klienten til spilleren som har den på seg. Avatarmoduler bruker de samme bindingene som rekvisitter, så `FileStorage`, `WorldPermissions`, `WorldSettings` og `World` er tomme stuber der. I gjeldende spillbygg mangler avatarroten dessuten skriptkontekst, så alle kall som kjører en tilgangskontroll, kaster et unntak. Les neste avsnitt før du bygger noe på avataren.

## Status i 4.0.3-Preview.2-WASM

I gjeldende spillbygg tildeler `CVRScriptContext` bare kontekster til røtter med `CVRSpawnable` (rekvisitt) eller `CVRWorld` (verden). En avatarrot (`CVRAvatar`) får `None` som både objektkontekst og eierkontekst. Alle bindinger som kjører en tilgangskontroll, kaster derfor `WasmAccessDeniedException`. `None` oppfyller ingen av kravene til eierkontekst, heller ikke `Any`.

Dette gjelder alle Unity-medlemmer bortsett fra `Debug.Log*`, `Object.ToString` og `Object.GetHashCode`. For eksempel kaster `transform.position`, `Time.time` og `GetComponent` unntak. Det samme gjelder CVR-kall med tilgangskontroll, som `Player.GetUsername`, `LocalPlayer.Respawn` og `Avatar.SetCollisionExcludeLayers`. Objekter i avataren regnes ikke som en del av tilgangsområdet `Self`. Skriveoperasjoner som `GameObject.SetActive` på avatarens egne underobjekter avvises derfor. `WasmUtils.GetOwnerContext()` returnerer `None` når du ville forventet `Self` eller `Other`.

Kall uten tilgangskontroll fungerer fortsatt. Det gjelder `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, de andre lesemetodene for `Player`, `Avatar`, `AvatarPoint`, `Prop` og `Portal`, `LocalPlayer.PlayerObject`, lesemetodene til `LocalPlayer.CharacterController` og lesing fra `CVRInput`. Du kan finne ut hvem som har på seg avataren, ved å sammenligne `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`. Begge kallene kjører uten tilgangskontroll.

Kall til `Networking` kjører, men meldingene kommer ikke alltid fram. Nettverks-ID-en kommer fra navnet på rotobjektet. Spillerobjektet til spilleren som har på seg avataren, heter `_PLAYERLOCAL` på egen klient, mens alle andre ser det under spillerens bruker-ID. Dermed får spillerens egen kopi av avataren en annen nettverks-ID enn de andre kopiene. Meldingene spilleren sender, når aldri de andre kopiene, og meldinger til spillerens egen kopi kommer heller ikke fram. [Nettverk](/wasm/networking/#batching-and-flushing) beskriver hvordan ID-en brukes.

Hver side i [typereferansen](/wasm/api/types/) viser hvilke medlemmer som fungerer i avatarer. Test avatarskript på gjeldende klient før du tar dem i bruk. Resten av siden og eksemplene beskriver hvordan du skal kunne jobbe med avatarer når kontekstene er på plass.

## Hva avatarskript er ment å gjøre

Funksjonene nedenfor beskriver hva avatarskriptene er ment å støtte. I gjeldende spillbygg kaster kall i avatarhierarkiet et unntak, og `WasmUtils.GetOwnerContext()` returnerer `None` på alle klienter.

Et avatarskript leser og skriver i sitt eget hierarki. Det omfatter `transform` og underordnede `GameObject`-objekter med tilhørende komponenter. Skriptet reagerer på livssyklushendelser fra Unity (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) og trigger- og kollisjonshendelser fra egne kolliderere. Det kan også lytte etter spillhendelser fra CVR som `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (som utløses ved bytte av instanseier, selv om `Networking.GetInstanceOwner()` ikke returnerer noen faktisk spiller i gjeldende spillbygg) og `OnInputReady`.

Skriptet skal kunne avgjøre hvem som har på seg avataren, med `WasmUtils.GetOwnerContext()`. Kallet skal returnere `Self` på spillerens egen klient og `Other` på de andre. Skriptet sender og mottar nettverksmeldinger med `WasmScripting.Networking`. I gjeldende spillbygg kan spillerens egen kopi av avataren og kopiene på de andre klientene ikke utveksle meldinger. Skriptet leser inndata med `CVR.CVRInput`. Verdiene kommer alltid fra den lokale brukeren, og skriving via `CVRInput.Set*` har bare effekt i virtuelle maskiner for verdener.

## Hva avatarskript ikke kan gjøre

`FileStorage`, `WorldPermissions`, `WorldSettings` og `World` har ingen bindinger for avatarer. Du får ingen effekt eller feilmelding hvis du kaller dem. Unity-typene som bare finnes i verdener (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`), er heller ikke tilgjengelige.

Et avatarskript kan ikke endre objekter utenfor avatarroten fordi sjekken av tilgangsområdet feiler. Skriptet mottar heller aldri `OnWorldPermissionsChanged`, som bare utløses i virtuelle maskiner for verdener.

## Slik jobber du med begrensningene

I gjeldende spillbygg returnerer `WasmUtils.GetOwnerContext()` alltid `None` på en avatar, så en sjekk med `== Self` blir aldri sann. For å finne ut om det er du som har på deg avataren, sammenligner du `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject` én gang i `Start` og lagrer resultatet.

Legg endringer som skal være synlige eller synkroniseres over nettverket, i en rekvisitt. En rekvisitt festet til avataren med `CVR Attachment` kan bruke `SetActive` på sine egne underobjekter og synkronisere mellom klientene. For enkle vekslevalg holder det å bruke avatarens Advanced Settings.

Kosmetiske endringer kjører på alle klienter. Hvis noe bare skal skje én gang, lar du klienten til spilleren som har på seg avataren, gjøre jobben. Bruk sjekken over før du kjører kostbar kode eller kode som bestemmer den felles tilstanden. Det samme gjelder inndata. `CVRInput` på andre klienter leser inndataene til den lokale spilleren, så bare klienten til spilleren som har på seg avataren, skal reagere.

Koble brukergrensesnittet via vedvarende UnityEvents til `public` metoder merket med `[ExternallyVisible]`. Bruk `[WasmSerialized]` på private felt som får en verdi i Inspector, for eksempel et tilstandsvalg eller en indeks for tilbehør.

## Vanlige feil

Et avatarskript kan ikke endre tilstanden i verdenen fordi sjekkene av tilgangsområdet feiler. Skriving til Transform-komponenter i annet innhold feiler av samme grunn, selv om du har en referanse til dem. Om du får lest fra dem, avhenger av masken for tilgangsområdet i hver binding.

Avatarer har ikke noe lagrings-API, så tilstanden varer bare så lenge avataren er lastet inn. Skriptet vil heller ikke motta `OnApplicationQuit`, `OnGUI` eller `OnApplicationFocus`. [Hendelser](/wasm/events/) viser hvilke hendelser du kan lytte etter fra en avatar.

## Eksempel

[Vis og skjul tilbehør](/wasm/examples/avatar/accessory-toggle/) viser hvordan du bytter tilbehør i gjeldende spillbygg. Bruk et vekslevalg i Advanced Settings uten skript, eller fest en rekvisitt med et skript til avataren for å synkronisere valget for alle.

## Relatert

[Tillatelser](/wasm/permissions/) forklarer tilgangsmodellen, [Nettverk](/wasm/networking/) viser hvordan du når andre klienter, og [CVR Input](/wasm/api/cvr-input/) beskriver reglene for lesing og skriving av inndata.
