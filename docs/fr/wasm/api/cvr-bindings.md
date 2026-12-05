---
title: Fonctions hôtes de CVR
description: Tous les imports du module WASM de CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage), avec leur disponibilité selon l’éditeur de liens et leurs contrôles d’accès.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

Toutes les fonctions propres à CVR que votre script peut appeler passent par le module d’import `CVR`. Cela couvre aussi bien les joueurs et les props que le réseau et le stockage de fichiers. Le module contient 226 fonctions hôtes écrites à la main, avec des noms comme `Player_fn_GetUserId_1`. World, WorldSettings, WorldPermissions et FileStorage sont réservés aux scripts de monde. Toutes les autres liaisons sont disponibles pour les mondes, les props et les avatars. La plupart des méthodes de lecture passent directement, sans appel à `CheckAccess`. Les méthodes de modification vérifient le propriétaire et la portée.

Les tableaux ci-dessous correspondent au CCK 4.0.3-Preview.2-WASM (module WASM 0.0.86) et au jeu sur la branche public-scripting du 2026-11-28 (build 27001621). Le module du CCK importe chacune des 226 fonctions du jeu sous le même nom. Il déclare aussi 12 imports `CVRClone_*` que le jeu ne définit pas. Les scripts qui utilisent `CVR.CVRClone` compilent donc, mais le jeu fournit une implémentation vide dans tous les contextes (voir [API non exposées](not-exposed.md#in-the-module-but-not-callable)).

## Conventions

Tous les imports se trouvent dans le module `CVR`. Leurs noms suivent la forme `<Type>_fn_<Method>_<n>` ou `<Type>_get_<Property>_<n>` (voir la [Référence de l’API](index.md#import-naming)).

La colonne API C# indique le membre à utiliser dans votre code. Il est déclaré dans les implémentations vides du CCK, dans les espaces de noms `CVR` et `WasmScripting` (`Assembly-CSharp.dll`). Les colonnes Propriétaire et Portée indiquent les masques transmis à `CheckAccess(owner, scope, targetScope)`. La mention `none` indique que la fonction n’appelle pas `CheckAccess`. Si la fonction vérifie le masque de portée sur une référence passée en argument, la cellule précise cet argument, par exemple `Self (target)` (« Self (cible) » dans les tableaux). Chaque section indique si la liaison est disponible dans les deux éditeurs de liens ou uniquement dans celui des mondes. L’éditeur de liens des props sert aussi aux avatars. Lorsqu’un script de prop ou d’avatar utilise un import réservé aux mondes, une implémentation vide renvoie une valeur par défaut.

Tout appel depuis un autre thread que le thread principal de Unity lève également une exception `InvalidOperationException`.

Gardez à l’esprit la restriction des avatars décrite dans la [Référence de l’API](index.md#world-linker-versus-prop-linker). Dans cette version du jeu, le contexte de propriétaire d’un script d’avatar vaut `None`. Tout appel soumis à un masque de propriétaire lève donc une exception `WasmAccessDeniedException` dans un script d’avatar, même avec `Any`. Seules les lignes marquées `none` fonctionnent dans un script d’avatar.

## Player

La liaison est disponible dans tous les éditeurs de liens. Type C# `CVR.Player`.

| Import | API C# | Propriétaire | Portée | Notes |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Inclut le joueur local |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Renvoie `Guid.Empty` si le monde n’a pas accordé `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Indépendant des autorisations du monde |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | Identifiant `short` utilisé pour adresser les messages réseau |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Renvoie un `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Renvoie un `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Lève une exception `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Lève une exception `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Renvoie un `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Renvoie un `CVR.Prop[]` |

Pour déplacer le joueur local, utilisez [LocalPlayer.CharacterController](character-controller.md) (`TeleportTo`, `SetPosition`, etc.). Les fonctions `SetOrigin*` ci-dessus lèvent une exception.

## LocalPlayer

La liaison est disponible dans tous les éditeurs de liens. Type C# `CVR.LocalPlayer`. La classe imbriquée `LocalPlayer.CharacterController` gère les déplacements et la physique du joueur local. Consultez sa page [LocalPlayer.CharacterController](character-controller.md).

| Import | API C# | Propriétaire | Portée | Notes |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | Référence `Player` du joueur local |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (caméra) | Masque la tête de l’avatar local dans cette caméra. La caméra doit faire partie de votre contenu |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Si vous portez un ancien script, les fonctions `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` et `IgnoreCollision` ont été retirées de `LocalPlayer`. Vous trouverez leurs équivalents dans `LocalPlayer.CharacterController`.

## Avatar

La liaison est disponible dans tous les éditeurs de liens. Type C# `CVR.Avatar`.

| Import | API C# | Propriétaire | Portée | Notes |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | Avatar sur lequel s’exécute ce script. Vaut `null` hors d’un avatar |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Sans restriction de portée. Un script de monde ou de prop peut modifier ce réglage sur n’importe quel avatar |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

La liaison est disponible dans tous les éditeurs de liens. Le type C# `CVR.AvatarPoint` est renvoyé par `Player.GetViewPoint()` et `GetVoicePoint()`. Aucune de ces fonctions n’appelle `CheckAccess`.

| Import | API C# |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (repère du monde) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (repère du monde) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

Voici les signatures déclarées par le module du CCK.

| API C# | Type de retour | Valeur renvoyée par le jeu |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Transform de référence, ou `null` si l’avatar n’en possède aucun (voir ci-dessous) |
| `Vector3 GetPointPosition()` | Position dans le repère du monde | Position du Transform de référence, ou du point de secours en son absence |
| `Vector3 GetLocalPointPosition()` | Position dans le repère local | Par rapport à l’os de la tête pour le point de vue ou à l’os parent du point vocal |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Position du point moins la position de la racine de l’avatar |
| `Quaternion GetPointRotation()` | Rotation dans le repère du monde | |
| `Quaternion GetLocalPointRotation()` | Rotation dans le repère local | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Rotation du point par rapport à celle de la racine de l’avatar |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Directions dans le repère du monde | Axes du Transform de référence, ou du point de secours en son absence |

Les types `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` et `AvatarHeadPoint`, dans `Assembly-CSharp.dll`, créent ces points. Au chargement de l’avatar, le jeu crée un Transform de référence pour le point de vue, sous l’os de la tête. Pour le point vocal, il utilise l’os choisi dans les paramètres de l’avatar comme parent de ce point. Le jeu place le Transform à la position du point de vue ou du point vocal et l’oriente dans l’axe avant de l’avatar au repos. Le point de vue suit donc les déplacements et les rotations de l’os de la tête, y compris son inclinaison vers le haut ou le bas si cet os s’incline. Pour aligner précisément la visée sur le réticule, utilisez `Camera.main` (voir [Caméras de CVR](cvr-camera.md#the-players-view-cameramain)).

Si l’avatar n’est pas humanoïde ou si le point est marqué comme masqué, toutes les méthodes de lecture utilisent un point de secours situé à 1,6 m au-dessus de l’objet du joueur. Ce point reprend la rotation de l’objet du joueur et son vecteur avant reste donc horizontal. La version actuelle du jeu n’active jamais l’indicateur de masquage. Les Transforms de référence et de secours sont des objets du jeu portant le tag `ABI_INTERNAL_OBJECT`. Leurs références ont la portée `ExternalContent`. Vous pouvez lire leurs valeurs, mais vous ne pouvez pas déplacer les objets.

## Prop

La liaison est disponible dans tous les éditeurs de liens. Le type C# `CVR.Prop` sert d’enveloppe à `CVRSpawnable`.

| Import | API C# | Propriétaire | Portée | Notes |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | Prop sur lequel s’exécute ce script. Vaut `null` hors d’un prop |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (cible) | Appelle `CVRSpawnable.Delete()`. Fonctionne dans un script de monde ou dans un script de prop sur le client du joueur qui l’a fait apparaître |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (cible) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (cible) | |

Le masque « Any (cible) » refuse tout de même une référence dont la portée est `None`, par exemple une ressource de type prefab.

## Portal

La liaison est disponible dans tous les éditeurs de liens. Type C# `CVR.Portal`.

| Import | API C# | Propriétaire | Portée | Notes |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (cible) | Sans effet si le portail n’est plus valide |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (cible) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking

La liaison est disponible dans tous les éditeurs de liens. Type C# `WasmScripting.Networking`. Aucune de ces fonctions n’appelle `CheckAccess`. Consultez la page [Réseau](../networking.md) pour le fonctionnement de la messagerie et les limites de taille.

| Import | API C# | Notes |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` ou `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | L’hôte reçoit `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Le module invité gère le renvoi au client local. L’hôte ne met jamais de message en file d’attente pour celui-ci |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Renvoie vrai si la file d’attente dépasserait 262 144 octets ou si le message à lui seul, avec les 15 octets d’en-tête, dépasse la limite de 8 128 octets par lot |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Taille utilisée dans la rafale en cours divisée par 32 768. La valeur n’est pas bornée |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Dans cette version du jeu, la méthode renvoie la référence brute `0` sans rechercher le propriétaire. L’enveloppe `Player` reçue par le module invité ne désigne donc aucun joueur réel et `GetInstanceOwner() == LocalPlayer.PlayerObject` n’est jamais vrai. Pour déterminer qui fait autorité, utilisez la méthode de l’identifiant réseau le plus bas décrite sur la page [Réseau](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Millisecondes |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Renvoie `0` dans cette version du jeu |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Horodatage Unix actuel en millisecondes, moins l’heure de démarrage. Dans cette version, cela revient à renvoyer l’horodatage Unix actuel |

Les messages entrants passent par l’export du module invité `CVR_Networking_OnReceiveMessage`. Dans votre script, utilisez le délégué `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils

La liaison est disponible dans tous les éditeurs de liens. Type C# `WasmScripting.WasmUtils`. Le CCK ne déclare aucune implémentation vide publique dans `CVR.CCK.Wasm` pour `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` ou `WasmUtils_fn_CrashVM_1`. Seul le module WASM du CCK les appelle en interne. Côté hôte, ces fonctions sont réparties entre `WasmScripting.UtilBindings` et `WasmScripting.WasmUtilsBindings`.

| Import | API C# | Propriétaire | Portée | Notes |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Portée de la référence côté hôte |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Contexte de propriétaire de cette machine virtuelle |
| `WasmUtils_fn_IsDestroyed_1` | environnement d’exécution | none | none | Renvoie vrai si l’objet encapsulé n’existe plus. Dans l’éditeur, `ProxyExtensions.IsDestroyed()` effectue la même vérification en C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | environnement d’exécution | Any | Self (GameObject) | Ajoute un `WasmRuntimeBehaviour` et appelle `LateInitialize` avec l’identifiant du comportement |
| `WasmUtils_fn_CrashVM_1` | environnement d’exécution | none | none | Marque la machine virtuelle comme plantée et lève une exception |

`WasmUtils.GetObjectContext()` n’a besoin d’aucun import hôte, car le module invité traite lui-même l’appel.

## World

La liaison est réservée à l’éditeur de liens des mondes. Type C# `CVR.World`.

| Import | API C# | Notes |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Lève une exception `NotImplementedException` dans cette version du jeu |
| `World_get_Name_1` | `Name` | Lève une exception `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Lève une exception `NotImplementedException` |

## WorldSettings

La liaison est réservée à l’éditeur de liens des mondes. Type C# `CVR.WorldSettings`. Consultez la page [Paramètres du monde](world-settings.md).

| Import | API C# | Propriétaire | Portée | Appels |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

La liaison est réservée à l’éditeur de liens des mondes. Type C# `WasmScripting.WorldPermissions`. Côté hôte, `WasmScripting.WorldPermissionsBindings` fournit la liaison dans le CCK et dans le jeu. Consultez la page [Autorisations des mondes](../world-permissions.md).

| Import | API C# | Propriétaire | Portée | Notes |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Lit les autorisations demandées dans la mémoire du module invité et peut afficher la demande d’autorisation |

Le jeu transmet les autorisations accordées par l’export du module invité `CVR_WorldPermissions_OnWorldPermissionsChanged`. Vous pouvez les lire dans `WorldPermissions.CurrentPermissions`.

## FileStorage

La liaison est réservée à l’éditeur de liens des mondes. Type C# `WasmScripting.FileStorage`. Chaque fonction effectue le contrôle `(Any, Any)`, puis `FileStorageManager` lève une exception si le monde ne dispose pas de l’autorisation `FileStorageApiAllowed`. Consultez la page [Stockage de fichiers](../file-storage.md).

| Import | API C# |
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

## API en dehors du module CVR

Quelques API liées à CVR passent par d’autres mécanismes. `CVR.CVRInput` lit une structure que l’hôte écrit dans la mémoire du module invité et n’a donc besoin d’aucune fonction hôte (voir [Commandes de CVR](cvr-input.md)). `CVR.CVRCamera` possède des implémentations vides dans le CCK, mais aucune fonction hôte dans cette version (voir [Caméras de CVR](cvr-camera.md)). `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` et `GameObject.GetComponent*` / `AddComponent` sont des liaisons écrites à la main dans le module d’import `UnityEngine`. Elles sont implémentées dans l’espace de noms `WasmScripting.Bindings.Manual`, dans `Assembly-CSharp.dll` (voir [Liaisons disponibles](bindings-surface.mdx)).

## Source

| Code | Rôle |
| --- | --- |
| Espace de noms `WasmScripting` dans `Assembly-CSharp.dll` | Copies des liaisons hôtes dans le CCK. |
| Implémentations vides du CCK dans les espaces de noms `CVR` et `WasmScripting` (`Assembly-CSharp.dll`) | API C# utilisée à la compilation. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Copies présentes dans le jeu. |
| `BindingManager` | Répartition des groupes entre les éditeurs de liens. |
| `WasmNetworkManager` | File d’attente réseau et limites. |

## Voir aussi

La [Référence de l’API](index.md) décrit la répartition entre les éditeurs de liens et le fonctionnement des contrôles d’accès. Consultez aussi [LocalPlayer.CharacterController](character-controller.md) et la page [Autorisations](../permissions.md).
