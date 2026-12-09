---
title: "OSC et OSCQuery"
description: "Adresses OSC émises et reçues par ChilloutVR : paramètres d’avatar, changement d’avatar et de profil, hauteur des yeux, commandes, ChatBox et suivi du visage, avec les ports, les options de lancement et OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

Le serveur OSC de ChilloutVR permet aux applications du PC de piloter les paramètres de l’avatar, de changer d’avatar, de déplacer le joueur ou de saisir du texte dans la ChatBox. Le jeu leur renvoie les valeurs des paramètres de l’avatar. Ces adresses servent à intégrer ou à développer des outils OSC, par exemple pour le suivi du visage, la fréquence cardiaque, la visualisation musicale ou les commandes de jeu. La page [Suivi du visage par OSC](/avatars/osc-face-tracking/) détaille le nom des paramètres et le bloc de données du visage.

## Activation d’OSC [#turning-osc-on]

Le réglage **Settings > Implementation > OSC > Enable OSC** (`ImplementationOSCServerEnabled`) est activé par défaut. Il démarre ou arrête le serveur immédiatement, sans redémarrage du jeu. L’option de lancement `--safe-mode` désactive ce réglage et l’enregistre dans cet état. Réactivez-le après une session en mode sans échec.

La même rubrique contient **Enable Verbose Logging** (`ImplementationOSCVerboseLoggingEnabled`), désactivé par défaut. Ce réglage consigne tous les messages reçus ou émis, ceux qu’aucun module n’a acceptés et le motif de rejet des valeurs. Activez-le en premier lorsqu’un outil semble sans effet.

## Ports, hôte et options de lancement [#ports-host-and-launch-arguments]

Le jeu écoute en UDP sur toutes les interfaces réseau et utilise la même socket pour émettre. Les réponses proviennent donc du port d’écoute.

| Paramètre | Valeur par défaut | Option de lancement | Valeurs acceptées |
| --- | --- | --- | --- |
| Port d’écoute (réception par le jeu) | `9000` | `--osc-listener-port=<port>` | De `1` à `65535` |
| Adresse de destination (émission par le jeu) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | Adresse IP ou nom d’hôte résolu une seule fois au lancement. La première adresse est retenue. |
| Port de destination | `9001` | `--osc-sender-port=<port>` | De `1` à `65535` |
| Préfixe du nom du service OSCQuery | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Toute chaîne non vide |

