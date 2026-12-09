---
title: Vertsfunksjoner i CVR
description: "Alle importene i WASM-modulen CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage) med oversikt over hvilke lenkere som har bindingene, og hvilke tilgangskrav som gjelder."
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

Alle funksjoner som er spesifikke for CVR, fra håndtering av spillere og propper til nettverk og fillagring, går gjennom importmodulen `CVR`. Modulen inneholder 226 håndskrevne vertsfunksjoner med navn som `Player_fn_GetUserId_1`. Bare verdensskript har bindinger for World, WorldSettings, WorldPermissions og FileStorage, mens de øvrige funksjonene har bindinger for både verdener, propper og avatarer. De fleste lesemetodene kjører uten `CheckAccess`, mens metodene som endrer tilstanden, kontrollerer både eier og tilgangsområde.

Tabellene gjelder CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) sammen med spillbuilden public-scripting fra 2026-12-08 (build 27217775), den stabile utgaven 2026.4.0 med skriptstøtte. CCK-modulen importerer alle de 226 funksjonene under de samme navnene som i spillet. Den deklarerer i tillegg 12 `CVRClone_*`-importer som spillet mangler. Kode som bruker `CVR.CVRClone`, kan dermed kompileres, men får bare en stub uansett skripttype. Se [API-er som ikke er tilgjengelige](not-exposed.md#in-the-module-but-not-callable).

## Importnavn og tabellforklaring [#conventions]

Importene i modulen `CVR` følger navnemønstrene `<Type>_fn_<Method>_<n>` og `<Type>_get_<Property>_<n>`, som er beskrevet i [API-referansen](index.md#import-naming).

Kolonnen C#-API viser medlemmet du bruker i koden, slik CCK-stubbene deklarerer det i navnerommene `CVR` og `WasmScripting` i `Assembly-CSharp.dll`. Kolonnene Eier og Tilgangsområde viser maskene som funksjonen sender til `CheckAccess(owner, scope, targetScope)`. Verdien `none` står som «ingen» i tabellene og betyr at funksjonen kjører uten å kalle `CheckAccess`. Når funksjonen kontrollerer tilgangsområdet mot et håndtak den får som argument, står argumentet i cellen, for eksempel `Self (target)`.

For hver type står det hvilke lenkere som har bindingene. «Begge lenkerne» viser til verdenslenkeren og proplenkeren, der proplenkeren dekker både propper og avatarer. «Bare verdenslenkeren» betyr at bindingene bare gjelder verdensskript. Kaller et propskript eller avatarskript en import som bare verdenslenkeren har, returnerer en stub standardverdien.

Alle funksjonene kaster dessuten `InvalidOperationException` ved kall utenfor hovedtråden i Unity.

I denne spillbuilden har avatarskript en egen begrensning som er beskrevet i [API-referansen](index.md#world-linker-versus-prop-linker). Eierkonteksten deres er `None`, så alle kall med eiermaske kaster `WasmAccessDeniedException` når de kommer fra et avatarskript, også med masken `Any`. For avatarskript fungerer bare radene merket `none` (ingen).

## Player [#player]

Begge lenkerne har bindinger for C#-typen `CVR.Player`.

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | ingen | ingen | Resultatet omfatter også den lokale spilleren |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | ingen | ingen | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Returnerer `Guid.Empty` med mindre verdenen har fått tillatelsen `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Uavhengig av verdenstillatelser |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | ingen | ingen | Nettverks-ID av typen `short` som angir mottakeren av nettverksmeldinger |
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

Når du skal flytte den lokale spilleren, bruker du en metode fra [LocalPlayer.CharacterController](character-controller.md), som `TeleportTo` eller `SetPosition`, siden funksjonene med navn på formen `SetOrigin*` kaster et unntak.

## LocalPlayer [#localplayer]

Begge lenkerne har bindinger for C#-typen `CVR.LocalPlayer`. API-et for den lokale spillerens bevegelse og fysikk ligger i den nøstede klassen `LocalPlayer.CharacterController`, som er beskrevet på siden om [LocalPlayer.CharacterController](character-controller.md).

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | ingen | ingen | `Player`-håndtaket til den lokale spilleren |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | ingen | ingen | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | ingen | ingen | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (kamera) | Skjuler hodet på den lokale avataren i bildet fra det angitte kameraet. Kameraet må ligge i skriptets eget innhold |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Når du oppdaterer et eldre skript, må du erstatte kall som `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` og `IgnoreCollision`. De gamle funksjonene er fjernet fra `LocalPlayer`, og erstatningene ligger i `LocalPlayer.CharacterController`.

## Avatar [#avatar]

Begge lenkerne har bindinger for C#-typen `CVR.Avatar`.

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | ingen | ingen | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | ingen | ingen | Returnerer avataren som skriptet er knyttet til, eller `null` hvis skriptet kjører utenfor en avatar |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | ingen | ingen | |
| `Avatar_fn_GetName_1` | `GetName()` | ingen | ingen | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | ingen | ingen | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | ingen | ingen | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | ingen | ingen | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Verdensskript og propskript kan sette verdien på en hvilken som helst avatar, uavhengig av tilgangsområde |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | ingen | ingen | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint [#avatarpoint]

Begge lenkerne har bindinger for C#-typen `CVR.AvatarPoint`, som `Player.GetViewPoint()` og `GetVoicePoint()` returnerer. Ingen av funksjonene nedenfor kaller `CheckAccess`.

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

Tabellen viser signaturene fra CCK-modulen og returverdiene fra spillet.

| C#-API | Returverdi | Merknader |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Avatarens referansetransform hvis den finnes, ellers `null` (se nedenfor) |
| `Vector3 GetPointPosition()` | posisjon i verdenskoordinater | Posisjonen til referansetransformen hvis den finnes, ellers posisjonen til reservepunktet |
| `Vector3 GetLocalPointPosition()` | posisjon i lokale koordinater | Synspunktet i forhold til hodebeinet, eller stemmepunktet i forhold til beinet valgt i Voice Parent |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Punktets posisjon med posisjonen til avatarens rotobjekt trukket fra |
| `Quaternion GetPointRotation()` | rotasjon i verdenskoordinater | |
| `Quaternion GetLocalPointRotation()` | rotasjon i lokale koordinater | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Punktets rotasjon i forhold til rotasjonen til avatarens rotobjekt |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | retninger i verdenskoordinater | Aksene til referansetransformen hvis den finnes, ellers aksene til reservepunktet |

`ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` og `AvatarHeadPoint` i `Assembly-CSharp.dll` oppretter punktene når spillet laster inn avataren. I hierarkiet ligger referansetransformen for synspunktet rett under hodebeinet, mens den for stemmepunktet ligger rett under beinet som er valgt i avatarens Voice Parent-felt. Spillet plasserer de to referansetransformene ved hvert sitt punkt og roterer dem slik at de peker samme vei som avataren i hvilepositur. Synspunktet følger derfor både hodebeinets bevegelser og rotasjon, også når beinet vipper opp eller ned. Kameraet er uavhengig av synspunktet, så bruk `Camera.main` når sikteretningen må samsvare nøyaktig med trådkorset. Se [CVR-kameraer](cvr-camera.md#the-players-view-cameramain).

Hvis avataren ikke er humanoid eller punktet er merket som skjult, bruker alle lesemetodene et reservepunkt 1,6 m over spillerobjektet. Reservepunktet har samme rotasjon som spillerobjektet, så framovervektoren peker vannrett. Ingenting i denne spillbuilden setter flagget som skjuler punktet. Både referansetransformene og reservetransformene er spillobjekter med taggen `ABI_INTERNAL_OBJECT`. Håndtakene får tilgangsområdet `ExternalContent`, som gir lesetilgang uten rett til å flytte objektene.

## Prop [#prop]

Begge lenkerne har bindinger for C#-typen `CVR.Prop`, som er en innpakning rundt en `CVRSpawnable`.

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | ingen | ingen | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | ingen | ingen | Returnerer proppen som skriptet er knyttet til, eller `null` hvis skriptet kjører utenfor en prop |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | ingen | ingen | |
| `Prop_fn_GetName_1` | `GetName()` | ingen | ingen | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | ingen | ingen | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | ingen | ingen | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | ingen | ingen | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (mål) | Kaller `CVRSpawnable.Delete()` og kan brukes fra verdensskript eller fra propskript på klienten til spilleren som satte ut proppen |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (mål) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | ingen | ingen | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (mål) | |

Selv med «Any (mål)» avviser tilgangskontrollen håndtak med tilgangsområdet `None`, som gjelder prefabressurser.

## Portal [#portal]

Begge lenkerne har bindinger for C#-typen `CVR.Portal`.

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | ingen | ingen | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | ingen | ingen | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (mål) | Spillet ignorerer kallet hvis portalen ikke lenger er gyldig |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (mål) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | ingen | ingen | |
| `Portal_get_Spawner_1` | `Spawner` | ingen | ingen | |
| `Portal_get_RootObject_1` | `RootObject` | ingen | ingen | |
| `Portal_get_RootTransform_1` | `RootTransform` | ingen | ingen | |

## Networking [#networking]

Begge lenkerne har bindinger for C#-typen `WasmScripting.Networking`, og ingen av funksjonene kaller `CheckAccess`. Meldingsflyten og grensene for sending er beskrevet under [Nettverk](../networking.md).

| Import | C#-API | Merknader |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` eller `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Verten mottar `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Hvis avsenderen skal få sin egen melding tilbake, håndterer gjesten det selv, siden verten aldri legger meldinger til den lokale klienten i kø |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Returnerer sann hvis køen ville passere 262144 byte, eller hvis meldingen alene ville overstige grensen på 8128 byte per pulje når de 15 bytene til meldingshodene regnes med |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Antall byte som for øyeblikket belaster budsjettet for sendetopper, delt på 32768. Resultatet avgrenses ikke |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Bare en plassholder i denne spillbuilden. Metoden returnerer det rå håndtaket `0` uten å slå opp eieren. Dermed får gjesten en `Player`-innpakning som ikke viser til noen spiller, og `GetInstanceOwner() == LocalPlayer.PlayerObject` gir alltid usann. Bruk mønsteret med laveste nettverks-ID som er beskrevet under [Nettverk](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Målt i millisekunder |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Gir alltid `0` i denne spillbuilden |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Gjeldende Unix-tid i millisekunder minus starttiden. Siden starttiden er null i denne spillbuilden, får du i praksis bare gjeldende Unix-tid |

Meldinger kommer inn via gjesteeksporten `CVR_Networking_OnReceiveMessage`, som er tilgjengelig i skriptet som delegaten `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils [#wasmutils]

Begge lenkerne har bindinger for C#-typen `WasmScripting.WasmUtils`. Funksjonene `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` og `WasmUtils_fn_CrashVM_1` har ingen offentlige CCK-stubber i `CVR.CCK.Wasm`, og bare WASM-modulen i CCK kaller dem internt. På vertssiden ligger funksjonene fordelt mellom `WasmScripting.UtilBindings` og `WasmScripting.WasmUtilsBindings`.

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | ingen | ingen | Tilgangsområdet håndtaket har hos verten |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | ingen | ingen | Eierkonteksten til den virtuelle maskinen som kjører skriptet |
| `WasmUtils_fn_IsDestroyed_1` | kjøremiljø | ingen | ingen | Returnerer sann hvis det innpakkede objektet ikke lenger finnes. I Unity-editoren gjør `ProxyExtensions.IsDestroyed()` den samme kontrollen i C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | kjøremiljø | Any | Self (GameObject) | Legger til en `WasmRuntimeBehaviour` og sender ID-en til skriptkomponenten i kallet til `LateInitialize` |
| `WasmUtils_fn_CrashVM_1` | kjøremiljø | ingen | ingen | Registrerer at den virtuelle maskinen har krasjet, og kaster et unntak |

Gjesten håndterer `WasmUtils.GetObjectContext()` selv, så metoden trenger ingen vertsimport.

## World [#world]

Bare verdenslenkeren har bindinger for C#-typen `CVR.World`.

| Import | C#-API | Merknader |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Kaster `NotImplementedException` i denne spillbuilden |
| `World_get_Name_1` | `Name` | Kaster `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Kaster `NotImplementedException` |

## WorldSettings [#worldsettings]

Bare verdenslenkeren har bindinger for C#-typen `CVR.WorldSettings`, som er beskrevet under [Verdensinnstillinger](world-settings.md).

| Import | C#-API | Eier | Tilgangsområde | Kaller |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

Bare verdenslenkeren har bindinger for C#-typen `WasmScripting.WorldPermissions`. Både CCK og spillet bruker `WasmScripting.WorldPermissionsBindings` som vertsbinding. Tillatelsene er beskrevet under [Verdenstillatelser](../world-permissions.md).

| Import | C#-API | Eier | Tilgangsområde | Merknader |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Leser fra gjesteminnet hvilke tillatelser skriptet ber om, og kan åpne en dialog for å be om dem |

Tillatelsene som gis, kommer tilbake via gjesteeksporten `CVR_WorldPermissions_OnWorldPermissionsChanged`. Skriptet leser dem fra `WorldPermissions.CurrentPermissions`.

## FileStorage [#filestorage]

Bare verdenslenkeren har bindinger for C#-typen `WasmScripting.FileStorage`. Alle funksjonene kontrollerer tilgangen med `(Any, Any)`, og deretter kaster `FileStorageManager` et unntak hvis verdenen mangler tillatelsen `FileStorageApiAllowed`. Se [Fillagring](../file-storage.md) for detaljer.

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

## API-er utenfor CVR-modulen [#not-in-the-cvr-module]

Enkelte API-er for CVR ligger utenfor modulen. `CVR.CVRInput` leser en struktur som verten skriver til gjesteminnet, og trenger derfor ingen vertsfunksjoner. Du finner detaljene under [CVR-inndata](cvr-input.md). For `CVR.CVRCamera` leverer CCK stubber, men spillbuilden mangler vertsfunksjonene, som beskrevet under [CVR-kameraer](cvr-camera.md).

`Debug.Log*`, `Object.Destroy`, `Object.Instantiate`, `GameObject.GetComponent*` og `AddComponent` har håndskrevne bindinger i importmodulen `UnityEngine`. Koden for bindingene ligger i navnerommet `WasmScripting.Bindings.Manual` i `Assembly-CSharp.dll`. Du finner dem i [bindingsoversikten](bindings-surface.mdx).

## Kilde [#source]

| Kode | Rolle |
| --- | --- |
| Navnerommet `WasmScripting` i `Assembly-CSharp.dll` | CCKs kopier av vertsbindingene |
| CCK-stubbene i navnerommene `CVR` og `WasmScripting` (`Assembly-CSharp.dll`) | C#-API for kompilering av skript |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Vertsbindingene slik de ligger i spillet |
| `BindingManager` | Fordeler gruppene med bindinger mellom lenkerne |
| `WasmNetworkManager` | Håndterer nettverkskøen og grensene for den |

## Relaterte sider [#related]

I [API-referansen](index.md) finner du en beskrivelse av hvordan lenkerne fordeler bindingene og hvordan tilgangskontrollen fungerer. Se også [LocalPlayer.CharacterController](character-controller.md) og [Tillatelser](../permissions.md).
