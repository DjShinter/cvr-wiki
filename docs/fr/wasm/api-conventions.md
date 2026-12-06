---
title: Conventions de l’API
description: Méthodes Get et Set des types CVR, accès aux propriétés Unity et repères pour les API WASM qui ont changé.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

Les API de CVR emploient des méthodes explicites `Get*()` et `Set*()` pour signaler que chaque appel entraîne un coût de conversion et de transfert des données entre l’hôte et le module invité. UnityEngine et les API des bibliothèques conservent leur accès habituel par propriété. Les API disponibles continuent d’évoluer pendant la phase de test fermée, avec parfois des changements incompatibles. Les conventions et les exemples qui suivent permettent de retrouver les propriétés devenues des méthodes.

## API disponible avec le CCK 4.0.3-Preview.2-WASM [#author-facing-surface-as-of-cck-403-preview2-wasm]

### Méthodes des types CVR [#methods-not-properties-on-cvr-types]

Les types CVR exposent une méthode pour toute opération qui renvoie un objet hôte dans une enveloppe ou qui nécessite un passage entre l’hôte et le module invité.

```csharp
// Player
string   userId    = player.GetUserId();
string   name      = player.GetUsername();
short    netId     = player.GetNetworkId();
GameObject rootGO  = player.GetGameObject();
AvatarPoint view   = player.GetViewPoint();
AvatarPoint voice  = player.GetVoicePoint();
Avatar   avatar    = player.GetWornAvatar();
Prop[]   spawned   = player.GetSpawnedProps();

// Avatar
Player   wearer    = avatar.GetWearer();
string   aName     = avatar.GetName();
string   aId       = avatar.GetContentId();
GameObject aRoot   = avatar.GetRootObject();
Transform  aT      = avatar.GetRootTransform();
avatar.SetCollisionExcludeLayers(someLayerMask);
LayerMask exclude  = avatar.GetCollisionExcludeLayers();
avatar.ResetCollisionExcludeLayers();

// Prop
Player   spawner   = prop.GetSpawner();
string   pName     = prop.GetName();
string   pId       = prop.GetContentId();
GameObject pRoot   = prop.GetRootObject();
Transform  pT      = prop.GetRootTransform();
prop.Destroy();

// World
World world = World.GetCurrentWorld();
string wName = world.Name;          // one of the few remaining property accessors
string wId   = world.ContentId;
```

Chaque appel nécessite une conversion des données pour leur transfert entre l’hôte et le module invité. La syntaxe d’un appel de méthode rend ce coût plus apparent qu’un accès à une propriété. Elle rappelle notamment que, dans une boucle serrée, chaque lecture de `player.Username` entraîne un aller-retour vers l’hôte.

### Propriétés héritées [#legacy-properties-that-remain]

La migration des types CVR est toujours en cours. Certains types, comme `CVR.Portal`, exposent encore des propriétés.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` conserve également les propriétés `Name` et `ContentId`, qui pourraient devenir des méthodes `Get*()` dans une prochaine préversion. Dans le build du 28 novembre 2026 de la branche public-scripting (build 27001621), les trois fonctions hôtes de `World` lèvent toutes `NotImplementedException`.

### Propriétés d’UnityEngine et de TMPro [#unityengine--tmpro-unchanged]

Les liaisons reprennent telles quelles les propriétés utilisées dans le code Unity.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Pour certaines propriétés Unity, la liaison contrôle la portée avant d’autoriser l’écriture. Cette opération exige généralement `CVRScriptScopeContext.Self`. Les [règles pratiques de la page Autorisations](permissions.md#rules-of-thumb) en détaillent les conditions.

## Types statiques dans `WasmScripting` [#static-types-in-wasmscripting]

Les utilitaires de l’espace de noms `WasmScripting` prennent la forme de classes statiques dont le CCK fournit des implémentations vides, compilées dans `Assembly-CSharp.dll`.

| Type | Membres |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (fonction provisoire qui ne renvoie aucun joueur réel dans la version actuelle du jeu, voir [Réseau](networking.md#authority-patterns)), `Ping` (propriété), `GetServerStartTime()`, `GetServerUptime()`, délégué `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. En l’absence des fonctions utilitaires `CanUseFileStorage` et `RequestUseFileStorage`, appelez directement `WorldPermissions.Request`. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`, propriété statique `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (traité dans le module invité sans import hôte), `GetScopeContext(UnityEngine.Object)` et `GetOwnerContext()` (ces deux méthodes font appel à l’hôte). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Encodage binaire des messages réseau. Consultez la page [BufferReader et BufferWriter](api/buffer-reader-writer.md). |

L’espace de noms `CVR` fournit lui aussi des types statiques.

| Type | Membres |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Déplacements, gravité, saut, téléportation et vitesse du joueur local. Les méthodes de déplacement comme `TeleportTo`, `SetPosition` et `SetVelocity` se trouvent désormais ici. Consultez la page [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Réservé aux mondes. |
| `CVR.CVRInput` | Lecture et remplacement des valeurs des commandes. Consultez la page [CVRInput](api/cvr-input.md). |

## Copies des listes et des tableaux [#lists-and-arrays-are-copies]

Une propriété ou une méthode exposée qui renvoie une liste ou un tableau, comme `Dropdown.options`, `Mesh.vertices` ou `Renderer.materials`, fournit au script une nouvelle copie à chaque accès. Pour qui a l’habitude du code Unity, le piège est que modifier cette copie (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) reste sans effet en jeu. Récupérez la valeur dans une variable, modifiez-la, puis réaffectez-la à la propriété (`renderer.materials = mats;`), ou utilisez la méthode de modification prévue par le type (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). La copie conserve toutefois les références aux objets de la liste. Un élément `Dropdown.OptionData` désigne ainsi l’objet lui-même, que le script peut modifier directement.

## API supprimées ou déplacées [#known-removed-surface]

`BufferReaderWriter` a été supprimé. Utilisez désormais `BufferWriter` pour écrire et `BufferReader` pour lire. Les méthodes de déplacement `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` et les méthodes du même type sont désormais regroupées dans `LocalPlayer.CharacterController`.

La lecture du nom d’utilisateur ne demande pas l’autorisation de monde `AccessUserIdentity`. Parmi ces appels, seul `GetUserId()` l’exige.

## Repérage des API déplacées [#how-to-tell-if-a-surface-has-moved]

Si un appel qui compilait jusque-là échoue avec l’erreur `error CS1061: 'Player' does not contain a definition for 'Username'`, suivez les étapes ci-dessous dans l’ordre.

1. Repérez sur cette page le nom de remplacement (`GetUsername()`).
2. Consultez les implémentations vides du CCK (`CVR.Player`, `WasmScripting.Networking` et les autres classes du même type dans `Assembly-CSharp.dll`), qui font foi pour l’API accessible au module invité.
3. Au besoin, recherchez l’import hôte dans les classes de liaison CVR du jeu (`PlayerBindings`, `PropBindings`, etc.). Le nom de l’import reprend celui de l’API du module invité, si bien que `player.GetUsername()` correspond à `Player_fn_GetUsername_1`.

## Pages associées [#related]

La page [Fonctions hôtes de CVR](api/cvr-bindings.md) répertorie les noms des liaisons telles que le module WASM les importe. La page [Écriture d’un script WASM](authoring.md) décrit la démarche de création d’un script, et la page [Autorisations](permissions.md) précise dans quels cas la lecture d’une propriété peut lever une exception.
