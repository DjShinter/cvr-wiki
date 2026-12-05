---
title: Autorisations des mondes
description: Ce qu’un script de monde CVR peut demander à l’utilisateur, notamment l’accès à son identité, au stockage de fichiers, à un quota de stockage et à des domaines HTTP.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Certaines opérations d’un script de monde nécessitent l’accord de l’utilisateur. Avec `WorldPermissions.Request(...)`, le script peut demander à connaître l’identifiant réel de l’utilisateur, à stocker des fichiers dans la limite d’un quota, à lire des fichiers bruts ou à accéder à une liste de domaines HTTPS. L’utilisateur examine la demande sur une page d’autorisations. Le jeu enregistre ses choix pour chaque monde dans `ChilloutVR/WorldData/{worldId}/WasmPermissions.json`, sous le dossier local des données d’application. L’API est disponible uniquement dans l’éditeur de liens des mondes. Les props et les avatars ne peuvent donc pas l’utiliser.

## Autorisations disponibles

Le type qui regroupe les autorisations côté module invité est `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`). Côté hôte, c’est `WasmWorldPermissions`.

| Champ | Valeur par défaut côté invité | Effet |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Sans cette autorisation, `Player.GetUserId()` renvoie `Guid.Empty` sous forme de chaîne. `GetUsername()` reste accessible. |
| `FileStorageApiAllowed` | `false` | Sans cette autorisation, chaque appel à `FileStorage` lève une exception. |
| `FileStorageReadRawFiles` | `false` | Permet à une lecture de se rabattre sur les fichiers bruts que l’utilisateur a placés dans le dossier `LocalStorage` du monde. Dans la version actuelle du jeu, cette autorisation est aussi nécessaire pour créer un fichier. Consultez [Stockage de fichiers](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 Mio) | Quota en octets. |
| `HttpApiAllowed` | `false` | Le jeu enregistre et diffuse cette valeur. Cette version ne fournit aucune liaison hôte pour HTTP. |
| `HttpAllowedDomains` | Aucune | Chaque entrée doit commencer par `https://`. Sinon, la demande lève une exception avec le message "only https protocol is allowed in http api". |

L’hôte initialise ses autorisations différemment du module invité. Si le monde n’a pas de fichier d’autorisations enregistré, l’hôte crée un `WasmWorldPermissions` dont tous les indicateurs sont désactivés et le quota de stockage vaut 0 jusqu’à ce que l’utilisateur applique une demande.

## Traitement d’une demande

1. Lors de l’événement `CVRGameEventSystem.World.OnWorldLoad` pour un monde créé par un utilisateur, `WorldPermissionsManager` charge `WasmPermissions.json` ou, à défaut, les autorisations vides. Il déclenche `OnPermissionsChanged` et réinitialise l’indicateur qui limite l’affichage à une demande par session. Les VM de monde qui définissent `OnWorldPermissionsChanged` reçoivent l’état actuel.
2. Le script appelle `WorldPermissions.Request(permissions)`. Cet appel passe par la fonction hôte `WorldPermissions_fn_Request_1(structPtr)` du module `CVR`, liée uniquement dans l’éditeur de liens des mondes. La fonction lit une structure `WorldPermissionsMarshalStruct` dans la mémoire du module invité et la convertit.
3. `RequestNewPermissions` ouvre la page seulement si aucune demande n’a encore été affichée pendant cette session et si les autorisations demandées diffèrent des autorisations actuelles (`IsContentsSame`). Un monde peut donc afficher au plus une demande par chargement.
4. `WasmPermissionsPage` affiche une case à cocher par autorisation, un curseur pour le quota de stockage, les domaines demandés sous forme de texte en lecture seule, un bouton qui ouvre le dossier de stockage et le bouton Apply.
5. Quand vous cliquez sur Apply, `AcceptPermissions` enregistre `WasmPermissions.json`. Si l’enregistrement concerne le monde actuellement chargé, la méthode déclenche `OnPermissionsChanged` et remplace `CurrentPermissions`.
6. La VM appelle l’export du module invité `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`. Le module invité transmet ensuite l’événement à chaque comportement qui définit `OnWorldPermissionsChanged`. Seules les VM de monde s’abonnent à cet événement.

## Curseur du quota de stockage

Le curseur de `WasmPermissionsPage` propose 46 valeurs prédéfinies de 1 Kio à 16 Gio (`17179869184` octets).

## Fichiers sur le disque

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` est l’identifiant du monde publié. La page [Stockage de fichiers](file-storage.md) décrit l’organisation des fichiers.

## Lien avec les contrôles d’accès

Les autorisations de monde s’ajoutent à la séparation entre les éditeurs de liens et aux contrôles de propriétaire et de portée décrits dans [Autorisations](permissions.md). Elles ne peuvent pas donner accès au stockage de fichiers à un prop ou à un avatar, car l’éditeur de liens des props ne fournit aucune fonction `FileStorage`.

## Lire l’état actuel

L’API du module invité expose les autorisations actuelles via `WorldPermissions.CurrentPermissions`. En pratique, faites la demande une fois et réagissez dans `OnWorldPermissionsChanged`. Cet événement se déclenche aussi une fois au chargement avec l’état enregistré.

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 1024 * 1024,
        });
    }

    void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadGame();
    }

    void LoadGame() { }
}
```

## Source

| Type | Rôle |
|------|------|
| `WasmWorldPermissions` | Ensemble des autorisations côté hôte. |
| `WorldPermissionsManager` | Chargement, enregistrement et affichage d’une demande par session. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Structure échangée entre le module invité et l’hôte, avec vérification du préfixe `https://`. |
| `WasmPermissionsPage` | Interface et valeurs proposées par le curseur. |
| `WasmScripting.WorldPermissions` | API du module invité. |

## Voir aussi

La page [Autorisations](permissions.md) présente les contrôles qui s’appliquent dans tous les cas. La page [Stockage de fichiers](file-storage.md) décrit l’API que ces autorisations rendent accessible. Les fonctions de [réseau](networking.md) au sein d’une instance ne demandent aucune autorisation de monde.
