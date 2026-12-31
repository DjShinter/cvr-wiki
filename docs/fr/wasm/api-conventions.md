---
title: Conventions de l’API
description: "API WASM de ChilloutVR : méthodes Get et Set des types CVR, propriétés des types Unity, espaces de noms à importer et copies de listes."
tags: [wasm, api, conventions]
sourceHash: "e685847facf2"
---

Les types CVR de l’API WASM utilisent des méthodes `Get` et `Set`, tandis que les types Unity conservent leurs propriétés habituelles. Cette page présente ces conventions, les espaces de noms à importer, quelques différences avec le comportement habituel du code Unity et les noms qui ont changé dans les versions récentes du CCK. L’API continue d’évoluer pendant la phase de test fermée. Consultez cette page lorsqu’un appel qui compilait auparavant ne compile plus.

## Méthodes des types CVR [#methods-on-cvr-types]

Chez les types CVR (`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` et les autres), presque tous les membres qui renvoient des données du jeu sont des méthodes. Leur forme permet de repérer dans le code chaque interrogation du jeu. Lisez une valeur une seule fois par image et conservez-la dans une variable locale plutôt que d’appeler la même méthode de lecture dans une boucle.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;   // UnityEngine also has an Avatar type

public partial class ApiShapes : WasmBehaviour
{
    void Start()
    {
        Player player = LocalPlayer.PlayerObject;
        string name    = player.GetUsername();
        short netId    = player.GetNetworkId();
        AvatarPoint view = player.GetViewPoint();
        Avatar avatar  = player.GetWornAvatar();
        Prop[] props   = player.GetSpawnedProps();

        Player wearer  = avatar.GetWearer();
        string avatarId = avatar.GetContentId();
        Transform root = avatar.GetRootTransform();

        foreach (Prop prop in props)
        {
            Player spawner = prop.GetSpawner();
            Debug.Log("[Api] " + prop.GetName() + " by " + spawner.GetNetworkId());
        }

        Debug.Log("[Api] " + name + " " + netId + " " + avatarId + " " + root.position + " " + view.GetPointPosition() + " " + wearer.GetNetworkId());
    }

