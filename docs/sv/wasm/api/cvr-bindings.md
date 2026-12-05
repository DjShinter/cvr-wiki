---
title: CVR:s värdfunktioner
description: Alla importer i WASM-modulen CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage), vilka länkare de finns i och hur de kontrollerar åtkomst.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

Allt CVR-specifikt som ett skript kan anropa går genom importmodulen `CVR`. Det gäller allt från spelare och props till nätverk och fillagring. Modulen innehåller 226 handskrivna värdfunktioner, med namn som `Player_fn_GetUserId_1`. World, WorldSettings, WorldPermissions och FileStorage är bara bundna för världsskript. Övriga funktioner är bundna för världar, props och avatarer. De flesta läsmetoder hoppar över `CheckAccess`. Metoder som ändrar något kontrollerar ägare och åtkomstomfång.

Tabellerna nedan gäller CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) tillsammans med public-scripting 2026-11-28 (bygge 27001621). CCK-modulen importerar alla de 226 funktionerna under samma namn som i spelet. Den deklarerar också 12 `CVRClone_*`-importer som spelet saknar. Det går därför att kompilera kod med `CVR.CVRClone`, men typen är en stubb i alla skript (se [Otillgängliga API:er](not-exposed.md#in-the-module-but-not-callable)).

## Så läser du tabellerna

Alla importer ligger i modulen `CVR` och har namn enligt mönstren `<Type>_fn_<Method>_<n>` och `<Type>_get_<Property>_<n>` (se [API-referensen](index.md#import-naming)).

Kolumnen C#-API visar den medlem du använder i koden. Den kommer från CCK:s stubbar i namnrymderna `CVR` och `WasmScripting` (`Assembly-CSharp.dll`). Ägare och Åtkomstomfång är maskerna som skickas till `CheckAccess(owner, scope, targetScope)`. Värdet `none` betyder att funktionen hoppar över `CheckAccess`. När masken för åtkomstomfång kontrolleras mot ett handtag står namnet på argumentet i cellen, till exempel `Self (target)`. Under varje rubrik står det vilken länkare som används. ”Alla skripttyper” omfattar både världslänkaren och prop-länkaren (för props och avatarer). ”Världsskript” avser bara världslänkaren. I ett prop- eller avatarskript ersätts importer som bara finns för världsskript med stubbar som returnerar standardvärden.

Alla funktioner kastar också `InvalidOperationException` om du anropar dem utanför Unitys huvudtråd.

Tänk på begränsningen för avatarer i [API-referensen](index.md#world-linker-versus-prop-linker). I det här spelbygget har avatarskript ägarkontexten `None`. Alla rader med en ägarmask kastar därför `WasmAccessDeniedException` från ett avatarskript, även om masken är `Any`. Bara raderna märkta `none` fungerar i avatarskript.

## Player

Länkare för alla skripttyper. C#-typ `CVR.Player`.

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Inkluderar den lokala spelaren |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Returnerar `Guid.Empty` om världen saknar behörigheten `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Oberoende av världens behörigheter |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | ID av typen `short` som används för att adressera nätverksmeddelanden |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Returnerar en `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Returnerar en `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Kastar `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Kastar `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Returnerar en `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Returnerar `CVR.Prop[]` |

Använd [LocalPlayer.CharacterController](character-controller.md) (`TeleportTo`, `SetPosition`, med flera) för att flytta den lokala spelaren. Funktionerna `SetOrigin*` ovan kastar ett undantag.

## LocalPlayer

Länkare för alla skripttyper. C#-typ `CVR.LocalPlayer`. Den kapslade klassen `LocalPlayer.CharacterController` styr den lokala spelarens rörelse och fysik. Se [LocalPlayer.CharacterController](character-controller.md).

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | `Player`-handtag till den egna spelaren |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Döljer den lokala avatarens huvud för kameran, som måste ligga i ditt innehåll |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Om du portar ett äldre skript hittar du ersättarna till `LocalPlayer.SetPosition` / `SetVelocity` / `SetRotation` / `SetImmobilized` / `IgnoreCollision` i den kapslade klassen. De gamla funktionerna i `LocalPlayer` har tagits bort, och de nya finns i `LocalPlayer.CharacterController`.

## Avatar

Länkare för alla skripttyper. C#-typ `CVR.Avatar`.

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | Avataren som skriptet körs på, eller `null` utanför en avatar |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Ett världs- eller propskript kan sätta värdet på vilken avatar som helst |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

Länkare för alla skripttyper. C#-typen `CVR.AvatarPoint` returneras av `Player.GetViewPoint()` och `GetVoicePoint()`. Ingen av funktionerna nedan anropar `CheckAccess`.

| Import | C#-API |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (världskoordinater) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (världskoordinater) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

Så här deklarerar CCK-modulen signaturerna.

| C#-API | Returvärde | Vad spelet returnerar |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Transformkomponenten som används som referens, eller `null` om avataren saknar en sådan (se nedan) |
| `Vector3 GetPointPosition()` | Position i världskoordinater | Referensens position, annars reservpunktens |
| `Vector3 GetLocalPointPosition()` | Position i lokala koordinater | Relativt huvudbenet (för blickpunkten) eller det ben som röstpunkten är fäst vid |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Punktens position minus avatarrotens position |
| `Quaternion GetPointRotation()` | Rotation i världskoordinater | |
| `Quaternion GetLocalPointRotation()` | Rotation i lokala koordinater | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Punktens rotation relativt avatarrotens rotation |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Riktningar i världskoordinater | Referensens axlar, annars reservpunktens |

`ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` och `AvatarHeadPoint` i `Assembly-CSharp.dll` skapar punkterna. När en avatar laddas skapar spelet ett barnobjekt till avatarens huvudben och använder dess transformkomponent som referens för blickpunkten. För röstpunkten används det ben du har valt att fästa röstpunkten vid i avatarens inställningar. Spelet placerar referensen vid avatarens blick- eller röstposition och roterar den så att den pekar framåt i avatarens viloläge. Blickpunkten följer därför huvudbenets rörelse och rotation, även när benet lutar uppåt eller nedåt. Vill du sikta exakt längs hårkorset använder du `Camera.main` (se [CVR-kameror](cvr-camera.md#the-players-view-cameramain)).

Om avataren inte är humanoid eller om punkten har markerats som dold använder alla läsmetoder en reservpunkt 1,6 m ovanför spelarobjektet. Inget i det aktuella spelbygget sätter flaggan för dolda punkter. Reservpunkten använder spelarobjektets rotation, så framåtvektorn saknar lutning uppåt eller nedåt. Både referensen och reservpunkten är spelobjekt taggade med `ABI_INTERNAL_OBJECT`. Handtagen får åtkomstomfånget `ExternalContent` och ger bara läsåtkomst.

## Prop

Länkare för alla skripttyper. C#-typen `CVR.Prop` är ett omslag runt en `CVRSpawnable`.

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | Propen som skriptet körs på, eller `null` utanför en prop |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Anropar `CVRSpawnable.Delete()`. Fungerar i världar och från ett propskript på klienten hos spelaren som spawnade propen |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

”Any (target)” nekar fortfarande handtag med åtkomstomfånget `None` (en prefabresurs).

## Portal

Länkare för alla skripttyper. C#-typ `CVR.Portal`.

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Anropet ignoreras om portalen inte längre är giltig |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Nätverk

Länkare för alla skripttyper. C#-typ `WasmScripting.Networking`. Ingen av funktionerna nedan anropar `CheckAccess`. Se [Nätverk](../networking.md) för hur meddelanden skickas och vilka gränser som gäller.

| Import | C#-API | Kommentarer |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` eller `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Värden tar emot `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Återsändning till den egna klienten hanteras i modulen. Värden köar aldrig ett meddelande till den lokala klienten |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Sant om kön skulle överstiga 262144 byte eller om meddelandet plus 15 byte meddelandehuvuden överskrider gränsen på 8128 byte per sändningsgrupp |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Antalet byte som har använts av sändningsbudgeten, delat med 32768. Värdet begränsas inte |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Platshållare i det aktuella spelbygget. Funktionen returnerar det råa handtaget `0`, så modulen får ett `Player`-omslag utan någon verklig spelare. Därför är `GetInstanceOwner() == LocalPlayer.PlayerObject` alltid falskt. Använd mönstret med lägsta nätverks-ID i [Nätverk](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Millisekunder |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Returnerar `0` i det här spelbygget |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Aktuell Unix-tid i millisekunder minus starttiden. I det här bygget får du därför i praktiken den aktuella Unix-tiden |

Inkommande meddelanden kommer via modulens export `CVR_Networking_OnReceiveMessage`, som ditt skript ser som delegaten `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils

Länkare för alla skripttyper. C#-typ `WasmScripting.WasmUtils`. `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` och `WasmUtils_fn_CrashVM_1` saknar publika CCK-stubbar i `CVR.CCK.Wasm`. CCK:s WASM-modul anropar dem internt. På värdsidan är funktionerna uppdelade mellan `WasmScripting.UtilBindings` och `WasmScripting.WasmUtilsBindings`.

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Handtagets åtkomstomfång enligt värden |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Den virtuella maskinens ägarkontext |
| `WasmUtils_fn_IsDestroyed_1` | körmiljö | none | none | Sant om objektet som omslaget pekar på inte längre finns. I redigeraren gör `ProxyExtensions.IsDestroyed()` samma kontroll i C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | körmiljö | Any | Self (GameObject) | Lägger till en `WasmRuntimeBehaviour` och anropar `LateInitialize` med skriptkomponentens ID |
| `WasmUtils_fn_CrashVM_1` | körmiljö | none | none | Markerar den virtuella maskinen som kraschad och kastar ett undantag |

`WasmUtils.GetObjectContext()` saknar en värdimport eftersom modulen svarar själv.

## World

Länkare för världsskript. C#-typ `CVR.World`.

| Import | C#-API | Kommentarer |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Kastar `NotImplementedException` i det här spelbygget |
| `World_get_Name_1` | `Name` | Kastar `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Kastar `NotImplementedException` |

## WorldSettings

Länkare för världsskript. C#-typ `CVR.WorldSettings`. Se [Världsinställningar](world-settings.md).

| Import | C#-API | Ägare | Åtkomstomfång | Anrop |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

Länkare för världsskript. C#-typ `WasmScripting.WorldPermissions`. Värdbindningen heter `WasmScripting.WorldPermissionsBindings` i både CCK och spelet. Se [Världsbehörigheter](../world-permissions.md).

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Läser de begärda behörigheterna från modulens minne och kan öppna behörighetsdialogen |

De beviljade behörigheterna kommer tillbaka via modulens export `CVR_WorldPermissions_OnWorldPermissionsChanged`. Du läser dem från `WorldPermissions.CurrentPermissions`.

## FileStorage

Länkare för världsskript. C#-typ `WasmScripting.FileStorage`. Varje funktion kontrollerar `(Any, Any)`. Därefter kastar `FileStorageManager` ett undantag om världen saknar `FileStorageApiAllowed`. Se [Fillagring](../file-storage.md).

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

## API:er utanför CVR-modulen

Några CVR-relaterade API:er ligger utanför modulen. `CVR.CVRInput` saknar värdfunktioner eftersom det läser en struktur som värden skriver till modulens minne (se [CVR-indata](cvr-input.md)). `CVR.CVRCamera` har stubbar i CCK men saknar värdfunktioner i det här bygget (se [CVR-kameror](cvr-camera.md)). `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` och `GameObject.GetComponent*` / `AddComponent` är manuella bindningar i importmodulen `UnityEngine`. De är implementerade i namnrymden `WasmScripting.Bindings.Manual` i `Assembly-CSharp.dll` (se [Bindningsöversikten](bindings-surface.mdx)).

## Källor

| Kod | Roll |
| --- | --- |
| Namnrymden `WasmScripting` i `Assembly-CSharp.dll` | CCK:s kopior av värdbindningarna. |
| CCK-stubbarna i namnrymderna `CVR` och `WasmScripting` (`Assembly-CSharp.dll`) | C#-API:t du kompilerar mot. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Spelets kopior. |
| `BindingManager` | Vilka grupper varje länkare får. |
| `WasmNetworkManager` | Meddelandekön och dess gränser. |

## Relaterat

[API-referensen](index.md) beskriver hur länkningen delas upp och hur åtkomstkontrollerna fungerar. Se även [LocalPlayer.CharacterController](character-controller.md) och [Behörigheter](../permissions.md).