Une valeur invalide ou hors plage est consignée puis ignorée, et le jeu conserve la valeur par défaut. Si le port 9000 est déjà occupé, le serveur ne démarre pas et le journal invite à en choisir un autre avec `--osc-listener-port=`. Renseignez les options de lancement dans Steam, sous **Properties > General > Launch Options** dans les propriétés du jeu, par exemple `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Au démarrage du serveur, le jeu lance aussi un service OSCQuery (`ABI_RC.Systems.OSC.OSCQuery.OscQueryServer` dans `OSCQuery.dll`). Le nom se compose du préfixe, d’un trait d’union et de six chiffres hexadécimaux aléatoires, par exemple `ChilloutVR-GameClient-3FA91C`. Il change à chaque démarrage du serveur. `--osc-query-prefix=` remplace uniquement le préfixe, auquel le jeu ajoute toujours le suffixe aléatoire. Le changement de préfixe permet de prendre en charge les applications OSC qui recherchent un nom de service précis et ne reconnaissent pas ChilloutVR.

Le jeu annonce deux services par mDNS, `_oscjson._tcp` (serveur HTTP) et `_osc._udp` (port d’écoute OSC), tous deux sur `127.0.0.1`. La découverte vise donc les applications du même PC. Au démarrage, le jeu choisit un port TCP libre pour HTTP et le consigne dans la ligne qui commence par `Starting OSCQuery Server on`.

| Requête HTTP | Résultat |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (port d’écoute), `OSC_TRANSPORT` (`UDP`) et extensions prises en charge (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Arborescence complète des adresses, avec les nœuds `avatar`, `input` et `chatbox` |
| `GET /avatar` et ses descendants | Nœud demandé, par exemple `/avatar/parameters/<name>` ou `/avatar/eyeheight` |
| `GET /input` et `/input/<name>` | Nœud des commandes ou commande individuelle |

Chaque nœud possède `FULL_PATH`, `ACCESS` (`0` aucun accès, `1` lecture seule, `2` écriture seule, `3` lecture et écriture), `TYPE` (`f`, `i`, `T` ou `s`), `VALUE` et parfois `DESCRIPTION` et `RANGE`. Le nœud de l’avatar est reconstruit à chaque chargement d’avatar. `VALUE` contient la valeur actuelle de chaque paramètre et `ACCESS` vaut `1` si le jeu interdit de l’écrire.

Le jeu recherche aussi les autres applications qui annoncent `_oscjson._tcp`. Pour chacune, il lit `?HOST_INFO` et l’arborescence à la racine, puis envoie chaque message sortant à son `OSC_IP` et à son `OSC_PORT` en plus de la destination habituelle. Les messages sous `/avatar` sont envoyés uniquement aux applications dont l’arborescence comprend un nœud `avatar`. Lorsqu’une application n’est plus annoncée par mDNS, le jeu cesse de lui envoyer des messages.

## Types de valeurs [#value-types]

| Type OSC | Balise | Utilisation dans le jeu |
| --- | --- | --- |
| Flottant sur 32 bits | `f` | Paramètres flottants, axes, hauteur des yeux |
| Entier sur 32 bits | `i` | Paramètres entiers, valeurs d’emote et de bascule |
| Booléen | `T` ou `F` | Paramètres booléens, boutons, indicateurs de la ChatBox |
| Chaîne | `s` | Identifiant d’avatar, nom de profil, texte de la ChatBox, nom de l’avatar |
| Bloc binaire | `b` | Bloc de données de suivi du visage |
| Aucun argument | | `/avatar/parameters/<name>` sans argument écrit `1` |

Le jeu accepte les bundles et en extrait les messages. Les préfixes d’adresse comme `/avatar/parameters/` et `/input/` sont comparés sans distinction de casse. Le thread réseau met les messages en file d’attente et le thread principal les applique une fois par image. Lorsque la file est pleine (8192 messages par type de paramètre, 1024 par type de commande), les messages supplémentaires sont ignorés.

## Adresses de l’avatar [#avatar-addresses]

Ces adresses sont traitées par `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` et concernent uniquement l’avatar local.

### Messages reçus [#received]

| Adresse | Arguments | Effet |
| --- | --- | --- |
| `/avatar/parameters/<name>` | Un `f`, un `i` ou un `T`/`F`, ou aucun argument | Écrit dans le paramètre `<name>`, décrit ci-dessous. |
| `/avatar/change` | `s`, identifiant d’avatar (GUID) | Change l’avatar. Le jeu ignore le message pendant les 3 secondes qui suivent le dernier changement d’avatar par OSC ou si le texte n’est pas un GUID. |
| `/avatar/profile/change` | `s`, nom de profil | Charge le profil Advanced Avatar Settings indiqué. `default` charge les valeurs par défaut. Un nom inconnu est consigné et ignoré. |
| `/avatar/eyeheight` | `f`, en mètres | Fixe la hauteur des yeux (voir [Mise à l’échelle](#scaling)). |

### Messages émis [#sent]

| Adresse | Type | Moment de l’envoi |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` ou `T`/`F`, selon le paramètre | À chaque nouvelle valeur du paramètre, comme décrit ci-dessous. |
| `/avatar/change` | `s` | À la fin du chargement d’un avatar et lorsque le module actif de suivi des yeux ou de la bouche change. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Immédiatement après chaque `/avatar/change`. |
| `/avatar/profile/change` | `s` | Au chargement d’un avatar et à chaque changement de profil. En l’absence de profil actif, la valeur est `default`. |
| `/avatar/eyeheight` | `f` | Au chargement d’un avatar et à chaque changement de hauteur des yeux. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Au chargement d’un avatar et lorsque les règles de mise à l’échelle du monde changent. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Aux mêmes moments que les deux adresses précédentes. |

