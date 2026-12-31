---
title: "Synchronisation AAS"
description: "Paramètres de l’Animator synchronisés par Advanced Avatar Settings, répartition du budget de 3 200 bits, fréquence d’envoi, noms utilisés par le menu, valeurs enregistrées dans les profils et messages du journal en cas d’échec."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "a160c41863ae"
---

Advanced Avatar Settings (AAS) permet de transmettre les paramètres personnalisés de l’Animator aux autres joueurs. Ces paramètres ne sont synchronisés que si la case Advanced Settings du composant [CVR Avatar](/cck/components/cvr-avatar) est cochée (dans l’en-tête de la section repliable Advanced Settings). Ils se partagent un budget de 3 200 bits : chaque paramètre flottant ou entier synchronisé coûte 32 bits et chaque groupe de huit booléens au maximum en coûte 8. Les paramètres qui ne tiennent pas dans ce budget restent locaux. Les entrées de couleur et de joystick du menu exigent des suffixes dans les noms des paramètres (`-r`, `-g`, `-b` et `-x`, `-y`, `-z`). Seuls les paramètres associés à une entrée du menu sont enregistrés dans les profils.

## Critères de synchronisation [#which-parameters-sync]

Au chargement de l’avatar, le jeu parcourt une seule fois les paramètres de son `Animator`, dans l’ordre du contrôleur d’animation. Un paramètre est retenu pour la synchronisation si toutes les conditions suivantes sont réunies : la case Advanced Settings de CVR Avatar est cochée, son nom ne commence pas par `#`, son type est différent de Trigger, il ne fait pas partie des [paramètres de base](/avatars/animator-parameters/), aucune courbe d’animation ne le pilote et le budget restant suffit.

Le menu Advanced Settings n’intervient pas dans la sélection des paramètres à synchroniser. Tout paramètre du contrôleur d’animation qui remplit les conditions compte dans le budget, y compris les anciens paramètres devenus inutiles. Si la case Advanced Settings de l’avatar est décochée, tous les paramètres personnalisés restent locaux.

## Budget en bits [#bit-budget]

| Type de paramètre | Coût |
| --- | --- |
| Float | 32 bits |
| Int | 32 bits (toute la plage des valeurs entières est synchronisée) |
| Bool | 8 bits pour le premier booléen de chaque groupe de huit, `0` pour les sept suivants |
| Trigger | 0 (toujours local) |

Le jeu examine les paramètres un par un, dans l’ordre du contrôleur d’animation. Un paramètre qui ferait dépasser le total de 3 200 bits est ignoré et reste local, mais les paramètres moins coûteux qui suivent peuvent encore tenir dans le budget (un booléen qui complète un groupe déjà entamé, par exemple). Prévoyez une marge, car le jeu ne signale pas les paramètres écartés.

Le CCK affiche le total dans la section repliable Advanced Settings de CVR Avatar sous la forme `(current, generated) of 3200 Synced Bits used`. Le premier chiffre correspond au contrôleur Animation Overrides actuel, le second au contrôleur que le CCK générerait à partir des entrées du menu. Le CCK inclut les paramètres pilotés par une courbe d’animation, que le jeu exclut. Son total peut donc être légèrement supérieur à celui utilisé en jeu.

## Transmission des valeurs aux autres joueurs [#how-values-reach-other-players]

