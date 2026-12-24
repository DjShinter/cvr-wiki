---
title: CVR:s värdfunktioner
description: En referens över samtliga importer i WASM-modulen CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage), med uppgifter om länkare och åtkomstkontroller.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

Importmodulen `CVR` samlar de CVR-specifika funktioner som skript kan anropa för att hantera allt från spelare och props till nätverk och fillagring. Modulen innehåller 226 handskrivna värdfunktioner med namn som `Player_fn_GetUserId_1`. Bindningarna för World, WorldSettings, WorldPermissions och FileStorage finns bara för världsskript. Övriga bindningar finns för världs-, prop- och avatarskript. De flesta läsmetoder hoppar över `CheckAccess`, medan metoder som ändrar tillstånd kontrollerar både ägare och åtkomstomfång.

Tabellerna gäller CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) med spelbuilden public-scripting 2026-12-08 (build 27217775), den stabila versionen 2026.4.0 med skriptstöd. CCK-modulen importerar spelets alla 226 funktioner med deras ursprungliga namn och deklarerar dessutom 12 `CVRClone_*`-importer som spelet saknar. Kod som använder `CVR.CVRClone` går därför att kompilera, men typen fungerar bara som en stubb oavsett skripttyp. Se [API:er som saknas](not-exposed.md#in-the-module-but-not-callable).

## Importnamn, länkare och åtkomstkontroller [#conventions]

Importerna i modulen `CVR` följer namnmönstren `<Type>_fn_<Method>_<n>` och `<Type>_get_<Property>_<n>`, som beskrivs i [API-referensen](index.md#import-naming).

Kolumnen C#-API visar den medlem som används i koden. Den deklareras av CCK:s stubbar i namnrymderna `CVR` och `WasmScripting` (`Assembly-CSharp.dll`). Kolumnerna Ägare och Åtkomstomfång visar maskerna som skickas till `CheckAccess(owner, scope, targetScope)`. Värdet `none` anger att funktionen saknar anrop till `CheckAccess`. Om åtkomstmasken kontrolleras mot ett handtag anges även argumentets namn, som i `Self (target)`.

Under varje rubrik anges vilka länkare som tillhandahåller importerna. Bindningar för alla skripttyper finns i både världslänkaren och proplänkaren (för props och avatarer). Bindningar som bara finns i världslänkaren är tillgängliga för världsskript. Om ett prop- eller avatarskript använder en sådan import får det en stubb som returnerar ett standardvärde.

Vid anrop utanför Unitys huvudtråd kastar samtliga funktioner `InvalidOperationException`.

Begränsningen för avatarskript som beskrivs i [API-referensen](index.md#world-linker-versus-prop-linker) gäller alla tabeller. I den här spelbuilden har avatarskript ägarkontexten `None`, så anrop till funktioner med en ägarmask kastar `WasmAccessDeniedException` även om masken är `Any`. Bara funktioner märkta `none` går att anropa från avatarskript.

## Player [#player]

C#-typen `CVR.Player` har bindningar för alla skripttyper.

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Den lokala spelaren ingår i resultatet |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Returnerar `Guid.Empty` om världen inte har beviljat behörigheten `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Kräver ingen världsbehörighet |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | Nätverks-ID av typen `short` för adressering av nätverksmeddelanden |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Vypunkten returneras som en `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Röstpunkten returneras som en `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Kastar `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Kastar `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Returnerar en `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Returnerar `CVR.Prop[]` |

Den lokala spelaren flyttas med metoder i [LocalPlayer.CharacterController](character-controller.md), till exempel `TeleportTo` och `SetPosition`. Anrop till `SetOrigin*` ovan kastar ett undantag.

## LocalPlayer [#localplayer]

C#-typen `CVR.LocalPlayer` har bindningar för alla skripttyper. Den kapslade klassen `LocalPlayer.CharacterController` hanterar den lokala spelarens rörelse och fysik och beskrivs på sidan [LocalPlayer.CharacterController](character-controller.md).

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | `Player`-handtag för den lokala spelaren |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Döljer den lokala avatarens huvud för kameran, förutsatt att kameran ingår i skriptets eget innehåll |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Vid portering av äldre skript behöver anrop som `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` och `IgnoreCollision` bytas ut. Metoderna har tagits bort från `LocalPlayer` och ersatts av metoder i `LocalPlayer.CharacterController`.

## Avatar [#avatar]

C#-typen `CVR.Avatar` har bindningar för alla skripttyper.

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | Returnerar avataren där skriptet körs, eller `null` om skriptet körs utanför en avatar |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Världs- och propskript kan ändra värdet på valfri avatar, eftersom åtkomstomfånget inte begränsar valet |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint [#avatarpoint]

C#-typen `CVR.AvatarPoint` har bindningar för alla skripttyper och returneras av `Player.GetViewPoint()` och `GetVoicePoint()`. Funktionerna nedan gör inga anrop till `CheckAccess`.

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

Tabellen visar de signaturer som CCK-modulen deklarerar och motsvarande returvärden i spelet.

| C#-API | Returvärde | Beteende i spelet |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Den Transform-komponent som fungerar som referens, eller `null` om avataren saknar referensen (se nedan) |
| `Vector3 GetPointPosition()` | Position i världskoordinater | Positionen för referensen om den finns, annars för reservpunkten |
| `Vector3 GetLocalPointPosition()` | Position i lokala koordinater | Vypunktens position relativt huvudbenet, eller röstpunktens position relativt det ben som den är fäst vid |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Punktens position minus positionen för avatarens rotobjekt |
| `Quaternion GetPointRotation()` | Rotation i världskoordinater | |
| `Quaternion GetLocalPointRotation()` | Rotation i lokala koordinater | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Punktens rotation relativt rotationen för avatarens rotobjekt |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Riktningar i världskoordinater | Axlarna för referensen om den finns, annars för reservpunkten |

Punkterna skapas av `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` och `AvatarHeadPoint` i `Assembly-CSharp.dll`. När en avatar läses in skapar spelet ett barnobjekt under avatarens huvudben och använder objektets Transform-komponent som referens för vypunkten. Röstpunktens referens ligger under det ben som anges som förälder för rösten i avatarens inställningar. Spelet placerar referenserna vid vypunktens position respektive röstpositionen och riktar dem åt samma håll som avataren är vänd i viloläget. Vypunkten följer därmed huvudbenets förflyttning och rotation, även huvudbenets lutning uppåt eller nedåt. Sikte som måste stämma exakt med hårkorset behöver därför utgå från `Camera.main`. Se [CVR-kameror](cvr-camera.md#the-players-view-cameramain).

Om avataren inte är humanoid, eller så länge punkten är markerad som dold, använder samtliga läsmetoder en reservpunkt 1,6 m ovanför spelarobjektet. Den aktuella spelbuilden sätter aldrig flaggan för dolda punkter. Reservpunkten har samma rotation som spelarobjektet, vilket innebär att framåtvektorn är horisontell. Både referensen och reservpunkten hör till spelobjekt med taggen `ABI_INTERNAL_OBJECT`. Handtagen har åtkomstomfånget `ExternalContent`, så att skript kan läsa av objekten men inte flytta dem.

## Prop [#prop]

C#-typen `CVR.Prop` är ett omslag för `CVRSpawnable` och har bindningar för alla skripttyper.

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | Returnerar propen där skriptet körs, eller `null` om skriptet körs utanför en prop |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Anropar `CVRSpawnable.Delete()` och fungerar i världar samt i propskript på klienten för spelaren som spawnade propen |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

Med ”Any (target)” nekas fortfarande handtag med åtkomstomfånget `None`, som för en prefabresurs.

## Portal [#portal]

C#-typen `CVR.Portal` har bindningar för alla skripttyper.

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Anropet får ingen effekt om portalen har blivit ogiltig |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Nätverk [#networking]

C#-typen `WasmScripting.Networking` har bindningar för alla skripttyper, och ingen av funktionerna nedan anropar `CheckAccess`. Hur meddelanden skickas och vilka gränser som gäller beskrivs i [Nätverk](../networking.md).

| Import | C#-API | Kommentarer |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` eller `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Värden tar emot `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Modulen sköter återsändningen till den egna klienten, eftersom värden aldrig köar meddelanden till den lokala klienten |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Returnerar sant om kön skulle överstiga 262144 byte eller om meddelandet plus 15 byte för meddelandehuvuden skulle överskrida gränsen på 8128 byte per meddelandepaket |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Hur stor del av sändningstoppens budget som används just nu, beräknat som antalet byte dividerat med 32768. Kvoten begränsas inte till något intervall |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | I den aktuella spelbuilden returnerar platshållaren det råa handtaget `0` utan att slå upp instansägaren. Modulen får därmed ett `Player`-omslag som saknar motsvarande spelare, så `GetInstanceOwner() == LocalPlayer.PlayerObject` är alltid falskt. Se mönstret med lägsta nätverks-ID i [Nätverk](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Millisekunder |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | I den här spelbuilden är returvärdet `0` |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Aktuell Unix-tid i millisekunder minus starttiden, vilket i den här spelbuilden i praktiken ger den aktuella Unix-tiden |

Modulen tar emot meddelanden via exporten `CVR_Networking_OnReceiveMessage`, som i skriptet motsvaras av delegaten `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils [#wasmutils]

C#-typen `WasmScripting.WasmUtils` har bindningar för alla skripttyper. Importerna `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` och `WasmUtils_fn_CrashVM_1` saknar publika CCK-stubbar i `CVR.CCK.Wasm` och anropas bara internt av CCK:s WASM-modul. På värdsidan är funktionerna fördelade mellan `WasmScripting.UtilBindings` och `WasmScripting.WasmUtilsBindings`.

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Returnerar det åtkomstomfång som handtaget har hos värden |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Returnerar ägarkontexten för den aktuella virtuella maskinen |
| `WasmUtils_fn_IsDestroyed_1` | körmiljö | none | none | Returnerar sant om objektet bakom omslaget har försvunnit. I Unity-redigeraren gör `ProxyExtensions.IsDestroyed()` motsvarande kontroll i C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | körmiljö | Any | Self (GameObject) | Lägger till en `WasmRuntimeBehaviour` och skickar sedan skriptkomponentens ID i ett anrop till `LateInitialize` |
| `WasmUtils_fn_CrashVM_1` | körmiljö | none | none | Markerar den virtuella maskinen som kraschad innan ett undantag kastas |

`WasmUtils.GetObjectContext()` behöver ingen värdimport, eftersom modulen själv tar fram svaret.

## World [#world]

Bara världslänkaren har bindningar för C#-typen `CVR.World`.

| Import | C#-API | Kommentarer |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | I den här spelbuilden kastar anropet `NotImplementedException` |
| `World_get_Name_1` | `Name` | Kastar `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Kastar `NotImplementedException` |

## WorldSettings [#worldsettings]

Bara världslänkaren har bindningar för C#-typen `CVR.WorldSettings`, som beskrivs i [Världsinställningar](world-settings.md).

| Import | C#-API | Ägare | Åtkomstomfång | Anrop |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

Bara världslänkaren har bindningar för C#-typen `WasmScripting.WorldPermissions`. Både CCK och spelet använder `WasmScripting.WorldPermissionsBindings` som värdbindning. Se [Världsbehörigheter](../world-permissions.md).

| Import | C#-API | Ägare | Åtkomstomfång | Kommentarer |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Hämtar uppgifterna om vilka behörigheter som begärs från modulens minne. Anropet kan öppna behörighetsdialogen |

Modulen får de beviljade behörigheterna via exporten `CVR_WorldPermissions_OnWorldPermissionsChanged`, och skriptet läser av dem via `WorldPermissions.CurrentPermissions`.

## FileStorage [#filestorage]

Bara världslänkaren har bindningar för C#-typen `WasmScripting.FileStorage`. Varje funktion gör först en åtkomstkontroll med `(Any, Any)`, varefter `FileStorageManager` kastar ett undantag om världen saknar behörigheten `FileStorageApiAllowed`. Se [Fillagring](../file-storage.md).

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

## API:er utanför CVR-modulen [#not-in-the-cvr-module]

Vissa API:er med koppling till CVR ligger utanför importmodulen. `CVR.CVRInput` behöver inga värdfunktioner, eftersom typen läser från en struktur som värden skriver till modulens minne. Se [CVR:s insignaler](cvr-input.md). För `CVR.CVRCamera` finns stubbar i CCK, men den här spelbuilden saknar värdfunktioner för typen. Se [CVR-kameror](cvr-camera.md). Funktionerna `Debug.Log*`, `Object.Destroy`, `Object.Instantiate`, `GameObject.GetComponent*` och `AddComponent` har handskrivna bindningar i importmodulen `UnityEngine`, med implementationer i namnrymden `WasmScripting.Bindings.Manual` i `Assembly-CSharp.dll`. Se [Bindningsöversikten](bindings-surface.mdx).

## Källor [#source]

| Kod | Roll |
| --- | --- |
| Namnrymden `WasmScripting` i `Assembly-CSharp.dll` | Värdbindningarna i CCK |
| CCK-stubbarna i namnrymderna `CVR` och `WasmScripting` (`Assembly-CSharp.dll`) | C#-API för kompilering av skript |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Värdbindningarna i spelet |
| `BindingManager` | Valet av bindningsgrupper för respektive länkare |
| `WasmNetworkManager` | Nätverkets meddelandekö och gränser |

## Vidare läsning [#related]

[API-referensen](index.md) beskriver vilka skript som använder respektive länkare och hur åtkomstkontrollen fungerar. Se även [LocalPlayer.CharacterController](character-controller.md) och [Behörigheter](../permissions.md).