### Données propres à OSCQuery [#oscquery-only]

`/avatar/name` contient le nom de l’avatar actuel sous forme de chaîne en lecture seule. Le jeu ne l’envoie pas dans un message. Lisez cette valeur via OSCQuery, qui l’actualise lors de la reconstruction du nœud de l’avatar. `/avatar/avatarfullfacetracking` y est aussi accessible en lecture.

### Paramètres [#parameters]

Le texte après `/avatar/parameters/` correspond exactement au nom du paramètre de l’Animator, avec ses barres obliques éventuelles et en respectant la casse. Par exemple, `/avatar/parameters/v2/JawOpen` vise le paramètre `v2/JawOpen`. Le jeu recherche le nom dans l’Animator de l’avatar local. Si le paramètre n’est pas déclaré, le message est ignoré sans erreur, même avec la journalisation détaillée. Un flottant reste transmis aux modules de suivi du visage, ce qui permet à OSC de piloter des avatars qui ne déclarent pas toutes les expressions (voir [Suivi du visage par OSC](/avatars/osc-face-tracking/)). Le jeu rejette les messages qui contiennent plusieurs arguments ou un argument de type chaîne.

La conversion dépend du type déclaré pour le paramètre.

| Type de paramètre | Valeur écrite par OSC |
| --- | --- |
| Float | Nombre inchangé. `T` vaut `1` et `F` vaut `0`. |
| Int | Nombre arrondi à l’entier le plus proche. |
| Bool | `true` si la valeur atteint au moins `0.5`. |
| Trigger | S’active si la valeur atteint au moins `0.5` et se réinitialise sinon. |

Toutes les écritures passent par `PlayerSetup.ChangeAnimatorParam` avec la source `OSC`, comme celles du menu Advanced Avatar Settings, ce qui actualise aussi les menus (voir [Écriture des paramètres](/avatars/parameter-setters/)). La transmission aux autres joueurs dépend du paramètre.

| Paramètre | Écriture OSC | Visible par les autres joueurs |
| --- | --- | --- |
| Nom ordinaire sur un avatar avec Advanced Avatar Settings activé, dans la limite du budget de synchronisation | Appliquée | Oui |
| Nom commençant par `#` | Appliquée | Non, uniquement en local |
| Trigger | Appliquée | Non, les déclencheurs ne sont jamais synchronisés |
| Au-delà du budget de synchronisation ou Advanced Avatar Settings désactivé sur l’avatar | Appliquée | Non |
| Paramètre de base (`GestureLeft`, `Grounded`, etc.) ou paramètre contrôlé par une courbe d’animation | Ignorée | |

Ces règles sont détaillées dans [Paramètres de l’Animator](/avatars/animator-parameters/) et [Synchronisation AAS](/avatars/aas-bookkeeping/). Les valeurs écrites par OSC ne sont jamais enregistrées dans un profil.

Les messages sortants proviennent des événements de modification du gestionnaire de l’Animator. Le jeu signale donc tout paramètre déclaré dont la valeur change via ce gestionnaire, y compris les paramètres de base comme `GestureLeft` ou `MovementY`, les changements de menu, les pilotes de l’Animator, les flux de paramètres, Lua et les écritures OSC elles-mêmes. Les écritures directes dans l’`Animator` de Unity (contacts, capteurs, WASM) ne sont pas signalées. Un paramètre est envoyé uniquement si sa valeur diffère de la dernière valeur envoyée. Cet historique est effacé au changement d’avatar, de sorte que chaque valeur est de nouveau envoyée lorsqu’elle est écrite sur le nouvel avatar.

## Mise à l’échelle [#scaling]

