---
title: Référence de l’API
description: Les appels disponibles dans les scripts WASM de CVR, les noms de leurs imports et les liaisons propres aux scripts de monde, de prop et d’avatar.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

Votre script C# appelle des membres de types Unity et de quelques types CVR (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, etc.). À la compilation, chaque appel devient un import WASM. Le jeu résout cet import avec l’un de ses deux éditeurs de liens, celui des mondes pour les scripts de monde et celui des props pour les scripts de prop et d’avatar. L’éditeur de liens des mondes reprend toutes les liaisons de celui des props et y ajoute la création d’objets, l’état global du rendu et de la physique, le calcul sur GPU, `Input` et les API World, WorldSettings, WorldPermissions et FileStorage.

Cette section couvre le CCK 4.0.3-Preview.2-WASM (module WASM 0.0.86) avec le jeu sur la branche public-scripting du 2026-11-28 (build 27001621).

## Pages de cette section

| Page | Contenu |
| --- | --- |
| [Liaisons disponibles](bindings-surface.mdx) | Tous les types Unity qui disposent d’une liaison, classés par espace de noms, avec leur disponibilité dans les mondes et les props |
| [Fonctions hôtes de CVR](cvr-bindings.md) | Tous les imports du module `CVR`, regroupés par API, avec leurs contrôles d’accès |
| [LocalPlayer.CharacterController](character-controller.md) | Déplacement, gravité, saut et téléportation du joueur local |
| [API UnityEngine disponible](unity-surface.md) | Guide pratique des types Unity que vous utiliserez dans vos scripts |
| [API non exposées](not-exposed.md) | Ce que le bac à sable laisse de côté et les solutions de remplacement |
| [Attributs disponibles](available-attributes.md) | Attributs pris en charge par la chaîne d’outils WASM |
| [BufferReader et BufferWriter](buffer-reader-writer.md) | Outils de conversion en données binaires pour les messages réseau et le contenu des fichiers |
| [Commandes de CVR](cvr-input.md) | Lire et remplacer les commandes du joueur local avec `CVR.CVRInput` |
| [Caméras de CVR](cvr-camera.md) | Implémentations vides de `CVR.CVRCamera` et leur état dans cette version |
| [Paramètres du monde](world-settings.md) | Régler la visibilité locale des props et des joueurs avec `CVR.WorldSettings` |

## Comment un appel arrive au jeu

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Votre script se compile avec les adaptateurs du module WASM du CCK. Ils convertissent chaque appel à un membre Unity ou CVR en import WASM, par exemple un import du module `UnityEngine` nommé `Transform_set_position_1`. Côté jeu, un délégué hôte dans l’éditeur de liens des mondes ou des props prend en charge cet import. Il exécute `WasmAccessManager.CheckAccess` (propriétaire, portée et portée de la cible), puis appelle Unity ou CVR.

Les adaptateurs du module invité sont fournis dans le module WASM que le CCK télécharge à la compilation. Côté hôte, il existe une classe `WasmScripting.Bindings.<Namespace>.<Type>Links` générée pour chaque type, par exemple `WasmScripting.Bindings.UnityEngine.TransformLinks` dans `Assembly-CSharp.dll`. Le CCK et le jeu en contiennent chacun une copie. Quelques liaisons Unity sont écrites à la main dans `WasmScripting.Bindings.Manual`. Les API de CVR se trouvent dans des classes de liaison comme `WasmScripting.PlayerBindings`.

## Noms des imports

Chaque import appartient à un module WASM nommé d’après l’espace de noms C# du type concerné. Les modules sont `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` et `CVR` pour les API de CVR. Les noms des imports suivent les formes ci-dessous.

| Forme | Exemple | Signification |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Méthode. Le suffixe `<n>` numérote les surcharges. |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Méthode de lecture d’une propriété |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Méthode d’écriture d’une propriété |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Constructeur |

