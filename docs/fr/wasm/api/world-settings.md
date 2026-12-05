---
title: Paramètres du monde
description: "CVR.WorldSettings permet à un script de monde de masquer les props ou les joueurs distants pour le joueur local."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Avec `CVR.WorldSettings`, un script de monde peut masquer les props ou les autres joueurs pour le joueur local, par exemple pendant une séquence scriptée. Les deux méthodes disponibles, `SetPropVisibility(bool)` et `SetPlayerVisibility(bool)`, modifient ce que le joueur local voit et ce qu’il peut faire. Ces liaisons sont réservées aux scripts de monde. Dans un prop ou un avatar, les imports pointent vers des implémentations vides et les appels restent sans effet.

## Signature de l’API

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visible);
        public static void SetPlayerVisibility(bool visible);
    }
}
```

L’implémentation du CCK contient aussi `SetPropUsability`, `SetPenVisibility` et `SetPenUsability`. Ces méthodes sont en commentaire et n’ont aucune liaison hôte, vous ne pouvez donc pas les appeler.

## Liaisons hôtes

| Import (module `CVR`) | Propriétaire | Portée | Appel dans le jeu |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

Seul `BindingManager.BindWorld` enregistre `WorldSettingsBindings`. Les scripts qui passent par `BindProp` n’ont donc pas accès à ces méthodes. Consultez la [Référence de l’API](index.md#world-linker-versus-prop-linker).

## Visibilité des props

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

D’après la documentation de l’implémentation du CCK, quand la visibilité des props est désactivée, le joueur local ne peut plus en faire apparaître et ne voit plus ceux que les autres joueurs font apparaître. Les props déjà présents sont désactivés et restent chargés. Le téléchargement et l’instanciation des props sont suspendus.

Ce réglage est propre à chaque client. Le script du monde s’exécute sur tous les clients. Si vous faites cet appel sans condition, le réglage s’applique donc à tous les joueurs de l’instance, chacun sur sa machine.

## Visibilité des joueurs

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

D’après la documentation de l’implémentation du CCK, quand la visibilité des joueurs est désactivée, le joueur local ne voit plus les autres joueurs et ne peut plus communiquer par la voix. Les autres joueurs peuvent encore le voir. Les props et les stylos continuent de fonctionner normalement.

## Remarques

Ces deux réglages sont dépourvus de méthode de lecture et d’événement de changement. Conservez dans vos propres champs les valeurs que vous avez définies.

Au déchargement du monde, `WorldLoader` rétablit la visibilité des props et des joueurs. Dans votre monde, le réglage reste en vigueur jusqu’à ce que vous le modifiiez. Remettez donc la visibilité à `true` à la fin de votre séquence.

## Source

| Type | Rôle |
| --- | --- |
| `CVR.WorldSettings` | API C# et méthodes en commentaire. |
| `WasmScripting.WorldSettingsBindings` | Liaison hôte du CCK. |
| `WorldSettingsBindings` | Liaison hôte du jeu. |

## Voir aussi

Consultez les pages [Fonctions hôtes de CVR](cvr-bindings.md) et [Autorisations](../permissions.md).