Les autres clients n’appliquent les valeurs que si leur copie de l’avatar possède les mêmes paramètres synchronisés, avec les mêmes noms et types dans le même ordre. C’est le cas lorsque tous ont chargé le même avatar envoyé au service. En cas de différence, généralement parce qu’un client dispose encore d’une ancienne version, la copie distante ignore les valeurs, conserve ses valeurs par défaut et le client consigne le deuxième message de la section [Échec de synchronisation](#when-sync-fails).

Le client du joueur qui porte l’avatar envoie les valeurs synchronisées qui ont changé environ tous les quatre cycles du serveur (dix fois par seconde à la fréquence par défaut de 40, que le serveur peut modifier). Une valeur modifiée puis rétablie entre deux envois peut donc ne jamais parvenir aux autres joueurs. Un client qui commence à recevoir les valeurs ou qui a manqué une mise à jour reçoit d’abord l’ensemble des valeurs et ignore les modifications tant qu’il ne l’a pas reçu.

Si le client d’un autre joueur termine le chargement de l’avatar avant celui du joueur qui le porte, il garde sa copie masquée jusqu’à ce que le client du porteur ait chargé l’avatar ou que sa première pose et ses premières valeurs soient arrivées. Les composants et les scripts de l’avatar exécutent tout de même `Awake` et `OnEnable` avant l’application de ces valeurs. Ils y lisent donc les valeurs par défaut du contrôleur d’animation. Avant la version 2026.4.0, le client destinataire activait l’avatar, puis le masquait de nouveau pendant l’attente.

Pendant ce temps, le joueur destinataire voit le [Lookalike](/avatars/lookalikes) du porteur ou la silhouette de secours, avec la mention Waiting for wearer sous son étiquette de nom. Une copie en attente ne retarde plus le chargement des autres avatars sur ce client. Si le client du porteur signale que le chargement de son avatar a échoué (par exemple parce qu’un script ne termine pas son initialisation ou parce que ses propres filtres bloquent l’avatar), les autres clients abandonnent le chargement de leur copie et signalent l’échec. Ils affichent la silhouette de secours sous forme d’hologramme rouge, avec la mention Failed to load sous l’étiquette de nom. Lorsque le client du porteur signale par la suite que l’avatar est chargé, les autres clients le chargent de nouveau. Pendant le téléchargement, le client du porteur communique sa progression au moins toutes les 20 secondes tant qu’elle augmente. Un téléchargement lent ne ressemble donc plus à un échec pour les autres joueurs.

## Entrées Advanced Settings et noms des paramètres [#advanced-settings-entries-and-parameter-names]

Le jeu lit chaque entrée d’Advanced Settings et relève les noms des paramètres de l’Animator qu’elle pilote, à partir du nom du paramètre de l’entrée.

| Type d’entrée | Paramètres de l’Animator |
| --- | --- |
| Color | `<name>-r`, `<name>-g`, `<name>-b` |
| Joystick 3D, Input Vector 3 | `<name>-x`, `<name>-y`, `<name>-z` |
| Joystick 2D, Input Vector 2 | `<name>-x`, `<name>-y` |
| Tous les autres (Toggle, Dropdown, Slider, Input Single) | `<name>` |

Un sélecteur de couleur appelé `HairColor` nécessite donc les trois paramètres flottants `HairColor-r`, `HairColor-g` et `HairColor-b` dans le contrôleur d’animation. Un paramètre unique appelé `HairColor` ne recevra aucune valeur du sélecteur. L’association à une entrée du menu détermine si un paramètre peut être enregistré dans les profils.

## Profils [#profiles]

Un profil enregistre chaque paramètre associé à une entrée du menu qui n’est ni un paramètre de base ni piloté par une courbe d’animation, avec la valeur qu’il possède au moment de l’enregistrement par le joueur. Un paramètre piloté uniquement par des déclencheurs, des pilotes de l’Animator, des flux de paramètres ou OSC est tout de même synchronisé s’il tient dans le budget, mais sa valeur n’est jamais enregistrée.

Au chargement de l’avatar, le jeu applique d’abord les valeurs par défaut des entrées du menu, puis charge le dernier profil sélectionné par le joueur pour cet avatar, s’il en existe un. Le chargement d’un profil depuis le menu ou via OSC `/avatar/profile/change` écrit chaque valeur enregistrée par le même mécanisme que le menu. Les valeurs sont donc synchronisées comme lors d’une modification dans le menu. Seul l’avatar local reçoit ainsi les valeurs par défaut et celles des profils. Les copies des autres joueurs reçoivent leurs valeurs par synchronisation.

Le jeu conserve les profils de chaque avatar dans un fichier unique, `<avatar id>.advavtr`, dans le dossier `AvatarsAdvancedSettingsProfiles` du dossier de données du jeu (celui qui contient `Player.log`, voir [Journaux du jeu](/logs/)). Supprimez ce fichier pour remettre l’avatar à ses valeurs par défaut et effacer ses profils enregistrés. Un profil enregistré retient uniquement les noms des paramètres. Après le changement de nom d’un paramètre, les anciens profils ne le renseignent donc plus.

## Échec de synchronisation [#when-sync-fails]

Les messages suivants dans le journal du jeu indiquent un problème.

| Ligne du journal | Signification |
| --- | --- |
| `Could not lay out the synced parameters of <avatar>, none of them will sync: <reason>` | Le client du joueur qui porte l’avatar n’a pas pu construire la structure de synchronisation. Aucun paramètre personnalisé de cet avatar n’est synchronisé. |
| `Ignoring <player>'s avatar settings, their copy of the avatar has different parameters from ours` | La copie de l’avatar du client destinataire possède un ensemble de paramètres synchronisés différent, généralement parce que les deux clients ont chargé des versions différentes de l’avatar. Cette copie conserve ses valeurs par défaut. |

Pour tester la synchronisation, modifiez une entrée du menu sur un client et observez l’avatar depuis un deuxième client dans la même instance. Les paramètres dont la valeur change sur le premier écran seulement restent locaux. Vérifiez le préfixe `#`, le type, le budget et la case Advanced Settings de CVR Avatar. Effectuez le test avec l’avatar envoyé au service. Avec un avatar issu de Build & Test, le joueur apparaît comme Incompatible aux autres joueurs (qui voient la silhouette de secours) et le jeu n’envoie aucune de ses valeurs de paramètres (voir [Test des builds locaux](/cck/testing-and-performance#testing-local-builds)).