Un tiret bas sépare le nom du type englobant de celui du type imbriqué (`ParticleSystem_MainModule`). Les adaptateurs génèrent ces noms pour vous. Vous les rencontrerez surtout dans les journaux de compilation, les messages d’erreur WASM ou les [données de liaison](bindings-surface.mdx).

## Éditeurs de liens des mondes et des props

Au démarrage, `WasmManager` crée deux objets `Linker` qui partagent le même `Engine`. `BindingManager.BindWorld` enregistre les liaisons des mondes et `BindingManager.BindProp` celles des props. Au chargement du contenu, `WasmScriptingBridge` instancie le module du monde avec `WasmManager.WorldLinker` et chaque module d’avatar ou de prop avec `WasmManager.PropLinker`.

| Groupe de liaisons | Scripts de monde | Scripts de prop | Scripts d’avatar |
| --- | --- | --- | --- |
| Liaisons Unity générées (la plupart des types) | Oui | Oui, sous réserve du contrôle d’accès | Lève une exception (voir ci-dessous) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, les constructeurs de `RenderParams` et tous les appels à `Graphics` | Oui | Non (implémentations vides) | Non (implémentations vides) |
| Membres de types partagés réservés aux mondes (constructeurs d’objets, méthodes d’écriture de l’état global, rendu direct) | Oui | Non (implémentations vides) | Non (implémentations vides) |
| `Object.Instantiate`, `GameObject.AddComponent` (liaisons écrites à la main) | Oui | Non (implémentations vides) | Non (implémentations vides) |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (liaisons écrites à la main, sans contrôle d’accès) | Oui | Oui | Oui |
| `Object.Destroy`, `GameObject.GetComponent*` (liaisons écrites à la main) | Oui | Oui, sous réserve du contrôle d’accès | Lève une exception |
| `CVR` (Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils) | Oui | Oui | Oui (voir ci-dessous) |
| `CVR` (World, WorldSettings, WorldPermissions, FileStorage) | Oui (chaque membre de `World` lève une exception `NotImplementedException`) | Non (implémentations vides) | Non (implémentations vides) |

Parmi les types partagés, les membres Unity réservés aux mondes servent à créer des objets ou à modifier l’état global. Il s’agit par exemple de `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()`, `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, de toutes les méthodes d’écriture de `RenderSettings`, de `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, des méthodes d’écriture des paramètres d’ombre de `QualitySettings`, de `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` et des méthodes liées aux tampons de commandes. La page [Liaisons disponibles](bindings-surface.mdx) les répertorie par type.

Un module de prop ou d’avatar qui importe une fonction réservée aux mondes se charge quand même. Avant l’instanciation, `WasmVM.FillNonLinkedWithEmptyStubs` fournit une implémentation vide pour chaque import non résolu. L’appel est sans effet et renvoie `0`, `false`, une structure remplie de zéros ou une chaîne vide, sans lever d’exception. Si l’appel renvoie un objet, le module reçoit la référence `0` et l’enveloppe dans un objet non nul, puisque seule la référence `-1` représente une valeur nulle. Votre test de nullité passe donc alors que l’objet obtenu ne correspond pas à celui demandé.

Dans cette version du jeu, `CVRScriptContext` reconnaît uniquement les racines `CVRSpawnable` (Prop) et `CVRWorld` (World). Pour la racine d’un avatar, le contexte de l’objet et celui du propriétaire valent donc tous deux `None`. `CheckAccess` exige au moins un bit commun entre le masque de propriétaire et le contexte de propriétaire du script. `None` n’en partage aucun. Dans un script d’avatar, toute liaison qui vérifie l’accès lève donc une exception `WasmAccessDeniedException`, même si elle accepte n’importe quelle cible. Cela concerne tous les membres Unity sauf `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` et `Object.ToString`, ainsi que toutes les méthodes de modification de CVR. Les membres sans contrôle restent utilisables. Cela inclut les méthodes de lecture de `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` et `LocalPlayer.CharacterController`, ainsi que `Networking.SendMessage`, les autres appels de `Networking` et `WasmUtils.GetOwnerContext`. Environ 137 des membres qui disposent d’une liaison fonctionnent dans un avatar. La [Référence des types](types/) les signale un par un. Le code qui ne fait aucun appel à l’hôte, comme les calculs avec `Vector3`, `Quaternion` et `Mathf`, s’exécute dans le module et fonctionne partout.

