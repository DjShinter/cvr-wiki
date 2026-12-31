---
title: Accès des scripts aux objets
description: "Objets lisibles et modifiables en WASM dans les mondes, props et avatars de ChilloutVR, appel réservé au propriétaire et exception en cas de refus."
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "e08ab2fd2623"
---

Un script peut lire la plupart des objets dont il obtient une référence. Il peut uniquement modifier les objets de son propre contenu, et un appel, `Prop.Destroy()`, est réservé au client propriétaire du contenu. Cette page précise ce qui appartient au script selon le type de contenu, monde, prop ou avatar, les conséquences d’un refus d’accès et les pratiques à suivre pour respecter ces règles.

Ces règles sont indépendantes des [Autorisations de monde](world-permissions.md), que le joueur accorde dans une boîte de dialogue pour permettre au monde d’utiliser le stockage de fichiers, son identifiant utilisateur ou les requêtes web.

## Récapitulatif des règles [#the-rules-at-a-glance]

| | Script de monde | Script de prop | Script d’avatar (version actuelle du jeu) |
| --- | --- | --- | --- |
| API disponible | Toutes les API | Ni création d’objets, ni paramètres globaux, ni commandes via l’API Unity, ni services de monde (voir [Appels réservés aux scripts de monde](architecture.md#what-only-world-scripts-can-call)) | Comme pour un prop |
| Objets modifiables | Tous les objets de la scène du monde | Les objets propres au prop | Aucun |
| Objets accessibles en lecture | Tous les objets accessibles, hormis les ressources de type prefab | Les mêmes | Uniquement via les méthodes et accesseurs en lecture de CVR sans contrôle d’accès |
| `Prop.Destroy()`, seul appel réservé au propriétaire | Autorisé sur tous les clients | Uniquement sur le client du joueur qui a fait apparaître le prop | Jamais |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` pour le joueur qui a fait apparaître le prop, `Other` sur les autres clients | `None` |

## Contenu propre au script [#what-counts-as-your-own-content]

Pour un script de monde, tous les objets de la scène du monde font partie de son contenu. Les joueurs, leurs avatars, les props, les portails et les objets ajoutés par le jeu pour ses menus et ses systèmes restent en dehors de cette scène, même s’ils sont présents dans le monde. Un script de monde peut donc les lire, mais ne peut pas les modifier.

Pour un script de prop, son contenu comprend l’objet qui porte le composant CVR Spawnable et tous ses descendants. Le monde, les autres props, les joueurs et les avatars sont extérieurs à ce contenu.

Les ressources assignées aux champs dans l’Inspector, comme les matériaux, les maillages, les textures et les clips audio, appartiennent au contenu du script. Un prefab du projet n’appartient à aucun contenu. Tout appel soumis à un contrôle d’accès échoue sur cette ressource, y compris sa lecture ou son instanciation avec `Instantiate`. Placez l’objet à copier dans la scène ou dans le prop (il peut rester inactif) et référencez cet objet. Les copies créées avec `Instantiate` appartiennent au même contenu que l’original.

Le jeu détermine si un objet appartient au contenu du script dès que celui-ci en obtient une première référence. Ce résultat reste définitif, même si l’objet change ensuite de parent. `WasmUtils.GetScopeContext(obj)` renvoie ce résultat, à savoir `CVRScriptScopeContext.Self` pour les objets propres au script, `ExternalContent` pour les autres objets accessibles et `None` pour les ressources de type prefab.

## Lecture et modification [#reading-and-changing]

La plupart des accesseurs en lecture des objets Unity, comme `transform.position`, `renderer.enabled` ou `light.color`, fonctionnent sur les objets propres au script et sur tous les autres objets accessibles. Les accesseurs en écriture et les méthodes qui modifient un objet, comme l’affectation de `transform.position`, `SetActive`, `Destroy` ou `AudioSource.Play`, fonctionnent uniquement sur les objets propres au script. Certains membres obéissent à des règles particulières, détaillées sur leur page dans la [Référence des types](/wasm/api/types/).

La plupart des méthodes et accesseurs en lecture de CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, les accesseurs en lecture de `LocalPlayer.CharacterController`) ainsi que les appels à `Networking` ne procèdent à aucun contrôle. Certains appels CVR acceptent n’importe quelle cible, quel que soit son propriétaire. `LocalPlayer.Respawn()`, les méthodes de déplacement de `LocalPlayer.CharacterController`, `Portal.SetPosition` et `SetRotation`, ainsi que les méthodes de gestion des calques de collision de `Avatar` et `Prop` fonctionnent depuis les scripts de monde et de prop sur tous les clients. Un script de prop s’exécute sur tous les clients qui ont chargé le prop et autorisent ses scripts à s’exécuter (par défaut, le client du joueur qui a fait apparaître le prop et ceux de ses amis). Un appel à `LocalPlayer.CharacterController.MoveTo(...)` sans condition dans un prop déplace donc le joueur local sur chacun de ces clients. Exécutez ce type d’appel uniquement sur le client concerné, par exemple à la pression d’un bouton, qui déclenche l’action uniquement pour le joueur qui l’a pressé, ou après avoir vérifié `WasmUtils.GetOwnerContext()`.

## Refus d’accès [#when-a-call-is-refused]

Un appel refusé lève une exception. Le jeu inscrit d’abord le message suivant dans le journal.

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

Il lève ensuite une exception dans le script. Dans la version actuelle du jeu, il s’agit d’une `WasmScripting.WasmRemoteException` (et non d’une `WasmAccessDeniedException`). Interceptez donc `Exception` et lisez son message. Celui-ci nomme l’appel et précise la règle qui a entraîné son refus.

| Message | Signification |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | Le script a tenté de modifier un objet extérieur à son contenu. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | L’objet est une ressource de type prefab, à laquelle aucun script ne peut accéder. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | L’appel fonctionne uniquement sur le client du propriétaire, ici le joueur qui a fait apparaître le prop. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | Un script d’avatar a rencontré un contrôle d’accès (voir ci-dessous). |

Le premier mot de chaque message est le nom que le jeu donne au membre appelé, suivi d’un numéro qui distingue les surcharges. `Transform_set_position_1` correspond à l’accesseur en écriture de `transform.position`, `Transform_get_position_1` à son accesseur en lecture et `Prop_fn_Destroy_1` à `Prop.Destroy()`.

Si le script n’intercepte pas l’exception, le reste du traitement de cet événement est ignoré et le module consigne à nouveau l’exception sous forme d’erreur (voir [Exécution des scripts](architecture.md#when-your-script-throws)). Les joueurs ne voient rien.

Un appel indisponible pour le type de contenu, comme `FileStorage.WriteFile` ou l’affectation de `RenderSettings.fog` dans un prop, reste sans effet, sans exception ni message dans le journal. Si l’appel renvoie un résultat, celui-ci vaut la valeur par défaut. Vérifiez le type de contenu avant ces appels plutôt que leur résultat après coup.

## Scripts d’avatar [#avatar-scripts]

Dans la version actuelle du jeu, un script d’avatar s’exécute sans propriétaire sur tous les clients, y compris celui du joueur qui porte l’avatar. Aucun contrôle d’accès n’accepte ce contexte. Tout membre soumis à un contrôle lève donc une exception, ce qui concerne presque tous les membres Unity, même les accesseurs en lecture comme `transform.position` et `Time.deltaTime`, ainsi que `Player.GetUsername()`. Les lectures échouent avec le message `... requires Any owner context, this script runs as None.` et les modifications des objets de l’avatar échouent avec `... requires Self scope, the target object is ExternalContent.`, car les objets de l’avatar ne sont pas considérés comme le contenu propre au script. Le mode de test du CCK dans l’éditeur ne reproduit pas ce comportement. Un script d’avatar qui y fonctionne peut donc échouer en jeu.

Les appels qui fonctionnent encore comprennent `Debug.Log` et les méthodes apparentées, `Object.ToString` et `Object.GetHashCode`, les méthodes et accesseurs en lecture de CVR sans contrôle (`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, les lectures de `Avatar`, `AvatarPoint`, `Prop` et `Portal`, `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, les appels à `Networking` et les calculs en C# standard sur `Vector3`, `Quaternion` et `Mathf`. Pour toute action visible ou synchronisée sur le réseau, placez la logique dans un prop que le joueur qui porte l’avatar fait apparaître ou attache à son avatar (voir [Bascule d’accessoire](/wasm/examples/avatar/accessory-toggle/)).

Ce script d’avatar utilise uniquement des appels qui fonctionnent.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;

// Avatar script: only CVR getters without an access check work in the current game build.
public partial class AvatarReader : WasmBehaviour
{
    private int frames;

    void Update()
    {
        if (++frames % 600 != 0) return;   // counting frames needs no game call

        Avatar avatar = Avatar.GetCurrentAvatar();
        Player wearer = avatar.GetWearer();
        Vector3 head = wearer.GetViewPoint().GetPointPosition();
        Debug.Log("[AvatarReader] " + avatar.GetName() + " worn by " + wearer.GetNetworkId() + ", head at " + head);

        // transform.position, SetActive, Time.deltaTime and GetUsername throw here.
    }
}
```

## Exemples pratiques [#worked-examples]

### Déplacement des éléments d’un prop [#a-prop-moving-its-own-parts]

Un prop peut déplacer ses objets enfants et lire les autres objets. Ce script vérifie qu’un objet appartient au prop avant de le modifier et intercepte tout de même l’exception si la vérification se révèle erronée.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class PropMover : WasmBehaviour
{
    public Transform lid;           // a child of this prop
    public Transform somethingElse; // any object, maybe outside the prop

    void Start()
    {
        lid.localPosition += Vector3.up * 0.1f;   // allowed: inside your own content

        Vector3 seen = somethingElse.position;     // reading works on any object you can reach
        if (WasmUtils.GetScopeContext(somethingElse) != CVRScriptScopeContext.Self)
        {
            Debug.Log("[Mover] not ours, only reading it at " + seen);
            return;
        }

        try
        {
            somethingElse.position = seen + Vector3.forward;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Mover] " + e.GetBaseException().Message);
        }
    }
}
```

### Appels réservés au propriétaire [#owner-only-calls]

`Prop.Destroy()` est le seul appel réservé au propriétaire. Seule la copie du script de prop exécutée sur le client qui l’a fait apparaître, ou un script de monde, peut l’effectuer. Sur le client du joueur qui a fait apparaître le prop, l’appel supprime le prop pour tout le monde. Sur tout autre client, par exemple lorsqu’un script de monde réagit à la pression d’un bouton par un joueur, il masque uniquement le prop sur ce client. Vérifiez d’abord le propriétaire pour éviter une exception sur les autres clients.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PropCleaner : WasmBehaviour
{
    [ExternallyVisible]
    public void DeleteThisProp()
    {
        // Only the spawner's copy may delete the prop. Other clients would throw.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        Prop.GetCurrentProp().Destroy();
    }
}
```

### Lecture des joueurs et déplacement des objets d’un monde [#a-world-reading-players-and-moving-its-own-objects]

Un script de monde peut lire les données de tous les joueurs et déplacer uniquement les objets du monde. Celui-ci dirige une flèche vers le joueur qui se trouve le plus haut.

```csharp
using System.Collections.Generic;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PlayerTracker : WasmBehaviour
{
    public Transform pointer;   // an object in this world
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        // In a world, OnPlayerJoined also reports the players who were already in the
        // instance when you joined, so OnPlayerJoined skips anyone already in the list.
        players.AddRange(Player.GetAllPlayers());
    }

    void OnPlayerJoined(Player player) { if (!players.Contains(player)) players.Add(player); }
    void OnPlayerLeft(Player player)   { players.Remove(player); }

    void Update()
    {
        Player highest = null;
        float best = float.MinValue;
        foreach (Player p in players)
        {
            if (p == null) continue;
            float y = p.GetViewPoint().GetPointPosition().y;   // reading another player is allowed
            if (y > best) { best = y; highest = p; }
        }

        if (highest != null)
            pointer.position = highest.GetViewPoint().GetPointPosition() + Vector3.up * 0.5f;   // writing your own object
    }
}
```

## Dépannage [#rules-of-thumb]

| Symptôme | Cause et solution |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | Le script a modifié un objet extérieur à son contenu. Référencez un objet enfant du monde ou du prop concerné, ou adressez une demande au propriétaire sur le réseau. |
| `the target object is None` | La référence désigne une ressource de type prefab. Référencez un objet de la scène ou du prop. |
| `requires Self owner context, this script runs as Other` | L’appel fonctionne uniquement sur le client du joueur qui a fait apparaître le prop. Vérifiez d’abord `WasmUtils.GetOwnerContext()` ou envoyez un message à ce joueur. |
| `this script runs as None` | Un script d’avatar a rencontré un contrôle d’accès. Utilisez uniquement les appels indiqués dans [Scripts d’avatar](#avatar-scripts) ou transférez la logique dans un prop. |
| Aucune exception, aucun effet | L’appel est réservé aux mondes et le script est dans un prop ou un avatar. Utilisez `#if CVR_SCRIPTING_CONTEXT_WORLD` (voir [Écriture de scripts](authoring.md#compile-defines)). |
| Fonctionnement dans l’éditeur, mais pas en jeu | Le mode de test dans l’éditeur exécute chaque script en tant que propriétaire avec un accès complet. Effectuez les tests en jeu. Pour le code réservé au propriétaire, testez un build envoyé avec un deuxième client, car le contenu chargé via Build & Test existe uniquement sur le client local. |

## Ressources complémentaires [#related]

La page [Exécution des scripts](architecture.md) explique les types de contenu et les références aux objets. La page [Autorisations de monde](world-permissions.md) présente les fonctionnalités soumises à l’accord du joueur et la page [API CVR](api/cvr-bindings.md) précise les règles de chaque appel CVR.
