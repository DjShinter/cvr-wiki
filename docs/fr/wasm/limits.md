---
title: Limites
description: Le temps de calcul, la mémoire, le stockage et la bande passante dont dispose un script WASM dans CVR, les appels Unity soumis à des limites et les fonctionnalités WASM désactivées.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Chaque appel à un script dispose d’un budget en millisecondes tiré de la réserve de calcul de sa machine virtuelle (VM). Un monde reçoit de 10 à 200 ms par appel sur une réserve de 10 s. Un prop ou un avatar reçoit de 2 à 50 ms sur une réserve de 0,5 s. Tout appel qui dépasse son budget est interrompu. Des classes de garde-fous encadrent aussi les appels Unity les plus risqués. Le stockage de fichiers est limité par défaut à 4 Mo par monde et le débit réseau est plafonné à 8 Ko/s par VM.

## Budget de calcul

La source est `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). La version de cette classe dans le CCK utilise les variables locales indiquées ci-dessous.

Chaque `WasmVM` tient une réserve de calcul mesurée en millisecondes. Avant un appel, la réserve se recharge en fonction du temps écoulé depuis l’appel précédent, jusqu’à sa capacité maximale. Le budget de l’appel correspond au niveau de la réserve, ramené si nécessaire à un minimum ou à un maximum. Au retour de l’appel, le temps qu’il a réellement pris est déduit de la réserve.

| Paramètre | VM de monde | VM de prop ou d’avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms par seconde | 50 ms par seconde |
| `minEpochTime` (minimum par appel) | 10 ms | 2 ms |
| `maxEpochTime` (maximum par appel) | 200 ms | 50 ms |

En pratique, un script de monde peut utiliser en moyenne 200 ms de calcul par seconde écoulée (20 %), et un script de prop ou d’avatar 50 ms par seconde (5 %). Si vous dépassez ce rythme, la réserve se vide et les appels suivants n’obtiennent plus que le minimum. Passée la première image, le budget de chaque appel reste compris entre le minimum et le maximum, même si la réserve est vide.

La première image fait exception. Jusqu’à la fin du premier traitement de `PostFixedUpdate`, tout le contenu de la réserve peut servir à un seul appel. Une VM neuve démarre avec une réserve pleine. L’initialisation (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) et les événements de la première image peuvent donc utiliser jusqu’à 10 s pour un monde ou 0,5 s pour un prop ou un avatar. Le budget couvre tout le temps écoulé entre l’entrée dans le module invité et le retour de l’appel. Le temps passé dans les liaisons hôtes est donc décompté lui aussi.

Dans `WasmManager`, le thread `WasmEpochTimer` attend que le budget soit écoulé, puis appelle `Engine.IncrementEpoch()`. L’échéance du Store est d’une époque. Le module invité subit donc une interruption WASM à sa prochaine vérification de l’époque.

### Effets d’une interruption WASM

Tout dépend du moment où elle se produit. Pendant l’initialisation (`CreateInstance` ou `DeserializeInstance`), la VM intercepte l’exception `TrapException`, l’inscrit dans le journal et définit `IsCrashed = true`. La VM ne reçoit alors plus d’événements.

Pendant le traitement des événements (`Update`, événements de physique, du jeu ou des scripts), `WasmVM` n’intercepte pas l’exception dans cette version du jeu. L’exception apparaît dans le journal d’Unity et la VM continue à recevoir les événements suivants. Un script qui dépasse son budget à chaque image sera donc interrompu à chaque image.

Pour arrêter volontairement une VM, appelez `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`), qui la marque comme arrêtée sur erreur.

### Fréquence variable de FixedUpdate

Dans CVR, `Time.fixedDeltaTime` suit la fréquence de rafraîchissement de l’écran de l’utilisateur. Sa valeur peut donc varier d’un client à l’autre. Lisez `Time.fixedDeltaTime` sans supposer qu’il vaut `0.02`, la valeur par défaut d’Unity.

## Fonctionnalités WASM

`WasmManager.Awake()` règle les fonctionnalités suivantes.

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

## Mémoire

Aucune limite de mémoire ni aucun limiteur du Store ne sont configurés. Wasmtime applique donc ses réglages par défaut. Seules les limites propres à Wasmtime et au processus hôte freinent un `memory.grow` qui s’emballe.

## Garde-fous

Les liaisons générées font passer plusieurs membres Unity par des classes de garde-fous de l’espace de noms `WasmScripting`. Le CCK en fournit aussi une copie. Si une règle est enfreinte, le garde-fou lève une exception `InvalidOperationException`, que votre script reçoit comme une exception ordinaire.

| Garde-fou | Règles appliquées |
| --- | --- |
| `WasmTextureGuards` | Limite les dimensions à 16 384 par axe et la taille à 1 Gio par texture ou texture de rendu. Refuse la création de textures non initialisées (`createUninitialized: true`). Suit les résultats de `RenderTexture.GetTemporary` et les libère au déchargement du monde. |
| `WasmShaderGuards` | `Shader.SetGlobal*` accepte uniquement les identifiants de propriété que `Shader.PropertyToID` renvoie pour des noms commençant par `_CCK`, `_AudioTexture` ou `_Udon`. Les valeurs globales modifiées sont réinitialisées au déchargement du monde. |
| `WasmGlobalStateGuards` | Limite la norme de `Physics.gravity` et de `Physics2D.gravity` à 1 000. Ramène la distance des ombres entre 0 et 10 000 et les seuils des cascades entre 0 et 1. Les valeurs doivent être finies. Les données NavMesh, les liens et les paramètres d’agents créés par les scripts sont suivis. |
| `WasmEngineGuards` | `Light.cullingMask` désactive toujours les calques 13 à 15 (masque `57344`). `AudioClip.Create` exige de 1 à 8 canaux et une fréquence de 1 000 à 192 000 Hz. Le produit du nombre d’échantillons par le nombre de canaux ne peut pas dépasser 48 000 000. `AddComponent<AudioSource>` envoie la source vers le groupe SFX du mixeur du monde. `Destroy` retire l’objet de la liste des éléments à nettoyer pour ce contenu. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` et les méthodes du même type renvoient leurs valeurs par défaut tant que `WasmInputGate.BlockInput` est activé. |

