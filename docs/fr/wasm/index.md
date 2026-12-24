---
title: Scripts WASM
description: Exécution des scripts C# dans le bac à sable Wasmtime de ChilloutVR, guides sur l’architecture, l’écriture de scripts et les autorisations, référence de l’API et exemples.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

Dans ChilloutVR, les scripts C# s’exécutent sous forme de modules WebAssembly dans le bac à sable de l’environnement d’exécution Wasmtime intégré au jeu. Le CCK les compile avec la chaîne d’outils NativeAOT de la préversion de .NET 10 et le SDK WASI 25, puis le client charge un module par racine de contenu, soit un par monde, par prop ou par avatar. L’API complète est réservée aux mondes. Pour les props et les avatars, elle ne couvre ni la création d’objets, ni les réglages globaux, ni les services propres aux mondes.

La documentation de cette section s’appuie sur le CCK 4.0.3-Preview.2-WASM (module WASM 0.0.86) et sur la version stable 2026.4.0 avec prise en charge des scripts (build 27217775 du 8 décembre 2026, branche public-scripting).

> Le contenu WASM fonctionne déjà sur la branche public-scripting, qui suit la version stable, ainsi que sur public-nightly. Le CCK WASM qui permet de compiler ce contenu reste en phase de test à accès restreint. Il est prévu que les scripts WASM remplacent à terme les scripts Lua dans ChilloutVR. L’API et la chaîne d’outils continuent d’évoluer d’une version du CCK à l’autre.

## Scripts de monde, de prop et d’avatar [#world-prop-and-avatar-scripts]

