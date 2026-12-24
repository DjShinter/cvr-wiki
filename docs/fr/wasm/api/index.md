---
title: Référence de l’API
description: Les appels accessibles aux scripts WASM de CVR, les noms des imports correspondants et les liaisons disponibles selon que le script s’exécute dans un monde, un prop ou un avatar.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

Un script C# peut appeler des membres de types Unity et de quelques types CVR (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, etc.). À la compilation, chaque appel devient un import WASM, que le jeu résout avec l’éditeur de liens des mondes ou avec celui des props, également utilisé pour les avatars. L’éditeur de liens des mondes reprend toutes les liaisons de celui des props et donne aussi accès à la création d’objets, à l’état global du rendu et de la physique, au calcul sur GPU, à `Input` et aux API World, WorldSettings, WorldPermissions et FileStorage.

Cette section décrit le CCK 4.0.3-Preview.2-WASM (module WASM 0.0.86) pour la version stable 2026.4.0 du jeu, qui prend en charge les scripts (build 27217775 du 8 décembre 2026, branche public-scripting).

## Pages de cette section [#pages-in-this-section]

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

## Transmission d’un appel au jeu [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

À la compilation du script, les adaptateurs du module WASM du CCK convertissent chaque appel à un membre Unity ou CVR en import WASM, par exemple `UnityEngine` pour le module et `Transform_set_position_1` pour le nom de l’import. Dans le jeu, un délégué hôte de l’éditeur de liens des mondes ou des props traite l’import. Il exécute `WasmAccessManager.CheckAccess` avec le masque de propriétaire, le masque de portée et la portée de la cible, puis appelle le membre Unity ou CVR correspondant.

Le CCK télécharge à la compilation le module WASM qui contient les adaptateurs du module invité. Côté hôte, les liaisons sont générées par type dans des classes de la forme `WasmScripting.Bindings.<Namespace>.<Type>Links`, comme `WasmScripting.Bindings.UnityEngine.TransformLinks`, dans `Assembly-CSharp.dll`. Le CCK et le jeu en possèdent chacun une copie. Quelques liaisons Unity sont écrites à la main dans `WasmScripting.Bindings.Manual`, tandis que les API de CVR sont exposées par des classes de liaison telles que `WasmScripting.PlayerBindings`.

## Noms des imports [#import-naming]

Le module WASM auquel appartient un import reprend le nom de l’espace de noms C# du type exposé. Il s’agit de `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` ou, pour les API de CVR, `CVR`. Le nom de l’import suit la même convention dans tous ces modules.

| Forme | Exemple | Signification |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Méthode. Le suffixe `<n>` numérote les surcharges. |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Méthode de lecture d’une propriété |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Méthode d’écriture d’une propriété |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Constructeur |

Pour un type imbriqué, un tiret bas sépare le nom du type englobant de celui du type imbriqué (`ParticleSystem_MainModule`). Les adaptateurs génèrent automatiquement ces noms, qui n’apparaissent que dans les journaux de compilation, les messages d’interruption WASM ou les [données de liaison](bindings-surface.mdx).

## Éditeurs de liens des mondes et des props [#world-linker-versus-prop-linker]

Au démarrage, `WasmManager` crée deux objets `Linker` qui partagent le même `Engine`. Les liaisons sont enregistrées par `BindingManager.BindWorld` pour les mondes et par `BindingManager.BindProp` pour les props. Lors du chargement d’un contenu, `WasmScriptingBridge` instancie son module avec `WasmManager.WorldLinker` s’il s’agit d’un monde, ou avec `WasmManager.PropLinker` s’il s’agit d’un avatar ou d’un prop.