Lorsqu’un monde est déchargé, `WorldManager` appelle `WasmGlobalStateGuards.RestoreAll()`. Cet appel remet `Time.timeScale` à 1 et la gravité à `(0, -9.81, 0)`, rétablit les masques de collision des calques 2D et les paramètres d’ombre, puis supprime les données NavMesh, les liens et les paramètres d’agents créés par le script.

La plupart de ces membres sont réservés aux mondes. Consultez leur liste dans la page [Architecture](architecture.md#what-only-the-world-linker-has).

## Stockage de fichiers

La page [Stockage de fichiers](file-storage.md) détaille toute l’API. Les limites figurent dans le tableau suivant.

| Limite | Valeur |
| --- | --- |
| Quota par défaut | `4194304` octets (4 Mo) par monde (`WorldPermissions.FileStorageStorageLimit`). L’utilisateur peut modifier le quota sur la page des autorisations du monde. |
| Autorisation | Exige l’autorisation de monde `FileStorageApiAllowed`. L’API existe uniquement dans l’éditeur de liens des mondes. La création de fichiers dans la version actuelle du jeu exige aussi `FileStorageReadRawFiles`. |
| Noms et nombre de fichiers | `MaxFileNameCharacterLimit` vaut 100 caractères et `MaxFileLimit` vaut 1 000 fichiers (`FileStorageManager`). Les caractères renvoyés par `Path.GetInvalidFileNameChars()` sont retirés avant la vérification de la longueur. |

## Réseau

Ces constantes viennent de `WasmNetworkManager`. La page [Réseau](networking.md) explique comment elles régissent la file d’attente et l’envoi par lots.

| Constante | Valeur | Signification |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Débit d’envoi soutenu par VM. Le compteur d’octets envoyés diminue à ce rythme. |
| `MaxBytesSendSpike` | 32768 | Un lot reste en attente tant que son envoi ferait dépasser ce seuil au compteur. |
| `MaxBytesQueued` | 262144 | Les messages sont abandonnés si leur ajout ferait dépasser cette limite à la file d’attente de la VM. |
| `MaxBatchBytes` | 8128 | Taille maximale d’un lot. Un message doit y tenir avec ses 15 octets d’en-têtes. Les blocs de données de plus de 8 113 octets sont donc abandonnés. |

## Coût au démarrage

À la première compilation sur une machine, le CCK télécharge le SDK .NET, le SDK WASI et le module WASM du CCK dans le dossier des outils de compilation de CVR. Les compilations suivantes réutilisent ces outils. Côté client, le premier chargement compile le module et écrit une copie sérialisée dans le cache. Les chargements suivants désérialisent cette copie, ce qui est bien plus rapide.

## Pratiques à éviter

| À éviter | Pourquoi et comment faire |
| --- | --- |
| Les longues boucles dans un seul événement | Un prop ou un avatar dispose d’au plus 50 ms par appel, et de 2 ms si la réserve est vide. |
| Allouer de grands tableaux à chaque image | La mémoire du module invité peut augmenter et ne diminue jamais. |
| Multiplier les appels à l’hôte par image et par comportement | Chaque appel passe du module invité à l’hôte. Mettez les valeurs en cache et regroupez le travail. |
| Interroger l’état de chaque joueur à chaque image | Tenez votre propre liste à partir de `OnPlayerJoined` et `OnPlayerLeft`. |

## Source

| Type | Rôle |
| --- | --- |
| `WasmVM` | Réserve de calcul et traitement des interruptions WASM. |
| `WasmManager` | Configuration des fonctionnalités et thread du minuteur d’époque. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Garde-fous. |
| `WasmNetworkManager` | Constantes réseau. |
| `FileStorageManager` | Limites sur le nombre et le nom des fichiers. |

## Voir aussi

La page [Architecture](architecture.md) montre où se trouvent le minuteur et les éditeurs de liens. La page [Cycle de vie à l’exécution](runtime-lifecycle.md) indique quels appels puisent dans la réserve. La page [Performances](performance.md) explique comment rester dans le budget.
