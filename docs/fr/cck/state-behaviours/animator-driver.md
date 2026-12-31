---
title: "Animator Driver (comportement d’état)"
description: "Comportement d’état qui définit, copie, tire au hasard ou calcule les valeurs des paramètres de l’Animator à l’entrée ou à la sortie d’un état."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

Le comportement d’état Animator Driver exécute une première liste de tâches sur les paramètres à l’entrée de l’état auquel il est associé, puis une seconde à la sortie. Chaque tâche écrit une valeur dans un paramètre à partir d’une constante, d’un autre paramètre, d’un nombre aléatoire ou d’un calcul simple. Utilisez-le pour les compteurs, les animations d’attente aléatoires, la logique des menus et tout traitement qui doit s’exécuter une fois par changement d’état.

Le comportement d’état Animator Driver s’attache à un état de l’Animator. Il est distinct du composant [CVR Animator Driver](/cck/components/cvr-animator-driver), qui s’attache à un GameObject et copie à chaque image les emplacements de valeurs flottantes animées vers d’autres Animator.

## Champs [#fields]

| Nom | Type | Valeur par défaut | Description |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | Vide | Tâches exécutées dans l’ordre de la liste à l’entrée de l’état. Intitulé On Enter Tasks dans l’Inspector. |
| `ExitTasks` | `List<AnimatorDriverTask>` | Vide | Tâches exécutées dans l’ordre de la liste à la sortie de l’état. Intitulé On Exit Tasks dans l’Inspector. |
| `localOnly` | `bool` | `false` | Les tâches ne sont pas exécutées sur les copies distantes d’un avatar ni sur les props que le joueur local n’a pas fait apparaître. Voir [Règles de synchronisation](#sync-rules). |

L’Inspector présente chaque tâche sous forme de formule, par exemple `Counter = Counter + 1`. Des commandes de menu permettent de déplacer une tâche ou l’ensemble des tâches d’une liste à l’autre. Le comportement ne peut pas être modifié en Play Mode.

## Champs des tâches [#task-fields]

Chaque entrée des deux listes possède les champs suivants.

| Nom | Type | Valeur par défaut | Description |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Type du paramètre à modifier (`None`, `Float`, `Int`, `Bool` ou `Trigger`). À la sélection du paramètre, l’éditeur renseigne son type d’après le contrôleur d’animation. |
| `targetName` | `string` | Vide | Nom du paramètre dans lequel écrire. |
| `op` | `Operator` | `Set` | Opération à effectuer, décrite dans le tableau ci-dessous. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Provenance de chaque opérande (`Static`, `Parameter` ou `Random`). |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Constante pour `Static` ou valeur minimale pour `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Valeur maximale pour `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Type du paramètre source pour `Parameter`. |
| `aName`, `bName`, `cName` | `string` | Vide | Nom du paramètre source pour `Parameter`. |

Un opérande `Random` correspond à un appel à `Random.Range(min, max)` avec des valeurs flottantes. Un opérande `Parameter` lit un Bool sous forme de `1` ou `0`, un Int avec `GetInteger` et un Float avec `GetFloat`. Une source Trigger ou `None` est lue comme `0`.

## Opérateurs [#operators]

L’opérande A est toujours lu. B est lu pour tous les opérateurs sauf `Set`, `IPart` et `FPart`, et C uniquement pour `Conditional`. Chaque résultat reste une valeur flottante jusqu’à son écriture dans le paramètre cible.

| Opérateur | Résultat |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (reste de division flottante en C#, conserve le signe de A) |
| `Power` | A à la puissance B |
| `Log` | Logarithme de A en base B |
| `Equal`, `NotEqual` | `1` ou `0`, comparaison effectuée avec `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` ou `0` |
| `IPart` | Plus grand entier inférieur ou égal à A |
| `FPart` | A moins le plus grand entier inférieur ou égal à A |
| `LogicalAnd`, `LogicalOr` | `1` ou `0`, les valeurs supérieures ou égales à `0.5` étant considérées comme vraies |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A et B tronqués en `int`, puis combinés bit à bit |
| `LeftShift`, `RightShift` | A tronqué en `int`, puis décalé de B bits |
| `RotateLeft`, `RotateRight` | A tronqué en `int`, puis soumis à une rotation de B bits modulo 32 |
| `Conditional` | B si A vaut au moins `0.5`, C sinon |

La version actuelle du jeu emploie les graphies `LessThen` et `MoreThen` pour deux de ces opérateurs. Les opérateurs sont enregistrés par numéro, de sorte que cette différence est sans effet sur le contrôleur d’animation.

Lors de l’écriture du résultat, un paramètre cible de type Bool prend la valeur vraie à partir de `0.5`, un Int est arrondi à l’entier le plus proche (une valeur exactement à mi-chemin, comme `2.5`, est arrondie à l’entier pair) et un Trigger se déclenche lorsque le résultat atteint au moins `0.5`. Un résultat inférieur reste sans effet sur les Animator des props et des mondes ainsi que sur les Animator secondaires des avatars. En revanche, sur l’Animator principal d’un avatar (local ou distant), il réinitialise le déclencheur, ce qui annule un déclencheur activé dont aucune transition n’a encore fait usage.

## Entrée et sortie d’état [#enter-and-exit]

Toutes les tâches d’entrée s’exécutent dans l’ordre à l’entrée de l’état. Le comportement ne fait ensuite plus rien jusqu’à la sortie de l’état, où toutes les tâches de sortie s’exécutent à leur tour dans l’ordre. Les tâches lisent les paramètres au moment de leur exécution. Une tâche dans la même liste peut donc lire la valeur écrite par une tâche précédente, à condition que l’écriture ait eu lieu directement dans l’Animator. En Play Mode dans Unity avec le CCK, le comportement écrit directement dans l’Animator, sans appliquer les règles de synchronisation.

## Règles de synchronisation [#sync-rules]

À sa première exécution, le comportement détermine la catégorie de l’Animator auquel il est associé (voir [Comportements d’état](/cck/state-behaviours/)). Cette catégorie conditionne à la fois l’exécution des tâches et la manière dont le résultat est écrit.

| Animator | Conditions d’exécution | Mode d’écriture |
| --- | --- | --- |
| Animator principal de l’avatar local | Toujours | Selon le même mécanisme que le menu Advanced Settings. Les paramètres synchronisés sont transmis aux autres joueurs comme d’habitude et les paramètres en lecture seule sont ignorés (voir [Écriture des paramètres](/avatars/parameter-setters)). |
| Animator principal d’un avatar distant | Uniquement si Local Only est désactivé | Sur la seule copie de cet avatar présente chez le joueur local. L’écriture reste locale à son client. |
| Animator de prop, sur le client du joueur qui l’a fait apparaître | Toujours | Si une valeur synchronisée du composant [CVR Spawnable](/cck/components/cvr-spawnable) porte le nom du paramètre, elle est modifiée et synchronisée avec les autres joueurs. Dans le cas contraire, l’écriture se fait directement dans l’Animator. |
| Animator de prop, sur les autres clients | Uniquement si Local Only est désactivé | Écriture directe dans l’Animator. Elle reste locale au client concerné. |
| Animator de monde et Animator secondaires d’avatar | Toujours, Local Only est ignoré | Écriture directe dans l’Animator, sur chaque client. |

Activez Local Only lorsque le comportement écrit dans un paramètre synchronisé. Le propriétaire calcule ainsi la valeur une seule fois et les autres joueurs la reçoivent par synchronisation, ce qui évite que les clients distants effectuent des écritures contradictoires. Laissez Local Only désactivé lorsque chaque client doit calculer sa propre valeur, par exemple pour un paramètre local `#` d’un avatar. Chaque client qui exécute la tâche tire les opérandes aléatoires indépendamment. Une valeur aléatoire n’est donc identique chez tous les joueurs que si le propriétaire effectue le tirage et écrit le résultat dans un paramètre synchronisé.

Les Animator secondaires d’avatar sont classés parmi les autres Animator. Le comportement d’état installé sur un Animator secondaire s’exécute sur chaque client indépendamment de Local Only et ne passe jamais par la synchronisation des paramètres d’avatar.

## Avatars, props et mondes [#avatars-props-and-worlds]

| Contenu | Remarques |
| --- | --- |
| Avatars | Fonctionne sur l’Animator principal avec synchronisation complète pour le porteur. Voir [Écriture des paramètres](/avatars/parameter-setters) pour la transmission des valeurs aux autres joueurs. |
| Props | Le joueur qui a fait apparaître le prop pilote les valeurs synchronisées d’après les noms des paramètres. Les autres joueurs exécutent le comportement uniquement si Local Only est désactivé, et leurs écritures restent locales. |
| Mondes | S’exécute sur chaque client. Le comportement ne synchronise rien par lui-même. Utilisez des valeurs qui sont déjà identiques sur tous les clients pour le piloter. |

## Pages associées [#related]

Le même type est accessible en Lua, voir [Liaisons du CCK](/lua/api/bindings-cck).
