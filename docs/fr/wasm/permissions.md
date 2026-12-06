---
title: Autorisations et contrôle d’accès
description: Contrôles qui régissent l’accès des scripts WASM aux API et aux objets de CVR selon l’éditeur de liens, le contexte de propriétaire, la portée de l’objet et les masques de la liaison.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

L’accès d’un script WASM aux API et aux objets dépend de deux niveaux de contrôle. Le type de contenu détermine d’abord quel éditeur de liens fournit les API au script, ce qui exclut les API réservées aux mondes dans les props et les avatars. Dans chaque liaison, `WasmAccessManager.CheckAccess` vérifie ensuite que le contexte de propriétaire du script et la portée de l’objet cible correspondent aux masques inscrits dans le code de la liaison. Si la portée ou le contexte de propriétaire ne correspond pas au masque prévu, la méthode lève une exception `WasmAccessDeniedException`.

## Premier niveau de contrôle par l’éditeur de liens [#layer-1-the-linker]

Depuis le CCK 4.0.2 Preview.3, le jeu ne vérifie plus le contexte d’objet à l’exécution. Il instancie les scripts de monde avec l’éditeur de liens des mondes, et les scripts de prop ou d’avatar avec celui des props (voir [Architecture de l’environnement WASM](architecture.md#two-linkers-world-and-prop)). Comme l’éditeur de liens des props ne définit pas les fonctions réservées aux mondes, telles que `Object.Instantiate`, `FileStorage.WriteFile` ou `RenderSettings.fog = ...`, le jeu associe une implémentation vide à l’import correspondant au chargement. Un premier appel depuis un prop ou un avatar peut donc surprendre, puisque la fonction renvoie une valeur par défaut sans lever d’exception.

| Contenu | Éditeur de liens | Accès aux API réservées aux mondes |
| --- | --- | --- |
| Monde | Éditeur de liens des mondes | Oui |
| Prop | Éditeur de liens des props | Non |
| Avatar | Éditeur de liens des props | Non |

Pour compiler des parties différentes du script selon le type de contenu, utilisez les symboles de préprocesseur `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` et `CVR_SCRIPTING_CONTEXT_AVATAR` (voir [Écriture d’un script WASM](authoring.md#compile-defines)).

## Deuxième niveau de contrôle par le contexte du script [#layer-2-the-script-context]

`CVRScriptContext` établit les contextes d’objet et de propriétaire de la VM d’après le composant `ICleanableContent` présent à la racine du contenu.

| Composant à la racine | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` que le joueur local a fait apparaître | `Prop` | `Self` |
| `CVRSpawnable` qu’un autre joueur a fait apparaître | `Prop` | `Other` |
| Tout autre composant, y compris `CVRAvatar` | `None` | `None` |

Les valeurs de ces contextes figurent dans `CVRScriptObjectContext` et les énumérations associées. Le CCK fournit des copies de ces énumérations, dont `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` a été retiré de l’énumération `CVRScriptObjectContext`. Le budget de calcul reste déterminé par le contexte d’objet (voir [Limites](limits.md#compute-budget)).

:::caution[Scripts d’avatar dans ce build]
Le contexte de propriétaire d’une racine d’avatar vaut `None`. Comme aucun masque de propriétaire n’accepte `None`, pas même `Any`, tout appel d’un script d’avatar à une liaison qui exécute `CheckAccess` échoue dans le build public-scripting du 28 novembre 2026 (identifiant de build 27001621). Les scripts d’avatar gardent accès aux liaisons qui omettent ce contrôle, dont la plupart des méthodes de lecture de CVR, comme `Player.GetAllPlayers` et `Avatar.GetWearer`, ainsi qu’aux appels réseau. Les liaisons Unity générées, même pour de simples accesseurs en lecture comme `Transform.position`, lèvent une exception `WasmAccessDeniedException`. Le mode de test du CCK dans l’éditeur utilise systématiquement `Self` et `Any`, si bien que ce comportement ne se manifeste que dans le client du jeu.
:::

## Portée d’un objet cible [#scope-of-a-target-object]

Lorsque l’hôte crée une référence pour un objet, `WasmAccessManager.GetWrappedObjectScope` enregistre la portée de l’objet en s’arrêtant à la première règle applicable.

1. La portée est `None` pour un objet qui fait partie d’une ressource de prefab. Aucun masque n’accepte cette portée.
2. Si l’objet est interne à CVR (`ContentTools.IsInternalObject`), sa portée est `ExternalContent`.
3. Pour la VM d’un prop, la portée d’un objet enfant de la racine du prop est `Self`.
4. Pour la VM d’un monde, la portée d’un objet de la scène du monde qui se trouve hors de `DontDestroyOnLoad` est `Self`.
5. Tout autre objet, par exemple un autre joueur, un avatar ou un prop, a la portée `ExternalContent`.

Les références aux comportements que le script reçoit ont toujours la portée `Self`. La valeur `GameInternal` figure dans l’énumération et dans les messages d’erreur, mais le jeu ne l’attribue à aucun objet dans cette version.

Un script peut lire la portée d’un objet avec `WasmUtils.GetScopeContext(obj)` et connaître son propre contexte de propriétaire avec `WasmUtils.GetOwnerContext()`.

## CheckAccess [#checkaccess]

`WasmScripting.WasmAccessManager` définit la méthode de contrôle d’accès.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

La méthode vérifie d’abord la portée et lève une exception si `scopeContextMask & targetScopeContext` vaut zéro. Elle passe ensuite au contexte de propriétaire et lève une exception si `ownerContextMask & OwnerContext` vaut zéro. Un échec du contrôle de portée peut produire le message « `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` », tandis qu’un échec du contrôle du contexte de propriétaire peut produire le message « `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` ».

Les liaisons lancent ce contrôle par l’intermédiaire de `WasmBindingUtils.CheckAccess`. Si le contrôle lève une exception, la liaison l’intercepte puis la transmet au module invité par `WasmBindingUtils.RaiseException`, afin que le script puisse la traiter avec `try` et `catch`. L’hôte consigne également chaque exception transmise en tant qu’erreur.

## Exemples [#worked-examples]

### Transform.position [#transformposition]

Dans `TransformLinks`, l’accesseur en lecture et l’accesseur en écriture vérifient chacun un masque de portée différent.

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

Un script peut lire la position de tout composant Transform auquel il a une référence, sauf si le composant appartient à une ressource de prefab. Il peut déplacer uniquement les composants Transform de son propre contenu.

### Prop.Destroy [#propdestroy]

`PropBindings` exige le contexte de propriétaire `Self` et accepte toutes les portées. L’appel est possible depuis un script de monde, dont le contexte de propriétaire est `Any`. Dans le cas d’un prop, seul le client du joueur qui l’a fait apparaître peut exécuter cet appel.

### LocalPlayer.Respawn [#localplayerrespawn]

`LocalPlayerBindings` applique les masques `(Any, Any, Any)`. Comme la fonction figure dans les deux éditeurs de liens, les scripts de monde et de prop peuvent faire réapparaître le joueur local.

## Règles générales [#rules-of-thumb]

Le tableau présente les règles qui s’appliquent à la plupart des liaisons générées, avec des exceptions selon la liaison.

| Type d’appel | Propriétaire | Portée |
| --- | --- | --- |
| Méthodes de lecture d’instance | `Any` | `Self` ou `ExternalContent` |
| Méthodes d’écriture d’instance et méthodes qui modifient l’objet | `Any` | `Self` |
| Paramètres contenant des objets encapsulés | `Any` | En général, le même masque est vérifié pour le paramètre et pour la cible. |
| Fonctions utilitaires statiques sur les types valeur (`Vector3`, `Mathf`, `Quaternion`) | Aucun contrôle | Aucun contrôle. Elles s’exécutent dans le module invité. |
| Méthodes de lecture de CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Généralement aucun contrôle | Généralement aucun contrôle |
| Méthodes de modification de CVR (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, sauf `Self` pour `Prop.Destroy` | `Any` ou la portée de la cible |

En règle générale, la lecture est libre et l’écriture reste limitée au contenu auquel le script appartient. En cas d’échec, le symptôme permet de déterminer quel contrôle a bloqué l’appel.

| Symptôme | Cause et correction |
| --- | --- |
| "requires Self scope" | Vous avez accédé à un objet hors de votre racine de contenu. Utilisez une référence à un enfant de votre propre racine. |
| "requires Self owner context" | L’appel fonctionne uniquement sur le client qui possède le contenu. Vérifiez d’abord `WasmUtils.GetOwnerContext()`. |
| Aucune exception et aucun effet visible | La fonction est réservée aux mondes et votre script s’exécute dans un prop ou un avatar. |

## Source [#source]

| Type | Rôle |
| --- | --- |
| `CVRScriptContext` | Détermine le contexte d’objet et de propriétaire à partir du composant à la racine. |
| `WasmAccessManager` | Table des références, `GetWrappedObjectScope` et `CheckAccess`. |
| `WasmBindingUtils` | Enveloppe de `CheckAccess`, `RaiseException` et noms des contextes de portée et de propriétaire. |
| `WasmAccessDeniedException` | Type de l’exception. |
| `WasmScripting.CVRScriptContext` | Copie du CCK, avec les valeurs de secours `Self` et `Any` utilisées uniquement dans l’éditeur. |

## Pages connexes [#related]

La page [Autorisations des mondes](world-permissions.md) présente les fonctionnalités qui, en plus de ces contrôles, sont soumises à l’accord de l’utilisateur. La page [Architecture de l’environnement WASM](architecture.md) détaille la répartition entre les deux éditeurs de liens et la page [Fonctions hôtes de CVR](api/cvr-bindings.md) indique les masques utilisés par chaque fonction.
