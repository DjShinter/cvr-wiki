---
title: Vertsfunksjoner i CVR
description: Alle importene i WASM-modulen CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage), med tilgjengelighet per lenker og tilgangskontroller.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

Alle CVR-spesifikke kall fra skript går gjennom importmodulen `CVR`, enten du jobber med spillere, rekvisitter, nettverk eller fillagring. Modulen inneholder 226 håndskrevne vertsfunksjoner med navn som `Player_fn_GetUserId_1`. World, WorldSettings, WorldPermissions og FileStorage har bindinger bare for verdensskript. Resten har bindinger for verdener, rekvisitter og avatarer. De fleste lesemetoder hopper over `CheckAccess`. Metoder som endrer tilstanden, sjekker eier og tilgangsområde.

Tabellene nedenfor gjelder CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) i kombinasjon med spillbygget public-scripting 2026-11-28 (bygg 27001621). CCK-modulen importerer alle de 226 spillfunksjonene med samme navn som i spillet. Den deklarerer også 12 `CVRClone_*`-importer som spillet mangler. Kode som bruker `CVR.CVRClone`, kompilerer, men typen fungerer bare som en stub. Se [API-er som ikke er tilgjengelige](not-exposed.md#in-the-module-but-not-callable).

## Konvensjoner

Alle importene ligger i modulen `CVR` og følger navnemønstrene `<Type>_fn_<Method>_<n>` og `<Type>_get_<Property>_<n>`. Se [API-referansen](index.md#import-naming).

Kolonnen C#-API viser medlemmet du bruker i koden. Medlemmene kommer fra CCK-stubbene i navnerommene `CVR` og `WasmScripting` (`Assembly-CSharp.dll`). Kolonnene Eier og Tilgangsområde viser maskene som sendes til `CheckAccess(owner, scope, targetScope)`. Verdien `none` (ingen) betyr at funksjonen hopper over `CheckAccess`. Når masken for tilgangsområde sjekkes mot et håndtak du sender inn, står argumentet i cellen, for eksempel `Self (target)`. Under hver overskrift står det hvilke lenkere som har bindingen. «Lenkere for alle innholdstyper» betyr både verdenslenkeren og rekvisittlenkeren (rekvisitter og avatarer). «Verdenslenkeren» betyr at bindingen bare er tilgjengelig for verdensskript. Når du bruker en import som bare er for verdener i et rekvisittskript eller avatarskript, returnerer en stub standardverdien.

Alle funksjonene kaster også `InvalidOperationException` hvis du kaller dem utenfor hovedtråden i Unity.

Husk begrensningen for avatarskript fra [API-referansen](index.md#world-linker-versus-prop-linker). I dette spillbygget er eierkonteksten for avatarskript `None`. Alle kall med en eiermaske kaster derfor `WasmAccessDeniedException` fra et avatarskript, også når eiermasken er `Any`. Bare radene merket `none` (ingen) fungerer i avatarskript.

## Player

Lenkere for alle innholdstyper. C#-typen er `CVR.Player`.

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | ingen | ingen | Tar med den lokale spilleren |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | ingen | ingen | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Returnerer `Guid.Empty` hvis verdenen mangler `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Krever ingen verdenstillatelse |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | ingen | ingen | ID av typen `short` som brukes til å adressere nettverksmeldinger |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | ingen | ingen | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | ingen | ingen | Returnerer et `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | ingen | ingen | Returnerer et `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | ingen | ingen | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | ingen | ingen | |
| `Player_fn_GetGravity_1` | `GetGravity()` | ingen | ingen | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Kaster `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Kaster `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | ingen | ingen | Returnerer en `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | ingen | ingen | Returnerer `CVR.Prop[]` |

Bruk [LocalPlayer.CharacterController](character-controller.md) til å flytte den lokale spilleren, for eksempel med `TeleportTo` eller `SetPosition`. Kall til `SetOrigin*` ovenfor kaster et unntak.

## LocalPlayer

Lenkere for alle innholdstyper. C#-typen er `CVR.LocalPlayer`. Den nøstede klassen `LocalPlayer.CharacterController` styrer den lokale spillerens bevegelse og fysikk. Se [LocalPlayer.CharacterController](character-controller.md).

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | ingen | ingen | `Player`-håndtak for din egen spiller |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | ingen | ingen | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | ingen | ingen | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (kamera) | Skjuler hodet på den lokale avataren for det kameraet. Kameraet må ligge i ditt eget innhold |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Hvis du tilpasser et eldre skript, er funksjoner som `LocalPlayer.SetPosition` / `SetVelocity` / `SetRotation` / `SetImmobilized` / `IgnoreCollision` fjernet fra `LocalPlayer`. Du finner erstatningene i `LocalPlayer.CharacterController`.

## Avatar

Lenkere for alle innholdstyper. C#-typen er `CVR.Avatar`.

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | ingen | ingen | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | ingen | ingen | Avataren skriptet kjører på. Returnerer `null` utenfor en avatar |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | ingen | ingen | |
| `Avatar_fn_GetName_1` | `GetName()` | ingen | ingen | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | ingen | ingen | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | ingen | ingen | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | ingen | ingen | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Et verdensskript eller rekvisittskript kan sette verdien på en hvilken som helst avatar |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | ingen | ingen | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

Lenkere for alle innholdstyper. C#-typen `CVR.AvatarPoint` returneres av `Player.GetViewPoint()` og `GetVoicePoint()`. Disse funksjonene hopper over `CheckAccess`.

| Import | C#-API |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (verdenskoordinater) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (verdenskoordinater) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

Slik deklarerer CCK-modulen signaturene.

| C# API | Returverdi | Hva spillet returnerer |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Referansetransformen, eller `null` hvis avataren mangler en (se nedenfor) |
| `Vector3 GetPointPosition()` | posisjon i verdenskoordinater | Posisjonen til referansetransformen, eller reservepunktet hvis den mangler |
| `Vector3 GetLocalPointPosition()` | posisjon i lokale koordinater | Relativt til hodebeinet for synspunktet eller forelderbeinet for stemmepunktet |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Punktets posisjon minus posisjonen til avatarens rotobjekt |
| `Quaternion GetPointRotation()` | rotasjon i verdenskoordinater | |
| `Quaternion GetLocalPointRotation()` | rotasjon i lokale koordinater | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Punktets rotasjon relativt til rotasjonen til avatarens rotobjekt |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | retninger i verdenskoordinater | Aksene til referansetransformen, eller til reservepunktet hvis den mangler |

`ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` og `AvatarHeadPoint` i `Assembly-CSharp.dll` oppretter punktene. Når en avatar lastes inn, oppretter spillet en referansetransform for synspunktet som et barn av avatarens hodebein. Til stemmepunktet bruker spillet beinet som er valgt i avatarens innstilling for stemmepunktets forelder. Referansetransformen plasseres ved avatarens synspunkt eller stemmepunkt og roteres slik at den peker i samme retning som avataren i hvilepositur. Synspunktet følger dermed hodebeinets bevegelser og rotasjon, også når beinet vipper opp eller ned. Bruk `Camera.main` hvis sikteretningen må samsvare nøyaktig med trådkorset. Se [CVR-kameraer](cvr-camera.md#the-players-view-cameramain).

Hvis avataren ikke er humanoid eller punktet er merket som skjult, bruker alle lesemetodene et reservepunkt 1,6 m over spillerobjektet. Det arver spillerobjektets rotasjon, så vektoren framover har ingen helning. Ingenting i dette spillbygget setter flagget for skjult punkt. Referansetransformene og reservetransformene er spillobjekter merket med `ABI_INTERNAL_OBJECT`. Håndtakene deres får tilgangsområdet `ExternalContent`, så du kan lese dem, mens flytting krever et annet tilgangsområde.

## Prop

Lenkere for alle innholdstyper. C#-typen `CVR.Prop` pakker inn en `CVRSpawnable`.

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | ingen | ingen | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | ingen | ingen | Rekvisitten skriptet kjører på. Returnerer `null` utenfor en rekvisitt |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | ingen | ingen | |
| `Prop_fn_GetName_1` | `GetName()` | ingen | ingen | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | ingen | ingen | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | ingen | ingen | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | ingen | ingen | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (mål) | Kaller `CVRSpawnable.Delete()`. Fungerer fra verdener og fra rekvisittskript på klienten til spilleren som satte ut rekvisitten |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (mål) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | ingen | ingen | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (mål) | |

«Any (mål)» avviser likevel håndtak med tilgangsområdet `None` (en prefab-ressurs).

## Portal

Lenkere for alle innholdstyper. C#-typen er `CVR.Portal`.

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | ingen | ingen | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | ingen | ingen | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (mål) | Kallet ignoreres hvis portalen ikke lenger er gyldig |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (mål) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | ingen | ingen | |
| `Portal_get_Spawner_1` | `Spawner` | ingen | ingen | |
| `Portal_get_RootObject_1` | `RootObject` | ingen | ingen | |
| `Portal_get_RootTransform_1` | `RootTransform` | ingen | ingen | |

## Networking

Lenkere for alle innholdstyper. C#-typen er `WasmScripting.Networking`. Disse funksjonene hopper over `CheckAccess`. Se [Nettverk](../networking.md) for hvordan meldinger sendes, og hvilke grenser som gjelder.

| Import | C#-API | Merknader |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` eller `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Verten mottar `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Gjesten selv leverer meldingen lokalt ved loopback. Verten legger aldri en melding til den lokale klienten i køen |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Sann hvis køen ville overstige 262144 byte, eller hvis meldingen alene ville overskride grensen på 8128 byte per meldingsgruppe når de 15 bytene med meldingshoder er medregnet |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Antall byte brukt av burstbudsjettet, delt på 32768. Verdien avgrenses ikke |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Plassholder i dette spillbygget. Funksjonen returnerer det rå håndtaket `0` uten å slå opp eieren. Gjesten får dermed en `Player`-innpakning uten en reell spiller, og `GetInstanceOwner() == LocalPlayer.PlayerObject` blir aldri sann. Bruk mønsteret med laveste nettverks-ID under [Nettverk](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Millisekunder |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Returnerer `0` i dette spillbygget |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Gjeldende Unix-tid i millisekunder minus starttiden. I dette bygget tilsvarer det gjeldende Unix-tid |

Innkommende meldinger går gjennom gjesteeksporten `CVR_Networking_OnReceiveMessage`. I skriptet bruker du delegaten `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils

Lenkere for alle innholdstyper. C#-typen er `WasmScripting.WasmUtils`. `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` og `WasmUtils_fn_CrashVM_1` mangler offentlige CCK-stubber i `CVR.CCK.Wasm`. Disse funksjonene kalles bare internt av WASM-modulen i CCK. På vertssiden er de fordelt mellom `WasmScripting.UtilBindings` og `WasmScripting.WasmUtilsBindings`.

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | ingen | ingen | Håndtakets tilgangsområde slik verten ser det |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | ingen | ingen | Eierkonteksten til denne virtuelle maskinen |
| `WasmUtils_fn_IsDestroyed_1` | kjøremiljø | ingen | ingen | Sann hvis det innpakkede objektet er borte. I editoren gjør `ProxyExtensions.IsDestroyed()` den samme sjekken i C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | kjøremiljø | Any | Self (GameObject) | Legger til en `WasmRuntimeBehaviour` og kaller `LateInitialize` med ID-en til skriptkomponenten |
| `WasmUtils_fn_CrashVM_1` | kjøremiljø | ingen | ingen | Merker den virtuelle maskinen som krasjet og kaster et unntak |

`WasmUtils.GetObjectContext()` trenger ingen import fra verten, siden gjesten svarer selv.

## World

Verdenslenkeren. C#-typen er `CVR.World`.

| Import | C#-API | Merknader |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Kaster `NotImplementedException` i dette spillbygget |
| `World_get_Name_1` | `Name` | Kaster `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Kaster `NotImplementedException` |

## WorldSettings

Verdenslenkeren. C#-typen er `CVR.WorldSettings`. Se [Verdensinnstillinger](world-settings.md).

| Import | C#-API | Eier | Tilgangsområde | Kaller |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

Verdenslenkeren. C#-typen er `WasmScripting.WorldPermissions`. Vertsbindingen er `WasmScripting.WorldPermissionsBindings` i både CCK og spillet. Se [Verdenstillatelser](../world-permissions.md).

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Leser de forespurte tillatelsene fra gjesteminnet og kan åpne dialogen for tillatelser |

De innvilgede tillatelsene kommer tilbake gjennom gjesteeksporten `CVR_WorldPermissions_OnWorldPermissionsChanged`. Les dem fra `WorldPermissions.CurrentPermissions`.

## FileStorage

Verdenslenkeren. C#-typen er `WasmScripting.FileStorage`. Alle funksjonene sjekker `(Any, Any)`. Deretter kaster `FileStorageManager` et unntak hvis verdenen mangler `FileStorageApiAllowed`. Se [Fillagring](../file-storage.md).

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

## API-er utenfor CVR-modulen

Noen CVR-relaterte API-er ligger utenfor denne modulen. `CVR.CVRInput` trenger ingen vertsfunksjoner fordi typen leser en struktur som verten skriver til gjesteminnet. Se [CVR-inndata](cvr-input.md). `CVR.CVRCamera` har stubber i CCK, men mangler vertsfunksjoner i dette bygget. Se [CVR-kameraer](cvr-camera.md). `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` og `GameObject.GetComponent*` / `AddComponent` har håndskrevne bindinger i importmodulen `UnityEngine`. Bindingene er implementert i navnerommet `WasmScripting.Bindings.Manual` i `Assembly-CSharp.dll`. Se [Bindingsoversikt](bindings-surface.mdx).

## Kilde

| Code | Rolle |
| --- | --- |
| `WasmScripting` namespace in `Assembly-CSharp.dll` | CCKs kopier av vertsbindingene. |
| The CCK stubs in the `CVR` and `WasmScripting` namespaces (`Assembly-CSharp.dll`) | C#-API-et du kompilerer mot. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Spillets kopier av vertsbindingene. |
| `BindingManager` | Hvilke grupper hver lenker får. |
| `WasmNetworkManager` | Nettverkskøen og grensene for den. |

## Se også

[API-referansen](index.md) beskriver hvordan bindingene er fordelt på lenkerne, og hvordan tilgangskontrollen fungerer. Se også [LocalPlayer.CharacterController](character-controller.md) og [Tillatelser](../permissions.md).
