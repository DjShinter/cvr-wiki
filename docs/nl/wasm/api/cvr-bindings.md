---
title: CVR-hostfuncties
description: Alle imports in de CVR-module voor WASM (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage), met de beschikbaarheid per linker en de toegangscontroles.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

Via de importmodule `CVR` kan je script CVR-specifieke functies aanroepen, van spelers en props opvragen tot berichten versturen en bestanden opslaan. De module bevat 226 handgeschreven hostfuncties met namen als `Player_fn_GetUserId_1`. World, WorldSettings, WorldPermissions en FileStorage hebben alleen bindings voor wereldscripts. De overige bindings zijn beschikbaar voor werelden, props en avatars. De meeste getters slaan `CheckAccess` over. Functies die iets wijzigen controleren de eigenaar en de scope.

De tabellen hieronder gelden voor CCK 4.0.3-Preview.2-WASM (WASM-module 0.0.86) in combinatie met public-scripting 2026-11-28 (build 27001621). De CCK-module importeert elk van de 226 spelfuncties onder dezelfde naam. De module declareert daarnaast 12 `CVRClone_*`-imports die het spel niet definieert. Daardoor compileert `CVR.CVRClone` wel, maar blijft het in alle contexten een stub. Zie [Niet beschikbaar](not-exposed.md#in-the-module-but-not-callable).

## Zo lees je de tabellen

Alle imports staan in de module `CVR`. De namen volgen het patroon `<Type>_fn_<Method>_<n>` of `<Type>_get_<Property>_<n>` (zie [API-naslag](index.md#import-naming)).

De kolom C#-API toont het lid dat je in je code gebruikt. Het komt uit de CCK-stubs in de naamruimten `CVR` en `WasmScripting` (`Assembly-CSharp.dll`). Eigenaar en Scope zijn de maskers die de binding doorgeeft aan `CheckAccess(owner, scope, targetScope)`. ‘Geen’ (in de Engelse tabel `none`) betekent dat de functie `CheckAccess` niet aanroept. Als de binding het scopemasker controleert aan de hand van een referentie die je meegeeft, staat het argument in de cel, bijvoorbeeld `Self (target)`. Onder elke kop staat welke linkers de functies aanbieden. De wereldlinker is er voor wereldscripts. De proplinker is er voor prop- en avatarscripts. Gebruik je een import die alleen via de wereldlinker beschikbaar is toch in een prop- of avatarscript, dan geeft een stub de standaardwaarde terug.

Elke functie geeft een `InvalidOperationException` als je die aanroept buiten de hoofdthread van Unity.

Houd rekening met de beperking voor avatarscripts in de [API-naslag](index.md#world-linker-versus-prop-linker). In deze build is de eigenaarscontext van een avatarscript `None`. Elke functie met een eigenaarsmasker geeft daarom een `WasmAccessDeniedException`, ook met `Any`. Vanuit een avatarscript werken alleen de functies zonder eigenaarsmasker (in de Engelse tabel `none`).

## Player

Beschikbaar via alle linkers. C#-type `CVR.Player`.

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | geen | geen | Bevat ook de lokale speler |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | geen | geen | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Geeft `Guid.Empty` terug tenzij de wereld het recht `AccessUserIdentity` heeft toegekend |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Wereldrechten hebben hier geen invloed op |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | geen | geen | Netwerk-ID van het type `short`, waarmee je netwerkberichten aan een speler adresseert |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | geen | geen | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | geen | geen | Geeft een `AvatarPoint` terug |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | geen | geen | Geeft een `AvatarPoint` terug |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | geen | geen | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | geen | geen | |
| `Player_fn_GetGravity_1` | `GetGravity()` | geen | geen | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Geeft een `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Geeft een `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | geen | geen | Geeft een `CVR.Avatar` terug |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | geen | geen | Geeft `CVR.Prop[]` terug |

Verplaats de lokale speler met [LocalPlayer.CharacterController](character-controller.md) (`TeleportTo`, `SetPosition`, enzovoort). De functies hierboven die met `SetOrigin*` beginnen, geven een uitzondering.

## LocalPlayer

Beschikbaar via alle linkers. C#-type `CVR.LocalPlayer`. De beweging en fysica van de lokale speler zitten in de geneste klasse `LocalPlayer.CharacterController`. Zie [LocalPlayer.CharacterController](character-controller.md).

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | geen | geen | `Player`-referentie voor je eigen speler |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | geen | geen | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | geen | geen | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Verbergt het hoofd van de lokale avatar voor die camera. De camera moet binnen je content staan |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Zet je een ouder script over, houd er dan rekening mee dat functies als `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` en `IgnoreCollision` van `LocalPlayer` zijn verwijderd. Je vindt hun vervangers in `LocalPlayer.CharacterController`.

## Avatar

Beschikbaar via alle linkers. C#-type `CVR.Avatar`.

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | geen | geen | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | geen | geen | De avatar waarop dit script draait. Geeft buiten een avatar `null` terug |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | geen | geen | |
| `Avatar_fn_GetName_1` | `GetName()` | geen | geen | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | geen | geen | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | geen | geen | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | geen | geen | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Vanuit een wereldscript of propscript kun je dit op elke avatar instellen |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | geen | geen | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

Beschikbaar via alle linkers. C#-type `CVR.AvatarPoint`, de retourwaarde van `Player.GetViewPoint()` en `GetVoicePoint()`. Deze functies roepen `CheckAccess` niet aan.

| Import | C#-API |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (wereldruimte) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (wereldruimte) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

Dit zijn de signaturen uit de CCK-module.

| C#-API | Retourwaarde | Wat het spel teruggeeft |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | De referentietransform, of `null` als de avatar er geen heeft (zie hieronder) |
| `Vector3 GetPointPosition()` | positie in wereldruimte | De positie van de referentietransform, of anders die van het reservepunt |
| `Vector3 GetLocalPointPosition()` | positie in lokale ruimte | Ten opzichte van de bone van het hoofd (kijkpunt) of de bovenliggende bone van het stempunt |
| `Vector3 GetRelativePointPosition()` | `Vector3` | De positie van het punt min de positie van het hoofdobject van de avatar |
| `Quaternion GetPointRotation()` | rotatie in wereldruimte | |
| `Quaternion GetLocalPointRotation()` | rotatie in lokale ruimte | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | De rotatie van het punt ten opzichte van de rotatie van het hoofdobject van de avatar |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | richtingen in wereldruimte | De assen van de referentietransform, of anders die van het reservepunt |

`ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` en `AvatarHeadPoint` in `Assembly-CSharp.dll` maken deze punten aan. Bij het laden van een avatar plaatst het spel de referentietransform voor het kijkpunt onder de bone van het hoofd. Voor het stempunt gebruikt het de bovenliggende bone die in de avatarinstellingen is gekozen. Het spel plaatst de transform op het kijkpunt of stempunt en draait hem zodat hij dezelfde kant op wijst als de avatar in rust. Het kijkpunt beweegt en draait mee met de bone van het hoofd, ook als die omhoog of omlaag kantelt. Gebruik `Camera.main` als je precies langs het richtkruis wilt mikken. Zie [CVR-camera’s](cvr-camera.md#the-players-view-cameramain).

Bij een avatar die niet humanoïde is of zolang het punt als verborgen is gemarkeerd, vallen alle getters terug op een punt 1,6 m boven het spelerobject. Het punt neemt de rotatie van het spelerobject over, waardoor de vector die naar voren wijst niet omhoog of omlaag kantelt. In de huidige build zet het spel de vlag voor verborgen punten nergens aan. De referentietransform en de reservetransform horen bij GameObjects met de tag `ABI_INTERNAL_OBJECT`. De referenties krijgen de scope `ExternalContent`. Je hebt daarmee alleen leestoegang tot die transforms.

## Prop

Beschikbaar via alle linkers. Het C#-type `CVR.Prop` is een wrapper voor een `CVRSpawnable`.

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | geen | geen | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | geen | geen | De prop waarop dit script draait. Geeft buiten een prop `null` terug |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | geen | geen | |
| `Prop_fn_GetName_1` | `GetName()` | geen | geen | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | geen | geen | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | geen | geen | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | geen | geen | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Roept `CVRSpawnable.Delete()` aan. Werkt vanuit werelden en vanuit een propscript op de client van de speler die de prop heeft gespawnd |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | geen | geen | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

Ook met ‘Any (target)’ wordt een referentie met scope `None` geweigerd. Dat geldt bijvoorbeeld voor een prefab-asset.

## Portal

Beschikbaar via alle linkers. C#-type `CVR.Portal`.

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | geen | geen | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | geen | geen | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | De aanroep heeft geen effect als het portaal niet meer geldig is |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | geen | geen | |
| `Portal_get_Spawner_1` | `Spawner` | geen | geen | |
| `Portal_get_RootObject_1` | `RootObject` | geen | geen | |
| `Portal_get_RootTransform_1` | `RootTransform` | geen | geen | |

## Networking

Beschikbaar via alle linkers. C#-type `WasmScripting.Networking`. Deze functies roepen `CheckAccess` niet aan. Zie [Netwerkcommunicatie](../networking.md) voor het gedrag van berichten en de geldende limieten.

| Import | C#-API | Opmerkingen |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` of `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | De host ontvangt `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. De gastmodule handelt loopback af. De host zet zelf geen berichten voor de lokale client in de wachtrij |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Geeft true terug als de wachtrij groter zou worden dan 262144 bytes of als het bericht op zichzelf, inclusief 15 bytes aan headers, boven de batchlimiet van 8128 bytes uitkomt |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Het huidige gebruik van het burstbudget gedeeld door 32768, zonder begrenzing van de uitkomst |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Tijdelijke implementatie in de huidige build. De functie geeft de ruwe handle `0` terug zonder de eigenaar op te zoeken. De gastmodule krijgt een `Player`-wrapper die niet naar een echte speler verwijst. Daardoor is `GetInstanceOwner() == LocalPlayer.PlayerObject` nooit waar. Gebruik het patroon op basis van het laagste netwerk-ID uit [Netwerkcommunicatie](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Milliseconden |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Geeft `0` terug in deze build |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | De huidige Unix-tijd in milliseconden min de starttijd. In deze build komt dat neer op de huidige Unix-tijd |

Je script ontvangt berichten via de gastexport `CVR_Networking_OnReceiveMessage`. In je script gebruik je daarvoor de delegate `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils

Beschikbaar via alle linkers. C#-type `WasmScripting.WasmUtils`. `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` en `WasmUtils_fn_CrashVM_1` hebben geen publieke CCK-stub in `CVR.CCK.Wasm`. De WASM-module van de CCK roept ze intern aan. Aan de hostkant zijn deze functies verdeeld over `WasmScripting.UtilBindings` en `WasmScripting.WasmUtilsBindings`.

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | geen | geen | De scope die de host aan de referentie toekent |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | geen | geen | De eigenaarscontext van deze VM |
| `WasmUtils_fn_IsDestroyed_1` | runtime | geen | geen | Geeft true terug als het object achter de wrapper niet meer bestaat. In de editor voert `ProxyExtensions.IsDestroyed()` dezelfde controle uit in C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | runtime | Any | Self (GameObject) | Voegt een `WasmRuntimeBehaviour` toe en roept `LateInitialize` aan met het ID van die behaviour |
| `WasmUtils_fn_CrashVM_1` | runtime | geen | geen | Markeert de VM als gecrasht en werpt een uitzondering op |

`WasmUtils.GetObjectContext()` heeft geen hostimport, want de gastmodule handelt de aanroep zelf af.

## World

Alleen beschikbaar via de wereldlinker. C#-type `CVR.World`.

| Import | C#-API | Opmerkingen |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Geeft een `NotImplementedException` in deze build |
| `World_get_Name_1` | `Name` | Geeft een `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Geeft een `NotImplementedException` |

## WorldSettings

Alleen beschikbaar via de wereldlinker. C#-type `CVR.WorldSettings`. Zie [Wereldinstellingen](world-settings.md).

| Import | C#-API | Eigenaar | Scope | Aanroep |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

Alleen beschikbaar via de wereldlinker. C#-type `WasmScripting.WorldPermissions`. In de CCK én in het spel heet de hostbinding `WasmScripting.WorldPermissionsBindings`. Zie [Wereldrechten](../world-permissions.md).

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Leest de aangevraagde rechten uit het gastgeheugen en kan een venster openen om toestemming te vragen |

De toegekende rechten komen terug via de gastexport `CVR_WorldPermissions_OnWorldPermissionsChanged`. Je leest ze uit via `WorldPermissions.CurrentPermissions`.

## FileStorage

Alleen beschikbaar via de wereldlinker. C#-type `WasmScripting.FileStorage`. Elke functie controleert `(Any, Any)`. Daarna geeft `FileStorageManager` een uitzondering als de wereld het recht `FileStorageApiAllowed` niet heeft. Zie [Bestandsopslag](../file-storage.md).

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

## Buiten de CVR-module

Een paar CVR-API’s staan buiten deze module. `CVR.CVRInput` heeft geen hostfuncties. Het leest een struct die de host naar het gastgeheugen schrijft (zie [CVR-invoer](cvr-input.md)). `CVR.CVRCamera` heeft stubs in de CCK en in deze build geen hostfuncties (zie [CVR-camera’s](cvr-camera.md)). `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` en `GameObject.GetComponent*` / `AddComponent` zijn handgeschreven bindings in de importmodule `UnityEngine`. Ze zijn geïmplementeerd in de naamruimte `WasmScripting.Bindings.Manual` in `Assembly-CSharp.dll`. Zie [Beschikbare bindings](bindings-surface.mdx).

## Broncode

| Code | Rol |
| --- | --- |
| De naamruimte `WasmScripting` in `Assembly-CSharp.dll` | De versies van de hostbindings in de CCK. |
| De CCK-stubs in de naamruimten `CVR` en `WasmScripting` (`Assembly-CSharp.dll`) | De C#-API waartegen je compileert. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | De versies van de hostbindings in het spel. |
| `BindingManager` | Bepaalt welke groepen elke linker aanbiedt. |
| `WasmNetworkManager` | Beheert de wachtrij en limieten voor netwerkberichten. |

## Zie ook

De [API-naslag](index.md) beschrijft welke bindings elke linker aanbiedt en hoe de toegangscontrole werkt. Zie ook [LocalPlayer.CharacterController](character-controller.md) en [Rechten](../permissions.md).
