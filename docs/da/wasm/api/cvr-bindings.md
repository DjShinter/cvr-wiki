---
title: CVR-værtsfunktioner
description: "Alle importer i WASM-modulet CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage) med oplysninger om linkere og adgangskontrol."
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

Alle CVR-specifikke kald fra scripts går gennem importmodulet `CVR`. Det gælder alt fra spillere og props til netværk og fillager. Modulet har 226 håndskrevne værtsfunktioner med navne som `Player_fn_GetUserId_1`. World, WorldSettings, WorldPermissions og FileStorage er kun bundet for verdensscripts. Resten er bundet for verdener, props og avatarer. De fleste læsemetoder springer `CheckAccess` over. Metoder, der ændrer noget, kontrollerer ejer og adgangsområde.

Tabellerne gælder CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) sammen med spilbuildet public-scripting fra 2026-11-28 (build 27001621). CCK-modulet importerer alle spillets 226 funktioner under samme navn. Det deklarerer også 12 `CVRClone_*`-importer, som spillet ikke definerer. Kode med `CVR.CVRClone` kan derfor kompileres, men bruger en stub i alle indholdstyper (se [API'er uden bindinger](not-exposed.md#in-the-module-but-not-callable)).

## Sådan læser du tabellerne

Alle importer ligger i modulet `CVR` og har navne på formen `<Type>_fn_<Method>_<n>` og `<Type>_get_<Property>_<n>` (se [API-reference](index.md#import-naming)).

Kolonnen C#-API viser det medlem, du bruger i koden, fra CCK-stubbene i navnerummene `CVR` og `WasmScripting` (`Assembly-CSharp.dll`). Ejer og Adgangsområde er de masker, der sendes til `CheckAccess(owner, scope, targetScope)`. Markeringen `none` betyder, at funktionen ikke kalder `CheckAccess`. Når adgangsområdet kontrolleres mod en reference, der er sendt som argument, nævner cellen argumentet, f.eks. `Self (target)`. Linjen under hver overskrift angiver, hvilke linkere der binder typen. Begge linkere betyder linkeren til verdener og linkeren til props (som også bruges af avatarer). Kun linkeren til verdener betyder, at importen kun virker i verdensscripts. I scripts på props og avatarer returnerer en stub en standardværdi for den slags importer.

Alle funktionerne kaster desuden `InvalidOperationException`, hvis du kalder dem uden for Unitys hovedtråd.

Husk begrænsningen for avatarer i [API-referencen](index.md#world-linker-versus-prop-linker). I dette spilbuild har avatarscripts ejerkonteksten `None`. Når du kalder et medlem med en ejermaske fra et avatarscript, kaster det derfor `WasmAccessDeniedException`. Det gælder også masken `Any`. Kun rækker mærket `none` virker i et avatarscript.

## Player

Begge linkere binder C#-typen `CVR.Player`.

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Omfatter den lokale spiller |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Returnerer `Guid.Empty`, medmindre verdenen har givet tilladelsen `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Kræver ingen verdenstilladelser |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | Netværks-id af typen `short`, som bruges til at adressere netværksbeskeder |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Returnerer et `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Returnerer et `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Kaster `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Kaster `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Returnerer en `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Returnerer `CVR.Prop[]` |

Brug [LocalPlayer.CharacterController](character-controller.md) (`TeleportTo`, `SetPosition`, ...) til at flytte den lokale spiller. Funktionerne `SetOrigin*` ovenfor kaster en undtagelse.

## LocalPlayer

Begge linkere binder C#-typen `CVR.LocalPlayer`. Du styrer den lokale spillers bevægelse og fysik med den indlejrede klasse `LocalPlayer.CharacterController`, som har sin egen side, [LocalPlayer.CharacterController](character-controller.md).

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | `Player`-reference til dig selv |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Skjuler den lokale avatars hoved for kameraet. Kameraet skal ligge i dit eget indhold |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Hvis du tilpasser et ældre script, er funktioner som `LocalPlayer.SetPosition` / `SetVelocity` / `SetRotation` / `SetImmobilized` / `IgnoreCollision` fjernet fra `LocalPlayer`. Du finder deres erstatninger i `LocalPlayer.CharacterController`.

## Avatar

Begge linkere binder C#-typen `CVR.Avatar`.

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | Avataren, scriptet kører på. Returnerer `null` uden for en avatar |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Et verdensscript eller prop-script kan ændre lagene på alle avatarer |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

Begge linkere binder C#-typen `CVR.AvatarPoint`, som `Player.GetViewPoint()` og `GetVoicePoint()` returnerer. Ingen af funktionerne kalder `CheckAccess`.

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

Tabellen viser signaturerne, som CCK-modulet deklarerer dem.

| C#-API | Returværdi | Hvad spillet returnerer |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Referencetransformen eller `null`, hvis avataren ikke har en (se nedenfor) |
| `Vector3 GetPointPosition()` | Position i verdensrummet | Referencetransformens position, ellers reservepunktets position |
| `Vector3 GetLocalPointPosition()` | Lokal position | Relativt til hovedknoglen for synspunktet eller stemmepunktets overordnede knogle |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Punktets position minus avatarens rodposition |
| `Quaternion GetPointRotation()` | Rotation i verdensrummet | |
| `Quaternion GetLocalPointRotation()` | Lokal rotation | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Punktets rotation relativt til avatarens rodrotation |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Retninger i verdensrummet | Referencetransformens akser, ellers reservepunktets akser |

Punkterne oprettes af `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` og `AvatarHeadPoint` i `Assembly-CSharp.dll`. Når avataren indlæses, opretter spillet en referencetransform til synspunktet som underobjekt til avatarens hovedknogle. Stemmepunktet bruger den knogle, der er valgt i avatarens indstillinger til at bære stemmen. Spillet placerer transformen ved avatarens syns- eller stemmeposition og drejer den, så den peger i samme retning som avataren i hvile. Synspunktet følger derfor hovedknoglens bevægelse og rotation, også når den vipper op eller ned. Hvis sigtet skal passe præcist til sigtekornet, så brug `Camera.main` (se [CVR-kameraer](cvr-camera.md#the-players-view-cameramain)).

Hvis avataren ikke er humanoid, eller hvis punktet er markeret som skjult (intet i det aktuelle spilbuild sætter det flag), bruger alle læsemetoder et reservepunkt 1,6 m over spillerobjektet. Punktet har spillerobjektets rotation, så vektoren fremad er vandret. Både referencetransformen og reservetransformen er spilobjekter med tagget `ABI_INTERNAL_OBJECT`. Deres referencer får adgangsområdet `ExternalContent`, så du kan læse deres værdier, men ikke flytte dem.

## Prop

Begge linkere binder C#-typen `CVR.Prop`, som er en wrapper om en `CVRSpawnable`.

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | Proppen, scriptet kører på. Returnerer `null` uden for en prop |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Kalder `CVRSpawnable.Delete()`. Virker fra verdener og fra et prop-script på klienten hos den spiller, der spawnede proppen |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

"Any (target)" afviser stadig en reference med adgangsområdet `None`, som et prefab-asset har.

## Portal

Begge linkere binder C#-typen `CVR.Portal`.

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Kaldet ignoreres, hvis portalen ikke længere er gyldig |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking

Begge linkere binder C#-typen `WasmScripting.Networking`. Ingen af funktionerne kalder `CheckAccess`. Se [Netværk](../networking.md) for at læse, hvordan beskeder sendes, og hvilke grænser der gælder.

| Import | C#-API | Bemærkninger |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` eller `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Værten modtager `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Gæsten håndterer loopback. Værten lægger aldrig en besked til den lokale klient i kø |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Returnerer sand, hvis køen ville overstige 262144 bytes, eller hvis beskeden alene ville overskride grænsen på 8128 bytes pr. gruppe efter 15 bytes til headere |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Det aktuelle forbrug af kapaciteten til korte trafikspidser divideret med 32768. Resultatet begrænses ikke |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Pladsholder i det aktuelle spilbuild. Funktionen returnerer den rå reference `0` uden at slå ejeren op. Gæsten får derfor en `Player`-wrapper uden en bagvedliggende spiller, og `GetInstanceOwner() == LocalPlayer.PlayerObject` er aldrig sand. Brug mønstret med det laveste netværks-id i [Netværk](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Millisekunder |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Returnerer `0` i dette spilbuild |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Den aktuelle Unix-tid i millisekunder minus starttidspunktet. I dette build svarer det til den aktuelle Unix-tid |

Dit script modtager beskeder via gæstens eksport `CVR_Networking_OnReceiveMessage`. I dit script svarer den til delegaten `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils

Begge linkere binder C#-typen `WasmScripting.WasmUtils`. `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` og `WasmUtils_fn_CrashVM_1` har ingen offentlig CCK-stub i `CVR.CCK.Wasm`. CCK-modulet kalder dem internt. Din egen kode kalder dem aldrig. Hos værten er funktionerne fordelt mellem `WasmScripting.UtilBindings` og `WasmScripting.WasmUtilsBindings`.

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Referencens adgangsområde, som værten ser det |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Denne virtuelle maskines ejerkontekst |
| `WasmUtils_fn_IsDestroyed_1` | under kørsel | none | none | Returnerer sand, hvis objektet bag wrapperen er væk. I editoren udfører `ProxyExtensions.IsDestroyed()` samme kontrol i C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | under kørsel | Any | Self (GameObject) | Tilføjer en `WasmRuntimeBehaviour` og kalder `LateInitialize` med adfærdens id |
| `WasmUtils_fn_CrashVM_1` | under kørsel | none | none | Markerer den virtuelle maskine som nedbrudt og kaster en undtagelse |

Gæsten håndterer selv `WasmUtils.GetObjectContext()`, så kaldet har ingen værtsimport.

## World

Kun linkeren til verdener binder C#-typen `CVR.World`.

| Import | C#-API | Bemærkninger |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Kaster `NotImplementedException` i dette spilbuild |
| `World_get_Name_1` | `Name` | Kaster `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Kaster `NotImplementedException` |

## WorldSettings

Kun linkeren til verdener binder C#-typen `CVR.WorldSettings`. Se [Verdensindstillinger](world-settings.md).

| Import | C#-API | Ejer | Adgangsområde | Kalder |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

Kun linkeren til verdener binder C#-typen `WasmScripting.WorldPermissions`. Værtsbindingen er `WasmScripting.WorldPermissionsBindings` i både CCK og spillet. Se [Verdenstilladelser](../world-permissions.md).

| Import | C#-API | Ejer | Adgangsområde | Bemærkninger |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Læser de ønskede tilladelser fra gæstens hukommelse og kan åbne en dialog, hvor spilleren kan give dem |

De tildelte tilladelser kommer tilbage via gæstens eksport `CVR_WorldPermissions_OnWorldPermissionsChanged`. Du kan læse dem i `WorldPermissions.CurrentPermissions`.

## FileStorage

Kun linkeren til verdener binder C#-typen `WasmScripting.FileStorage`. Hver funktion kontrollerer `(Any, Any)`. Derefter kaster `FileStorageManager` en undtagelse, hvis verdenen mangler tilladelsen `FileStorageApiAllowed`. Se [Fillager](../file-storage.md).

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

## API'er uden for modulet CVR

Nogle CVR-relaterede API'er ligger uden for dette modul. `CVR.CVRInput` har ingen værtsfunktioner, fordi typen læser en struct, som værten skriver i gæstens hukommelse (se [CVR-input](cvr-input.md)). `CVR.CVRCamera` har stubklasser i CCK, men ingen værtsfunktioner i dette build (se [CVR-kameraer](cvr-camera.md)). `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` og `GameObject.GetComponent*` / `AddComponent` er manuelle bindinger i importmodulet `UnityEngine`. De er implementeret i navnerummet `WasmScripting.Bindings.Manual` i `Assembly-CSharp.dll` (se [Bindingskatalog](bindings-surface.mdx)).

## Kilde

| Kode | Funktion |
| --- | --- |
| Navnerummet `WasmScripting` i `Assembly-CSharp.dll` | CCK-versionen af værtsbindingerne. |
| CCK-stubbene i navnerummene `CVR` og `WasmScripting` (`Assembly-CSharp.dll`) | Det C#-API, du kompilerer mod. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Spillets versioner. |
| `BindingManager` | Hvilke grupper hver linker får. |
| `WasmNetworkManager` | Netværkskø og grænser. |

## Relaterede sider

[API-referencen](index.md) beskriver fordelingen mellem linkerne og reglerne for adgangskontrol. Se også [LocalPlayer.CharacterController](character-controller.md) og [Tilladelser](../permissions.md).