| Groupe de liaisons | Scripts de monde | Scripts de prop | Scripts d’avatar |
| --- | --- | --- | --- |
| Liaisons Unity générées (la plupart des types) | Oui | Oui, sous réserve du contrôle d’accès | Lève une exception (voir ci-dessous) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, les constructeurs de `RenderParams` et tous les appels à `Graphics`, sauf la surcharge de `DrawMeshInstanced` à douze arguments | Oui | Non (implémentations vides) | Non (implémentations vides) |
| Membres de types partagés réservés aux mondes (constructeurs d’objets, méthodes d’écriture de l’état global, rendu direct) | Oui | Non (implémentations vides) | Non (implémentations vides) |
| `Object.Instantiate`, `GameObject.AddComponent` (liaisons écrites à la main) | Oui | Non (implémentations vides) | Non (implémentations vides) |
| Imports de compatibilité avec Unity 2022 (`Rigidbody.velocity`, `drag`, `PhysicMaterial`, `Object.GetInstanceID` et d’autres membres, voir [Imports de compatibilité](unity-surface.md#compatibility-imports)) | Oui | Oui, sous réserve du contrôle d’accès | Lève une exception |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (liaisons écrites à la main, sans contrôle d’accès) | Oui | Oui | Oui |
| `Object.Destroy`, `GameObject.GetComponent*` (liaisons écrites à la main) | Oui | Oui, sous réserve du contrôle d’accès | Lève une exception |
| `CVR` (Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils) | Oui | Oui | Oui (voir ci-dessous) |
| `CVR` (World, WorldSettings, WorldPermissions, FileStorage) | Oui (chaque membre de `World` lève une exception `NotImplementedException`) | Non (implémentations vides) | Non (implémentations vides) |

Parmi les types Unity partagés, le jeu réserve aux mondes les membres qui créent des objets ou modifient l’état global. Pour la création d’objets, c’est le cas de `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()` (à une surcharge près), `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary` ou `Sprite.Create`. Parmi les autres membres réservés figurent tous les accesseurs en écriture de `RenderSettings`, ainsi que `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, les accesseurs en écriture des paramètres d’ombre de `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` et les méthodes des tampons de commandes. La page [Liaisons disponibles](bindings-surface.mdx) les répertorie par type.

Un module de prop ou d’avatar se charge même s’il importe une fonction réservée aux mondes, car `WasmVM.FillNonLinkedWithEmptyStubs` remplace chaque import non résolu par une implémentation vide avant l’instanciation. L’appel est alors sans effet et renvoie `0`, `false`, une structure dont les champs sont à zéro ou une chaîne vide, sans lever d’exception. Lorsque l’appel doit renvoyer un objet, le module reçoit la référence `0` et l’encapsule dans un objet non nul. Comme seule la référence `-1` représente la valeur nulle, un test de nullité ne détecte pas l’absence de l’objet demandé.

Dans cette version du jeu, `CVRScriptContext` ne reconnaît comme racines que `CVRSpawnable` (Prop) et `CVRWorld` (World). Pour un avatar, le contexte d’objet et le contexte de propriétaire valent donc tous deux `None`. `CheckAccess` exige au moins un bit commun entre le masque de propriétaire et le contexte de propriétaire du script. Puisque `None` ne partage aucun bit avec ce masque, toute liaison qui effectue ce contrôle lève une exception `WasmAccessDeniedException` dans un script d’avatar, même si elle accepte n’importe quelle cible. Ce contrôle concerne toutes les méthodes de modification de CVR ainsi que tous les membres Unity à l’exception de `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` et `Object.ToString`.

Les membres sans contrôle d’accès restent utilisables. C’est le cas des méthodes de lecture de `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` et `LocalPlayer.CharacterController`, ainsi que de `Networking.SendMessage`, des autres appels de `Networking` et de `WasmUtils.GetOwnerContext`. La [référence des types](types/) indique individuellement les quelque 137 membres dont la liaison fonctionne dans un avatar. Le code qui s’exécute entièrement dans le module, comme les calculs avec `Vector3`, `Quaternion` et `Mathf`, fonctionne dans tous les contextes puisqu’il ne fait aucun appel à l’hôte.

## Contrôles d’accès [#access-checks]

`CheckAccess` reçoit trois arguments, à savoir le masque de propriétaire requis, le masque de portée requis et la portée de l’objet cible. Le choix de l’éditeur de liens tient déjà compte du contexte d’objet, qui n’entre donc pas dans ce contrôle.

| Axe | Valeurs | Origine |
| --- | --- | --- |
| Propriétaire | `Self`, `Other`, `Any` | Pour un prop, `Self` sur le client du joueur qui l’a fait apparaître et `Other` sur les autres clients. Pour un monde, `Any`. Pour un avatar, `None`. |
| Portée | `Self`, `ExternalContent`, `GameInternal`, `Any` | Déterminée pour chaque référence. `Self` dans votre propre contenu, `ExternalContent` ailleurs et `None` pour les ressources de type prefab. |

Les accesseurs en lecture de Unity exigent généralement la portée `Self | ExternalContent`, et les accesseurs en écriture, la portée `Self`. Un script peut ainsi lire les données d’autres contenus et modifier uniquement celles du contenu auquel il appartient. Les membres statiques et les membres de types valeur n’ont généralement pas d’objet cible, de sorte que leur contrôle d’accès porte uniquement sur le contexte de propriétaire. Ce contrôle réussit pour tous les scripts de monde et de prop et lève une exception pour les scripts d’avatar. La référence des types signale ces membres par la mention « toute cible ». Consultez la page [Autorisations](../permissions.md) pour le détail de ces règles.

## Conventions des tableaux [#reading-the-tables]

| Colonne | Signification |
| --- | --- |
| Import | Nom dans le module `CVR`, sans le préfixe du module. |
| Propriétaire / Portée | Masques transmis à `CheckAccess`. La mention `none` indique que la liaison n’appelle pas `CheckAccess`. |

Les signatures sont exprimées en types WASM. Le type `i32` correspond à une valeur sur 32 bits et sert notamment à représenter les pointeurs et les longueurs dans la mémoire du module invité. Le type `i64`, sur 64 bits, sert à représenter les références d’objets. Les types `f32` et `f64` représentent des nombres à virgule flottante.

## Références et mémoire [#handles-and-memory]

Les objets de l’hôte sont transmis au module invité sous forme de références sur 64 bits, dont les 32 bits de poids faible contiennent l’indice d’un emplacement et les 32 bits de poids fort, son numéro de version. La table de correspondance se trouve dans `WasmAccessManager`.

Une référence d’objet identifie un emplacement dans la table sans pointer vers une adresse mémoire. N’effectuez aucun calcul arithmétique sur cette valeur et ne l’enregistrez pas dans un stockage persistant. Lorsqu’un emplacement est libéré, son numéro de version change, si bien que toute utilisation de l’ancienne référence lève une exception `WasmInvalidHandleException` (« Handle ... is stale »). La référence nulle est représentée par `-1`.

Pour un résultat de taille variable, comme une chaîne ou un tableau, l’hôte appelle la fonction exportée `scripting_alloc(size)` du module invité. Il écrit ensuite dans le tampon obtenu, puis renvoie le pointeur et la longueur du résultat. L’hôte lève ses exceptions dans le module invité par l’intermédiaire de `scripting_raise_exception`, ce qui permet au script de les intercepter en C# avec `try` et `catch`.

## Source [#source]

| Type | Membres concernés |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Choix de l’éditeur de liens selon le type de contenu. |
| `CVRScriptContext` | Détermination des contextes de l’objet et du propriétaire. |
| `WasmAccessManager` | Références, détermination de la portée, `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` et `RegisterProp`. |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Imports de compatibilité avec Unity 2022, enregistrés dans les deux éditeurs de liens. |

## Pages associées [#related]

Consultez l’[architecture](../architecture.md) pour le fonctionnement de l’environnement d’exécution, ainsi que les pages [Autorisations](../permissions.md) et [Limites](../limits.md) pour les restrictions applicables aux scripts.
