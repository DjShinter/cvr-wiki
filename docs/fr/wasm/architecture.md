---
title: Architecture de l’environnement WASM
description: Intégration de Wasmtime dans CVR, répartition des liaisons hôtes entre les éditeurs de liens des mondes et des props, et utilisation d’un Store par racine de contenu.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

Au début de chaque session, CVR crée un `Engine` Wasmtime commun et deux `Linker`. Les modules sont instanciés avec l’éditeur de liens des mondes ou, pour les props et les avatars, avec celui des props, qui reprend les mêmes imports à l’exception de ceux réservés aux mondes. Chaque racine de contenu qui porte un module compilé dispose de son propre `Store` et de sa propre `Instance`. Lorsqu’un appel dépasse son budget de calcul, exprimé en millisecondes, Wasmtime l’interrompt au moyen de son mécanisme d’époques. Cette architecture explique pourquoi un appel peut se comporter différemment dans un prop et dans un monde, et comment les références aux objets sont représentées.

## Couches de l’environnement d’exécution [#layers]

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

## Objets partagés de WasmManager [#shared-objects-wasmmanager]

`WasmManager` gère les objets Wasmtime communs à l’ensemble du processus.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` construit la `Config` en activant l’interruption par époque, les types référence, les valeurs de retour multiples, les opérations de mémoire en bloc, les informations de débogage, SIMD et les exceptions WASM. La prise en charge des threads WASM reste désactivée. La méthode crée ensuite l’`Engine` et les deux éditeurs de liens, puis enregistre la table des exceptions (`BindingManager.Initialize`) et les liaisons de chaque éditeur de liens avant de démarrer le thread `WasmEpochTimer` en arrière-plan. Sous Windows, elle règle aussi la résolution du minuteur système à 1 ms pour mesurer précisément le temps écoulé.

CVR fournit sa propre enveloppe de Wasmtime dans l’assembly `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`). Les environnements d’exécution natifs pour `win-x64` et `android-aarch64` se trouvent sous `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Les anciennes versions du CCK fournissaient le package `Wasmtime.Dotnet` 34.0.2.

## Éditeurs de liens des mondes et des props [#two-linkers-world-and-prop]

La classe `WasmScripting.BindingManager`, également fournie avec le CCK, enregistre les liaisons dans les deux éditeurs de liens.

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

`BindProp` se limite aux mêmes implémentations vides et aux appels à `RegisterBindings.RegisterProp` et à `BindManualShared`. Les liaisons enregistrées par `BindManualShared` couvrent `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` ainsi que les API de CVR communes aux deux éditeurs de liens, à savoir Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop et les fonctions utilitaires de WasmUtils.

`WasmScriptingBridge` détermine l’éditeur de liens à utiliser pour chaque machine virtuelle.

| Contenu | Chargement | Éditeur de liens |
| --- | --- | --- |
| Monde | `SetupWasmInScene` après le chargement de la scène du monde | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (tâche de chargement du contenu) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (tâche de chargement du contenu) | `WasmManager.PropLinker` |

La passerelle transmet l’éditeur de liens choisi à `WasmVM.Setup`. En mode de test dans l’éditeur, le CCK choisit lui aussi l’éditeur de liens d’après `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Liaisons réservées aux mondes [#what-only-the-world-linker-has]

| Groupe | Membres |
| --- | --- |
| Classes de liaison entières | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. Les imports de compatibilité rétablissent une surcharge de `Graphics.DrawMeshInstanced` et `RenderParams.lightProbeProxyVolume` dans l’éditeur de liens des props. |
| Création d’objets | `Object.Instantiate*`, `GameObject.AddComponent`, ainsi que les constructeurs et méthodes de création comme `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (à une surcharge près), `new RenderTexture`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Écriture de l’état global | Méthodes d’écriture `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, paramètres d’ombre de `QualitySettings`, `Random.InitState`, enregistrement des données et des liens de `NavMesh`, `NavMeshSurface.BuildNavMesh`. |
| Rendu direct | `Camera.Render*`, tampons de commandes des caméras, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` / `GetData`. |
| API de CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Consultez les pages [Liaisons disponibles](api/bindings-surface.mdx) et [API UnityEngine disponible](api/unity-surface.md) pour le détail par type.

Un module de prop ou d’avatar qui importe une fonction réservée aux mondes peut tout de même être lié, car `WasmVM.FillNonLinkedWithEmptyStubs` associe chaque import de fonction non résolu à une implémentation vide qui met ses résultats à zéro. L’appel reste alors sans effet et renvoie `0`, `false` ou `default`. Lorsqu’un objet est attendu en retour, la fonction fournit la référence `0`, à partir de laquelle le module crée une enveloppe d’objet non nulle puisque seul `-1` représente la référence nulle. Dans un prop, un appel réservé aux mondes peut donc produire un objet qui ne provoquera une erreur qu’à l’usage.

## Liaisons générées et liaisons écrites à la main [#generated-and-hand-written-bindings]

