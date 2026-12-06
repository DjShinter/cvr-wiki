---
title: Autorisations des mondes
description: Autorisations supplémentaires qu’un script de monde ChilloutVR peut demander à l’utilisateur, notamment pour accéder à son identité, stocker des fichiers dans la limite d’un quota ou accéder à des domaines HTTP.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Un script de monde peut demander l’accord de l’utilisateur via `WorldPermissions.Request(...)` pour accéder à son identifiant réel, stocker des fichiers dans la limite d’un quota demandé, lire des fichiers bruts ou accéder à des domaines HTTPS qu’il précise dans la demande. L’utilisateur examine la demande sur la page d’autorisations et le jeu conserve les décisions propres à chaque monde dans `ChilloutVR/WorldData/{worldId}/WasmPermissions.json`, sous le dossier local des données d’application.

Seul l’éditeur de liens des mondes fournit cette API, qui reste donc inaccessible aux scripts de prop et d’avatar.

## Autorisations disponibles [#the-permission-set]

Le module invité utilise `WasmScripting.WorldPermissions` pour transmettre une demande. Il consulte aussi l’ensemble des autorisations en vigueur sous la forme d’un `WasmScripting.WorldPermissions`. L’hôte représente cet ensemble par un `WasmWorldPermissions`.

| Champ | Valeur par défaut côté invité | Effet |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Sans cette autorisation, `Player.GetUserId()` renvoie `Guid.Empty` sous forme de chaîne. `GetUsername()` reste accessible. |
| `FileStorageApiAllowed` | `false` | Sans cette autorisation, chaque appel à `FileStorage` lève une exception. |
| `FileStorageReadRawFiles` | `false` | Permet à une lecture de se rabattre sur les fichiers bruts que l’utilisateur a placés dans le dossier `LocalStorage` du monde. Dans la version actuelle du jeu, cette autorisation est aussi nécessaire pour créer un fichier. Consultez [Stockage de fichiers](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 Mio) | Quota en octets. |
| `HttpApiAllowed` | `false` | Le jeu enregistre et diffuse cette valeur. Cette version ne fournit aucune liaison hôte pour HTTP. |
| `HttpAllowedDomains` | Aucune | Chaque entrée doit commencer par `https://`. Sinon, la demande lève une exception avec le message "only https protocol is allowed in http api". |

Ces valeurs par défaut sont celles du module invité. En l’absence de fichier d’autorisations pour le monde, l’hôte crée un `WasmWorldPermissions` dont tous les indicateurs d’autorisation sont désactivés et le quota de stockage est fixé à zéro. Ces valeurs restent en vigueur jusqu’à ce que l’utilisateur applique une demande.

## Traitement d’une demande [#request-flow]

1. Au chargement d’un monde créé par un utilisateur, l’événement `CVRGameEventSystem.World.OnWorldLoad` amène `WorldPermissionsManager` à charger `WasmPermissions.json` ou à utiliser, à défaut, un ensemble d’autorisations vide. Le gestionnaire déclenche ensuite `OnPermissionsChanged` et réinitialise l’indicateur qui limite l’affichage des demandes à une fois par session. Les VM de monde qui définissent `OnWorldPermissionsChanged` reçoivent l’état des autorisations à ce stade.
2. L’appel du script à `WorldPermissions.Request(permissions)` passe par la fonction hôte `WorldPermissions_fn_Request_1(structPtr)` du module `CVR`, que seul l’éditeur de liens des mondes rend accessible. Cette fonction lit la structure `WorldPermissionsMarshalStruct` dans la mémoire du module invité, puis la convertit pour l’hôte.
3. `RequestNewPermissions` ouvre la page d’autorisations si deux conditions sont réunies. Aucune demande ne doit avoir été affichée pendant la session et la comparaison (`IsContentsSame`) doit montrer que les autorisations demandées diffèrent de celles en vigueur. La page peut donc s’ouvrir au plus une fois par chargement du monde.
4. La page `WasmPermissionsPage` propose une case à cocher pour chaque indicateur d’autorisation et un curseur pour régler le quota de stockage. Elle affiche aussi les domaines demandés sous forme de texte en lecture seule et comporte un bouton d’ouverture du dossier de stockage ainsi que le bouton Apply.
5. Le bouton Apply appelle `AcceptPermissions`, qui écrit les décisions dans `WasmPermissions.json`. Si le fichier concerne le monde actuellement chargé, la méthode déclenche `OnPermissionsChanged` et remplace `CurrentPermissions`.
6. La VM appelle la fonction exportée par le module invité, `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`, puis le module transmet l’événement à tous les comportements qui définissent `OnWorldPermissionsChanged`. L’abonnement à cet événement est réservé aux VM de monde.

## Curseur du quota de stockage [#storage-slider]

Dans `WasmPermissionsPage`, le curseur se cale sur l’un des 46 paliers de quota, de 1 Kio à 16 Gio (`17179869184` octets).

## Organisation des fichiers sur le disque [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

Le dossier nommé `{worldId}` porte l’identifiant du monde publié. Son arborescence est détaillée dans [Stockage de fichiers](file-storage.md).

## Lien avec les contrôles d’accès [#relation-to-access-checks]

Les autorisations de monde complètent la séparation entre les éditeurs de liens et les contrôles de propriétaire et de portée décrits dans [Autorisations et contrôle d’accès](permissions.md). Comme aucune fonction `FileStorage` ne figure dans l’éditeur de liens des props, ces autorisations ne peuvent ouvrir l’accès au stockage de fichiers ni aux props ni aux avatars.

## Consultation des autorisations en vigueur [#reading-the-current-state]

Dans le module invité, les autorisations en vigueur sont accessibles via `WorldPermissions.CurrentPermissions`. En règle générale, envoyez la demande une seule fois et traitez les changements d’autorisations dans `OnWorldPermissionsChanged`, qui se déclenche également une fois au chargement pour communiquer l’état enregistré.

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

## Source [#source]

| Type | Rôle |
|------|------|
| `WasmWorldPermissions` | Ensemble des autorisations côté hôte. |
| `WorldPermissionsManager` | Chargement, enregistrement et affichage d’une demande par session. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Structure échangée entre le module invité et l’hôte, avec vérification du préfixe `https://`. |
| `WasmPermissionsPage` | Interface et valeurs proposées par le curseur. |
| `WasmScripting.WorldPermissions` | API du module invité. |

## Voir aussi [#related]

La page [Autorisations et contrôle d’accès](permissions.md) décrit les contrôles qui s’appliquent dans tous les cas, tandis que [Stockage de fichiers](file-storage.md) présente l’API que ces autorisations rendent accessible. Les [échanges réseau](networking.md) au sein d’une instance se passent d’autorisation de monde.
