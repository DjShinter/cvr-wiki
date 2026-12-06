---
title: Limites
description: Budgets de calcul, limites de mémoire, quotas de stockage, débit réseau, garde-fous sur les appels Unity et fonctionnalités WASM désactivées dans ChilloutVR.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

La réserve de calcul de la machine virtuelle (VM) détermine le nombre de millisecondes allouées à chaque appel du script. Le budget par appel varie de 10 à 200 ms sur une réserve de 10 s pour un monde, et de 2 à 50 ms sur une réserve de 0,5 s pour un prop ou un avatar. Tout dépassement déclenche une interruption WASM. Des classes servent également de garde-fous pour les appels à Unity les plus risqués. Le quota de stockage de fichiers est de 4 Mo par monde par défaut, et le débit réseau est plafonné à 8 Ko/s par VM.

## Budget de calcul [#compute-budget]

La classe `WasmScripting.WasmVM` gère ce budget par ses méthodes `StartEpochTimer` et `StopEpochTimer`. Les noms de variables locales du tableau sont ceux de la version de cette classe fournie avec le CCK.

Chaque `WasmVM` dispose d’une réserve de calcul exprimée en millisecondes. Avant chaque appel, la réserve se reconstitue à proportion du temps écoulé depuis l’appel précédent, dans la limite de sa capacité. Le budget alloué correspond au temps disponible dans la réserve, porté au minimum ou ramené au maximum si nécessaire. Au retour de l’appel, la VM déduit de la réserve le temps réellement passé à l’exécuter.

| Paramètre | VM de monde | VM de prop ou d’avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms par seconde | 50 ms par seconde |
| `minEpochTime` (minimum par appel) | 10 ms | 2 ms |
| `maxEpochTime` (maximum par appel) | 200 ms | 50 ms |

En pratique, un script de monde dispose en moyenne de 200 ms de calcul par seconde écoulée (20 %), contre 50 ms (5 %) pour un script de prop ou d’avatar. Si le script dépasse ce rythme, la réserve s’épuise et les appels suivants ne disposent plus que du minimum. Passée la première image, le plafond s’applique à chaque appel et le minimum reste garanti même lorsque la réserve est vide.

La première image fait exception. Jusqu’à ce que la première transmission de `PostFixedUpdate` soit terminée, un seul appel peut utiliser toute la réserve disponible sans être soumis au minimum ni au plafond par appel. Comme la réserve est pleine à la création de la VM, l’initialisation (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) et les événements de la première image disposent de 10 s au maximum pour un monde et de 0,5 s pour un prop ou un avatar. Le budget couvre toute la durée de l’appel, de l’entrée dans le module invité jusqu’au retour, y compris le temps passé dans les liaisons hôtes.

Dans `WasmManager`, le thread `WasmEpochTimer` fait respecter ce budget en attendant son expiration pour appeler `Engine.IncrementEpoch()`. L’échéance du Store étant fixée à une époque, la prochaine vérification de l’époque dans le module invité déclenche l’interruption WASM.

### Effets d’une interruption WASM [#what-a-trap-does]

Si l’interruption survient pendant l’initialisation (`CreateInstance` ou `DeserializeInstance`), la VM intercepte l’exception `TrapException`, la consigne dans le journal, puis définit `IsCrashed = true`. Dès lors, elle ne reçoit plus d’événements.

Lors de la transmission des événements (`Update`, événements de physique, de jeu ou de script), `WasmVM` laisse remonter l’exception dans la version actuelle du jeu. Unity la consigne dans son journal, et la VM continue de recevoir les événements suivants. Un script qui dépasse son budget à chaque image subit donc une interruption à chaque image.

Pour provoquer l’arrêt d’une VM, appelez `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`). Cet appel place la VM dans le même état d’arrêt sur erreur.

### Fréquence de FixedUpdate selon le client [#variable-fixedupdate-rate]

La valeur de `Time.fixedDeltaTime` peut varier d’un client à l’autre, car ChilloutVR l’ajuste à la fréquence de rafraîchissement de l’écran de l’utilisateur. Lisez `Time.fixedDeltaTime` pour connaître l’intervalle effectif, car la valeur par défaut d’Unity, `0.02`, ne s’applique pas systématiquement.

## Fonctionnalités WASM [#wasm-feature-flags]

`WasmManager.Awake()` détermine quelles fonctionnalités WASM sont activées.

| Fonctionnalité | État |
| --- | --- |
| Interruption par époque | Activée |
| Types référence | Activés |
| Valeurs de retour multiples | Activées |
| Opérations de mémoire en bloc | Activées |
| Informations de débogage | Activées |
| SIMD | Activé |
| Exceptions WASM | Activées (`WithWasmExceptions(true)` dans la configuration de `CVR.Wasmtime`) |
| Threads | Désactivés |

## Mémoire [#memory]

En l’absence de plafond mémoire ou de limiteur configuré pour le Store, Wasmtime applique ses réglages par défaut. Si `memory.grow` entraîne une croissance incontrôlée de la mémoire, seules les limites propres à Wasmtime et au processus hôte la bornent.

## Garde-fous [#guards]

Pour plusieurs membres Unity, les liaisons générées passent par des classes de l’espace de noms `WasmScripting` qui servent de garde-fous. Le CCK fournit également une copie de ces classes. Lorsqu’un appel enfreint une règle, le garde-fou lève une exception `InvalidOperationException`, que le script reçoit comme une exception ordinaire.