Le jeu et le CCK disposent tous deux de liaisons Unity générées dans l’espace de noms `WasmScripting.Bindings.<Namespace>`, dans `Assembly-CSharp.dll`, à raison d’une classe par type. Parmi ces classes figurent `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` et `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Chaque classe définit les méthodes `BindWorld` et `BindProp`, dont `WasmScripting.Bindings.RegisterBindings` appelle l’une ou l’autre pour chaque type.

Les appels qui nécessitent une conversion particulière des données ou des restrictions d’accès spécifiques passent par des liaisons écrites à la main. Ces liaisons sont définies dans l’espace de noms `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Les liaisons de CVR sont toutes écrites à la main (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` et les autres) et le CCK contient les mêmes classes.

Pour les appels Unity les plus sensibles, des garde-fous (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`) vérifient les arguments et bornent leurs valeurs. La [section sur les garde-fous de la page Limites](limits.md#guards) recense ces classes.

Le jeu dispose aussi d’une classe de liaison de compatibilité avec Unity 2022, `WasmScripting.Bindings.Legacy2022.Legacy2022Links`. `RegisterWorld` et `RegisterProp` l’appellent en dernier et l’autorisent à remplacer les définitions déjà enregistrées. Dans les deux éditeurs de liens, elle associe les anciens noms d’import encore utilisés par le module du CCK (`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` et environ 130 autres) aux membres de Unity 6 correspondants. La section [Imports de compatibilité](api/unity-surface.md#compatibility-imports) en donne la liste.

Le nom des imports suit le modèle `<Type>_<kind>_<Member>_<overload>`, comme dans `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` et `GameObject_ctor_2`. Les API de CVR passent par le module d’importation `CVR` (`Player_fn_GetUserId_1`), tandis que celles de Unity passent par un module qui porte le nom de leur espace de noms (`UnityEngine`, `TMPro`, etc.).

## Environnement d’exécution par racine de contenu avec WasmVM [#per-root-runtime-wasmvm]

Chaque racine dotée d’un `WasmVMAnchor` reçoit un composant `WasmVM`. Cette instance de `WasmVM` gère un `Module`, chargé depuis le cache sur disque si l’empreinte des octets du module correspond, et un `Store` créé à partir de l’`Engine` partagé. Elle conserve aussi l’`Instance` créée par `linker.Instantiate(store, module)` et les données `VMData`, qui regroupent le `WasmAccessManager`, la mémoire `memory` du module invité, ses fonctions exportées `scripting_alloc` et `scripting_raise_exception`, ainsi qu’une référence à la machine virtuelle elle-même.

La machine virtuelle renseigne `VMData.Current` avant chaque appel au module invité. Toutes les liaisons lisent cette variable statique, dont la valeur est propre à chaque thread. Une liaison appelée hors du thread principal lève une exception `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Interruption des appels par époque [#preemption]

`WasmVM.StartEpochTimer` calcule, en millisecondes, le budget disponible d’après la réserve de calcul de la machine virtuelle, puis appelle `WasmManager.StartEpochTimer(store, budgetMs)`, qui fixe à 1 l’échéance en époques du Store et réveille le thread du minuteur. Si le module invité est encore en cours d’exécution à l’expiration du budget, le thread appelle `Engine.IncrementEpoch()` et Wasmtime interrompt le module avec une erreur. La réserve de calcul est plus importante pour les mondes que pour les props et les avatars. Les valeurs figurent dans la [section sur le budget de calcul de la page Limites](limits.md#compute-budget).

## Références aux objets hôtes [#object-handles]

Pour franchir l’ABI, les objets hôtes sont représentés par des références sur 64 bits que construit `WasmAccessManager`. Les 32 bits de poids faible donnent l’indice d’un emplacement et les 32 bits de poids fort indiquent une version. La valeur `-1` représente la référence nulle. Chaque emplacement mémorise également la portée de l’objet (`Self`, `ExternalContent`, etc.) au moment où l’enveloppe est créée. Tout appel qui utilise la référence d’un objet détruit ou remplacé lève une exception `WasmInvalidHandleException` (« Handle ... is stale »).

## Étapes de la compilation [#build-time-summary]

Lors d’une compilation avec le CCK, `WasmBuildProcessor` rassemble tous les `WasmBehaviour` et les scripts répertoriés dans `CCKWasmProjectDescriptor`, puis génère `WasmModule.csproj`, lance `dotnet publish` et stocke `Assets/WasmModule.wasm` sur le composant `WasmVMAnchor` de la racine. Chaque étape est détaillée dans la page [Chaîne de compilation](build-pipeline.md).

## Source [#source]

| Type | Rôle |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, les deux éditeurs de liens et le thread du minuteur d’époque. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Enregistrement par type via `BindWorld` / `BindProp`. |
| `WasmVM` | Store, cache des modules, réserve de calcul et ajout des implémentations vides. |
| `WasmAccessManager` | Table des références et résolution de la portée. |
| `WasmScriptingBridge` | Choix de l’éditeur de liens selon le type de contenu. |

## Pages associées [#related]

La page [Cycle de vie à l’exécution](runtime-lifecycle.md) suit le module depuis son chargement jusqu’à la libération de ses ressources. La page [Autorisations](permissions.md) détaille les contrôles de propriétaire et de portée effectués dans chaque liaison, et la page [Limites](limits.md) présente les budgets de calcul, les garde-fous et les quotas.
