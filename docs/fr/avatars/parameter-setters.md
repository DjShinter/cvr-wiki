---
title: "Écriture des paramètres"
description: "Tous les mécanismes qui modifient les paramètres de l’Animator d’un avatar en jeu (menu Advanced Settings, profils, OSC, déclencheurs, flux de paramètres, pilotes de l’Animator, Lua et WASM), ceux dont les effets sont visibles par les autres joueurs et leurs règles communes."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "7685783d392e"
---

Les paramètres de l’Animator d’un avatar peuvent être modifiés depuis le menu Advanced Settings, par des applications OSC, par des composants du CCK sur l’avatar ou par des scripts. La visibilité d’une modification pour les autres joueurs dépend du mécanisme d’écriture utilisé et du paramètre concerné. Cette page permet de diagnostiquer les modifications visibles uniquement sur l’écran du joueur qui porte l’avatar, ou les écritures qui semblent sans effet.

## Mécanismes d’écriture

| Mécanisme | Configuration | Visible par les autres joueurs |
| --- | --- | --- |
| Menu Advanced Settings, dans le menu rapide ou le menu principal | Une entrée dans la liste Advanced Settings du composant [CVR Avatar](/cck/components/cvr-avatar) | Oui |
| Profils et valeurs par défaut du menu | Aucune configuration supplémentaire, le joueur enregistre ses profils et les entrées du menu définissent les valeurs par défaut | Oui |
| OSC `/avatar/parameters/<name>` | Une application OSC sur le PC du joueur qui porte l’avatar, voir [OSC](/avatars/osc/) | Oui |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | Une zone de déclenchement sur l’avatar dans laquelle entrent des pointeurs | Oui |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream), champ Output réglé sur Avatar Animator | Une entrée de flux sur l’avatar, voir [Flux de paramètres](/avatars/parameter-streams/) | Oui |
| CVR Parameter Stream, champ Output réglé sur Sub Animator | Une entrée de flux qui cible un autre `Animator` dans l’avatar | Non |
| [CVR Animator Driver](/cck/components/cvr-animator-driver) ciblant l’`Animator` principal de l’avatar | Un pilote dont les animations modifient les valeurs des emplacements | Oui |
| Comportement d’état [Animator Driver](/cck/state-behaviours/animator-driver) sur le contrôleur de l’avatar | Des tâches à l’entrée et à la sortie d’un état | Oui, lorsqu’il s’exécute sur le client du joueur qui porte l’avatar |
| Lua `SetParameter` | Un script Lua, voir [AvatarAPI](/lua/api/avatar-api#animator-parameters) | Oui sur l’avatar du joueur local, non sur celui d’un autre joueur |
| WASM | Impossible dans le build de scripting actuel, voir [Scripts WASM](#wasm-scripts) | |

« Oui » signifie que la valeur écrite sur le client du joueur qui porte l’avatar est ensuite transmise aux autres joueurs par la synchronisation d’Advanced Avatar Settings. Cela ne se produit que si le paramètre dispose d’un emplacement de synchronisation. La case Advanced Settings du composant CVR Avatar doit être cochée, le nom du paramètre ne doit pas commencer par `#`, le paramètre ne doit pas être de type Trigger et il doit tenir dans le budget de 3 200 bits ([Synchronisation AAS](/avatars/aas-bookkeeping/)). Sans emplacement de synchronisation, le paramètre change uniquement sur l’écran du joueur qui porte l’avatar, quel que soit le mécanisme d’écriture.

Les composants CVR Parameter Stream et CVR Advanced Avatar Settings Trigger s’exécutent uniquement sur la copie locale de l’avatar du joueur qui le porte. Le jeu retire ces deux composants des copies chargées chez les autres joueurs. Une entrée de flux Sub Animator ne modifie donc cet `Animator` que sur l’écran du joueur qui porte l’avatar.

Le comportement d’état Animator Driver s’exécute aussi sur les copies des autres joueurs, où il modifie uniquement leur propre copie, sauf si l’option Local Only est cochée. Son tableau des [règles de synchronisation](/cck/state-behaviours/animator-driver#sync-rules) couvre tous les types d’Animator. De même, un composant CVR Animator Driver qui cible l’`Animator` principal de l’avatar écrit dans le paramètre sur la copie de chaque joueur qui voit l’avatar, chaque fois que l’animation sur sa copie modifie la valeur de l’emplacement.

## Règles communes aux mécanismes d’écriture

Le jeu utilise le même mécanisme d’écriture pour le menu, les profils, OSC, le déclencheur, la sortie Avatar Animator d’un flux, le comportement d’état Animator Driver et Lua. Un composant CVR Animator Driver qui cible l’`Animator` principal de l’avatar passe également par ce mécanisme, mais uniquement sur le client du joueur qui porte l’avatar. Les règles suivantes s’appliquent alors.

1. Le nom doit correspondre exactement à celui d’un paramètre de l’`Animator` de l’avatar, majuscules et minuscules comprises. Toute écriture dans un paramètre non déclaré par le contrôleur est ignorée sans message.
2. Les 25 [paramètres de base](/avatars/animator-parameters/), comme `GestureLeft` ou `Grounded`, ainsi que les paramètres pilotés par une courbe d’animation sont en lecture seule. Toute tentative d’écriture est ignorée.
3. La valeur est convertie dans le type déclaré du paramètre. Un Float conserve la valeur telle quelle, un Int l’arrondit à l’entier le plus proche, un Bool passe à `true` à partir de `0.5` et un Trigger s’active à partir de `0.5` et se réinitialise en dessous de ce seuil.
4. Une écriture dans un paramètre de type float, int ou bool est ignorée si elle répète la dernière valeur écrite par le jeu, voir [Écritures de valeurs répétées](#repeated-values-are-skipped).
5. Seule une écriture sur le client du joueur qui porte l’avatar peut être transmise aux autres joueurs, et uniquement si le paramètre dispose d’un emplacement de synchronisation. Les déclencheurs ne sont jamais synchronisés.

Deux composants échappent à certaines de ces règles. Un composant CVR Animator Driver fait passer un emplacement Bool à `true` uniquement au-dessus de `0.5`. Un emplacement Trigger s’active directement sur l’`Animator` chaque fois que sa valeur change et dépasse `0.5`, sans les vérifications précédentes. La sortie Sub Animator d’un flux de paramètres écrit directement dans son `Animator`. Les valeurs Int sont tronquées à l’entier au lieu d’être arrondies, un Bool vaut `true` à partir de `0.5`, les paramètres Trigger ne sont jamais modifiés et les paramètres pilotés par une courbe sont ignorés. Sur les copies des autres joueurs, le composant CVR Animator Driver écrit directement dans leur `Animator`. Les emplacements Float et Int ignorent uniquement les paramètres pilotés par une courbe, tandis que les emplacements Bool et Trigger n’en ignorent aucun. Un emplacement du pilote peut donc aussi modifier sur ces copies un paramètre de base comme `Grounded` ou un booléen piloté par une courbe.

## Écritures de valeurs répétées

Le jeu mémorise la dernière valeur flottante, entière ou booléenne qu’il a écrite pour chaque paramètre. Il ignore toute écriture qui répète cette valeur sans vérifier celle que contient actuellement l’`Animator`. Une écriture ignorée n’est ni transmise aux autres joueurs ni signalée par OSC. Les déclencheurs échappent à cette règle et s’activent à chaque écriture.

Ce comportement pose problème uniquement lorsque l’`Animator` est modifié à l’insu du jeu, par exemple lorsqu’un script Lua appelle directement les méthodes d’écriture de l’`Animator` de Unity. Une nouvelle écriture de la valeur précédente par l’un des mécanismes de cette page reste alors sans effet tant que la valeur ne change pas. Évitez de combiner ces deux types d’écriture sur un même paramètre. Le jeu oublie les valeurs mémorisées chaque fois qu’il reconstitue le contrôleur, notamment lorsqu’il remplace une animation de siège ou de mort dans un [emplacement de remplacement](/avatars/override-slots-and-layers/), lorsqu’un avatar distant masqué redevient visible ou lorsque le client d’un joueur qui voit cet avatar lui retire ou lui restitue son rig humanoïde (Dehumanize Remote Avatars). Avant la version 2026.4.0, chaque écriture était transmise à l’`Animator`.

## Affichage dans les menus

Les commandes Advanced Settings du menu rapide et du menu principal reflètent les modifications effectuées par les menus eux-mêmes, OSC, le déclencheur, la sortie Avatar Animator d’un flux, le comportement d’état Animator Driver et Lua. Un composant CVR Animator Driver modifie le paramètre sans en informer les menus. Une entrée du menu dans laquelle écrit aussi un pilote peut donc afficher une valeur périmée.

La page des paramètres de l’avatar dans le menu principal comporte une option Auto Apply Changes à côté du bouton Apply Changes (réglage `AvatarSettingsAutoApply`, activé par défaut). Lorsque cette option est désactivée, une modification apportée sur cette page apparaît uniquement sur l’avatar de prévisualisation jusqu’à ce que le joueur appuie sur Apply Changes. Elle atteint alors l’avatar réel et les autres joueurs.

## Scripts WASM

Dans le build de scripting actuel (public-scripting, build 27800895), un script WASM ne peut pas écrire dans les paramètres d’un avatar. Dans un script d’avatar, chaque méthode d’écriture de l’`Animator` (`SetFloat`, `SetInteger`, `SetBool`, `SetTrigger`, `ResetTrigger`) lève une exception, car le jeu n’attribue aux scripts d’avatar ni contexte de propriétaire ni contenu propre. Le journal du jeu indique une erreur `WasmAccessDeniedException`, mais le script reçoit une `WasmScripting.WasmRemoteException` qui contient le message du jeu, par exemple `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`. Interceptez-la donc en tant qu’`Exception` (voir [Exceptions dans un script](/wasm/errors-and-debugging#exceptions-in-your-script)). Un script de monde ou de prop peut appeler ces méthodes d’écriture uniquement sur des Animator appartenant à son propre monde ou prop. Il n’a donc accès à aucun avatar en écriture. Utilisez une entrée Advanced Settings ou Lua, qui fonctionne également uniquement dans le build de scripting. La lecture est possible depuis les scripts de monde et de prop, voir [Paramètres de l’Animator](/avatars/animator-parameters/#scripting-view).

## Tests

Pour vérifier quelles écritures aboutissent, activez Settings > Implementation > OSC > Enable Verbose Logging. Le jeu inscrit alors dans le journal chaque paramètre d’avatar qu’il envoie par OSC. Un paramètre n’est envoyé que si une écriture l’a effectivement modifié, de sorte qu’une écriture ignorée ne produit aucune ligne (voir [OSC](/avatars/osc/)). Pour vérifier ce que voient les autres joueurs, rejoignez la même instance avec un second client ou demandez à une autre personne de vérifier. Portez l’avatar envoyé au service, car un avatar Build & Test ne transmet aucune valeur de paramètre et apparaît comme Incompatible aux autres joueurs. Leur copie de l’avatar reflète exactement les valeurs synchronisées, à l’exclusion des modifications restées locales.
