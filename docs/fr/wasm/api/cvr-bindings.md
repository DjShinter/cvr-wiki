---
title: Fonctions hôtes de CVR
description: Référence de tous les imports du module WASM de CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage), avec les éditeurs de liens qui les exposent et les contrôles d’accès applicables.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

Toutes les fonctions propres à CVR que les scripts peuvent appeler, qu’elles concernent les joueurs, les props, le réseau ou le stockage de fichiers, passent par le module d’importation `CVR`. Ce module regroupe 226 fonctions hôtes écrites à la main, dont les noms suivent le modèle de `Player_fn_GetUserId_1`.

Les liaisons World, WorldSettings, WorldPermissions et FileStorage sont réservées aux scripts de monde. Les autres sont accessibles aux scripts de monde, de prop et d’avatar. La plupart des méthodes de lecture s’exécutent sans appeler `CheckAccess`, et les méthodes de modification contrôlent le propriétaire et la portée.

Les tableaux correspondent au CCK 4.0.3-Preview.2-WASM (module WASM 0.0.86) et à la version stable 2026.4.0 avec prise en charge des scripts (build 27217775 du 8 décembre 2026, branche public-scripting). Le module du CCK importe chacune des 226 fonctions sous le nom qu’elle porte dans le jeu. Comme ce module déclare aussi 12 imports `CVRClone_*` dépourvus de définition dans le jeu, les scripts qui emploient `CVR.CVRClone` compilent, mais les appels aboutissent à des implémentations vides dans tous les contextes (voir [API non exposées](not-exposed.md#in-the-module-but-not-callable)).

## Conventions [#conventions]

Dans le module `CVR`, chaque nom d’import suit l’un de ces deux modèles, `<Type>_fn_<Method>_<n>` ou `<Type>_get_<Property>_<n>`, détaillés dans la [Référence de l’API](index.md#import-naming).

La colonne API C# donne le membre à utiliser dans le script, tel qu’il est déclaré dans les implémentations vides du CCK, dans les espaces de noms `CVR` et `WasmScripting` de `Assembly-CSharp.dll`. Les colonnes Propriétaire et Portée donnent les masques transmis à `CheckAccess(owner, scope, targetScope)`, et la mention `none` signale un appel qui s’exécute sans passer par `CheckAccess`. Lorsque la fonction contrôle la portée d’une référence passée en argument, la cellule précise le nom de cet argument, comme dans `Self (target)` (« Self (cible) » dans les tableaux).

Chaque section indique si les imports sont disponibles dans les deux éditeurs de liens ou seulement dans celui des mondes. L’éditeur de liens des props sert aussi aux avatars, et dans un script de prop ou d’avatar, un import réservé aux mondes renvoie une valeur par défaut via une implémentation vide.

Toutes ces fonctions lèvent également une exception `InvalidOperationException` si l’appel a lieu en dehors du thread principal de Unity.

La restriction décrite dans la [Référence de l’API](index.md#world-linker-versus-prop-linker) s’applique à tous ces imports. Dans cette version du jeu, le contexte de propriétaire d’un script d’avatar vaut `None`, de sorte que tout appel soumis à un masque de propriétaire lève une exception `WasmAccessDeniedException`, même avec le masque `Any`. Un script d’avatar ne peut donc exécuter que les appels dont le masque de propriétaire est indiqué comme `none`.

## Player [#player]

Les deux éditeurs de liens exposent les liaisons du type C# `CVR.Player`.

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

Pour déplacer le joueur local, utilisez [LocalPlayer.CharacterController](character-controller.md), par exemple `TeleportTo` ou `SetPosition`, car les fonctions `SetOrigin*` du tableau lèvent une exception.

## LocalPlayer [#localplayer]

Les deux éditeurs de liens exposent les liaisons du type C# `CVR.LocalPlayer`. Les déplacements et la physique du joueur local relèvent de la classe imbriquée `LocalPlayer.CharacterController`, décrite sur la page [LocalPlayer.CharacterController](character-controller.md).

| Import | API C# | Propriétaire | Portée | Notes |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | Référence `Player` du joueur local |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (caméra) | Masque la tête de l’avatar local dans cette caméra. La caméra doit faire partie de votre contenu |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Le portage d’un ancien script peut nécessiter de remplacer des appels à des fonctions telles que `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` ou `IgnoreCollision`. Ces fonctions ont été retirées de `LocalPlayer` et leurs équivalents se trouvent dans `LocalPlayer.CharacterController`.

## Avatar [#avatar]

Les deux éditeurs de liens exposent les liaisons du type C# `CVR.Avatar`.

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

## AvatarPoint [#avatarpoint]

Les deux éditeurs de liens exposent les liaisons du type C# `CVR.AvatarPoint`, que renvoient `Player.GetViewPoint()` et `GetVoicePoint()`. Aucune des fonctions de cette section n’appelle `CheckAccess`.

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

Le tableau suivant reprend les signatures déclarées par le module du CCK.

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

Les types `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` et `AvatarHeadPoint`, dans `Assembly-CSharp.dll`, construisent ces points. Au chargement de l’avatar, le jeu crée le Transform de référence du point de vue sous l’os de la tête et celui du point vocal sous l’os choisi à cet effet dans les paramètres de l’avatar. Il place chaque Transform à la position du point correspondant et aligne son axe avant sur celui de l’avatar au repos.

Le point de vue suit donc les déplacements et les rotations de l’os de la tête, y compris l’inclinaison vers le haut ou vers le bas lorsque l’os lui-même s’incline. Le point de vue et la caméra sont deux repères distincts. Pour que la visée coïncide avec le réticule, utilisez `Camera.main` (voir [Caméras de CVR](cvr-camera.md#the-players-view-cameramain)).

Pour un avatar non humanoïde ou un point signalé comme masqué, toutes les méthodes de lecture s’appuient sur un point de secours situé à 1,6 m au-dessus de l’objet du joueur. Ce point reprend la rotation de l’objet du joueur, ce qui maintient le vecteur avant du point à l’horizontale. La version actuelle du jeu n’active jamais l’indicateur de masquage.

Les Transforms de référence et de secours sont des objets du jeu qui portent le tag `ABI_INTERNAL_OBJECT`. La portée `ExternalContent` de leurs références autorise la lecture de leurs valeurs, mais interdit de déplacer les objets.

## Prop [#prop]

Les deux éditeurs de liens exposent les liaisons du type C# `CVR.Prop`, qui sert d’enveloppe à `CVRSpawnable`.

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

Le masque « Any (cible) » rejette les références dont la portée est `None`, comme celle d’un prefab en tant que ressource.

## Portal [#portal]

Les deux éditeurs de liens exposent les liaisons du type C# `CVR.Portal`.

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

## Networking [#networking]

Les deux éditeurs de liens exposent les liaisons du type C# `WasmScripting.Networking`, dont les fonctions s’exécutent sans appeler `CheckAccess`. La page [Réseau](../networking.md) décrit l’acheminement des messages et les limites d’envoi.

| Import | API C# | Notes |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` ou `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | L’hôte reçoit `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Le module invité gère le renvoi au client local. L’hôte ne met jamais de message en file d’attente pour celui-ci |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Renvoie vrai si la file d’attente dépasserait 262 144 octets ou si le message à lui seul, avec les 15 octets d’en-tête, dépasse la limite de 8 128 octets par lot |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Taille utilisée dans la rafale en cours divisée par 32 768. La valeur n’est pas bornée |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Dans cette version du jeu, la méthode renvoie la référence brute `0` sans rechercher le propriétaire. L’enveloppe `Player` reçue par le module invité ne désigne donc aucun joueur réel et `GetInstanceOwner() == LocalPlayer.PlayerObject` n’est jamais vrai. Pour déterminer qui fait autorité, utilisez la méthode de l’identifiant réseau le plus bas décrite sur la page [Réseau](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Millisecondes |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Renvoie `0` dans cette version du jeu |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Horodatage Unix actuel en millisecondes, moins l’heure de démarrage. Dans cette version, cela revient à renvoyer l’horodatage Unix actuel |

Le module invité reçoit les messages entrants par son export `CVR_Networking_OnReceiveMessage` et les transmet au script par le délégué `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils [#wasmutils]

Les deux éditeurs de liens exposent les liaisons du type C# `WasmScripting.WasmUtils`. Dans `CVR.CCK.Wasm`, les imports `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` et `WasmUtils_fn_CrashVM_1` sont dépourvus d’implémentation vide publique. Le module WASM du CCK les appelle exclusivement pour ses besoins internes. Côté hôte, les classes `WasmScripting.UtilBindings` et `WasmScripting.WasmUtilsBindings` se répartissent ces fonctions.

| Import | API C# | Propriétaire | Portée | Notes |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Portée de la référence côté hôte |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Contexte de propriétaire de cette machine virtuelle |
| `WasmUtils_fn_IsDestroyed_1` | environnement d’exécution | none | none | Renvoie vrai si l’objet encapsulé n’existe plus. Dans l’éditeur, `ProxyExtensions.IsDestroyed()` effectue la même vérification en C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | environnement d’exécution | Any | Self (GameObject) | Ajoute un `WasmRuntimeBehaviour` et appelle `LateInitialize` avec l’identifiant du comportement |
| `WasmUtils_fn_CrashVM_1` | environnement d’exécution | none | none | Marque la machine virtuelle comme plantée et lève une exception |

`WasmUtils.GetObjectContext()` est traité entièrement dans le module invité, ce qui dispense d’un import hôte.

## World [#world]

Seul l’éditeur de liens des mondes expose les liaisons du type C# `CVR.World`.

| Import | API C# | Notes |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Lève une exception `NotImplementedException` dans cette version du jeu |
| `World_get_Name_1` | `Name` | Lève une exception `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Lève une exception `NotImplementedException` |

## WorldSettings [#worldsettings]

Seul l’éditeur de liens des mondes expose les liaisons du type C# `CVR.WorldSettings`, décrit sur la page [Paramètres du monde](world-settings.md).

| Import | API C# | Propriétaire | Portée | Appels |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

Seul l’éditeur de liens des mondes expose les liaisons du type C# `WasmScripting.WorldPermissions`. La classe `WasmScripting.WorldPermissionsBindings` fournit la liaison hôte dans le CCK comme dans le jeu. La page [Autorisations des mondes](../world-permissions.md) décrit le fonctionnement de ces autorisations.

| Import | API C# | Propriétaire | Portée | Notes |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Lit les autorisations demandées dans la mémoire du module invité et peut afficher la demande d’autorisation |

Le jeu transmet les autorisations accordées par l’intermédiaire de l’export `CVR_WorldPermissions_OnWorldPermissionsChanged` du module invité. Le script les lit dans `WorldPermissions.CurrentPermissions`.

## FileStorage [#filestorage]

Seul l’éditeur de liens des mondes expose les liaisons du type C# `WasmScripting.FileStorage`. Chaque fonction commence par le contrôle d’accès `(Any, Any)`, puis `FileStorageManager` lève une exception si le monde ne dispose pas de l’autorisation `FileStorageApiAllowed`. Les conditions d’accès sont détaillées sur la page [Stockage de fichiers](../file-storage.md).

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

## API en dehors du module CVR [#not-in-the-cvr-module]

Plusieurs API liées à CVR se trouvent en dehors de ce module. L’hôte écrit une structure dans la mémoire du module invité, où `CVR.CVRInput` peut la lire sans appeler de fonction hôte (voir [Commandes de CVR](cvr-input.md)). Pour `CVR.CVRCamera`, le CCK fournit des implémentations vides, et la version actuelle du jeu n’expose aucune fonction hôte correspondante (voir [Caméras de CVR](cvr-camera.md)).

Le module d’importation qui expose les liaisons écrites à la main pour `Debug.Log*`, `Object.Destroy`, `Object.Instantiate`, `GameObject.GetComponent*` et `AddComponent` est `UnityEngine`. Leur implémentation se trouve dans l’espace de noms `WasmScripting.Bindings.Manual` de `Assembly-CSharp.dll` (voir [Liaisons disponibles](bindings-surface.mdx)).

## Source [#source]

| Code | Rôle |
| --- | --- |
| Espace de noms `WasmScripting` dans `Assembly-CSharp.dll` | Copies des liaisons hôtes dans le CCK. |
| Implémentations vides du CCK dans les espaces de noms `CVR` et `WasmScripting` (`Assembly-CSharp.dll`) | API C# utilisée à la compilation. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Copies présentes dans le jeu. |
| `BindingManager` | Répartition des groupes entre les éditeurs de liens. |
| `WasmNetworkManager` | File d’attente réseau et limites. |

## Pages associées [#related]

La [Référence de l’API](index.md) explique comment les liaisons se répartissent entre les éditeurs de liens et comment les appels sont contrôlés. Les pages [LocalPlayer.CharacterController](character-controller.md) et [Autorisations](../permissions.md) complètent cette référence.
