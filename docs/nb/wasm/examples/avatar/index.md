---
title: Eksempler for avatarer
description: Muligheter og begrensninger for WASM-skript på avatarer i gjeldende spillbuild, med eksempler på hvordan du kan arbeide innenfor dem.
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

Når en klient laster inn en avatar, kjører den også avatarskriptet. Det gjelder både klienten til spilleren som bruker avataren, og klientene til dem som ser den. Avatarmoduler bruker de samme bindingene som propper, der `FileStorage`, `WorldPermissions`, `WorldSettings` og `World` er tomme stuber. I gjeldende spillbuild får dessuten avatarens rotobjekt ingen skriptkontekst, så alle kall med tilgangskontroll kaster unntak. Les neste avsnitt før du setter opp et skript på en avatar.

## Status i 4.0.3-Preview.2-WASM [#current-state-on-403-preview2-wasm]

I gjeldende spillbuild (public-scripting fra 2026-12-08, build 27217775, den stabile utgaven 2026.4.0 med skriptstøtte) tildeler `CVRScriptContext` bare skriptkontekst til rotobjekter med `CVRSpawnable` (prop) eller `CVRWorld` (verden). Avatarens rotobjekt (`CVRAvatar`) får `None` som både objektkontekst og eierkontekst. Alle bindinger med tilgangskontroll kaster derfor `WasmAccessDeniedException`, fordi `None` ikke oppfyller noen krav til eierkontekst, heller ikke `Any`.

Dette omfatter alle Unity-medlemmer unntatt `Debug.Log*`, `Object.ToString` og `Object.GetHashCode`. Både `transform.position`, `Time.time` og `GetComponent` kaster dermed unntak, i likhet med CVR-kall med tilgangskontroll, som `Player.GetUsername`, `LocalPlayer.Respawn` og `Avatar.SetCollisionExcludeLayers`. Objekter inne i avataren regnes ikke med i tilgangsområdet `Self`, så skriveoperasjoner som `GameObject.SetActive` avvises også på avatarens egne underordnede objekter. `WasmUtils.GetOwnerContext()` returnerer `None` der det ellers skulle ha returnert `Self` eller `Other`.

Kall uten tilgangskontroll fungerer fortsatt. Dette gjelder `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, de øvrige lesemetodene for `Player`, `Avatar`, `AvatarPoint`, `Prop` og `Portal`, `LocalPlayer.PlayerObject`, lesemetodene i `LocalPlayer.CharacterController` og lesing fra `CVRInput`. Siden begge kallene går uten tilgangskontroll, kan skriptet sammenligne `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject` for å se om det kjører på klienten til spilleren som bruker avataren.

Selv om kall til `Networking` kan kjøres, avhenger det av nettverks-ID-en hvilke avatarkopier som kan utveksle meldinger. ID-en avledes fra navnet på rotobjektet. Spillerobjektet heter `_PLAYERLOCAL` på klienten til spilleren som bruker avataren, mens det har spillerens bruker-ID som navn på alle de andre klientene. Avatarkopien på spillerens egen klient får dermed en annen nettverks-ID enn de øvrige kopiene. Meldinger fra den kopien når aldri de andre, og meldinger til den kommer heller ikke frem. [Nettverk](/wasm/networking/#batching-and-flushing) forklarer hvordan nettverks-ID-en brukes.

Sidene i [typereferansen](/wasm/api/types/) markerer hvilke medlemmer som fungerer på avatarer. Test avatarskript på gjeldende spillklient før du tar dem i bruk. Resten av siden og eksemplene viser hvordan avatarskript er ment å fungere når skriptkonteksten kommer på plass.

## Tiltenkt funksjonalitet for avatarskript [#what-avatar-scripts-are-meant-to-do]

Funksjonene nedenfor beskriver den tiltenkte virkemåten. I gjeldende spillbuild kaster kallene som gjelder avatarhierarkiet, unntak, og `WasmUtils.GetOwnerContext()` returnerer `None` på alle klienter.

Et avatarskript skal kunne lese og skrive i avatarens eget hierarki, altså i `transform`, underordnede `GameObject` og komponentene deres. Skriptet reagerer på Unitys livssyklushendelser (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) og på trigger- og kollisjonshendelser fra avatarens egne collidere. Det kan også lytte til spillhendelser i CVR, som `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (som utløses når instanseieren skifter, selv om `Networking.GetInstanceOwner()` ikke returnerer noen faktisk spiller i gjeldende spillbuild) og `OnInputReady`.

