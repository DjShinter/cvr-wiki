---
title: CVR-hostfuncties
description: Overzicht van de imports in de CVR-module voor WASM (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage), de linkers die ze aanbieden en de bijbehorende toegangscontroles.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

Alle functies die WASM-scripts specifiek voor ChilloutVR kunnen aanroepen, lopen via de importmodule `CVR`. Dat geldt zowel voor het opvragen van spelers en props als voor netwerkcommunicatie en bestandsopslag. De module bevat 226 handgeschreven hostfuncties met namen als `Player_fn_GetUserId_1`. World, WorldSettings, WorldPermissions en FileStorage zijn uitsluitend beschikbaar voor wereldscripts. De overige bindings zijn beschikbaar voor wereld-, prop- en avatarscripts. De meeste getters slaan `CheckAccess` over, terwijl functies die de toestand wijzigen de eigenaarscontext en de scope controleren.

Dit overzicht geldt voor CCK 4.0.3-Preview.2-WASM (WASM-module 0.0.86) in combinatie met de spelbuild op public-scripting van 2026-12-08 (build 27217775), de stabiele release 2026.4.0 met scripting. De CCK-module importeert alle 226 functies onder dezelfde naam als in het spel. De module declareert bovendien 12 `CVRClone_*`-imports zonder implementatie in het spel. Aanroepen van `CVR.CVRClone` compileren daardoor, maar komen in elke context uit bij een stub. Zie [Niet beschikbaar](not-exposed.md#in-the-module-but-not-callable).

## Naamgeving en tabelconventies [#conventions]

De module `CVR` bevat alle imports uit dit overzicht. Hun namen volgen het patroon `<Type>_fn_<Method>_<n>` of `<Type>_get_<Property>_<n>`. De naamgeving staat beschreven in de [API-naslag](index.md#import-naming).

De kolom C#-API toont het API-element zoals het in een script verschijnt. De declaraties komen uit de CCK-stubs in de naamruimten `CVR` en `WasmScripting` (`Assembly-CSharp.dll`). In de kolommen Eigenaar en Scope staan de maskers die de binding doorgeeft aan `CheckAccess(owner, scope, targetScope)`. Bij ‘geen’ (in het Engels `none`) slaat de functie de aanroep van `CheckAccess` over. Als de binding de scope van een meegegeven referentie aan het scopemasker toetst, staat het betreffende argument in de cel, zoals bij `Self (target)`. Onder elke kop staat of de functies alleen via de wereldlinker voor wereldscripts beschikbaar zijn of ook via de proplinker voor prop- en avatarscripts. Roept een prop- of avatarscript een import aan die alleen via de wereldlinker beschikbaar is, dan geeft een stub een standaardwaarde terug.

Een aanroep buiten de hoofdthread van Unity leidt bij elk van deze functies tot een `InvalidOperationException`.

Voor alle tabellen geldt de beperking voor avatarscripts uit de [API-naslag](index.md#world-linker-versus-prop-linker). In deze build heeft een avatarscript `None` als eigenaarscontext, waardoor een aanroep van een functie met een eigenaarsmasker leidt tot een `WasmAccessDeniedException`, zelfs bij `Any`. Voor avatarscripts werken alleen de functies met de aanduiding ‘geen’ (in het Engels `none`).

## Player [#player]

Het C#-type `CVR.Player` is beschikbaar via beide linkers.

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | geen | geen | De lijst omvat ook de lokale speler |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | geen | geen | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Geeft `Guid.Empty` terug zolang de wereld het recht `AccessUserIdentity` niet heeft toegekend |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Werkt ongeacht de wereldrechten |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | geen | geen | Netwerk-ID van het type `short`, waarmee een script netwerkberichten aan de speler adresseert |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | geen | geen | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | geen | geen | Geeft het kijkpunt terug als `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | geen | geen | Geeft het stempunt terug als `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | geen | geen | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | geen | geen | |
| `Player_fn_GetGravity_1` | `GetGravity()` | geen | geen | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Een aanroep leidt tot een `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Een aanroep leidt tot een `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | geen | geen | Geeft de gedragen avatar terug als `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | geen | geen | Geeft de gespawnde props terug als `CVR.Prop[]` |

Gebruik [LocalPlayer.CharacterController](character-controller.md) om de lokale speler te verplaatsen, bijvoorbeeld met `TeleportTo` of `SetPosition`. De bovenstaande functies met `SetOrigin*` leiden bij een aanroep tot een uitzondering.

## LocalPlayer [#localplayer]

Het C#-type `CVR.LocalPlayer` is beschikbaar via beide linkers. De geneste klasse `LocalPlayer.CharacterController` regelt de beweging en fysica van de lokale speler. De bindings daarvoor staan op de afzonderlijke pagina [LocalPlayer.CharacterController](character-controller.md).

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | geen | geen | `Player`-referentie naar de lokale speler |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | geen | geen | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | geen | geen | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Verbergt het hoofd van de lokale avatar voor de opgegeven camera, die tot dezelfde content als het script moet behoren |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Vervang bij het overzetten van oudere scripts aanroepen zoals `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` en `IgnoreCollision`, die uit `LocalPlayer` zijn verwijderd. De vervangende functies staan in `LocalPlayer.CharacterController`.

## Avatar [#avatar]

Het C#-type `CVR.Avatar` is beschikbaar via beide linkers.

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | geen | geen | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | geen | geen | Geeft de avatar terug waarop het script draait, of `null` bij een aanroep buiten een avatar |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | geen | geen | |
| `Avatar_fn_GetName_1` | `GetName()` | geen | geen | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | geen | geen | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | geen | geen | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | geen | geen | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Een wereld- of propscript kan ongeacht de scope de uitgesloten botsingslagen van elke avatar instellen |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | geen | geen | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint [#avatarpoint]

Het C#-type `CVR.AvatarPoint` is beschikbaar via beide linkers en is het retourtype van `Player.GetViewPoint()` en `GetVoicePoint()`. Geen van de onderstaande functies roept `CheckAccess` aan.

| Import | C#-API |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (wereldcoördinatenstelsel) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (wereldcoördinatenstelsel) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

De onderstaande signaturen komen uit de CCK-module.

| C#-API | Retourwaarde | Betekenis in het spel |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | De referentietransform van de avatar, of `null` als die ontbreekt (zie hieronder) |
| `Vector3 GetPointPosition()` | Positie in het wereldcoördinatenstelsel | De positie van de referentietransform of, als die ontbreekt, die van het reservepunt |
| `Vector3 GetLocalPointPosition()` | Positie in het lokale coördinatenstelsel | Ten opzichte van de bone van het hoofd voor het kijkpunt, of ten opzichte van de bovenliggende bone voor het stempunt |
| `Vector3 GetRelativePointPosition()` | `Vector3` | De positie van het punt verminderd met de positie van het hoofdobject van de avatar |
| `Quaternion GetPointRotation()` | Rotatie in het wereldcoördinatenstelsel | |
| `Quaternion GetLocalPointRotation()` | Rotatie in het lokale coördinatenstelsel | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Rotatie van het punt ten opzichte van die van het hoofdobject van de avatar |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Richtingen in het wereldcoördinatenstelsel | De assen van de referentietransform of, als die ontbreekt, die van het reservepunt |

Het spel maakt de punten aan met `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` en `AvatarHeadPoint` in `Assembly-CSharp.dll`. Bij het laden van een avatar maakt het voor het kijkpunt een referentietransform aan onder de bone van het hoofd. Voor het stempunt komt de referentietransform onder de bone die in de avatarinstelling Voice Parent is gekozen. Het spel plaatst de transform op de positie van het kijkpunt of stempunt en stemt de voorwaartse richting af op die van de avatar in rust. Daardoor volgt het kijkpunt de positie en rotatie van de bone van het hoofd, ook voor zover die omhoog of omlaag kantelt. Voor een straal die exact langs het richtkruis loopt, is de richting van de camera bepalend. Gebruik daarvoor `Camera.main`. Zie [CVR-camera’s](cvr-camera.md#the-players-view-cameramain).

Als de avatar niet humanoïde is of het punt als verborgen is gemarkeerd, gebruiken alle getters een reservepunt op 1,6 m boven het spelerobject. In deze build blijft de vlag voor een verborgen punt altijd uit. Het reservepunt neemt de rotatie van het spelerobject over, waardoor de voorwaartse vector horizontaal blijft. De referentietransform en de transform van het reservepunt horen bij GameObjects met de tag `ABI_INTERNAL_OBJECT`. Hun referenties krijgen de scope `ExternalContent`, die scripts uitsluitend leestoegang geeft tot de transforms.

## Prop [#prop]

Het C#-type `CVR.Prop` is via beide linkers beschikbaar als wrapper voor een `CVRSpawnable`.

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | geen | geen | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | geen | geen | Geeft de prop terug waarop het script draait, of `null` bij een aanroep buiten een prop |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | geen | geen | |
| `Prop_fn_GetName_1` | `GetName()` | geen | geen | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | geen | geen | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | geen | geen | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | geen | geen | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Roept `CVRSpawnable.Delete()` aan vanuit een wereldscript of vanuit een propscript op de client van de speler die de prop heeft gespawnd |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | geen | geen | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

Ook bij ‘Any (target)’ weigert de toegangscontrole een referentie met scope `None`, zoals een verwijzing naar een prefab-asset.

## Portal [#portal]

Het C#-type `CVR.Portal` is beschikbaar via beide linkers.

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | geen | geen | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | geen | geen | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Het spel negeert de aanroep zodra het portaal ongeldig is |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | geen | geen | |
| `Portal_get_Spawner_1` | `Spawner` | geen | geen | |
| `Portal_get_RootObject_1` | `RootObject` | geen | geen | |
| `Portal_get_RootTransform_1` | `RootTransform` | geen | geen | |

## Networking [#networking]

Het C#-type `WasmScripting.Networking` is beschikbaar via beide linkers. Geen van de functies roept `CheckAccess` aan. Hoe het spel netwerkberichten verwerkt en welke budgetten het hanteert, staat bij [Netwerkcommunicatie](../networking.md).

| Import | C#-API | Opmerkingen |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` of `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | De host ontvangt `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. De gastmodule handelt loopback af, dus berichten voor de lokale client komen nooit in de wachtrij van de host |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Geeft true terug als de wachtrij door het bericht boven 262144 bytes zou uitkomen of als het bericht alleen al, inclusief 15 bytes aan headers, de bundellimiet van 8128 bytes overschrijdt |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | De functie deelt het gebruikte deel van het burstbudget door 32768 en begrenst de uitkomst niet |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | In deze build is dit een voorlopige functie die de ruwe handle `0` teruggeeft zonder de eigenaar op te zoeken. De gastmodule ontvangt dus een `Player`-wrapper zonder bijbehorende speler, waardoor `GetInstanceOwner() == LocalPlayer.PlayerObject` nooit waar is. Gebruik het patroon met het laagste netwerk-ID uit [Netwerkcommunicatie](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Milliseconden |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | In deze build is de retourwaarde `0` |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | De functie trekt de starttijd af van de huidige Unix-tijd in milliseconden. In deze build is de uitkomst dus gelijk aan de huidige Unix-tijd |

Berichten komen binnen via de gastexport `CVR_Networking_OnReceiveMessage` en zijn in het script beschikbaar via de delegate `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils [#wasmutils]

Het C#-type `WasmScripting.WasmUtils` is beschikbaar via beide linkers. Voor `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` en `WasmUtils_fn_CrashVM_1` bevat `CVR.CCK.Wasm` geen publieke CCK-stubs. Alleen de WASM-module van de CCK roept deze functies intern aan. De host verdeelt de functies over `WasmScripting.UtilBindings` en `WasmScripting.WasmUtilsBindings`.

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | geen | geen | De scope van de referentie volgens de host |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | geen | geen | Geeft de eigenaarscontext van deze VM terug |
| `WasmUtils_fn_IsDestroyed_1` | runtime | geen | geen | Geeft true terug zodra het object waarnaar de wrapper verwijst niet meer bestaat. In de editor controleert `ProxyExtensions.IsDestroyed()` dit op dezelfde manier in C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | runtime | Any | Self (GameObject) | Voegt een `WasmRuntimeBehaviour` toe en roept `LateInitialize` aan met het ID van die scriptinstantie |
| `WasmUtils_fn_CrashVM_1` | runtime | geen | geen | Markeert de VM als gecrasht, waarna de aanroep tot een uitzondering leidt |

Voor `WasmUtils.GetObjectContext()` handelt de gastmodule de aanroep volledig zelf af, zonder hostimport.

## World [#world]

Het C#-type `CVR.World` is uitsluitend beschikbaar via de wereldlinker.

| Import | C#-API | Opmerkingen |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Een aanroep leidt in deze build tot een `NotImplementedException` |
| `World_get_Name_1` | `Name` | Uitlezen leidt tot een `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Uitlezen leidt tot een `NotImplementedException` |

## WorldSettings [#worldsettings]

Het C#-type `CVR.WorldSettings` is uitsluitend beschikbaar via de wereldlinker. De functies staan beschreven bij [Wereldinstellingen](world-settings.md).

| Import | C#-API | Eigenaar | Scope | Aangeroepen functie |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

Het C#-type `WasmScripting.WorldPermissions` is uitsluitend beschikbaar via de wereldlinker. Zowel de CCK als het spel gebruikt `WasmScripting.WorldPermissionsBindings` als hostbinding. De werking staat beschreven bij [Wereldrechten](../world-permissions.md).

| Import | C#-API | Eigenaar | Scope | Opmerkingen |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Leest uit het gastgeheugen welke rechten zijn aangevraagd en kan daarvoor een toestemmingsvenster openen |

De toegekende rechten komen terug via de gastexport `CVR_WorldPermissions_OnWorldPermissionsChanged`, waarna een script ze kan uitlezen via `WorldPermissions.CurrentPermissions`.

## FileStorage [#filestorage]

Het C#-type `WasmScripting.FileStorage` is uitsluitend beschikbaar via de wereldlinker. Elke functie voert de toegangscontrole uit met `(Any, Any)`, waarna de aanroep in `FileStorageManager` tot een uitzondering leidt als de wereld het recht `FileStorageApiAllowed` mist. Meer informatie staat bij [Bestandsopslag](../file-storage.md).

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

## API’s buiten de CVR-module [#not-in-the-cvr-module]

Een aantal API’s voor CVR valt buiten deze module. `CVR.CVRInput` heeft geen hostfuncties, omdat het een struct uitleest die de host naar het gastgeheugen schrijft (zie [CVR-invoer](cvr-input.md)). Voor `CVR.CVRCamera` bevat de CCK stubs, maar deze build biedt er geen hostfuncties voor (zie [CVR-camera’s](cvr-camera.md)). De handgeschreven bindings voor `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` en `GameObject.GetComponent*` / `AddComponent` staan in de importmodule `UnityEngine`. De implementatie staat in de naamruimte `WasmScripting.Bindings.Manual` in `Assembly-CSharp.dll`. Zie [Beschikbare bindings](bindings-surface.mdx).

## Broncode [#source]

| Code | Functie |
| --- | --- |
| Naamruimte `WasmScripting` in `Assembly-CSharp.dll` | Hostbindings zoals de CCK die levert |
| CCK-stubs in de naamruimten `CVR` en `WasmScripting` (`Assembly-CSharp.dll`) | C#-API voor het compileren van scripts |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Hostbindings zoals het spel die levert |
| `BindingManager` | Verdeelt de groepen bindings over de linkers |
| `WasmNetworkManager` | Regelt de wachtrij en de limieten voor netwerkberichten |

## Verwante onderwerpen [#related]

In de [API-naslag](index.md) staat welke bindings elke linker aanbiedt en hoe de toegangscontrole verloopt. Aanvullende informatie staat bij [LocalPlayer.CharacterController](character-controller.md) en [Rechten](../permissions.md).
