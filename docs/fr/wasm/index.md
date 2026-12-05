---
title: Écriture de scripts WASM
description: Comment ChilloutVR exécute des scripts C# sous forme de modules WebAssembly dans le bac à sable de Wasmtime, avec des liens vers l’architecture, l’écriture de scripts, les autorisations, la référence de l’API et les exemples.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

CVR exécute vos scripts C# sous forme de modules WebAssembly dans un environnement Wasmtime intégré. Le CCK les compile avec la chaîne d’outils NativeAOT de la préversion de .NET 10 et le SDK WASI 25. Le client charge un module par racine de contenu, soit un par monde, prop ou avatar. Les mondes ont accès à toute l’API. Les props et les avatars disposent d’une API réduite, sans création d’objets, paramètres globaux ni services propres aux mondes.

Cette section couvre le CCK 4.0.3-Preview.2-WASM (module WASM 0.0.86) et la version du jeu du 2026-11-28 sur la branche public-scripting (build 27001621).

> Le contenu WASM fonctionne déjà sur la branche public-scripting, qui suit la version stable, et sur public-nightly. Le CCK WASM qui sert à le compiler est encore en test privé. WASM est appelé à remplacer Lua pour les scripts dans CVR, et l’API disponible comme la chaîne d’outils évoluent encore d’une version du CCK à l’autre.

## Scripts de monde, de prop et d’avatar

