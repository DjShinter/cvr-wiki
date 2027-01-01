---
title: Scripts WASM
description: "Scripts WASM de ChilloutVR : présentation, possibilités dans les mondes, props et avatars, idées reçues, accès aux guides, à l’API et aux exemples."
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "fee85c1e1a73"
---

Les scripts WASM permettent d’ajouter du code C# aux mondes, aux props et aux avatars. L’écriture d’un `WasmBehaviour` ressemble beaucoup à celle d’un `MonoBehaviour` Unity. Lors de la compilation, le CCK regroupe tous les scripts du contenu dans un module WebAssembly que le jeu exécute dans un bac à sable sur chaque client qui charge le contenu.

Toute la documentation de cette section se réfère au CCK 4.0.3-Preview.2-WASM (module WASM 0.0.86) et à la version du jeu public-scripting du 1er janvier 2027 (build 27823568).

> Le contenu WASM fonctionne déjà sur la branche public-scripting, qui suit la version stable, ainsi que sur public-nightly. Le CCK WASM qui permet de compiler ce contenu est encore en phase de test privé. Les scripts WASM sont destinés à remplacer les scripts Lua de CVR. L’API et la chaîne d’outils continuent d’évoluer d’une version du CCK à l’autre.

## Scripts de monde, de prop et d’avatar [#world-prop-and-avatar-scripts]

| | Monde | Prop | Avatar |
| --- | --- | --- | --- |
| Durée maximale d’un appel | 200 ms | 50 ms | 50 ms |
| Modification des objets du contenu auquel appartient le script | Oui | Oui | Non, l’appel lève une exception dans la version actuelle du jeu |
| Lecture des autres objets, joueurs et props | Oui | Oui | Uniquement via les membres de lecture de CVR sans contrôle d’accès |
| Création d’objets (`Instantiate`, `new GameObject`, `new Material`, `AddComponent` d’Unity) | Oui | Non | Non |
| Ajout de classes de scripts personnalisées avec `AddComponent<T>()` | Non, l’appel lève une exception dans la version actuelle du jeu | Non, l’appel lève une exception | Non |
| Paramètres globaux (rendu, physique, temps, qualité), `Input`, shaders de calcul | Oui | Non | Non |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Oui | Non | Non |
| `Player`, `Prop`, `Portal`, `Networking`, `LocalPlayer` | Oui | Oui | La plupart des membres de lecture et `Networking` uniquement |
| `WasmUtils.GetOwnerContext()` | `Any` sur chaque client | `Self` sur le client du joueur qui a fait apparaître le prop, `Other` sur les autres | `None` |

Un script de prop ou d’avatar qui contient un appel réservé aux mondes compile et se charge normalement, mais cet appel reste ensuite sans effet et renvoie une valeur par défaut. Les scripts d’avatar sont soumis à des restrictions supplémentaires. Dans la version actuelle du jeu, chaque membre doté d’un contrôle d’accès lève une exception lorsqu’un script d’avatar l’appelle. Cela concerne presque tous les membres Unity, y compris `transform.position` et `Time.deltaTime`. Les pages [Fonctionnement des scripts](architecture.md) et [Autorisations des scripts](permissions.md) détaillent ces règles.

Pour écrire un script de prop, commencez par le [guide des scripts de props](/wasm/prop-scripting/). Il indique quels appels sont accessibles aux props, comment viser et lancer un rayon depuis le point de vue du joueur, comment détecter les clics et quels appels restent sans effet et sans erreur.

## Vérifications avant l’écriture d’un script [#before-you-write-code]

