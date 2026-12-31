---
title: Limites
description: "Temps, mémoire, stockage et débit des scripts WASM de ChilloutVR, conséquences des dépassements et appels Unity limités ou refusés."
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "10ec856e43ee"
---

Chaque script est soumis à plusieurs limites. Il dispose d’un temps de calcul pour chaque appel, de garde-fous sur les appels Unity les plus risqués, d’un quota de stockage par monde et d’un budget réseau par contenu. Cette page indique les valeurs de ces limites, les conséquences d’un dépassement et les moyens de le prévenir.

## Budget de calcul [#compute-budget]

Chaque copie chargée d’un contenu (le monde, chaque prop présent et chaque avatar) dispose d’une réserve de calcul commune à tous ses comportements. Chaque appel de script y puise, qu’il s’agisse d’un `Update`, d’une fonction de rappel de physique, d’un événement lié à un joueur ou de la réception d’un message. Le jeu mesure le temps réel écoulé entre l’entrée dans le code du script et son retour, y compris la durée des appels à Unity et à CVR.

| Paramètre | Monde | Prop ou avatar |
| --- | --- | --- |
| Réserve pleine | 10000 ms | 500 ms |
| Vitesse de reconstitution | 200 ms par seconde | 50 ms par seconde |
| Durée minimale allouée par appel | 10 ms | 2 ms |
| Durée maximale allouée par appel | 200 ms | 50 ms |

Avant chaque appel, la réserve se reconstitue en fonction du temps écoulé depuis le précédent, dans la limite de sa capacité. L’appel dispose alors du temps en réserve, dans les limites minimale et maximale indiquées. À la fin de l’appel, le temps utilisé est déduit de la réserve. En pratique, un script de monde peut consommer environ 200 ms de calcul par seconde réelle (20 %), contre 50 ms (5 %) pour un script de prop ou d’avatar. Au-delà de ce rythme, la réserve s’épuise et les appels suivants ne disposent plus que de la durée minimale.

La première image fait exception. Jusqu’à l’exécution du premier pas de simulation physique du contenu, un appel peut utiliser toute la réserve sans plafond. La création des comportements, la restauration des valeurs de leurs champs et les premiers événements peuvent ainsi prendre jusqu’à 10 s dans un monde ou 0,5 s dans un prop ou un avatar.

### Conséquences d’un dépassement de durée [#what-a-call-that-runs-over-does]

Le jeu interrompt l’appel en cours et le journal affiche une `TrapException`. Les conséquences dépendent du moment où survient l’interruption.

| Moment | Conséquences |
| --- | --- |
| Pendant la création des comportements et la restauration des valeurs enregistrées de leurs champs | Le journal affiche `WasmVM threw a trap exception:` suivi de la cause. Les scripts du contenu sont considérés comme arrêtés sur erreur et aucun de ses comportements ne reçoit plus d’événements. |
| Lors d’un événement ultérieur | Le journal affiche une `TrapException`. Le jeu continue d’appeler les scripts du contenu, mais un module interrompu en cours d’exécution ne peut pas reprendre. Chaque appel suivant à ce contenu échoue immédiatement avec une nouvelle `TrapException`. Aucun de ses scripts ne s’exécute à nouveau avant le rechargement du contenu. Les modifications en cours au moment de l’interruption restent inachevées. |

