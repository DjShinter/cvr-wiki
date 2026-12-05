---
title: Architecture
description: Comment CVR intègre Wasmtime, répartit les liaisons hôtes entre un éditeur de liens pour les mondes et un autre pour les props, et utilise un Store par racine de contenu.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

À chaque session, CVR crée un `Engine` Wasmtime partagé et deux `Linker`, l’un pour les mondes et l’autre pour les props. Les instances des modules de monde utilisent le premier. Celles des props et des avatars utilisent le second, qui contient les mêmes imports, à l’exception de ceux réservés aux mondes. Chaque racine de contenu qui porte un module compilé dispose de son propre `Store` et de sa propre `Instance`. Wasmtime utilise des époques pour interrompre les appels qui dépassent leur budget de calcul en millisecondes. Consultez cette page pour comprendre pourquoi un appel se comporte différemment dans un prop et dans un monde, ou ce que représente une référence d’objet.

## Couches

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Couche | Contenu |
| --- | --- |
| Votre module WASM (invité) | Il importe des fonctions de `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` et `wasi_snapshot_preview1`. Il exporte `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` et les points d’entrée `scripting_call_*`. |
| ABI de Wasmtime | Les valeurs `i32`, `i64`, `f32` et `f64`, ainsi que la mémoire linéaire du module. |
| `WasmVM` (hôte, une par racine de contenu) | Le `Store`, le `Module`, l’`Instance` et le `VMData` d’un monde, d’un prop ou d’un avatar. |
| Éditeurs de liens des mondes et des props | `BindingManager.BindWorld` et `BindingManager.BindProp` y enregistrent les liaisons. Les mondes utilisent le premier, les props et les avatars utilisent le second. |
| `WasmManager` | Les objets `Config` et `Engine` partagés, accessibles via l’enveloppe `CVR.Wasmtime`. |

## Objets partagés de WasmManager

`WasmManager` gère les objets Wasmtime que tout le processus partage.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` crée la `Config` en activant l’interruption par époque, les types référence, les valeurs de retour multiples, les opérations de mémoire en bloc, les informations de débogage, SIMD et les exceptions WASM. La prise en charge des threads WASM reste désactivée. La méthode crée ensuite l’`Engine` et les deux éditeurs de liens, enregistre la table des exceptions (`BindingManager.Initialize`), configure les liaisons de chacun et lance le thread `WasmEpochTimer` en arrière-plan. Sur Windows, elle règle aussi la résolution du minuteur système à 1 ms pour mesurer précisément le budget de calcul.

L’enveloppe de Wasmtime est l’assembly `CVR.Wasmtime` de CVR (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`). Les environnements d’exécution natifs pour `win-x64` et `android-aarch64` se trouvent dans `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Les anciennes versions du CCK fournissaient le package `Wasmtime.Dotnet` 34.0.2.

## Éditeurs de liens des mondes et des props

`WasmScripting.BindingManager` enregistre les liaisons dans les deux éditeurs de liens. Le CCK contient la même classe.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    WorldBindings.BindMethods(linker);
    WorldSettingsBindings.BindMethods(linker);
    WorldPermissionsBindings.BindMethods(linker);
    FileStorageBindings.BindMethods(linker);
}
```

`BindProp` se limite aux mêmes implémentations vides, à `RegisterBindings.RegisterProp` et à `BindManualShared`. C’est `BindManualShared` qui fournit `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` et les API de CVR communes aux deux éditeurs de liens. Il s’agit de Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop et des fonctions utilitaires de WasmUtils.

`WasmScriptingBridge` choisit l’éditeur de liens qu’utilise chaque machine virtuelle.

| Contenu | Chargement | Éditeur de liens |
| --- | --- | --- |
| Monde | `SetupWasmInScene` après le chargement de la scène du monde | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (tâche de chargement du contenu) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (tâche de chargement du contenu) | `WasmManager.PropLinker` |

Le mode de test du CCK dans l’éditeur fait le même choix à partir de `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Liaisons réservées aux mondes

| Groupe | Membres |
| --- | --- |
| Classes de liaison entières | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Création d’objets | `Object.Instantiate*`, `GameObject.AddComponent`, ainsi que les constructeurs et méthodes de création comme `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Écriture de l’état global | Méthodes d’écriture `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, paramètres d’ombre de `QualitySettings`, `Random.InitState`, enregistrement des données et des liens de `NavMesh`, `NavMeshSurface.BuildNavMesh`. |
| Rendu direct | `Camera.Render*`, tampons de commandes des caméras, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` / `GetData`. |
| API de CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Pour les listes par type, consultez les pages [Liaisons disponibles](api/bindings-surface.mdx) et [API UnityEngine disponible](api/unity-surface.md).

Un module de prop ou d’avatar qui importe une fonction réservée aux mondes passe quand même l’édition de liens. `WasmVM.FillNonLinkedWithEmptyStubs` remplace chaque import de fonction non résolu par une implémentation vide qui met les résultats à zéro. L’appel reste sans effet et renvoie `0`, `false` ou `default`. Lorsqu’un appel doit renvoyer un objet, il renvoie la référence `0`. Comme seul `-1` représente la référence nulle, le module crée une enveloppe d’objet non nulle. C’est pourquoi, dans un prop, un appel réservé aux mondes peut vous renvoyer un objet qui ne provoquera une erreur qu’au moment où vous l’utiliserez.

