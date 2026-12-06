---
title: Paramètres du monde
description: "Un script de monde peut utiliser CVR.WorldSettings pour masquer les props ou les joueurs distants sur le client local."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

`CVR.WorldSettings` permet à un script de monde de masquer les props ou les autres joueurs sur le client local, par exemple le temps d’une séquence. Les deux méthodes disponibles, `SetPropVisibility(bool)` et `SetPlayerVisibility(bool)`, modifient à la fois ce que le joueur local voit et les actions qu’il peut effectuer. Leurs liaisons sont réservées aux scripts de monde, de sorte que les imports correspondants aboutissent à des implémentations vides dans les scripts de prop ou d’avatar, où les appels restent sans effet.

## Déclaration de l’API [#shape]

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

L’implémentation vide fournie dans le CCK contient aussi `SetPropUsability`, `SetPenVisibility` et `SetPenUsability`. Ces trois méthodes figurent en commentaire et sont dépourvues de liaison hôte, ce qui les rend inaccessibles.

## Liaisons hôtes [#host-bindings]

| Import (module `CVR`) | Propriétaire | Portée | Appel dans le jeu |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

Seul `BindingManager.BindWorld` enregistre `WorldSettingsBindings`. Ces liaisons sont absentes de `BindProp`, ce qui réserve les deux méthodes aux scripts de monde. Consultez la [Référence de l’API](index.md#world-linker-versus-prop-linker) pour le détail.

## Visibilité des props [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

D’après la documentation de l’implémentation du CCK, lorsque les props sont masqués, le joueur local ne peut plus en faire apparaître et ne voit plus ceux que les autres joueurs font apparaître. Les props déjà présents restent chargés, mais sont désactivés. Le téléchargement et l’instanciation des props sont suspendus.

Ce réglage s’applique séparément sur chaque client. Comme le script du monde s’exécute sur tous les clients, un appel effectué sans condition applique le réglage à tous les joueurs de l’instance, chacun sur sa machine.

## Visibilité des joueurs [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

D’après la documentation de l’implémentation du CCK, le joueur local cesse de voir les autres joueurs et ne peut plus communiquer par la voix lorsque la visibilité des joueurs est désactivée. Les autres joueurs le voient toujours, et le réglage n’a aucun effet sur les props ni sur les stylos.

## Suivi et rétablissement de la visibilité [#notes]

Conservez dans des champs du script les valeurs attribuées à ces réglages, car aucune méthode de lecture ni aucun événement de changement ne permet de les suivre.

Au déchargement du monde, `WorldLoader` rétablit la visibilité des props et des joueurs, ce qui évite que les réglages persistent dans le monde suivant. Ils restent cependant en vigueur dans le monde courant tant qu’aucun appel ne les modifie. Rétablissez donc la visibilité à `true` à la fin de la séquence.

## Source [#source]

| Type | Rôle |
| --- | --- |
| `CVR.WorldSettings` | API C# et méthodes en commentaire. |
| `WasmScripting.WorldSettingsBindings` | Liaison hôte du CCK. |
| `WorldSettingsBindings` | Liaison hôte du jeu. |

## Pages associées [#related]

Pour en savoir plus sur ces liaisons et leurs conditions d’accès, consultez les pages [Fonctions hôtes de CVR](cvr-bindings.md) et [Autorisations](../permissions.md).