Une exception non gérée dans le script suit un autre traitement. Le jeu l’intercepte à la fin de l’événement, la consigne dans le journal et poursuit l’exécution (voir [Erreurs de compilation et débogage](errors-and-debugging.md#exceptions-in-your-script)). Pour arrêter volontairement les scripts du contenu, appelez `CVRUtils.CrashVM()` dans l’espace de noms `CVR`. Le journal affiche `Purposely crashing the WasmVM.` et aucun comportement du contenu ne reçoit plus d’événements. `CVRUtils` existe uniquement dans la version WASM, et est absent de la copie de l’API du CCK avec laquelle Unity compile les scripts. Placez donc l’appel dans un bloc `#if CVR_SCRIPTING_ENVIRONMENT`.

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### Fréquence de la simulation physique [#physics-rate]

`FixedUpdate` ne suit pas la fréquence habituelle de Unity de 50 pas par seconde. Le jeu détermine `Time.fixedDeltaTime` à partir de la fréquence de rafraîchissement du casque en VR et de la limite de fréquence d’images en mode bureau (144 en l’absence de limite). Il maintient la fréquence entre 30 et 144 pas par seconde et l’abaisse par paliers lorsque les images prennent plus de temps à s’afficher. Cette fréquence varie selon le joueur et peut changer en cours de jeu. Lisez donc `Time.fixedDeltaTime` pour connaître sa valeur effective.

## Threads et mémoire [#threads-and-memory]

Les scripts s’exécutent sur un seul thread. Ils ne disposent d’aucun thread de travail supplémentaire et le code `async` continue sur le même thread. Le mot-clé `await` ne permet donc pas d’exécuter du travail en parallèle.

Le jeu ne fixe pas de limite de mémoire propre à chaque script. La mémoire allouée reste réservée tant que le contenu est chargé, même après sa libération par le ramasse-miettes au sein du script. Un seul grand tableau suffit donc à immobiliser cette mémoire pour toute la session.

## Garde-fous [#guards]

Le jeu contrôle les arguments de certains appels Unity susceptibles de nuire à son fonctionnement ou à celui d’autres contenus. Un appel refusé lève une exception dans le script avec l’un des messages ci-dessous (le journal l’identifie comme une `InvalidOperationException` et la rubrique [Exceptions dans le script](errors-and-debugging.md#exceptions-in-your-script) explique comment l’intercepter). Lorsqu’une valeur est ramenée dans les limites, la modification se fait sans erreur. La plupart de ces appels sont de toute façon réservés aux mondes.

| Appels | Limite | Message en cas de refus |
| --- | --- | --- |
| Création de textures et de textures de rendu | Au plus 16384 pixels par côté et 1 Gio par texture | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` ou `RenderTexture size is too large: ...` |
| Création de textures avec `createUninitialized: true` | Refusée | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | Uniquement les identifiants renvoyés par `Shader.PropertyToID` pour un nom commençant par `_CCK`, `_AudioTexture` ou `_Udon` | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Modification de `Physics.gravity` ou de `Physics2D.gravity` | Norme finie, au plus égale à 1000 | `Physics.gravity magnitude is capped at 1000.` (ou `Physics2D`) |
| `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split`, coûts des zones NavMesh et `NavMesh.avoidancePredictionTime` | Valeurs finies. La distance des ombres est ramenée entre 0 et 10000, les seuils des cascades entre 0 et 1 et le temps de prédiction entre 0 et 60 | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`, `NavMesh.SetAreaCost` | Indice de calque ou de zone compris entre 0 et 31 | `Layer index must be 0..31.` ou `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | Uniquement les paramètres d’agents créés par les scripts du monde | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | Les calques 13 à 15 sont toujours retirés du masque | Aucun, la valeur est modifiée |
| `AudioClip.Create` | De 1 à 8 canaux, de 1000 à 192000 Hz, au moins un échantillon et un produit du nombre d’échantillons par le nombre de canaux limité à 48 000 000 | `AudioClip.Create: invalid length/channels/frequency.` ou `AudioClip.Create: clip is too large to be created at runtime.` |

Les sources audio qu’un script ajoute avec `AddComponent` passent par le mixeur des effets sonores du monde. Avec `AudioSource.PlayClipAtPoint`, le son est traité comme celui d’un monde dans un script de monde, et comme celui d’un prop dans les autres cas.

Au déchargement d’un monde, le jeu annule les modifications globales apportées par ses scripts. `Time.timeScale` revient à 1, la gravité à `(0, -9.81, 0)`, les masques de collision des calques 2D et les paramètres d’ombre retrouvent leurs valeurs par défaut. Les propriétés globales de shader modifiées par le script sont réinitialisées, les textures de rendu temporaires qu’il a conservées sont libérées et les données NavMesh, liens et paramètres d’agents qu’il a créés sont supprimés.

## Stockage de fichiers [#file-storage]

La page [Stockage de fichiers](file-storage.md) décrit l’ensemble de l’API.

| Limite | Valeur |
| --- | --- |
| Quota | Selon le choix du joueur sur la page des autorisations : 4 Mo s’il a accepté la valeur par défaut demandée par le script, 0 s’il n’a jamais répondu. Chaque fichier enregistré compte pour la taille de ses données, augmentée de 129 octets et de la taille de son nom. Une écriture qui dépasse le quota lève une exception sans rien écrire. |
| Fichiers | 1000 par monde, y compris le fichier d’index du jeu. |
| Noms de fichiers | Au plus 100 caractères ASCII, sans les caractères interdits par Windows dans les noms de fichiers. |
| Disponibilité | Scripts de monde uniquement, avec l’autorisation File Storage accordée par le joueur. La création d’un fichier exige aussi Read User Files dans la version actuelle du jeu. |

## Réseau [#networking]

La page [Échanges réseau](networking.md) explique comment la file d’attente et le regroupement par lots utilisent ces valeurs. Chaque copie chargée d’un contenu dispose de son propre budget.

| Limite | Valeur | En cas de dépassement |
| --- | --- | --- |
| Taille du message | Bloc de données de 8113 octets | Message écarté à l’appel de `SendMessage`, sans erreur |
| Débit soutenu | 8 Ko par seconde | Messages conservés dans la file d’attente |
| Envoi en pointe | 32 Ko | Messages en attente jusqu’à la reconstitution de la réserve |
| File d’attente | 256 Ko | Nouveaux messages écartés sans erreur |

## Coût au démarrage [#startup-cost]

Lors de la première compilation sur une machine, le CCK télécharge le SDK .NET, le SDK WASI et le module WASM du CCK dans le dossier des outils de compilation de CVR. Les compilations suivantes les réutilisent. Le jeu suit un principe similaire. Au premier chargement du contenu, il compile le module et met le résultat en cache. Les chargements suivants utilisent ce cache, ce qui les accélère considérablement.

## Respect des limites [#staying-inside-the-limits]

| À éviter | Pourquoi et comment faire |
| --- | --- |
| Les longues boucles dans un seul événement | Un prop ou un avatar dispose au maximum de 50 ms par appel, et de 2 ms si la réserve est vide. Répartissez le travail sur plusieurs images. |
| L’allocation de grands tableaux à chaque image | La mémoire réservée augmente sans être restituée. Allouez les tableaux une seule fois et réutilisez-les. |
| De nombreux appels à Unity ou à CVR par image et par comportement | Chaque appel entraîne un passage par le jeu. Mettez les valeurs en cache et regroupez les opérations (voir [Performances](performance.md)). |
| L’interrogation de chaque joueur à chaque image | Tenez une liste des joueurs à jour à partir de `OnPlayerJoined` et `OnPlayerLeft`. |
| L’envoi de l’état à chaque image | Envoyez uniquement les changements d’état et limitez la taille des messages fréquents. |

## Voir aussi [#related]

La page [Performances](performance.md) explique comment respecter le budget de calcul. La page [Cycle de vie à l’exécution](runtime-lifecycle.md) indique quels appels y puisent et la page [Erreurs de compilation et débogage](errors-and-debugging.md) présente les messages que ces limites produisent dans le journal.