Skriptet skal kunne skille spilleren som bruker avataren, fra spillerne som ser den, ved hjelp av `WasmUtils.GetOwnerContext()`. Kallet skal returnere `Self` på klienten til spilleren som bruker avataren, og `Other` på de andre klientene. Skriptet sender og mottar nettverksmeldinger med `WasmScripting.Networking`, men i gjeldende spillbuild kan spillerens egen avatarkopi og de andre kopiene ikke utveksle meldinger. Når skriptet leser inndata med `CVR.CVRInput`, kommer verdiene alltid fra den lokale spilleren. Skriving med `CVRInput.Set*` får bare virkning i virtuelle maskiner for verdener.

## Begrensninger for avatarskript [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` og `World` mangler bindinger for avatarer, så kallene har ingen virkning og gir heller ingen feilmelding. Avatarskript har heller ingen tilgang til Unity-typene som er forbeholdt verdener (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`). Proplenkeren har bindinger for én overlastet variant av `Graphics.DrawMeshInstanced` og for `RenderParams.lightProbeProxyVolume`, men begge har tilgangskontroll. De kaster derfor unntak i avatarskript, i likhet med navnene fra Unity 2022 som nå fungerer i propper (`Rigidbody.velocity`, `PhysicMaterial` og flere).

Sjekken av tilgangsområdet avviser endringer på objekter utenfor avatarens eget rotobjekt. Avatarskript mottar heller aldri `OnWorldPermissionsChanged`, som bare utløses i virtuelle maskiner for verdener.

## Oppsett og tilpasninger [#working-with-these-limits]

I gjeldende spillbuild returnerer `WasmUtils.GetOwnerContext()` verdien `None` i avatarskript, så en betingelse med `== Self` blir aldri sann. For å sjekke om skriptet kjører på klienten til spilleren som bruker avataren, kan du sammenligne `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject` én gang i `Start` og lagre resultatet til senere bruk.

Bruk en prop til endringer som skal være synlige eller synkroniseres over nettverket. Fester du proppen til avataren med `CVR Attachment`, kan propskriptet bruke `SetActive` på proppens egne underordnede objekter og synkronisere endringene mellom klientene. Til enkle vekslevalg holder det å bruke avatarens Advanced Settings uten skript.

Kode som endrer utseendet, kjører på alle klienter, mens logikk som bare skal kjøres én gang, hører hjemme hos spilleren som bruker avataren. Bruk sjekken ovenfor til å avgrense ressurskrevende kode og kode som styrer den felles tilstanden, til denne spillerens klient. Det samme gjelder behandlingen av inndata. Siden `CVRInput` på hver klient leser inndata fra den lokale spilleren, skal bare klienten til spilleren som bruker avataren, reagere på dem.

Koble brukergrensesnittet til `public`-metoder merket med `[ExternallyVisible]` via lagrede UnityEvent-lyttere. Bruk `[WasmSerialized]` på private felt som har verdier angitt i Inspector, for eksempel tilstanden til et vekslevalg eller indeksen til et tilbehørsobjekt.

## Vanlige feil [#common-mistakes]

Sjekken av tilgangsområdet hindrer avatarskript i å endre tilstanden i verdenen. Av samme grunn kan et avatarskript ikke skrive til Transform-komponenter i annet innhold, selv om det har referanser til dem. Om skriptet kan lese fra dem, avhenger av masken for tilgangsområde i den enkelte bindingen.

Avatarer har ikke noe lagrings-API, så tilstanden går tapt når avataren ikke lenger er lastet inn. Avatarskript mottar heller ikke `OnApplicationQuit`, `OnGUI` eller `OnApplicationFocus`. [Hendelser](/wasm/events/) viser hvilke hendelser du kan lytte til fra et avatarskript.

## Eksempel på avatartilbehør [#included-in-this-book]

[Synlighet for avatartilbehør](/wasm/examples/avatar/accessory-toggle/) viser hvordan du styrer hvilke tilbehørsobjekter som vises i gjeldende spillbuild. Bruk et vekslevalg i Advanced Settings uten skript, eller fest en prop med et skript som synkroniserer valget for alle som ser avataren.

## Relaterte emner [#related]

[Tillatelser](/wasm/permissions/) forklarer tilgangsmodellen, [Nettverk](/wasm/networking/) beskriver hvordan skript kommuniserer med andre klienter, og [CVR Input](/wasm/api/cvr-input/) gir reglene for lesing og skriving av inndata.