## Liaisons générées et liaisons écrites à la main

Les liaisons Unity générées se trouvent dans `WasmScripting.Bindings.<Namespace>`, à raison d’une classe par type, dans le fichier `Assembly-CSharp.dll` du jeu et du CCK. C’est le cas de `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` et `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Chaque classe comporte une méthode `BindWorld` et une méthode `BindProp`. `WasmScripting.Bindings.RegisterBindings` appelle l’une ou l’autre pour chaque type.

Les appels qui nécessitent une conversion particulière des données ou des restrictions supplémentaires passent par des liaisons écrites à la main, dans les classes de `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Toutes les liaisons CVR sont écrites à la main (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` et les autres). Le CCK en contient une copie.

Les appels Unity qui demandent des précautions passent par des garde-fous (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`) qui bornent et valident leurs arguments. La [section sur les garde-fous de la page Limites](limits.md#guards) les répertorie.

Les anciennes versions du jeu enregistraient aussi `Legacy2022Links`, une classe de liaison pour la compatibilité avec Unity 2022, dans les deux éditeurs de liens. Dans la version actuelle, les anciens noms d’import correspondent à des implémentations vides. La page [API non exposées](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds) les répertorie.

Les noms d’import suivent le modèle `<Type>_<kind>_<Member>_<overload>`, comme `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` et `GameObject_ctor_2`. Les API de CVR utilisent le module d’importation `CVR` (`Player_fn_GetUserId_1`). Les API Unity utilisent un module du même nom que leur espace de noms (`UnityEngine`, `TMPro`, etc.).

## Environnement d’exécution par racine de contenu avec WasmVM

Chaque racine qui porte un `WasmVMAnchor` reçoit un composant `WasmVM` (`WasmVM`). La machine virtuelle possède un `Module`, chargé depuis le cache sur disque si l’empreinte des octets du module correspond, et un `Store` créé à partir de l’`Engine` partagé. Elle possède également l’`Instance` créée par `linker.Instantiate(store, module)` et un `VMData` qui contient le `WasmAccessManager`, la `memory` du module invité, les exports `scripting_alloc` et `scripting_raise_exception` du module invité et une référence à la machine virtuelle.

`VMData.Current` est une variable statique propre à chaque thread. Chaque liaison la lit et la machine virtuelle la renseigne avant chaque appel au module invité. Une liaison appelée hors du thread principal lève `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Préemption

`WasmVM.StartEpochTimer` calcule un budget en millisecondes à partir de la réserve de calcul de la machine virtuelle, puis appelle `WasmManager.StartEpochTimer(store, budgetMs)`. Cet appel fixe à 1 l’échéance en époques du Store et réveille le thread du minuteur. Si l’appel au module invité est toujours en cours quand le budget est épuisé, le thread appelle `Engine.IncrementEpoch()` et Wasmtime interrompt l’exécution du module avec une erreur. Les mondes disposent d’une réserve plus grande que les props et les avatars. Consultez les valeurs dans la [section sur le budget de calcul de la page Limites](limits.md#compute-budget).

## Références d’objets

Les objets hôtes traversent l’ABI sous forme de références sur 64 bits générées par `WasmAccessManager`. Les 32 bits de poids faible contiennent l’indice d’un emplacement, les 32 bits de poids fort contiennent une version, et `-1` représente la référence nulle. Chaque emplacement conserve aussi la portée de l’objet (`Self`, `ExternalContent`, etc.) au moment où il a été placé dans une enveloppe. Si vous utilisez la référence d’un objet détruit ou remplacé, l’appel lève `WasmInvalidHandleException` ("Handle ... is stale").

## Étapes de la compilation

Quand vous compilez avec le CCK, `WasmBuildProcessor` recense tous les `WasmBehaviour` et les scripts répertoriés dans `CCKWasmProjectDescriptor`. Il génère `WasmModule.csproj`, lance `dotnet publish` et stocke `Assets/WasmModule.wasm` sur le `WasmVMAnchor` de la racine. La page [Chaîne de compilation](build-pipeline.md) détaille chaque étape.

## Source

| Type | Rôle |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, les deux éditeurs de liens et le thread du minuteur d’époque. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Enregistrement par type via `BindWorld` / `BindProp`. |
| `WasmVM` | Store, cache des modules, réserve de calcul et ajout des implémentations vides. |
| `WasmAccessManager` | Table des références et résolution de la portée. |
| `WasmScriptingBridge` | Choix de l’éditeur de liens selon le type de contenu. |

## Voir aussi

La page [Cycle de vie à l’exécution](runtime-lifecycle.md) suit un module du chargement au déchargement. La page [Autorisations](permissions.md) explique les contrôles de propriétaire et de portée effectués dans chaque liaison. La page [Limites](limits.md) présente le budget de calcul, les garde-fous et les quotas.