| | Monde | Prop | Avatar |
| --- | --- | --- | --- |
| Éditeur de liens de l’hôte | Éditeur de liens des mondes | Éditeur de liens des props | Éditeur de liens des props |
| Budget de calcul par appel | 10 à 200 ms | 2 à 50 ms | 2 à 50 ms |
| Création d’objets (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`) | Oui | Non | Non |
| Paramètres globaux de rendu, de physique, de temps et de qualité | Oui | Non | Non |
| `Input`, shaders de calcul, `Graphics` | Oui | Non | Non |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Oui | Non | Non |
| API Player, Prop, Portal, Networking et LocalPlayer | Oui | Oui | Uniquement les membres sans contrôle d’accès (les méthodes de lecture et `Networking`) |
| Membres Unity avec contrôle d’accès (presque tous, dont `transform.position`) | Oui | Oui, sur les cibles autorisées par le contrôle | Non, ils lèvent une exception |
| Contexte de propriétaire | `Any` | `Self` pour le joueur qui a fait apparaître le prop, `Other` ailleurs | `None` dans cette version |

Un appel réservé aux mondes se compile et se charge dans un prop ou un avatar, puis reste sans effet. Les restrictions sont plus fortes pour les avatars. Dans la version actuelle du jeu, un script d’avatar lève une exception dès qu’un membre effectue un contrôle d’accès. Cela concerne tous les membres Unity sauf `Debug.Log*`, `Object.ToString` et `Object.GetHashCode`. Environ 137 membres liés fonctionnent dans un avatar. Il s’agit pour la plupart de méthodes de lecture de CVR. Consultez les pages [Architecture](architecture.md) et [Autorisations](permissions.md) pour les détails.

Si vous écrivez un script de prop, commencez par le [guide des scripts de props](/wasm/prop-scripting/). Il indique les appels disponibles, comment viser et lancer un rayon depuis le point de vue du joueur, comment lire les clics et quels appels restent sans effet sans signaler d’erreur.

## Avant d’écrire votre script

Certains membres Unity n’ont pas de liaison ou sont réservés aux mondes. Un appel à l’un de ces membres compile quand même et renvoie `0`, `false`, un vecteur nul ou une référence différente de `null` mais inutilisable dès le premier accès. Aucun de ces cas ne produit d’erreur dans le journal. Avant d’utiliser un membre, vérifiez sa page dans la [référence des types](/wasm/api/types/) ou dans les [liaisons disponibles](/wasm/api/bindings-surface/). Lisez aussi la page consacrée à votre type de contenu, car le comportement peut différer de celui d’Unity. Le tableau ci-dessous reprend les erreurs les plus fréquentes chez les créateurs et les assistants IA.

| Question | Réponse dans la version actuelle du jeu |
| --- | --- |
| Un prop peut-il lire la souris ou le clavier ? | `UnityEngine.Input` est réservé aux mondes. Lisez `CVR.CVRInput`. En mode bureau, le bouton gauche de la souris correspond à `InteractRight` et le bouton droit à `GripRight`. Voir [Commandes de CVR](/wasm/api/cvr-input/). |
| Les événements `OnMouseDown` et les autres événements `OnMouse*` se déclenchent-ils ? | Non, quel que soit le type de contenu. Voir [Événements](/wasm/events/). |
| Un prop peut-il lancer un rayon ? | Oui. Toutes les requêtes de `Physics` ont une liaison pour les props, y compris les surcharges avec `Ray` et `QueryTriggerInteraction`. Seule la modification de `Physics.gravity` est réservée aux mondes. |
| D’où part la visée d’un prop ? | Utilisez `Camera.main` (en lecture seule) ou, si elle est indisponible, `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Quel client exécute le code qui lit les commandes ? | Chaque client exécute le script. Conditionnez la lecture des commandes à `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, qui est vrai uniquement pour le joueur qui a fait apparaître le prop. |
| Un prop peut-il créer des objets ou ajouter des composants ? | Non. Dans un prop, `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` et tous les constructeurs de textures ont des implémentations vides. Intégrez tout au prop à l’avance, puis activez ou désactivez les éléments voulus. Les petits objets représentant des valeurs, comme `new MaterialPropertyBlock()` et `new Keyframe(...)`, fonctionnent. |
| Que peut appeler un script d’avatar ? | Uniquement les membres sans contrôle d’accès. Cela comprend les méthodes de lecture de CVR (celles de `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` et `CharacterController`), ainsi que `Networking`, `WasmUtils.GetOwnerContext` et `Debug.Log*`. Tout le reste, y compris `transform.position` et `SetActive`, lève une exception `WasmAccessDeniedException` dans la version actuelle du jeu. `GetOwnerContext()` vaut `None` et les messages envoyés depuis la copie du joueur qui porte l’avatar ne parviennent jamais aux autres clients. Placez donc la logique qui doit être visible ou passer par le réseau dans un prop attaché. Voir [Avatar : afficher ou masquer les accessoires](/wasm/examples/avatar/accessory-toggle/). |
| `Rigidbody.velocity` fonctionne-t-il ? | Non. La version actuelle du jeu a abandonné les noms d’Unity 2022 encore proposés par le module du CCK (`velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping` et environ 110 autres). Les noms d’Unity 6 comme `linearVelocity` n’ont pas de liaison non plus. Les appels compilent mais restent sans effet et renvoient des valeurs par défaut, même dans les mondes. Lisez la vitesse avec `rb.GetPointVelocity(rb.worldCenterOfMass)` et modifiez-la avec `AddForce(..., ForceMode.VelocityChange)`. Voir [API non exposées](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds). |
| Un script peut-il piloter un CVR Wheel Hub Controller ? | Les composants de véhicule du CCK n’ont pas de liaison WASM. Pilotez leurs commandes via un Animator, lisez la vitesse via un CVR Parameter Stream ou pilotez vous-même `WheelCollider`. Voir [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Un monde peut-il enregistrer des fichiers ? | Oui, avec `FileStorage` une fois que l’utilisateur a accordé `FileStorageApiAllowed`. Dans la version actuelle du jeu, la création d’un fichier exige aussi `FileStorageReadRawFiles`. Le mode de test de l’éditeur utilise un code de stockage plus récent qui masque ce problème. Voir [Stockage de fichiers](/wasm/file-storage/#differences-in-the-current-game-build). |
| Les joueurs qui rejoignent l’instance plus tard reçoivent-ils les messages réseau précédents ? | Non. Dans `Start`, demandez l’état actuel au propriétaire. Voir [Réseau](/wasm/networking/). |

## Lire ces pages en texte brut

Chaque page a une version Markdown à la même adresse suivie de `.md`, par exemple https://cvr.wiki/wasm/events.md ou https://cvr.wiki/wasm/prop-scripting.md. Une requête à l’adresse normale avec `Accept: text/markdown` renvoie la même version. https://cvr.wiki/llms.txt répertorie toutes les pages. https://cvr.wiki/wasm/llms-full.txt et https://cvr.wiki/wasm/api/llms-full.txt regroupent chacun une section entière dans un seul fichier. Ces versions sont utiles si votre outil résume la page affichée ou omet les blocs de code.

## Organisation de cette section

### Pour commencer

Le [guide de démarrage](/wasm/quickstart/) vous montre comment lancer un script "Hello, world!" en cinq minutes. Si vous voulez vous aider d’un outil d’IA, lisez [Écriture de scripts assistée par IA](/wasm/ai-assisted-authoring/) et utilisez le [générateur d’instructions](/wasm/prompt-builder/).

### Concepts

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

En cas de problème, consultez les pages [Dépannage](/wasm/troubleshooting/) et [Erreurs de compilation et débogage](/wasm/errors-and-debugging/), ou utilisez le [validateur de scripts](/wasm/validator/). Si vous venez de VRChat, lisez les [correspondances avec UdonSharp](/wasm/udonsharp-mapping/).

### Compilation

La page [Chaîne de compilation](/wasm/build-pipeline/) explique la génération de `WasmModule.csproj`, l’étape `dotnet publish` et l’installation des outils à la demande.

### Entrées et sorties

La page [Réseau](/wasm/networking/) explique `SendType`, le regroupement par lots, les budgets et les sondes. La page [Stockage de fichiers](/wasm/file-storage/) décrit le stockage clé-valeur propre à chaque monde et les quotas associés.

### Performances

La page [Performances](/wasm/performance/) explique le coût des échanges entre le module invité et l’hôte, la mise en cache, le regroupement par lots et les moyens de limiter les allocations.

### Référence de l’API

Commencez par la [référence de l’API](/wasm/api/).

| Page | Contenu |
| --- | --- |
| [Liaisons disponibles](/wasm/api/bindings-surface/) | Tous les types Unity liés, avec une indication pour ceux qui sont réservés aux mondes. |
| [Fonctions hôtes de CVR](/wasm/api/cvr-bindings/) | Le module d’importation `CVR` (`Player_fn_GetUserId_1` et les autres fonctions). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Déplacement et physique du joueur local. |
| [API UnityEngine disponible](/wasm/api/unity-surface/) | Génération et répartition des liaisons Unity, et garde-fous qui les encadrent. |
| [API non exposées](/wasm/api/not-exposed/) | Ce à quoi le bac à sable ne donne pas accès et les solutions de remplacement. |

### Exemples

L’[index des exemples](/wasm/examples/) rassemble des jeux d’exemples pour les [avatars](/wasm/examples/avatar/), les [props](/wasm/examples/prop/) et les [mondes](/wasm/examples/world/), ainsi que des [portages UdonSharp](/wasm/examples/ports/). Vous trouverez les scripts d’autres créateurs dans les [exemples de la communauté](/wasm/community-examples/).

## Sources de référence

Côté jeu, l’environnement d’exécution hôte se trouve dans les espaces de noms `WasmScripting` (VM, liaisons et garde-fous) et `ABI_RC.Systems.WasmScripting` (intégration du chargement de contenu et page des autorisations) de `Assembly-CSharp.dll`. Les liaisons Unity générées se trouvent dans `WasmScripting.Bindings.*`.

Dans le CCK, le code de l’éditeur et de la compilation est compilé dans `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). La copie de l’environnement d’exécution, les attributs, les énumérations, les implémentations vides et les liaisons sont compilés dans `Assembly-CSharp.dll`, principalement dans les espaces de noms `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` et `CVR`.

Le CCK fournit Wasmtime dans `Assets/CVR.CCK.Wasm/Wasmtime/`, avec `CVR.Wasmtime.dll` et les environnements d’exécution natifs pour `win-x64` et `android-aarch64`.