    void OnPortalCreated(Portal created)
    {
        Player spawner = created.Spawner;         // still a property
        Vector3 where  = created.GetPosition();   // a method
        bool anchored  = created.IsAnchored();
        Debug.Log("[Api] portal by " + spawner.GetNetworkId() + " at " + where + " anchored " + anchored);
    }
}
```

Cet exemple fonctionne dans les scripts de monde et de prop. Dans un script d’avatar, `GetUsername()` et `root.position` lèvent une exception (voir [Scripts d’avatar](permissions.md#avatar-scripts)).

Quelques propriétés subsistent. `LocalPlayer.PlayerObject` et `Networking.Ping` interrogent le jeu à chaque lecture. Le type `Portal` conserve les propriétés `Spawner`, `RootObject` et `RootTransform` aux côtés de ses méthodes `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()` et `IsAnchored()`. Le type `World` possède la méthode `World.GetCurrentWorld()` et les propriétés `Name` et `ContentId`, mais dans la version actuelle du jeu, ces trois membres échouent dans les scripts de monde. Le jeu lève une exception `NotImplementedException`, qui parvient au script sous la forme d’une `WasmRemoteException` avec le message `The method or operation is not implemented.`

## Propriétés des types Unity [#properties-on-unity-types]

Les types Unity exposés conservent leurs propriétés et méthodes, comme `transform.position`, `rigidbody.mass`, `light.color` ou `text.text` sur un `TextMeshProUGUI`. Chaque accès constitue toujours un appel au jeu et les accesseurs en écriture ne fonctionnent que sur les objets du contenu propre au script (voir [Autorisations](permissions.md#reading-and-changing)). Certains membres Unity ne sont pas exposés. Consultez la [Référence des types](/wasm/api/types/) avant de les utiliser.

Les types valeur comme `Vector3`, `Quaternion`, `Color`, `Matrix4x4` et `Mathf` sont entièrement traités dans le module. Les calculs sur ces types ne nécessitent donc aucun appel au jeu.

## Espaces de noms à importer [#namespaces-to-import]

Commencez chaque script par `using CVR;` et `using WasmScripting;`, puis utilisez les types de l’API sans préfixe d’espace de noms. Certains types, comme `Networking` et `SendType`, se trouvent dans des espaces de noms différents dans l’éditeur Unity et dans le module. Un nom qualifié qui fonctionne dans l’un peut donc empêcher la compilation dans l’autre.

| Type | Utilité |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` et sa variante avec un `Span<byte>`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` et le délégué `OnReceiveMessage`. Dans la version actuelle du jeu, `GetServerStartTime()` renvoie 0. `GetServerUptime()` renvoie donc simplement l’heure Unix actuelle en millisecondes et `GetInstanceOwner()` ne renvoie aucun joueur réel. Voir [Réseau](networking.md). |
| `BufferWriter`, `BufferReader` | Encodage et décodage des messages réseau. Voir [BufferReader et BufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Réservé aux scripts de monde, avec l’autorisation du joueur. Voir [Stockage de fichiers](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` et `CurrentPermissions`. Réservé aux scripts de monde. Voir [Autorisations de monde](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Réservé aux scripts de monde. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)` et `GetObjectContext()`, qui renvoie le type de contenu pour lequel le script a été compilé sans interroger le jeu. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | Déplacements, gravité, saut, téléportation et vitesse du joueur local. Voir [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | Commandes du joueur local et remplacement de leurs valeurs dans les mondes. Voir [Commandes de CVR](api/cvr-input.md). |

Le nom `Avatar` désigne à la fois `CVR.Avatar` et `UnityEngine.Avatar`. Lorsque les deux espaces de noms sont importés, le nom `Avatar` seul ne compile pas (`CS0104`). Ajoutez `using Avatar = CVR.Avatar;` comme dans l’exemple ci-dessus.

## Copies des listes et des tableaux [#lists-and-arrays-are-copies]

Un membre exposé qui renvoie une liste ou un tableau, comme `Dropdown.options`, `Mesh.vertices` ou `Renderer.materials`, fournit au script une nouvelle copie à chaque accès. Modifier cette copie, par exemple avec `dropdown.options.Add(...)` ou `mesh.vertices[0] = ...`, reste sans effet en jeu. Récupérez la valeur dans une variable, modifiez-la, puis réaffectez-la (`renderer.materials = mats;`) ou utilisez la méthode de modification prévue par le type (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Les objets contenus dans ces listes constituent un cas différent. Un élément comme `Dropdown.OptionData` reste une référence à l’objet réel, que le script peut donc modifier directement.

## Appels qui compilent mais restent sans effet [#calls-that-compile-but-do-nothing]

`Debug.DrawLine` et `Debug.DrawRay` compilent mais ne dessinent rien. Les appels réservés aux mondes compilent dans les scripts de prop et d’avatar, où ils renvoient des valeurs par défaut (voir [Fonctionnement des scripts](architecture.md#what-only-world-scripts-can-call)). Certains membres sont déclarés dans le module WASM du CCK mais ne sont pas exposés par le jeu, notamment tous les membres de `CVR.CVRClone`. La page [API non exposées](api/not-exposed.md) les recense.

## API déplacées [#names-that-have-moved]

`BufferReaderWriter` a été supprimé. Utilisez `BufferWriter` pour écrire et `BufferReader` pour lire. Les méthodes de déplacement `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` et les autres sont désormais regroupées dans `LocalPlayer.CharacterController`. Les anciennes propriétés donnant accès aux données du joueur, comme `player.Username`, sont devenues des méthodes comme `player.GetUsername()`.

La lecture du nom d’utilisateur ne nécessite aucune autorisation. Seul `GetUserId()` dépend de l’autorisation de monde `AccessUserIdentity` et renvoie en son absence un identifiant composé uniquement de zéros.

Lorsqu’un appel qui compilait auparavant échoue avec une erreur comme `error CS1061: 'Player' does not contain a definition for 'Username'`, recherchez d’abord le nom de la méthode correspondante (`GetUsername()`), puis consultez la page du type dans la [Référence des types](/wasm/api/types/) ou collez le script dans le [Validateur de scripts](validator.mdx), qui indique les membres existants et propose le plus proche.

## Pages associées [#related]

La page [API CVR](api/cvr-bindings.md) répertorie chaque appel de CVR et ses règles, la page [Écriture d’un script WASM](authoring.md) décrit les règles relatives aux classes de scripts et la page [Autorisations](permissions.md) explique pourquoi un appel peut lever une exception.