`/avatar/eyeheight` demande une hauteur des yeux en mètres avec `ABI_RC.Systems.AvatarScaling.UniversalScaling` et la source `External`. La demande est ignorée si `/avatar/eyeheightscalingallowed` est faux (le monde interdit la mise à l’échelle manuelle) ou si le nombre n’est pas fini. Sinon, le jeu borne la hauteur au minimum et au maximum du monde si celui-ci les définit, ou à l’intervalle de `0.01` à `10000` mètres. Cet intervalle dépasse celui du curseur en jeu, de `0.2` à `5` mètres. En l’absence de limites propres au monde, `/avatar/eyeheightmin` et `/avatar/eyeheightmax` indiquent les bornes du curseur.

## Suivi du visage [#face-tracking]

`/tracking/face/v1` reçoit un seul argument, un bloc de 102 octets exactement, à raison d’un octet par expression Unified Expressions. Tout autre message est ignoré et seul le bloc le plus récent de chaque image est utilisé. Les modules OSC de suivi oculaire et de suivi de la bouche lisent ce bloc. Les flottants de suivi du visage peuvent aussi arriver par `/avatar/parameters/`.

Le jeu envoie `/avatar/avatarfullfacetracking` avec la valeur `true` si l’avatar actuel prend en charge le suivi du visage, si aucun de ses paramètres synchronisés ne commence par `v2/` ni ne contient `/v2/`, et si un module OSC de suivi des yeux ou de la bouche est actif. L’application émettrice peut lire cet indicateur pour choisir entre le bloc et les paramètres individuels. La page [Suivi du visage par OSC](/avatars/osc-face-tracking/) indique l’ordre des expressions, le nom des paramètres et les entrées `v2/` supplémentaires d’OSCQuery.

## Adresses des commandes [#input-addresses]

`/input/<name>` alimente `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC`, un module de commandes qui fonctionne en parallèle du clavier et des manettes. Les noms sont comparés sans distinction de casse. Chaque valeur est conservée jusqu’à la réception de la suivante. Pour relâcher un bouton, envoyez `F` ou `0`.

### Axes [#axes]

Un axe accepte un flottant, un entier ou une chaîne numérique, dans la limite de `-1` à `1`.

| Nom | Effet |
| --- | --- |
| `Horizontal` | Déplacement vers la gauche (négatif) ou la droite (positif). |
| `Vertical` | Déplacement vers l’arrière (négatif) ou l’avant (positif). Alimente aussi l’accélérateur et le frein. |
| `LookHorizontal` | Rotation vers la gauche ou la droite, en mode Desktop uniquement. |
| `LookVertical` | Orientation du regard vers le bas ou le haut, en mode Desktop uniquement. La valeur tient compte de la sensibilité de la souris. |
| `MoveHoldFB` | Valeur de défilement qui éloigne ou rapproche les objets tenus. |
| `GripLeftValue`, `GripRightValue` | Prise analogique, bornée à nouveau entre `0` et `1`. |

### Boutons [#buttons]

Un bouton accepte `T`/`F`, l’entier `0` ou `1`, le flottant `0` ou `1`, ou les chaînes `0`, `1`, `true` et `false`. Toute autre valeur est rejetée. La plupart des boutons agissent à l’appui, lorsque l’état passe de relâché à enfoncé.