## Contrôles d’accès

`CheckAccess` prend trois arguments. Il reçoit le masque de propriétaire requis, le masque de portée requis et la portée de l’objet cible. Le choix de l’éditeur de liens règle déjà l’accès selon le contexte de l’objet, ce qui dispense de vérifier ce contexte ici.

| Axe | Valeurs | Origine |
| --- | --- | --- |
| Propriétaire | `Self`, `Other`, `Any` | Pour un prop, `Self` sur le client du joueur qui l’a fait apparaître et `Other` sur les autres clients. Pour un monde, `Any`. Pour un avatar, `None`. |
| Portée | `Self`, `ExternalContent`, `GameInternal`, `Any` | Déterminée pour chaque référence. `Self` dans votre propre contenu, `ExternalContent` ailleurs et `None` pour les ressources de type prefab. |

En général, les méthodes de lecture de Unity exigent la portée `Self | ExternalContent` et les méthodes d’écriture exigent `Self`. Vous pouvez ainsi lire les autres contenus et modifier uniquement le vôtre. Les membres statiques et les membres de types valeur n’ont généralement pas d’objet cible. Leur contrôle porte uniquement sur le contexte de propriétaire. Il réussit dans tous les scripts de monde et de prop et lève une exception dans les scripts d’avatar. Les pages de référence des types affichent alors la mention « toute cible ». Consultez les [Autorisations](../permissions.md).

## Lire les tableaux

| Colonne | Signification |
| --- | --- |
| Import | Nom dans le module `CVR`, sans le préfixe du module. |
| Propriétaire / Portée | Masques transmis à `CheckAccess`. La mention `none` indique que la liaison n’appelle pas `CheckAccess`. |

Les signatures utilisent les types WASM. `i32` est une valeur sur 32 bits, également utilisée pour les pointeurs et les longueurs dans la mémoire du module invité. `i64` est une valeur sur 64 bits utilisée pour les références d’objets. `f32` et `f64` sont des flottants.

## Références et mémoire

Les objets hôtes passent d’un côté à l’autre sous forme de références sur 64 bits. Une référence contient un indice d’emplacement dans ses 32 bits de poids faible et un numéro de version dans ses 32 bits de poids fort. `WasmAccessManager` contient la table de correspondance.

Traitez la référence comme une valeur opaque. Évitez tout calcul arithmétique dessus et ne la stockez pas de façon persistante. Quand son emplacement est libéré, le numéro de version change. Réutiliser l’ancienne référence lève une exception `WasmInvalidHandleException` (« Handle ... is stale »). La référence nulle vaut `-1`.

Pour un résultat de taille variable, comme une chaîne ou un tableau, l’hôte appelle la fonction exportée `scripting_alloc(size)` du module invité. Il écrit dans le tampon obtenu, puis renvoie un pointeur et une longueur. L’hôte transmet ses exceptions au module invité par `scripting_raise_exception`. Vous pouvez donc les intercepter en C# avec `try` et `catch`.

## Source

| Type | Membres concernés |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Choix de l’éditeur de liens selon le type de contenu. |
| `CVRScriptContext` | Détermination des contextes de l’objet et du propriétaire. |
| `WasmAccessManager` | Références, détermination de la portée, `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` et `RegisterProp`. |

## Voir aussi

Consultez les pages [Architecture](../architecture.md), [Autorisations](../permissions.md) et [Limites](../limits.md).
