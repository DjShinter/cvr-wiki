---
title: Conventions de l’API
description: Pourquoi les types CVR utilisent des méthodes Get et Set, pourquoi les types Unity gardent leurs propriétés et quelles parties de l’API WASM ont changé de place.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

Les API de CVR utilisent des méthodes explicites `Get*()` et `Set*()` pour rappeler que chaque appel a un coût de transfert de données entre le module invité et l’hôte. UnityEngine et les API des bibliothèques conservent leur accès habituel par propriété. L’API disponible évolue encore pendant le test privé, avec parfois des changements incompatibles. Si une propriété que vous utilisiez est devenue une méthode, consultez cette page.

## API disponible dans le CCK 4.0.3-Preview.2-WASM

### Méthodes des types CVR

Toute opération qui renvoie un objet hôte dans une enveloppe ou qui franchit la frontière de la machine virtuelle passe par une méthode.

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

Chaque appel doit convertir et transférer des données entre l’hôte et le module invité. Un appel de méthode rend ce coût plus visible qu’une lecture de propriété. Vous risquez ainsi moins de lire `player.Username` en boucle sans vous rendre compte que chaque lecture fait un aller-retour vers l’hôte.

### Propriétés héritées encore disponibles

La migration des types CVR est encore en cours. `CVR.Portal` expose toujours quelques propriétés.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` expose encore les propriétés `Name` et `ContentId`. Elles pourraient devenir des méthodes `Get*()` dans une prochaine version de prévisualisation. Sur la branche public-scripting du 2026-11-28 (build 27001621), les trois fonctions hôtes de `World` lèvent de toute façon `NotImplementedException`.

### Propriétés de UnityEngine et TMPro

Le code Unity utilise des propriétés que les liaisons conservent telles quelles.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

La liaison contrôle la portée lors de l’écriture de certaines propriétés Unity. Une écriture exige généralement `CVRScriptScopeContext.Self`. Consultez les [règles pratiques de la page Autorisations](permissions.md#rules-of-thumb).

## Types statiques dans `WasmScripting`

Les API utilitaires sont des classes statiques de l’espace de noms `WasmScripting`. Le CCK fournit des implémentations vides qui sont compilées dans `Assembly-CSharp.dll`.

| Type | Membres |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (fonction provisoire qui ne renvoie aucun joueur réel dans la version actuelle du jeu, voir [Réseau](networking.md#authority-patterns)), `Ping` (propriété), `GetServerStartTime()`, `GetServerUptime()`, délégué `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. En l’absence des fonctions utilitaires `CanUseFileStorage` et `RequestUseFileStorage`, appelez directement `WorldPermissions.Request`. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`, propriété statique `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (traité dans le module invité sans import hôte), `GetScopeContext(UnityEngine.Object)` et `GetOwnerContext()` (ces deux méthodes font appel à l’hôte). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Encodage binaire des messages réseau. Consultez la page [BufferReader et BufferWriter](api/buffer-reader-writer.md). |

L’espace de noms `CVR` possède ses propres types statiques.

| Type | Membres |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Déplacements, gravité, saut, téléportation et vitesse du joueur local. Les méthodes de déplacement comme `TeleportTo`, `SetPosition` et `SetVelocity` se trouvent désormais ici. Consultez la page [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Réservé aux mondes. |
| `CVR.CVRInput` | Lecture et remplacement des valeurs des commandes. Consultez la page [CVRInput](api/cvr-input.md). |

## Les listes et les tableaux sont des copies

Les propriétés et méthodes exposées qui renvoient une liste ou un tableau, comme `Dropdown.options`, `Mesh.vertices` ou `Renderer.materials`, fournissent une nouvelle copie à chaque appel. Modifier cette copie (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) ne change rien en jeu. C’est un piège courant quand vous avez l’habitude d’écrire du code Unity. Placez la valeur dans une variable, modifiez-la puis réaffectez-la à la propriété (`renderer.materials = mats;`). Vous pouvez aussi utiliser la méthode prévue par le type (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Les objets de la liste restent accessibles par référence. Un élément `Dropdown.OptionData` désigne par exemple l’objet réel, que vous pouvez modifier directement.

## API supprimées ou déplacées

`BufferReaderWriter` a été supprimé. Utilisez `BufferWriter` pour écrire et `BufferReader` pour lire. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` et les autres méthodes de déplacement du même genre sont passées dans `LocalPlayer.CharacterController`.

Le nom d’utilisateur est accessible sans l’autorisation `AccessUserIdentity`. Seul `GetUserId()` exige cette autorisation du monde.

## Vérifier si une API a changé de place

Si un appel qui compilait auparavant échoue maintenant avec `error CS1061: 'Player' does not contain a definition for 'Username'`, suivez ces étapes dans l’ordre.

1. Cherchez le nouveau nom sur cette page (`GetUsername()`).
2. Consultez les déclarations du CCK (`CVR.Player`, `WasmScripting.Networking` et les autres classes d’implémentation vide dans `Assembly-CSharp.dll`). Elles définissent ce que voit le module invité.
3. Si vous avez encore un doute, cherchez l’import hôte dans les classes de liaison CVR du jeu (`PlayerBindings`, `PropBindings`, etc.). Le nom de l’import suit celui de l’API du module invité. L’appel `player.GetUsername()` correspond à `Player_fn_GetUsername_1`.

## Voir aussi

La page [Fonctions hôtes de CVR](api/cvr-bindings.md) donne les noms exacts des liaisons importées par le module WASM. La page [Écrire un script WASM](authoring.md) présente les étapes de création d’un script. La page [Autorisations](permissions.md) explique pourquoi une lecture de propriété peut lever une exception.
