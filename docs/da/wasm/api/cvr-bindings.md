---
title: CVR-værtsfunktioner
description: "Samlet reference over importerne i WASM-modulet CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage) med angivelse af linkere og adgangskrav."
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

Alle kald fra WASM-scripts til CVR's egne funktioner går gennem importmodulet `CVR`, fra opslag af spillere og props til netværk og fillager. Modulet indeholder 226 håndskrevne værtsfunktioner med navne som `Player_fn_GetUserId_1`. Kun verdensscripts har bindinger til World, WorldSettings, WorldPermissions og FileStorage, mens resten af modulet er bundet for verdensscripts, propscripts og avatarscripts. De fleste læsemetoder kører uden at kalde `CheckAccess`, mens metoder, der ændrer tilstand, kontrollerer ejer og adgangsområde.

Tabellerne gælder kombinationen af CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) og klientbuildet public-scripting fra 2026-12-08 (build 27217775), den stabile udgave 2026.4.0 med scripting. CCK-modulet bruger spillets egne navne, når det importerer de 226 funktioner. Modulet deklarerer desuden 12 `CVRClone_*`-importer, som spillet ikke definerer, så kode med `CVR.CVRClone` kan kompileres, men ved kørsel kalder den en stub i alle indholdstyper (se [API'er uden bindinger](not-exposed.md#in-the-module-but-not-callable)).

## Navne, linkere og adgangskontrol [#conventions]

Modulet `CVR` bruger navneformerne `<Type>_fn_<Method>_<n>` og `<Type>_get_<Property>_<n>` til alle importer (se [API-reference](index.md#import-naming)).

Kolonnen C#-API viser, hvilket medlem C#-koden bruger fra CCK-stubbene i navnerummene `CVR` og `WasmScripting` (`Assembly-CSharp.dll`). Kolonnerne Ejer og Adgangsområde viser de masker, funktionen sender til `CheckAccess(owner, scope, targetScope)`. Markeringen `none` angiver, at funktionen kører uden at kalde `CheckAccess`. Når funktionen sammenholder masken for adgangsområde med en reference, den har fået som argument, står argumentets navn i cellen, f.eks. `Self (target)`. Linjen under hver overskrift angiver, om importerne findes i både verdenslinkeren og proplinkeren (som bruges af propscripts og avatarscripts) eller kun i verdenslinkeren. Er importen forbeholdt verdensscripts, får propscripts og avatarscripts en standardværdi fra en stub.

Alle funktionerne udløser `InvalidOperationException` ved kald uden for Unitys hovedtråd.

Begrænsningen for avatarscripts i [API-referencen](index.md#world-linker-versus-prop-linker) gælder for alle tabellerne. I dette klientbuild har avatarscripts ejerkonteksten `None`, så ethvert kald med en ejermaske udløser `WasmAccessDeniedException`, også med masken `Any`. Et avatarscript kan kun bruge funktionerne i rækker mærket `none`.

## Player [#player]

C#-typen `CVR.Player` er tilgængelig via begge linkere.

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Listen omfatter også den lokale spiller |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Giver `Guid.Empty`, hvis verdenen ikke har givet tilladelsen `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Kan kaldes uden verdenstilladelser |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | Netværks-id af typen `short` til angivelse af modtagere af netværksbeskeder |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Synspunkt som `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Stemmepunkt som `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Udløser `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Udløser `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Spillerens aktuelle avatar som `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Spillerens spawnede props som `CVR.Prop[]` |

Til at flytte den lokale spiller kan du bruge [LocalPlayer.CharacterController](character-controller.md), f.eks. `TeleportTo` eller `SetPosition`, da funktionerne `SetOrigin*` i tabellen udløser en undtagelse.

## LocalPlayer [#localplayer]

C#-typen `CVR.LocalPlayer` er tilgængelig via begge linkere. Den indlejrede klasse `LocalPlayer.CharacterController` håndterer den lokale spillers bevægelse og fysik og er beskrevet på siden [LocalPlayer.CharacterController](character-controller.md).

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | `Player`-reference til den lokale spiller |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Skjuler den lokale avatars hoved i visningen fra kameraet, som skal ligge i dit eget indhold |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Når du opdaterer et ældre script, skal du erstatte kald som `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` og `IgnoreCollision`. Metoderne er fjernet fra `LocalPlayer` og har deres afløser i `LocalPlayer.CharacterController`.

## Avatar [#avatar]

C#-typen `CVR.Avatar` er tilgængelig via begge linkere.

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | Returnerer den avatar, scriptet kører på, eller `null`, hvis scriptet kører uden for en avatar |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Verdensscripts og propscripts kan ændre, hvilke kollisionslag der udelades på en hvilken som helst avatar, da kaldet ikke er afgrænset til et bestemt adgangsområde |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint [#avatarpoint]

C#-typen `CVR.AvatarPoint` er tilgængelig via begge linkere og er returtypen for `Player.GetViewPoint()` og `GetVoicePoint()`. Funktionerne kører uden at kalde `CheckAccess`.

| Import | C#-API |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (i verdensrummet) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (i verdensrummet) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

Signaturerne i tabellen kommer fra deklarationerne i CCK-modulet.

| C#-API | Returværdi | Betydning i spillet |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Avatarens referencetransform, hvis den findes, ellers `null` (se afsnittet nedenfor) |
| `Vector3 GetPointPosition()` | Position i verdensrummet | Positionen for referencetransformen eller reservepunktet, alt efter hvilket punkt spillet bruger |
| `Vector3 GetLocalPointPosition()` | Lokal position | Synspunktets position i forhold til hovedknoglen eller stemmepunktets position i forhold til den knogle, det følger |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Punktets position med avatarens rodposition trukket fra |
| `Quaternion GetPointRotation()` | Rotation i verdensrummet | |
| `Quaternion GetLocalPointRotation()` | Lokal rotation | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Punktets rotation i forhold til avatarens rodrotation |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Retninger i verdensrummet | Akserne for referencetransformen eller reservepunktet, alt efter hvilket punkt spillet bruger |

Spillet opretter punkterne via `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` og `AvatarHeadPoint` i `Assembly-CSharp.dll`. Når spillet indlæser en avatar, opretter det synspunktets referencetransform som underobjekt til avatarens hovedknogle, mens stemmepunktet bruger den knogle, der er valgt i feltet Voice Parent. Spillet placerer referencetransformen i avatarens syns- eller stemmeposition og drejer den, så den peger i samme retning som avataren i hvile. Synspunktet følger dermed hovedknoglens bevægelse og rotation, herunder dens eventuelle lodrette hældning. Da synspunktet er knyttet til hovedknoglen, skal du bruge selve kameraet via `Camera.main`, hvis sigtet skal flugte med sigtekornet (se [CVR-kameraer](cvr-camera.md#the-players-view-cameramain)).

Hvis avataren ikke er sat op som Humanoid, eller punktet er markeret som skjult, bruger alle læsemetoder et reservepunkt 1,6 m over spillerobjektet. Spillet sætter dog aldrig flaget for skjult i dette klientbuild. Reservepunktet har samme rotation som spillerobjektet, så dets fremadvektor er vandret. Referencetransformen og reservepunktets transform tilhører begge GameObjects med tagget `ABI_INTERNAL_OBJECT`, og deres referencer har adgangsområdet `ExternalContent`. Scripts kan derfor aflæse transformerne, mens deres position er skrivebeskyttet.

## Prop [#prop]

C#-typen `CVR.Prop` er tilgængelig via begge linkere og fungerer som wrapper for en `CVRSpawnable`.

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | Returnerer den prop, scriptet kører på, eller `null`, hvis scriptet kører uden for en prop |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Kalder `CVRSpawnable.Delete()` fra et verdensscript eller fra et propscript på den klient, hvor spilleren spawnede proppen |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

Med »Any (target)« afviser adgangskontrollen stadig referencer til prefab-assets, fordi de har adgangsområdet `None`.

## Portal [#portal]

C#-typen `CVR.Portal` er tilgængelig via begge linkere.

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Spillet ignorerer kaldet, hvis portalen ikke længere er gyldig |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking [#networking]

C#-typen `WasmScripting.Networking` er tilgængelig via begge linkere, og funktionerne kører uden at kalde `CheckAccess`. Siden [Netværk](../networking.md) beskriver, hvordan spillet håndterer beskeder, og hvilke grænser der gælder.

| Import | C#-API | Bemærkninger |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` eller `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Værten modtager `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Gæsten håndterer loopback, så værten aldrig sætter en besked til den lokale klient i kø |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Returnerer sandt, hvis køen ville overstige 262144 byte, eller hvis beskeden med sine 15 byte til beskedhoveder i sig selv ville overskride grænsen på 8128 byte pr. gruppe |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Det aktuelle forbrug ved kortvarig spidsbelastning divideret med 32768, uden at resultatet begrænses |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Fungerer som pladsholder i dette klientbuild og returnerer den rå reference `0` uden at slå instansejeren op. Gæsten får derfor en `Player`-wrapper, der ikke svarer til en spiller, og `GetInstanceOwner() == LocalPlayer.PlayerObject` er aldrig sandt. Brug i stedet modellen med det laveste netværks-id under [Netværk](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Millisekunder |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Starttidspunktet er `0` i dette klientbuild |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Trækker starttidspunktet fra den aktuelle Unix-tid i millisekunder, så resultatet i praksis er den aktuelle Unix-tid i dette klientbuild |

Indgående beskeder leveres via den eksporterede gæstefunktion `CVR_Networking_OnReceiveMessage`, som scriptet bruger gennem delegaten `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils [#wasmutils]

C#-typen `WasmScripting.WasmUtils` er tilgængelig via begge linkere. CCK's WASM-modul kalder `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` og `WasmUtils_fn_CrashVM_1` internt. Funktionerne har ingen offentlig stub i `CVR.CCK.Wasm` og kaldes aldrig direkte fra scripts. På værtssiden er funktionerne fordelt mellem `WasmScripting.UtilBindings` og `WasmScripting.WasmUtilsBindings`.

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Referencens adgangsområde på værtssiden |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Ejerkonteksten for den virtuelle maskine, der foretager kaldet |
| `WasmUtils_fn_IsDestroyed_1` | kørselsmiljø | none | none | Returnerer sandt, hvis objektet bag wrapperen ikke længere findes. I editoren foretager `ProxyExtensions.IsDestroyed()` den samme kontrol i C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | kørselsmiljø | Any | Self (GameObject) | Tilføjer en `WasmRuntimeBehaviour` og bruger scriptkomponentens id i kaldet til `LateInitialize` |
| `WasmUtils_fn_CrashVM_1` | kørselsmiljø | none | none | Registrerer den virtuelle maskine som nedbrudt, hvorefter kaldet udløser en undtagelse |

Gæsten besvarer selv kaldet til `WasmUtils.GetObjectContext()`, så funktionen kræver ingen værtsimport.

## World [#world]

C#-typen `CVR.World` er kun bundet i verdenslinkeren.

| Import | C#-API | Bemærkninger |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Udløser `NotImplementedException` i dette klientbuild |
| `World_get_Name_1` | `Name` | Udløser `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Udløser `NotImplementedException` |

## WorldSettings [#worldsettings]

C#-typen `CVR.WorldSettings` er kun bundet i verdenslinkeren. Se også [Verdensindstillinger](world-settings.md).

| Import | C#-API | Ejer | Adgangsområde | Kald i spillet |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

C#-typen `WasmScripting.WorldPermissions` er kun bundet i verdenslinkeren. Både CCK og spillet bruger `WasmScripting.WorldPermissionsBindings` som værtsbinding. Se også [Verdenstilladelser](../world-permissions.md).

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Værten læser de ønskede tilladelser fra gæstens hukommelse og kan derefter vise en dialog, hvor spilleren kan give dem |

Gæsten modtager de tildelte tilladelser via den eksporterede gæstefunktion `CVR_WorldPermissions_OnWorldPermissionsChanged`, hvorefter scriptet kan læse dem i `WorldPermissions.CurrentPermissions`.

## FileStorage [#filestorage]

C#-typen `WasmScripting.FileStorage` er kun bundet i verdenslinkeren. Hver funktion foretager først adgangskontrollen med `(Any, Any)`, hvorefter `FileStorageManager` udløser en undtagelse, hvis verdenen ikke har tilladelsen `FileStorageApiAllowed`. Se også [Fillager](../file-storage.md).

| Import | C#-API |
| --- | --- |
| `FileStorage_fn_ReadFile_1` | `ReadFile(string)` |
| `FileStorage_fn_ReadFile_2` | `ReadFile(string, int offset, int length)` |
| `FileStorage_fn_WriteFile_1` | `WriteFile(string, Span<byte>)` |
| `FileStorage_fn_WriteFile_2` | `WriteFile(string, Span<byte>, int offset)` |
| `FileStorage_fn_DeleteFile_1` | `DeleteFile(string)` |
| `FileStorage_fn_RenameFile_1` | `RenameFile(string, string)` |
| `FileStorage_fn_FileExists_1` | `FileExists(string)` |
| `FileStorage_fn_GetFiles_1` | `GetFiles()` |
| `FileStorage_fn_GetFileSize_1` | `GetFileSize(string)` |
| `FileStorage_fn_GetTotalSize_1` | `GetTotalSize()` |
| `FileStorage_fn_GetTotalCapacity_1` | `GetTotalCapacity()` |

## API'er uden for modulet CVR [#not-in-the-cvr-module]

Flere API'er med tilknytning til CVR ligger uden for modulet. `CVR.CVRInput` har ingen værtsfunktioner, fordi typen læser den struct, værten skriver i gæstens hukommelse (se [CVR-input](cvr-input.md)). CCK leverer stubbe til `CVR.CVRCamera` uden tilhørende værtsfunktioner i dette klientbuild (se [CVR-kameraer](cvr-camera.md)). `Debug.Log*`, `Object.Destroy`, `Object.Instantiate`, `GameObject.GetComponent*` og `AddComponent` har manuelle bindinger i importmodulet `UnityEngine`. Bindingerne ligger i navnerummet `WasmScripting.Bindings.Manual` i `Assembly-CSharp.dll` (se [Bindingskatalog](bindings-surface.mdx)).

## Kilde [#source]

| Kode | Rolle |
| --- | --- |
| Navnerummet `WasmScripting` i `Assembly-CSharp.dll` | Værtsbindingerne i CCK. |
| CCK-stubbene i navnerummene `CVR` og `WasmScripting` (`Assembly-CSharp.dll`) | Det C#-API, kompilatoren bruger. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Værtsbindingerne i spillet. |
| `BindingManager` | Fordeler grupperne af bindinger mellem linkerne. |
| `WasmNetworkManager` | Styrer netværkskøen og dens grænser. |

## Relaterede sider [#related]

[API-referencen](index.md) gennemgår, hvilke bindinger linkerne stiller til rådighed, og hvordan spillet håndhæver adgangskravene. Se også [LocalPlayer.CharacterController](character-controller.md) og [Tilladelser](../permissions.md).
