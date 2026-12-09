---
title: "Animator Driver (comportement d’état)"
description: "Comportement qui définit, copie, tire au hasard ou calcule les valeurs des paramètres de l’Animator à l’entrée ou à la sortie d’un état."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

Le comportement d’état Animator Driver exécute une liste de tâches sur les paramètres à l’entrée de son état dans l’Animator et une autre à la sortie. Chaque tâche écrit un paramètre à partir d’une constante, d’un autre paramètre, d’un nombre aléatoire ou d’un calcul. Utilisez-le pour les compteurs, les animations d’attente aléatoires, la logique de menu et tout traitement qui doit intervenir une fois par changement d’état.

Le composant [CVR Animator Driver](/cck/components/cvr-animator-driver) s’attache à un GameObject et copie à chaque image des emplacements flottants animés vers d’autres Animator. Le comportement d’état Animator Driver s’attache à un état de l’Animator.

## Champs [#fields]

| Nom | Type | Valeur par défaut | Description |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | Vide | Tâches exécutées dans l’ordre de la liste dans `OnStateEnter`. L’Inspector affiche On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | Vide | Tâches exécutées dans l’ordre de la liste dans `OnStateExit`. L’Inspector affiche On Exit Tasks. |
| `localOnly` | `bool` | `false` | Ignore les tâches sur les copies distantes d’un avatar et sur les props que le joueur local n’a pas fait apparaître. Voir [Règles de synchronisation](#sync-rules). |

L’Inspector affiche chaque tâche sous forme de formule, par exemple `Counter = Counter + 1`. Son menu utilitaire permet de déplacer une tâche ou toutes les tâches entre les listes d’entrée et de sortie. Le comportement ne peut pas être modifié en mode Play.

## Champs des tâches [#task-fields]

Chaque entrée est un `ABI.CCK.Components.AnimatorDriverTask`.

| Nom | Type | Valeur par défaut | Description |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Type du paramètre à écrire : `None`, `Float`, `Int`, `Bool` ou `Trigger`. Lors de la sélection du paramètre, l’éditeur renseigne son type d’après le contrôleur. |
| `targetName` | `string` | Vide | Nom du paramètre à écrire. |
| `op` | `Operator` | `Set` | Opération à effectuer, décrite ci-dessous. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Source de chaque opérande : `Static`, `Parameter` ou `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Constante pour `Static` ou minimum pour `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Maximum pour `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Type du paramètre source pour `Parameter`. |
| `aName`, `bName`, `cName` | `string` | Vide | Nom du paramètre source pour `Parameter`. |

Un opérande `Random` appelle `Random.Range(min, max)` sur des flottants. Un opérande `Parameter` lit un Bool sous forme de `1` ou `0`, un Int avec `GetInteger` et un Float avec `GetFloat`. Une source Trigger ou `None` donne `0`.

## Opérateurs [#operators]

L’opérande A est toujours lu. B est lu pour tous les opérateurs sauf `Set`, `IPart` et `FPart`. C est lu uniquement pour `Conditional`. Le résultat reste un flottant jusqu’à son écriture.

| Opérateur | Résultat |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (reste flottant de C#, qui conserve le signe de A) |
| `Power` | A à la puissance B |
| `Log` | Logarithme de A en base B |
| `Equal`, `NotEqual` | `1` ou `0`, selon la comparaison avec `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` ou `0` |
| `IPart` | Plus grand entier inférieur ou égal à A |
| `FPart` | A moins le plus grand entier inférieur ou égal à A |
| `LogicalAnd`, `LogicalOr` | `1` ou `0`, les valeurs d’au moins `0.5` étant considérées comme vraies |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A et B tronqués en `int`, puis combinés bit à bit |
| `LeftShift`, `RightShift` | A tronqué en `int`, puis décalé de B bits |
| `RotateLeft`, `RotateRight` | A tronqué en `int`, puis soumis à une rotation de B bits modulo 32 |
| `Conditional` | B si A vaut au moins `0.5`, et C sinon |

Le jeu nomme deux opérateurs `LessThen` et `MoreThen`. Cette différence est sans effet sur le contrôleur, car les opérateurs sont stockés par numéro.

À l’écriture, une cible Bool prend la valeur vraie à partir de `0.5`, une cible Int est arrondie avec `Mathf.RoundToInt` et une cible Trigger se déclenche si le résultat atteint au moins `0.5`. Une valeur inférieure ne déclenche aucune action sur un Trigger.

## Entrée et sortie d’état [#enter-and-exit]

Les tâches d’entrée s’exécutent dans l’ordre à l’entrée de l’état. Aucune autre tâche ne s’exécute avant la sortie, où les tâches de sortie s’exécutent à leur tour dans l’ordre. Chaque tâche lit les paramètres au moment où elle s’exécute. Une tâche peut donc lire le résultat d’une tâche précédente dans la même liste si l’écriture a été faite directement dans l’Animator. En mode Play de Unity avec le CCK, le comportement écrit directement dans l’Animator, sans appliquer de règle de synchronisation.

## Règles de synchronisation [#sync-rules]

À sa première exécution, le comportement détermine le type d’Animator auquel il est attaché (voir [Comportements d’état](/cck/state-behaviours/)). Ce type détermine à la fois si les tâches s’exécutent et comment le résultat est écrit.

| Animator | Conditions d’exécution | Écriture |
| --- | --- | --- |
| Animator principal de l’avatar local | Toujours | `PlayerSetup.ChangeAnimatorParam`, comme le menu. Les paramètres synchronisés sont transmis aux autres joueurs et les paramètres en lecture seule sont ignorés. |
| Animator principal d’un avatar distant | Seulement si Local Only est désactivé | Gestionnaire de l’Animator de la copie distante. L’écriture reste locale au client. |
| Animator de prop, client du joueur qui l’a fait apparaître | Toujours | Lorsqu’une valeur synchronisée du [CVR Spawnable](/cck/components/cvr-spawnable) porte le même nom que le paramètre, cette valeur est modifiée et synchronisée avec les autres joueurs. Sinon, l’écriture se fait directement dans l’Animator. |
| Animator de prop, autres clients | Seulement si Local Only est désactivé | Écriture directe dans l’Animator, locale à chaque client. |
| Animator de monde et Animator secondaires d’avatar | Toujours, Local Only est ignoré | Écriture directe dans l’Animator sur chaque client. |

Activez Local Only lorsque le comportement écrit un paramètre synchronisé. Le propriétaire calcule alors la valeur une seule fois et les autres clients la reçoivent par synchronisation, ce qui évite des écritures concurrentes. Laissez Local Only désactivé si chaque client doit calculer sa propre valeur, par exemple pour un paramètre local `#` d’un avatar. Les opérandes aléatoires sont tirés séparément sur chaque client qui exécute la tâche. Pour obtenir la même valeur chez tous les joueurs, le propriétaire doit écrire le résultat de son tirage dans un paramètre synchronisé.

Les Animator secondaires d’avatar sont classés parmi les autres Animator. Un comportement sur un Animator secondaire s’exécute donc sur tous les clients quel que soit le réglage Local Only et ne passe jamais par la synchronisation des paramètres d’avatar.

## Avatars, props et mondes [#avatars-props-and-worlds]

| Contenu | Remarques |
| --- | --- |
| Avatars | Fonctionne sur l’Animator principal avec synchronisation complète pour le porteur. Voir [Écriture des paramètres](/avatars/parameter-setters) pour la transmission aux autres joueurs. |
| Props | Le joueur qui a fait apparaître le prop pilote les valeurs synchronisées par nom de paramètre. Les autres joueurs exécutent le comportement uniquement si Local Only est désactivé, et leurs écritures restent locales. |
| Mondes | S’exécute sur chaque client. Le comportement ne synchronise rien lui-même. Pilotez-le à partir de valeurs déjà identiques sur tous les clients. |

## Pages associées [#related]

Ce type est également accessible en Lua (voir [Liaisons du CCK](/lua/api/bindings-cck)).
