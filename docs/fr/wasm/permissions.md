---
title: Autorisations et contrôle d’accès
description: Comment CVR limite l’accès des scripts WASM selon leur éditeur de liens, leur contexte de propriétaire, la portée des objets et les contrôles propres à chaque liaison.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

Deux niveaux de contrôle déterminent ce à quoi un script WASM peut accéder. D’abord, le type de contenu détermine l’éditeur de liens utilisé. Les API réservées aux mondes sont absentes de celui des props et des avatars. Ensuite, dans chaque liaison, `WasmAccessManager.CheckAccess` compare le contexte de propriétaire du script et la portée de l’objet cible aux masques définis dans la liaison. Si une vérification échoue, la méthode lève une exception `WasmAccessDeniedException`.

## Premier niveau de contrôle par l’éditeur de liens

Depuis le CCK 4.0.2 Preview.3, le contexte d’objet n’est plus vérifié à l’exécution. Les mondes sont instanciés avec l’éditeur de liens des mondes, les props et les avatars avec celui des props (voir [Architecture](architecture.md#two-linkers-world-and-prop)). Les fonctions réservées aux mondes, comme `Object.Instantiate`, `FileStorage.WriteFile` ou `RenderSettings.fog = ...`, sont absentes de l’éditeur de liens des props. Au chargement, une implémentation vide tient lieu d’import. Dans un prop ou un avatar, l’appel renvoie donc une valeur par défaut sans lever d’exception, ce qui peut surprendre.

| Contenu | Éditeur de liens | Accès aux API réservées aux mondes |
| --- | --- | --- |
| Monde | Éditeur de liens des mondes | Oui |
| Prop | Éditeur de liens des props | Non |
| Avatar | Éditeur de liens des props | Non |

Pour choisir le code à compiler selon le contexte, utilisez les symboles de préprocesseur `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` et `CVR_SCRIPTING_CONTEXT_AVATAR` (voir [Écrire un script WASM](authoring.md#compile-defines)).

## Deuxième niveau de contrôle par le contexte du script

`CVRScriptContext` détermine le contexte de la VM à partir du composant `ICleanableContent` de la racine.

| Composant à la racine | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` que le joueur local a fait apparaître | `Prop` | `Self` |
| `CVRSpawnable` qu’un autre joueur a fait apparaître | `Prop` | `Other` |
| Tout autre composant, y compris `CVRAvatar` | `None` | `None` |

Les contextes sont définis par `CVRScriptObjectContext` et les énumérations associées. Le CCK en fournit une copie dans `WasmScripting.CVRScriptObjectContext` et les types associés.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` ne fait plus partie des valeurs de `CVRScriptObjectContext`. Le contexte d’objet détermine toujours le budget de calcul (voir [Limites](limits.md#compute-budget)).

:::caution[Avatar scripts in this build]
Une racine d’avatar reçoit le contexte de propriétaire `None`. Aucun masque de propriétaire n’accepte `None`, y compris `Any`. Dans la version public-scripting du 28 novembre 2026 (identifiant de build 27001621), toute liaison qui appelle `CheckAccess` échoue donc pour un script d’avatar. Ces scripts peuvent toujours utiliser les liaisons qui sautent le contrôle, notamment la plupart des méthodes de lecture de CVR, comme `Player.GetAllPlayers` et `Avatar.GetWearer`, ainsi que les appels réseau. Les liaisons Unity générées, y compris les simples méthodes de lecture comme `Transform.position`, lèvent une exception `WasmAccessDeniedException`. Le mode de test du CCK dans l’éditeur utilise toujours `Self` et `Any`. Vous ne verrez donc ce comportement qu’en testant dans le client.
:::

## Portée d’un objet cible

Quand l’hôte encapsule un objet dans une référence, `WasmAccessManager.GetWrappedObjectScope` enregistre sa portée selon la première règle qui s’applique.

1. L’objet fait partie d’une ressource de prefab. Sa portée est `None`, qu’aucun masque n’accepte.
2. C’est un objet interne de CVR (`ContentTools.IsInternalObject`). Sa portée est `ExternalContent`.
3. La VM appartient à un prop et l’objet est un enfant de la racine du prop. Sa portée est `Self`.
4. La VM appartient à un monde et l’objet se trouve dans la scène du monde, hors de `DontDestroyOnLoad`. Sa portée est `Self`.
5. Pour tout autre objet, par exemple un autre joueur, un avatar ou un prop, la portée est `ExternalContent`.

Les références aux comportements transmises à votre script ont toujours la portée `Self`. La valeur `GameInternal` figure dans l’énumération et apparaît dans les messages d’erreur. Dans cette version, aucune partie du code ne l’attribue.

Depuis votre script, `WasmUtils.GetScopeContext(obj)` vous donne la portée d’un objet et `WasmUtils.GetOwnerContext()` vous indique le contexte de propriétaire du script.

## CheckAccess

Le contrôle est défini dans `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

La méthode vérifie d’abord la portée. Elle lève une exception si `scopeContextMask & targetScopeContext` vaut zéro. Elle vérifie ensuite le propriétaire et lève une exception si `ownerContextMask & OwnerContext` vaut zéro. Si le contrôle de portée échoue, vous obtenez un message comme `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`. Pour un échec du contrôle de propriétaire, vous obtenez un message comme `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`.

Les liaisons passent par `WasmBindingUtils.CheckAccess`. La liaison intercepte l’exception et la transmet au module invité avec `WasmBindingUtils.RaiseException`. Vous pouvez donc l’intercepter avec `try` et `catch`. L’hôte consigne aussi chaque exception transmise comme une erreur.

## Exemples

### Transform.position

Dans `TransformLinks`, les méthodes de lecture et d’écriture utilisent des masques de portée différents.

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

Vous pouvez lire la position de tous les Transform auxquels vous avez une référence, à l’exception des ressources de prefab. Vous ne pouvez déplacer que les Transform de votre propre contenu.

### Prop.Destroy

`PropBindings` exige un contexte de propriétaire `Self` et accepte toutes les portées. Les scripts de monde (contexte de propriétaire `Any`) peuvent appeler cette méthode. Pour un prop, seul le script exécuté sur le client du joueur qui l’a fait apparaître peut l’appeler.

### LocalPlayer.Respawn

`LocalPlayerBindings` vérifie les masques `(Any, Any, Any)`. La fonction existe dans les deux éditeurs de liens, donc les scripts de monde comme ceux de prop peuvent faire réapparaître le joueur local.

## Règles générales

Ce tableau décrit le comportement de la plupart des liaisons générées. Certaines appliquent des règles différentes.

| Type d’appel | Propriétaire | Portée |
| --- | --- | --- |
| Méthodes de lecture d’instance | `Any` | `Self` ou `ExternalContent` |
| Méthodes d’écriture d’instance et méthodes qui modifient l’objet | `Any` | `Self` |
| Paramètres contenant des objets encapsulés | `Any` | En général, le même masque est vérifié pour le paramètre et pour la cible. |
| Fonctions utilitaires statiques sur les types valeur (`Vector3`, `Mathf`, `Quaternion`) | Aucun contrôle | Aucun contrôle. Elles s’exécutent dans le module invité. |
| Méthodes de lecture de CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Généralement aucun contrôle | Généralement aucun contrôle |
| Méthodes de modification de CVR (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, sauf `Self` pour `Prop.Destroy` | `Any` ou la portée de la cible |

En général, vous pouvez lire librement, mais seules les écritures dans votre propre contenu sont autorisées. Si un appel échoue, le symptôme vous indique quel contrôle l’a bloqué.

| Symptôme | Cause et correction |
| --- | --- |
| "requires Self scope" | Vous avez accédé à un objet hors de votre racine de contenu. Utilisez une référence à un enfant de votre propre racine. |
| "requires Self owner context" | L’appel fonctionne uniquement sur le client qui possède le contenu. Vérifiez d’abord `WasmUtils.GetOwnerContext()`. |
| Aucune exception et aucun effet visible | La fonction est réservée aux mondes et votre script s’exécute dans un prop ou un avatar. |

## Source

| Type | Rôle |
| --- | --- |
| `CVRScriptContext` | Détermine le contexte d’objet et de propriétaire à partir du composant à la racine. |
| `WasmAccessManager` | Table des références, `GetWrappedObjectScope` et `CheckAccess`. |
| `WasmBindingUtils` | Enveloppe de `CheckAccess`, `RaiseException` et noms des contextes de portée et de propriétaire. |
| `WasmAccessDeniedException` | Type de l’exception. |
| `WasmScripting.CVRScriptContext` | Copie du CCK, avec les valeurs de secours `Self` et `Any` utilisées uniquement dans l’éditeur. |

## Voir aussi

La page [Autorisations du monde](world-permissions.md) présente les fonctionnalités soumises à l’accord de l’utilisateur en plus de ces contrôles. La page [Architecture](architecture.md) explique le rôle des deux éditeurs de liens. La page [Fonctions hôtes de CVR](api/cvr-bindings.md) indique les masques utilisés par chaque fonction.