| Garde-fou | Règles appliquées |
| --- | --- |
| `WasmTextureGuards` | Limite les dimensions à 16 384 par axe et la taille à 1 Gio par texture ou texture de rendu. Refuse la création de textures non initialisées (`createUninitialized: true`). Suit les résultats de `RenderTexture.GetTemporary` et les libère au déchargement du monde. |
| `WasmShaderGuards` | `Shader.SetGlobal*` accepte uniquement les identifiants de propriété que `Shader.PropertyToID` renvoie pour des noms commençant par `_CCK`, `_AudioTexture` ou `_Udon`. Les valeurs globales modifiées sont réinitialisées au déchargement du monde. |
| `WasmGlobalStateGuards` | Limite la norme de `Physics.gravity` et de `Physics2D.gravity` à 1 000. Ramène la distance des ombres entre 0 et 10 000 et les seuils des cascades entre 0 et 1. Les valeurs doivent être finies. Les données NavMesh, les liens et les paramètres d’agents créés par les scripts sont suivis. |
| `WasmEngineGuards` | `Light.cullingMask` désactive toujours les calques 13 à 15 (masque `57344`). `AudioClip.Create` exige de 1 à 8 canaux et une fréquence de 1 000 à 192 000 Hz. Le produit du nombre d’échantillons par le nombre de canaux ne peut pas dépasser 48 000 000. `AddComponent<AudioSource>` envoie la source vers le groupe SFX du mixeur du monde. `Destroy` retire l’objet de la liste des éléments à nettoyer pour ce contenu. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` et les méthodes du même type renvoient leurs valeurs par défaut tant que `WasmInputGate.BlockInput` est activé. |

Au déchargement d’un monde, `WorldManager` rétablit l’état global en appelant `WasmGlobalStateGuards.RestoreAll()`. Cet appel ramène `Time.timeScale` à 1 et la gravité à `(0, -9.81, 0)`. Il rétablit aussi les masques de collision des calques 2D et les paramètres d’ombre, puis retire les données NavMesh, les liens et les paramètres d’agents créés par le script.

La plupart des membres soumis à ces garde-fous sont réservés aux mondes, comme l’indique la liste de la page [Architecture](architecture.md#what-only-the-world-linker-has).

## Stockage de fichiers [#file-storage]

La page [Stockage de fichiers](file-storage.md) décrit l’ensemble de l’API, dont le tableau ci-dessous récapitule les limites.

| Limite | Valeur |
| --- | --- |
| Quota par défaut | `4194304` octets (4 Mo) par monde (`WorldPermissions.FileStorageStorageLimit`). L’utilisateur peut modifier le quota sur la page des autorisations du monde. |
| Autorisation | Exige l’autorisation de monde `FileStorageApiAllowed`. L’API existe uniquement dans l’éditeur de liens des mondes. La création de fichiers dans la version actuelle du jeu exige aussi `FileStorageReadRawFiles`. |
| Noms et nombre de fichiers | `MaxFileNameCharacterLimit` vaut 100 caractères et `MaxFileLimit` vaut 1 000 fichiers (`FileStorageManager`). Les caractères renvoyés par `Path.GetInvalidFileNameChars()` sont retirés avant la vérification de la longueur. |

## Réseau [#networking]

Le tableau reprend les constantes de `WasmNetworkManager`. La page [Réseau](networking.md) explique comment elles s’appliquent à la file d’attente et au regroupement des messages par lots.

| Constante | Valeur | Signification |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Débit d’envoi soutenu par VM. Le compteur d’octets envoyés diminue à ce rythme. |
| `MaxBytesSendSpike` | 32768 | Un lot reste en attente tant que son envoi ferait dépasser ce seuil au compteur. |
| `MaxBytesQueued` | 262144 | Les messages sont abandonnés si leur ajout ferait dépasser cette limite à la file d’attente de la VM. |
| `MaxBatchBytes` | 8128 | Taille maximale d’un lot. Un message doit y tenir avec ses 15 octets d’en-têtes. Les blocs de données de plus de 8 113 octets sont donc abandonnés. |

## Coût au démarrage [#startup-cost]

Lors de la première compilation sur une machine, le CCK télécharge le SDK .NET, le SDK WASI et son module WASM dans le dossier des outils de compilation de CVR pour les réutiliser lors des compilations suivantes. Le client suit un principe similaire. Au premier chargement, il compile le module et en conserve une copie sérialisée dans le cache. Les chargements suivants sont bien plus rapides, car il suffit de désérialiser cette copie.

## Pratiques à éviter [#things-to-avoid]

| À éviter | Pourquoi et comment faire |
| --- | --- |
| Les longues boucles dans un seul événement | Un prop ou un avatar dispose d’au plus 50 ms par appel, et de 2 ms si la réserve est vide. |
| Allouer de grands tableaux à chaque image | La mémoire du module invité peut augmenter et ne diminue jamais. |
| Multiplier les appels à l’hôte par image et par comportement | Chaque appel passe du module invité à l’hôte. Mettez les valeurs en cache et regroupez le travail. |
| Interroger l’état de chaque joueur à chaque image | Tenez votre propre liste à partir de `OnPlayerJoined` et `OnPlayerLeft`. |

## Source [#source]

| Type | Rôle |
| --- | --- |
| `WasmVM` | Réserve de calcul et traitement des interruptions WASM. |
| `WasmManager` | Configuration des fonctionnalités et thread du minuteur d’époque. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Garde-fous. |
| `WasmNetworkManager` | Constantes réseau. |
| `FileStorageManager` | Limites sur le nombre et le nom des fichiers. |

## Voir aussi [#related]

La page [Architecture](architecture.md) situe le minuteur et les éditeurs de liens dans le système, et la page [Cycle de vie à l’exécution](runtime-lifecycle.md) indique quels appels puisent dans la réserve. La page [Performances](performance.md) présente les pratiques qui permettent de respecter le budget de calcul.