| Nom | Effet |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Déplacement tant que le bouton est maintenu, en plus des valeurs des axes. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Rotation tant que le bouton est maintenu, en mode Desktop uniquement. |
| `Jump` | Saut tant que le bouton est maintenu, ou montée en mode vol. |
| `Run` | Course tant que le bouton est maintenu. |
| `Crouch`, `Prone` | Bascule de la position accroupie ou allongée à l’appui. `Crouch` fait également descendre en mode vol tant qu’il est maintenu. |
| `UseLeft`, `UseRight` | Interaction (gâchette) avec la main correspondante. |
| `GrabLeft`, `GrabRight` | Prise avec la main correspondante. `GrabLeft` fonctionne uniquement en VR. |
| `DropLeft`, `DropRight` | Force le lâcher de l’objet tenu. En mode Desktop, les deux commandes lâchent le même objet. |
| `QuickMenuToggleLeft` | Ouvre ou ferme le menu rapide. |
| `QuickMenuToggleRight` | Ouvre ou ferme le menu principal. |
| `Voice` | Agit comme la touche vocale. L’appui et l’état maintenu sont transmis pour permettre le mode à appui maintenu et le mode à bascule. |
| `IndependentHeadTurn` | Rotation indépendante de la tête tant que le bouton est maintenu. Deux appuis rapides basculent cet état. |
| `Zoom` | Zoom tant que le bouton est maintenu. |
| `Reload` | Recharge les menus et le HUD. |
| `ToggleNameplates`, `ToggleHUD` | Affiche ou masque les étiquettes de nom ou le HUD. |
| `SwitchMode` | Commande acceptée, sans effet dans la version actuelle du jeu. |
| `ToggleFlightMode` | Active ou désactive le vol. |
| `Respawn` | Fait réapparaître le joueur. |
| `ToggleCamera` | Affiche ou range la caméra portable. |
| `ToggleSeated` | Active ou désactive le mode assis. |
| `PanicButton` | Masque tous les autres avatars et retire tous les props. Il peut être nécessaire de rejoindre à nouveau l’instance pour les retrouver. |
| `QuitGame` | Quitte le jeu. |

### Valeurs [#values]

Une valeur accepte un flottant, un entier ou une chaîne numérique et s’applique uniquement si elle diffère de la dernière valeur envoyée.

| Nom | Type OSCQuery | Effet |
| --- | --- | --- |
| `Emote` | `i` | Joue l’emote de ce numéro. La valeur initiale est `-1`, de sorte que le premier `0` compte aussi comme un changement. |
| `Toggle` | `i` | Définit l’état de bascule. |
| `GestureLeft`, `GestureRight` | `f` | Définit le geste de la main correspondante, selon l’échelle décrite dans [Gestes des mains](/avatars/hand-gestures/). |

Les 44 noms de commandes figurent sous `/input` dans OSCQuery, sous forme de nœuds en écriture seule.

## ChatBox [#chatbox]

`ABI_RC.Systems.OSC.Modules.OSCChatBoxModule` traite deux adresses. Toutes deux nécessitent que la ChatBox soit active et que **Settings > Audio & Comms > ChatBox > Enable OSC Msgs** (`ChatBoxOSCMessagesEnabled`, activé par défaut) soit sélectionné. Les joueurs qui désactivent ce réglage ne voient pas non plus les messages OSC des autres, sauf s’ils définissent une exception pour un joueur donné.

| Adresse | Arguments | Effet |
| --- | --- | --- |
| `/chatbox/input` | Message `s`, envoi immédiat `T`/`F`, puis les options facultatives suivantes : notification sonore `T`/`F` (désactivée par défaut), affichage dans la bulle de la ChatBox `T`/`F` (activé par défaut) et affichage dans l’historique `T`/`F` (désactivé par défaut) | Si l’envoi immédiat est désactivé, ouvre le clavier avec le texte prérempli. Sinon, envoie le message immédiatement. |
| `/chatbox/typing` | Saisie en cours `T`/`F`, puis notification sonore facultative `T`/`F` (désactivée par défaut) | Affiche ou masque l’indicateur de saisie au-dessus du joueur. |

Les indicateurs doivent être des booléens. Les entiers sont rejetés. Les messages envoyés par ce canal respectent les limites habituelles de la ChatBox dans `ABI_RC.Systems.ChatBox.ChatBoxNetwork`. Ils sont limités à 256 caractères, à 1300 octets après encodage et à 4 messages sur toute période de 10 secondes. Les messages supplémentaires sont ignorés sans avertissement. Les caractères de contrôle autres que les sauts de ligne et les tabulations sont retirés, et les autres joueurs voient les messages OSC dans une bulle bleu-vert.