Certains membres Unity sont indisponibles, ce qui se traduit par deux types d’échecs. Si le module du CCK ne contient pas un membre, la compilation échoue, généralement avec l’erreur `CS1061`, `CS0117`, `CS0103` ou `CS0246`. Un membre qui compile mais ne fonctionne pas pour le type de contenu concerné, par exemple un appel réservé aux mondes dans un prop, échoue silencieusement. Il renvoie `0`, `false`, un vecteur nul, `null` ou une référence d’objet non `null` qui provoque un échec dès sa première utilisation. Aucun de ces cas ne produit d’erreur dans le journal. Avant d’utiliser un membre, vérifiez sa fiche dans la [référence des types](/wasm/api/types/) ou dans les [liaisons disponibles](/wasm/api/bindings-surface/). Le tableau présente les points qui prêtent le plus souvent à confusion chez les créateurs et les assistants IA.

| Question | Réponse dans la version actuelle du jeu |
| --- | --- |
| Un prop peut-il lire les commandes de la souris ou du clavier ? | `UnityEngine.Input` est réservé aux mondes. Utilisez `CVR.CVRInput`. En mode bureau, le bouton gauche de la souris correspond à `InteractRight` et le bouton droit à `GripRight`. Voir [Commandes de CVR](/wasm/api/cvr-input/). |
| Les événements `OnMouseDown` et les autres événements `OnMouse*` se déclenchent-ils ? | Non, quel que soit le type de contenu. Voir [Événements](/wasm/events/#mouse-events). |
| Un prop peut-il lancer un rayon ? | Oui. Toutes les requêtes de `Physics` disposent d’une liaison pour les props, y compris les surcharges avec `Ray` et `QueryTriggerInteraction`. Seule la modification de `Physics.gravity` est réservée aux mondes. |
| D’où part la visée d’un prop ? | De `Camera.main` (en lecture seule) ou, à défaut, de `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Quels clients exécutent le code qui lit les commandes ? | Chaque client qui exécute le script, soit tous les clients pour un monde et, pour un prop, ceux dont le filtre de contenu Scripts en autorise l’exécution. Dans un prop, conditionnez la lecture des commandes à `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, qui est vrai uniquement pour le joueur qui a fait apparaître le prop. Dans un monde, `GetOwnerContext()` vaut `Any` sur chaque client. Laissez donc chaque client lire les commandes de son propre joueur et transmettre aux autres les données nécessaires. |
| Un prop peut-il créer des objets ou ajouter des composants ? | La création d’objets Unity est impossible. `Instantiate`, `AddComponent` pour les composants Unity, `new GameObject()`, `new Material(...)`, `new Mesh()` et les constructeurs de textures restent sans effet dans un prop. Intégrez tous les éléments au prop à l’avance, puis activez-les ou désactivez-les selon les besoins. Les petits objets représentant des valeurs, comme `new MaterialPropertyBlock()` et `new Keyframe(...)`, fonctionnent, tout comme `new PhysicMaterial()` et la surcharge à huit arguments de `new Texture2D(...)`. L’ajout d’une classe de script personnalisée avec `AddComponent<T>()` lève également une exception dans la version actuelle du jeu (il fonctionne uniquement en mode de test du CCK dans l’éditeur). Placez donc le script sur l’objet dans Unity, désactivez-le si nécessaire, puis activez-le avec `enabled`. |
| Quels appels sont accessibles à un script d’avatar ? | Seuls les membres sans contrôle d’accès sont utilisables, soit les membres de lecture de CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` et les membres de lecture de `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` et `Debug.Log*`. Tous les autres appels lèvent une exception, y compris `transform.position`, `SetActive`, `Time.deltaTime` et `Player.GetUsername()`. Placez la logique qui doit produire un effet visible ou passer par le réseau dans un prop attaché. Voir [Scripts d’avatar](/wasm/permissions/#avatar-scripts) et [Affichage et masquage des accessoires](/wasm/examples/avatar/accessory-toggle/). |
| Peut-on intercepter `WasmAccessDeniedException` ? | Non. Toute erreur provenant du jeu est reçue par le script sous la forme d’une exception `WasmScripting.WasmRemoteException` contenant le message du jeu. Interceptez `Exception` et lisez son message. Voir [Exceptions levées par un script](/wasm/architecture/#when-your-script-throws). |
| `[WasmSerialized]` permet-il de conserver une valeur entre les sessions ? | Non. Il sert uniquement à transmettre une valeur de l’éditeur au build. Les modifications apportées par un script à l’exécution ne sont pas enregistrées. Un monde peut conserver des données avec `FileStorage`. Voir [Sérialisation](/wasm/serialization/). |
| `Rigidbody.velocity` fonctionne-t-il ? | Oui, dans les mondes et les props, sous son nom Unity 2022. Utilisez `velocity`, `drag` et `angularDrag`. Le module du CCK ne contient pas les noms Unity 6 `linearVelocity`, `linearDamping` et `angularDamping`, qui provoquent donc une erreur `CS1061`. Le jeu redirige les anciens noms vers les membres Unity 6 correspondants. `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` et une soixantaine d’autres membres fonctionnent de la même manière. Comme pour tout accesseur en écriture, la modification exige que la cible appartienne au même contenu que le script. Voir [API non exposées](/wasm/api/not-exposed/#unity-2022-names). |
| Un script peut-il piloter un CVR Wheel Hub Controller ? | Aucun accès direct, car les composants de véhicule du CCK ne disposent pas de liaison WASM. Pilotez leurs commandes via un Animator, lisez la vitesse via un CVR Parameter Stream ou pilotez directement `WheelCollider`. Voir [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Un prop peut-il modifier, sur un `AudioSource`, les propriétés `priority` ou `spatialize` ? | Non. Les deux accesseurs en écriture sont réservés aux mondes et restent sans effet dans un prop, mais la lecture des propriétés fonctionne. `SetSpatializerFloat` reste sans effet dans tous les types de contenu et renvoie `false`. Réglez le son du prop avec `spatialBlend`, `spread`, `minDistance` et `maxDistance`. Voir [API non exposées](/wasm/api/not-exposed/#in-the-module-but-not-callable). |
| Un monde peut-il enregistrer des fichiers ? | Oui, avec `FileStorage`, une fois que le joueur a accordé `FileStorageApiAllowed`. Dans la version actuelle du jeu, la création d’un fichier nécessite aussi `FileStorageReadRawFiles`. Le mode de test dans l’éditeur utilise un code de stockage plus récent qui masque le problème. Voir [Stockage de fichiers](/wasm/file-storage/#differences-in-the-current-game-build). |
| Les joueurs qui rejoignent l’instance plus tard reçoivent-ils les messages réseau précédents ? | Non. Dans `Start`, demandez l’état actuel au client qui en a la charge. Voir [Réseau](/wasm/networking/). |

## Accès aux pages en texte brut [#reading-these-pages-as-plain-text]

Chaque page dispose d’une version Markdown accessible en ajoutant `.md` à son adresse, par exemple https://cvr.wiki/wasm/events.md ou https://cvr.wiki/wasm/prop-scripting.md. Une requête à l’adresse habituelle avec l’en-tête `Accept: text/markdown` renvoie la même version. Le fichier https://cvr.wiki/llms.txt répertorie toutes les pages. Les fichiers https://cvr.wiki/wasm/llms-full.txt et https://cvr.wiki/wasm/api/llms-full.txt regroupent chacun le contenu d’une section entière. Ces versions sont utiles lorsqu’un outil renvoie seulement un résumé de la page affichée ou omet les blocs de code.

## Organisation de la documentation [#how-this-section-is-organized]

### Premiers pas [#start-here]

Le [guide des premiers pas](/wasm/quickstart/) permet d’exécuter un script « Hello, world! » en quelques minutes. Pour travailler avec un outil d’IA, consultez le guide sur l’[écriture de scripts assistée par IA](/wasm/ai-assisted-authoring/) et utilisez le [générateur d’instructions](/wasm/prompt-builder/).

### Concepts [#concepts]

| Page | Contenu |
| --- | --- |
| [Conventions de l’API](/wasm/api-conventions/) | Méthodes Get et Set, espaces de noms à importer, listes renvoyées sous forme de copies et membres renommés. |
| [Fonctionnement des scripts](/wasm/architecture/) | Un module par contenu, références d’objets, budget de temps et exceptions. |
| [Cycle de vie des scripts](/wasm/runtime-lifecycle/) | Ordre de chargement, événements par image, clients qui exécutent le code, retrait et rechargement. |
| [Écriture de scripts](/wasm/authoring/) | Règles applicables aux classes de scripts, coopération entre scripts et symboles de compilation. |
| [Événements](/wasm/events/) | Tous les événements avec leur signature, le moment où ils se déclenchent et les clients concernés. |
| [Autorisations des scripts](/wasm/permissions/) | Accès au contenu auquel appartient le script, appels réservés au propriétaire, appels refusés et limites des avatars. |
| [Autorisations des mondes](/wasm/world-permissions/) | Demande d’autorisation aux joueurs pour les identifiants d’utilisateur, le stockage de fichiers et les requêtes web. |
| [Sérialisation](/wasm/serialization/) | Valeurs de l’Inspector transmises aux champs, types pris en charge et champs UnityEvent. |
| [Limites](/wasm/limits/) | Budget de temps, garde-fous et quotas. |
| [Appels de scripts depuis les événements Unity](/wasm/unity-events-rewiring/) | Appels de méthodes depuis les boutons, cases à cocher, curseurs et éléments interactifs de CVR. |

En cas de problème, consultez le [guide de dépannage](/wasm/troubleshooting/), la page [Erreurs de compilation et débogage](/wasm/errors-and-debugging/) et le [validateur](/wasm/validator/). Pour passer de VRChat à ChilloutVR, consultez les [correspondances avec UdonSharp](/wasm/udonsharp-mapping/).

### Compilation [#build]

La page [Compilation](/wasm/build-pipeline/) explique ce que font les boutons Build & Test et Build & Upload, ce que la première compilation installe, comment lire les erreurs de compilation et comment régler le descripteur de projet.

### Entrées et sorties [#io]

La page [Réseau](/wasm/networking/) décrit `SendType`, le regroupement des messages par lots, les budgets et les sondes. La page [Stockage de fichiers](/wasm/file-storage/) explique le stockage des fichiers propre à chaque monde et les quotas associés.

### Performances [#performance]

La page [Performances](/wasm/performance/) traite du coût des appels au jeu, de la mise en cache, du regroupement des opérations par lots et des moyens de limiter les allocations.

### Référence de l’API [#api-reference]

Commencez par la [vue d’ensemble de l’API](/wasm/api/).

| Page | Contenu |
| --- | --- |
| [Liaisons disponibles](/wasm/api/bindings-surface/) | Tous les types Unity liés, avec une indication pour ceux qui sont réservés aux mondes. |
| [API de CVR](/wasm/api/cvr-bindings/) | Tous les appels de l’API de CVR, avec les types de contenu compatibles et les règles d’accès applicables. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Déplacement et physique du joueur local. |
| [API UnityEngine disponible](/wasm/api/unity-surface/) | Membres Unity qui disposent d’une liaison et ceux qui sont réservés aux mondes. |
| [API non exposées](/wasm/api/not-exposed/) | Fonctionnalités absentes du bac à sable et solutions de remplacement. |

### Exemples [#examples]

L’[index des exemples](/wasm/examples/) propose des séries par type de contenu pour les [avatars](/wasm/examples/avatar/), les [props](/wasm/examples/prop/) et les [mondes](/wasm/examples/world/), ainsi que des [portages UdonSharp](/wasm/examples/ports/). Les [exemples de la communauté](/wasm/community-examples/) rassemblent les scripts écrits par d’autres créateurs.