| | Monde | Prop | Avatar |
| --- | --- | --- | --- |
| Éditeur de liens de l’hôte | Éditeur de liens des mondes | Éditeur de liens des props | Éditeur de liens des props |
| Budget de calcul par appel | 10 à 200 ms | 2 à 50 ms | 2 à 50 ms |
| Création d’objets (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture` et la plupart des surcharges de `new Texture2D`) | Oui | Non | Non |
| Paramètres globaux de rendu, de physique, de temps et de qualité | Oui | Non | Non |
| `Input`, shaders de calcul, `Graphics` (à l’exception d’une surcharge de `DrawMeshInstanced`) | Oui | Non | Non |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Oui | Non | Non |
| API Player, Prop, Portal, Networking et LocalPlayer | Oui | Oui | Uniquement les membres sans contrôle d’accès (les méthodes de lecture et `Networking`) |
| Membres Unity avec contrôle d’accès (presque tous, dont `transform.position`) | Oui | Oui, sur les cibles autorisées par le contrôle | Non, ils lèvent une exception |
| Contexte de propriétaire | `Any` | `Self` pour le joueur qui a fait apparaître le prop, `Other` ailleurs | `None` dans cette version |

Dans un script de prop ou d’avatar, un appel réservé aux mondes reste sans effet à l’exécution, même si la compilation et le chargement aboutissent. Les avatars sont soumis à une restriction supplémentaire dans la version actuelle du jeu. Tout appel à un membre qui effectue un contrôle d’accès lève une exception, ce qui concerne tous les membres Unity à l’exception de `Debug.Log*`, `Object.ToString` et `Object.GetHashCode`. Parmi les membres qui disposent d’une liaison, environ 137 sont utilisables dans un script d’avatar, principalement des méthodes de lecture de CVR. Les pages [Architecture](architecture.md) et [Autorisations](permissions.md) détaillent ces restrictions.

Pour écrire un script de prop, commencez par le [guide des scripts de props](/wasm/prop-scripting/). Il indique quels appels sont disponibles et lesquels ne produisent ni effet ni erreur. Il explique aussi comment détecter les clics et comment viser et lancer un rayon depuis le point de vue du joueur.

## Vérifications avant l’écriture d’un script [#before-you-write-code]

La compilation aboutit même lorsqu’un appel vise un membre Unity dépourvu de liaison ou réservé aux mondes. Selon le membre, l’appel renvoie alors `0`, `false`, un vecteur nul ou une référence non `null` qui provoque un échec dès sa première utilisation. Le journal ne signale aucune erreur dans ces cas.

Avant de faire appel à un membre, vérifiez sa fiche dans la [référence des types](/wasm/api/types/) ou dans les [liaisons disponibles](/wasm/api/bindings-surface/), puis consultez la page consacrée au type de contenu concerné, car le comportement peut différer de celui d’Unity. Le tableau ci-dessous revient sur les points qui prêtent le plus souvent à confusion chez les créateurs et les assistants IA.

| Question | Réponse dans la version actuelle du jeu |
| --- | --- |
| Un prop peut-il lire la souris ou le clavier ? | `UnityEngine.Input` est réservé aux mondes. Lisez `CVR.CVRInput`. En mode bureau, le bouton gauche de la souris correspond à `InteractRight` et le bouton droit à `GripRight`. Voir [Commandes de CVR](/wasm/api/cvr-input/). |
| Les événements `OnMouseDown` et les autres événements `OnMouse*` se déclenchent-ils ? | Non, quel que soit le type de contenu. Voir [Événements](/wasm/events/). |
| Un prop peut-il lancer un rayon ? | Oui. Toutes les requêtes de `Physics` ont une liaison pour les props, y compris les surcharges avec `Ray` et `QueryTriggerInteraction`. Seule la modification de `Physics.gravity` est réservée aux mondes. |
| D’où part la visée d’un prop ? | Utilisez `Camera.main` (en lecture seule) ou, si elle est indisponible, `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Quel client exécute le code qui lit les commandes ? | Chaque client exécute le script. Conditionnez la lecture des commandes à `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, qui est vrai uniquement pour le joueur qui a fait apparaître le prop. |
| Un prop peut-il créer des objets ou ajouter des composants ? | Non. Dans un prop, `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` et la plupart des constructeurs de textures ont des implémentations vides. Intégrez tout au prop à l’avance, puis activez ou désactivez les éléments voulus. Les petits objets représentant des valeurs, comme `new MaterialPropertyBlock()` et `new Keyframe(...)`, fonctionnent. C’est aussi le cas de `new PhysicMaterial()` et de la surcharge à huit arguments de `new Texture2D(...)`, que les imports de compatibilité du jeu avec Unity 2022 exposent également aux props. |
| Que peut appeler un script d’avatar ? | Uniquement les membres sans contrôle d’accès. Cela comprend les méthodes de lecture de CVR (celles de `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` et `CharacterController`), ainsi que `Networking`, `WasmUtils.GetOwnerContext` et `Debug.Log*`. Tout le reste, y compris `transform.position` et `SetActive`, lève une exception `WasmAccessDeniedException` dans la version actuelle du jeu. `GetOwnerContext()` vaut `None` et les messages envoyés depuis la copie du joueur qui porte l’avatar ne parviennent jamais aux autres clients. Placez donc la logique qui doit être visible ou passer par le réseau dans un prop attaché. Voir [Avatar : afficher ou masquer les accessoires](/wasm/examples/avatar/accessory-toggle/). |
| `Rigidbody.velocity` fonctionne-t-il ? | Oui, dans les mondes et les props. Le jeu enregistre les imports de compatibilité avec Unity 2022 dans les deux éditeurs de liens. Les noms d’Unity 2022 fournis par le module du CCK donnent ainsi accès aux membres correspondants d’Unity 6. La propriété `velocity` lit et modifie `linearVelocity`, tandis que `drag` et `angularDrag` correspondent à `linearDamping` et `angularDamping`. `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` et une soixantaine d’autres membres sont accessibles par le même mécanisme. Comme pour tout accesseur en écriture, une modification exige que la cible appartienne au même contenu que le script. Cette condition s’applique aussi à `GetInstanceID`. Dans les avatars, ces appels lèvent une exception, comme tout appel soumis à un contrôle d’accès. Consultez la page [API non exposées](/wasm/api/not-exposed/#unity-2022-names). |
| Un script peut-il piloter un CVR Wheel Hub Controller ? | Les composants de véhicule du CCK n’ont pas de liaison WASM. Pilotez leurs commandes via un Animator, lisez la vitesse via un CVR Parameter Stream ou pilotez vous-même `WheelCollider`. Voir [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Un monde peut-il enregistrer des fichiers ? | Oui, avec `FileStorage` une fois que l’utilisateur a accordé `FileStorageApiAllowed`. Dans la version actuelle du jeu, la création d’un fichier exige aussi `FileStorageReadRawFiles`. Le mode de test de l’éditeur utilise un code de stockage plus récent qui masque ce problème. Voir [Stockage de fichiers](/wasm/file-storage/#differences-in-the-current-game-build). |
| Les joueurs qui rejoignent l’instance plus tard reçoivent-ils les messages réseau précédents ? | Non. Dans `Start`, demandez l’état actuel au propriétaire. Voir [Réseau](/wasm/networking/). |

## Accès aux pages en texte brut [#reading-these-pages-as-plain-text]

La version Markdown d’une page est accessible en ajoutant `.md` à son adresse, comme dans https://cvr.wiki/wasm/events.md ou https://cvr.wiki/wasm/prop-scripting.md. Une requête à l’adresse habituelle renvoie le même contenu si elle inclut l’en-tête `Accept: text/markdown`.

Le fichier https://cvr.wiki/llms.txt recense toutes les pages, et les fichiers https://cvr.wiki/wasm/llms-full.txt et https://cvr.wiki/wasm/api/llms-full.txt regroupent chacun une section entière. Ces versions en texte brut donnent accès au contenu complet lorsqu’un outil se limite à un résumé de la page affichée ou omet les blocs de code.

## Organisation de la documentation [#how-this-section-is-organized]

### Premiers pas [#start-here]

Le [guide des premiers pas](/wasm/quickstart/) permet d’exécuter un script « Hello, world! » en cinq minutes. Pour travailler avec un outil d’IA, consultez le guide sur l’[écriture de scripts assistée par IA](/wasm/ai-assisted-authoring/) et utilisez le [générateur d’instructions](/wasm/prompt-builder/).

### Concepts [#concepts]

| Page | Contenu |
| --- | --- |
| [Conventions de l’API](/wasm/api-conventions/) | API fondée sur des méthodes, espaces de noms et conventions de nommage. |
| [Architecture](/wasm/architecture/) | Intégration de Wasmtime, éditeurs de liens des mondes et des props, un Store par racine de contenu. |
| [Cycle de vie à l’exécution](/wasm/runtime-lifecycle/) | Chargement, instanciation, transmission des événements et déchargement. |
| [Écrire un script WASM](/wasm/authoring/) | Héritage de `WasmBehaviour`, détection des événements et `CCKWasmProjectDescriptor`. |
| [Événements](/wasm/events/) | Événements Unity, de physique et du jeu. |
| [Autorisations](/wasm/permissions/) | Répartition entre éditeurs de liens, contrôles de propriétaire et de portée. |
| [Autorisations des mondes](/wasm/world-permissions/) | Fonctionnalités soumises à l’accord de l’utilisateur (identité, stockage et domaines HTTP). |
| [Sérialisation](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]` et valeurs par défaut. |
| [Limites](/wasm/limits/) | Budget de calcul, garde-fous et quotas. |
| [Redirection des événements Unity](/wasm/unity-events-rewiring/) | Comment `Button.onClick` parvient à votre script. |

Pour diagnostiquer un problème, reportez-vous au [guide de dépannage](/wasm/troubleshooting/) ou à la page [Erreurs de compilation et débogage](/wasm/errors-and-debugging/), et utilisez au besoin le [validateur de scripts](/wasm/validator/). Pour passer de VRChat à ChilloutVR, consultez les [correspondances avec UdonSharp](/wasm/udonsharp-mapping/).

### Compilation [#build]

La page [Chaîne de compilation](/wasm/build-pipeline/) décrit la génération de `WasmModule.csproj` et l’étape `dotnet publish`. Elle explique aussi comment les outils sont installés lorsqu’ils deviennent nécessaires.

### Entrées et sorties [#io]

La page [Réseau](/wasm/networking/) détaille les modes d’envoi `SendType`, le regroupement des messages par lots, les budgets d’envoi et les sondes. La page [Stockage de fichiers](/wasm/file-storage/) décrit le stockage clé-valeur dont dispose chaque monde et la façon dont le quota s’applique à ses fichiers.

### Performances [#performance]

La page [Performances](/wasm/performance/) détaille le coût des échanges entre le module invité et l’hôte. Elle aborde la mise en cache, le regroupement des opérations par lots et les moyens de limiter les allocations.

### Référence de l’API [#api-reference]

Commencez par la [vue d’ensemble de l’API](/wasm/api/).

| Page | Contenu |
| --- | --- |
| [Liaisons disponibles](/wasm/api/bindings-surface/) | Tous les types Unity liés, avec une indication pour ceux qui sont réservés aux mondes. |
| [Fonctions hôtes de CVR](/wasm/api/cvr-bindings/) | Le module d’importation `CVR` (`Player_fn_GetUserId_1` et les autres fonctions). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Déplacement et physique du joueur local. |
| [API UnityEngine disponible](/wasm/api/unity-surface/) | Génération et répartition des liaisons Unity, et garde-fous qui les encadrent. |
| [API non exposées](/wasm/api/not-exposed/) | Ce à quoi le bac à sable ne donne pas accès et les solutions de remplacement. |

### Exemples [#examples]

L’[index des exemples](/wasm/examples/) propose des séries consacrées aux [avatars](/wasm/examples/avatar/), aux [props](/wasm/examples/prop/) et aux [mondes](/wasm/examples/world/), ainsi que des [portages UdonSharp](/wasm/examples/ports/). Les [exemples de la communauté](/wasm/community-examples/) rassemblent les scripts d’autres créateurs.

## Sources techniques [#reference-sources]

Côté jeu, `WasmScripting` regroupe la VM, les liaisons et les garde-fous de l’environnement d’exécution hôte. `ABI_RC.Systems.WasmScripting` assure l’intégration au chargement des contenus et fournit la page des autorisations. Ces deux espaces de noms font partie de `Assembly-CSharp.dll`, et les liaisons Unity générées relèvent de `WasmScripting.Bindings.*`.

Dans le CCK, `Assembly-CSharp-Editor.dll` contient le code de l’éditeur et des outils de compilation (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). La compilation place la copie de l’environnement d’exécution, les attributs, les énumérations, les implémentations vides et les liaisons dans `Assembly-CSharp.dll`, principalement dans les espaces de noms `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` et `CVR`.

Le CCK distribue Wasmtime dans `Assets/CVR.CCK.Wasm/Wasmtime/`, qui contient `CVR.Wasmtime.dll` et les environnements d’exécution natifs pour `win-x64` et `android-aarch64`.
