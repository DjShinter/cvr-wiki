---
title: "OSC et OSCQuery"
description: "Toutes les adresses OSC reçues et émises par ChilloutVR dans le build actuel : paramètres, changement d’avatar et de profil, hauteur des yeux, commandes, ChatBox et suivi du visage, avec les ports, les options de lancement, OSCQuery, les lignes du journal et un exemple."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "8b183c152b8c"
---

ChilloutVR dispose d’un petit serveur OSC qui permet aux applications du PC de piloter les paramètres de l’avatar, de changer d’avatar, de déplacer le joueur et de saisir du texte dans la ChatBox. Le jeu leur renvoie les valeurs des paramètres de l’avatar. Ces adresses servent à préparer un avatar pour des outils OSC (suivi du visage, fréquence cardiaque, visualisation musicale, applications de commande du jeu) ou à développer de tels outils. La page [Suivi du visage par OSC](/avatars/osc-face-tracking/) détaille les noms des paramètres et le bloc de données de suivi du visage.

## Activation d’OSC [#turning-osc-on]

Le réglage Settings > Implementation > OSC > Enable OSC (`ImplementationOSCServerEnabled`) est activé par défaut. Sa modification démarre ou arrête le serveur immédiatement, sans redémarrage du jeu. L’option de lancement `--safe-mode` désactive le réglage et l’enregistre dans cet état. Réactivez-le après une session en mode sans échec. Lors de la désactivation, le journal indique `OSC has been disabled in the settings, this happens when starting the game in safe mode.`.

La même rubrique contient Enable Verbose Logging (`ImplementationOSCVerboseLoggingEnabled`, désactivé par défaut). Lorsqu’il est activé, le journal du jeu indique tous les messages reçus ou envoyés, les messages qu’aucune partie du serveur n’a acceptés et la raison du rejet des valeurs. Activez ce réglage en premier lorsqu’un outil semble sans effet. La rubrique [Vérification de la configuration](#testing-your-setup) recense les lignes à rechercher.

## Ports, hôte et options de lancement [#ports-host-and-launch-arguments]

Le jeu écoute en UDP sur toutes les interfaces réseau et utilise la même socket pour émettre. Les réponses proviennent donc du port d’écoute.

| Paramètre | Valeur par défaut | Option de lancement | Valeurs acceptées |
| --- | --- | --- | --- |
| Port d’écoute (réception par le jeu) | `9000` | `--osc-listener-port=<port>` | De `1` à `65535` |
| Adresse de destination (émission par le jeu) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | Adresse IP ou nom d’hôte résolu une seule fois au lancement (la première adresse est retenue) |
| Port de destination | `9001` | `--osc-sender-port=<port>` | De `1` à `65535` |
| Préfixe du nom du service OSCQuery | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Tout texte non vide |

Une valeur invalide ou hors plage est consignée dans le journal puis ignorée, et la valeur par défaut est conservée. Si un autre programme occupe déjà le port 9000, le serveur ne démarre pas et le journal invite à choisir un autre port avec `--osc-listener-port=`. Dans Steam, renseignez les options de lancement sous Propriétés > Général > Options de lancement, par exemple `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Au démarrage du serveur, le jeu lance également un service OSCQuery. Son nom se compose du préfixe, d’un trait d’union et de six chiffres hexadécimaux aléatoires, par exemple `ChilloutVR-GameClient-3FA91C`. Il change à chaque démarrage du serveur. `--osc-query-prefix=` remplace uniquement le préfixe, auquel le jeu ajoute toujours le suffixe aléatoire. Modifier le préfixe permet d’utiliser des applications OSC qui recherchent un nom de service précis et ne reconnaissent pas ChilloutVR.

Le jeu annonce deux services par mDNS, `_oscjson._tcp` (le serveur HTTP) et `_osc._udp` (le port d’écoute OSC), tous deux sur `127.0.0.1`. La découverte vise donc les applications du même PC. Au démarrage, le jeu choisit un port TCP libre pour HTTP et l’indique dans le journal, sur la ligne qui commence par `Starting OSCQuery Server on`.

| Requête HTTP | Résultat |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (port d’écoute), `OSC_TRANSPORT` (`UDP`) et extensions prises en charge (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Arborescence complète des adresses, avec les nœuds `avatar`, `input` et `chatbox` |
| `GET /avatar` et tout nœud descendant | Nœud demandé, par exemple `/avatar/parameters/<name>` ou `/avatar/eyeheight` |
| `GET /input` et `/input/<name>` | Nœud des commandes ou commande individuelle |

Chaque nœud possède `FULL_PATH`, `ACCESS` (`0` aucun accès, `1` lecture seule, `2` écriture seule, `3` lecture et écriture), `TYPE` (`f`, `i`, `T` ou `s`), `VALUE`, et parfois `DESCRIPTION` et `RANGE`. Le nœud de l’avatar est reconstruit à chaque chargement d’avatar. `VALUE` contient donc la valeur actuelle des paramètres et `ACCESS` vaut `1` pour ceux dont le jeu interdit l’écriture. `/avatar/profile/change` répertorie les noms des profils de l’avatar actuel dans son champ `RANGE`.

Le jeu recherche aussi les autres applications qui annoncent `_oscjson._tcp`. Pour chacune, il lit `?HOST_INFO` et l’arborescence à la racine, puis envoie tous les messages sortants à son adresse `OSC_IP` et à son port `OSC_PORT`, en plus de la destination habituelle. Les messages sous `/avatar` sont envoyés uniquement aux applications dont l’arborescence contient un nœud `avatar`. Lorsqu’une application n’est plus annoncée par mDNS, le jeu cesse de lui envoyer des messages.

Les services dont le nom commence par `ChilloutVR-GameClient` (sans distinction de casse) sont ignorés, car ils correspondent à d’autres clients ChilloutVR, par exemple un deuxième client sur le même PC. Le jeu ne leur envoie rien et consigne `Ignoring the service <name> because it's another ChilloutVR client`. Un client lancé avec un autre `--osc-query-prefix=` échappe à ce contrôle et est traité comme toute autre application.

## Types de valeurs [#value-types]

| Type OSC | Balise | Utilisation dans le jeu |
| --- | --- | --- |
| Flottant sur 32 bits | `f` | Paramètres flottants, axes, hauteur des yeux |
| Entier sur 32 bits | `i` | Paramètres entiers, valeurs d’emote et de bascule |
| Booléen | `T` ou `F` | Paramètres booléens, boutons, indicateurs de la ChatBox |
| Chaîne | `s` | Identifiant d’avatar, nom de profil, texte de la ChatBox, nom de l’avatar |
| Bloc binaire | `b` | Bloc de données de suivi du visage |
| Aucun argument | | `/avatar/parameters/<name>` sans argument écrit `1` |

Le jeu accepte les bundles OSC et en extrait les messages. Les préfixes d’adresse tels que `/avatar/parameters/` et `/input/` sont reconnus sans distinction de casse. Le jeu applique les messages reçus une fois par image, un type à la fois. Les messages d’un même type (les écritures de paramètres flottants, par exemple) sont appliqués dans leur ordre d’arrivée, mais chaque type est traité dans un lot distinct. Ne comptez donc pas sur un ordre précis entre l’écriture d’un entier et celle d’un flottant au cours de la même image. Lorsque plus de 8192 messages d’un même type de paramètre (1024 pour un même type de commande) arrivent au cours d’une image, les messages supplémentaires sont ignorés. Seuls les 128 premiers flottants de chaque image sont également transmis au suivi du visage.

## Adresses de l’avatar [#avatar-addresses]

Ces adresses agissent uniquement sur l’avatar local.

### Messages reçus [#received]

| Adresse | Arguments | Effet |
| --- | --- | --- |
| `/avatar/parameters/<name>` | Un `f`, un `i` ou un `T`/`F`, ou aucun argument | Écrit dans le paramètre `<name>`, décrit ci-dessous. |
| `/avatar/change` | `s`, identifiant d’avatar (GUID) | Change l’avatar du joueur et consigne `Received OSC command to change avatar to <id>. Changing...`. Le message est ignoré pendant les 3 secondes qui suivent le dernier changement d’avatar par OSC (le journal signale que le délai entre deux utilisations n’est pas encore écoulé), ou si le texte n’est pas un GUID. |
| `/avatar/profile/change` | `s`, nom de profil | Charge le profil Advanced Avatar Settings indiqué. `default` charge les valeurs par défaut. Un nom inconnu est ignoré et le journal recense les noms des profils de l’avatar actuel. |
| `/avatar/eyeheight` | `f`, en mètres | Fixe la hauteur des yeux, voir [Mise à l’échelle](#scaling). |

### Messages émis [#sent]

| Adresse | Type | Moment de l’envoi |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` ou `T`/`F`, selon le paramètre | À chaque nouvelle valeur du paramètre, comme décrit ci-dessous. |
| `/avatar/change` | `s` | À la fin du chargement d’un avatar et lors du changement de module actif de suivi oculaire ou de suivi de la bouche. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Immédiatement après chaque `/avatar/change`. |
| `/avatar/profile/change` | `s` | Au chargement de l’avatar et à chaque changement de profil. En l’absence de profil actif, la valeur est `default`. |
| `/avatar/eyeheight` | `f` | Au chargement de l’avatar et à chaque changement de hauteur des yeux. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Au chargement de l’avatar et lorsque le joueur quitte un monde. Ces adresses indiquent toujours `0.2` et `5`, les bornes du curseur en jeu, car les mondes ne peuvent pas définir leur propre plage dans le build actuel. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Aux mêmes moments que les adresses précédentes. Toujours `true` dans le build actuel. |

### Données propres à OSCQuery [#oscquery-only]

`/avatar/name` est une chaîne en lecture seule qui contient le nom de l’avatar actuel. Le jeu ne l’envoie jamais sous forme de message. Lisez-la via OSCQuery, qui l’actualise lors de la reconstruction du nœud de l’avatar. `/avatar/avatarfullfacetracking` y est également accessible en lecture.

### Paramètres [#parameters]

Le texte après `/avatar/parameters/` correspond exactement au nom du paramètre de l’Animator, y compris les éventuelles barres obliques (`/avatar/parameters/v2/JawOpen` cible un paramètre nommé `v2/JawOpen`) et en respectant la casse. Le jeu recherche le nom dans l’Animator de l’avatar local. Si l’avatar ne le déclare pas, le message est ignoré sans erreur, même avec la journalisation détaillée. Un flottant reste dans ce cas transmis aux modules de suivi du visage, ce qui permet à OSC de piloter le suivi du visage sur des avatars qui ne déclarent pas chaque expression (voir [Suivi du visage par OSC](/avatars/osc-face-tracking/)). Un message contenant plusieurs arguments ou un argument de type chaîne est rejeté.

La valeur est convertie selon le type déclaré du paramètre.

| Type de paramètre | Valeur écrite par OSC |
| --- | --- |
| Float | Nombre inchangé. `T` vaut `1` et `F` vaut `0` |
| Int | Nombre arrondi à l’entier le plus proche |
| Bool | `true` si la valeur est supérieure ou égale à `0.5` |
| Trigger | S’active si la valeur est supérieure ou égale à `0.5` et se réinitialise sinon |

Une écriture OSC utilise le même mécanisme d’écriture de paramètres que le menu Advanced Avatar Settings, ce qui actualise aussi les menus (voir [Écriture des paramètres](/avatars/parameter-setters/)). La transmission du changement aux autres joueurs dépend du paramètre lui-même, indépendamment d’OSC.

| Paramètre | Écriture OSC | Visible par les autres joueurs |
| --- | --- | --- |
| Nom ordinaire sur un avatar avec Advanced Avatar Settings activé, dans la limite du budget de synchronisation | appliquée | oui |
| Nom commençant par `#` | appliquée | non, uniquement en local |
| Trigger | appliquée | non, les déclencheurs ne sont jamais synchronisés |
| Au-delà du budget de synchronisation ou Advanced Avatar Settings désactivé sur l’avatar | appliquée | non |
| Paramètre de base (`GestureLeft`, `Grounded`, etc.) ou paramètre piloté par une courbe d’animation | ignorée | |

Le tableau reprend les règles des pages [Paramètres de l’Animator](/avatars/animator-parameters/) et [Synchronisation AAS](/avatars/aas-bookkeeping/). Les valeurs écrites par OSC ne sont jamais enregistrées automatiquement dans un profil. Un profil mémorise les valeurs présentes dans les entrées du menu au moment de son enregistrement.

Le jeu transmet tout paramètre déclaré dont la valeur change effectivement via son mécanisme d’écriture de paramètres. Cela concerne les paramètres de base comme `GestureLeft` ou `MovementY`, les modifications dans les menus, les pilotes de l’Animator, les flux de paramètres, les déclencheurs, Lua et même les écritures OSC, qui sont renvoyées à l’émetteur. Une écriture qui répète simplement la dernière valeur n’est pas transmise, et les écritures directes dans l’`Animator` de Unity non plus. Chaque paramètre est envoyé uniquement lorsque sa valeur diffère de la dernière valeur envoyée. Cet historique est effacé lors d’un changement d’avatar, de sorte que le nouvel avatar transmet à nouveau chaque valeur au moment où elle est écrite.

## Mise à l’échelle [#scaling]

`/avatar/eyeheight` demande une hauteur des yeux en mètres. La demande est ignorée si le nombre n’est pas fini. Sinon, la valeur est bornée entre `0.01` et `10000` mètres. Cet intervalle est plus large que celui de `0.2` à `5` mètres autorisé par le curseur en jeu, dont les bornes sont indiquées par `/avatar/eyeheightmin` et `/avatar/eyeheightmax`. Dans le build actuel, les mondes ne peuvent restreindre aucun des deux intervalles (voir [Plage](/avatars/scaling-and-culling/#range)). La page [Échelle et masquage des avatars](/avatars/scaling-and-culling/) explique comment la hauteur des yeux détermine l’échelle de l’avatar.

## Suivi du visage [#face-tracking]

`/tracking/face/v1` accepte un seul argument, un bloc de données de 102 octets exactement, à raison d’un octet par expression Unified Expressions. Tout autre message est ignoré et seul le bloc le plus récent de chaque image est utilisé. Les modules OSC de suivi oculaire et de suivi de la bouche lisent ce bloc. Les flottants de suivi du visage peuvent également arriver par `/avatar/parameters/`.

Le jeu envoie `/avatar/avatarfullfacetracking` avec la valeur `true` lorsque l’avatar actuel possède un composant [CVR Face Tracking](/cck/components/cvr-face-tracking), qu’aucun de ses paramètres synchronisés ne porte un nom commençant par `v2/` (ou contenant `/v2/`), et qu’un module OSC de suivi oculaire ou de suivi de la bouche fonctionne. L’application émettrice peut lire cet indicateur pour choisir entre le bloc de données et les paramètres individuels. La page [Suivi du visage par OSC](/avatars/osc-face-tracking/) indique l’ordre des octets du bloc, les noms des paramètres et les entrées `v2/` supplémentaires répertoriées par OSCQuery.

## Adresses des commandes [#input-addresses]

`/input/<name>` alimente une source de commandes qui fonctionne en parallèle du clavier et des manettes. Les noms sont reconnus sans distinction de casse. Chaque valeur est conservée jusqu’à la réception d’une nouvelle valeur, de sorte qu’un bouton reste enfoncé jusqu’à l’envoi de `F` ou de `0`.

### Axes [#axes]

Un axe accepte un flottant, un entier ou une chaîne numérique, borné entre `-1` et `1`.

| Nom | Effet |
| --- | --- |
| `Horizontal` | Déplacement vers la gauche (négatif) ou la droite (positif). |
| `Vertical` | Déplacement vers l’arrière (négatif) ou l’avant (positif). Alimente aussi les commandes d’accélération et de freinage. |
| `LookHorizontal` | Rotation vers la gauche ou la droite. Uniquement en mode bureau. |
| `LookVertical` | Orientation du regard vers le bas ou le haut. Uniquement en mode bureau. La valeur est ajustée à la sensibilité de la souris. |
| `MoveHoldFB` | Valeur de défilement qui sert à éloigner ou à rapprocher les objets tenus. |
| `GripLeftValue`, `GripRightValue` | Préhension analogique, bornée à nouveau entre `0` et `1`. |

### Boutons [#buttons]

Un bouton accepte `T`/`F`, un entier `0` ou `1`, un flottant `0` ou `1`, ou les chaînes `0`, `1`, `true` ou `false`. Toute autre valeur est rejetée. La plupart des boutons agissent à l’appui (lors du passage de l’état relâché à l’état enfoncé).

| Nom | Effet |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Déplacement tant que le bouton est maintenu, en plus des commandes transmises par les axes. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Rotation tant que le bouton est maintenu. Uniquement en mode bureau. |
| `Jump` | Saut tant que le bouton est maintenu, également utilisé pour monter en mode vol. |
| `Run` | Course rapide tant que le bouton est maintenu. |
| `Crouch`, `Prone` | Bascule de la position accroupie ou allongée à l’appui. `Crouch` permet aussi de descendre en mode vol tant qu’il est maintenu. |
| `UseLeft`, `UseRight` | Interaction (gâchette) avec la main correspondante. |
| `GrabLeft`, `GrabRight` | Préhension avec la main correspondante. `GrabLeft` fonctionne uniquement en VR. |
| `DropLeft`, `DropRight` | Force le lâcher de l’objet saisissable tenu. En mode bureau, les deux commandes lâchent le même objet. |
| `QuickMenuToggleLeft` | Ouvre ou ferme le menu rapide. |
| `QuickMenuToggleRight` | Ouvre ou ferme le menu principal. |
| `Voice` | Agit comme la touche de commande vocale. L’appui et l’état maintenu sont tous deux transmis, de sorte que les modes à appui maintenu et à bascule fonctionnent. |
| `IndependentHeadTurn` | Rotation indépendante de la tête tant que le bouton est maintenu. Appuyez deux fois rapidement pour basculer cet état. |
| `Zoom` | Zoom tant que le bouton est maintenu. |
| `Reload` | Recharge les menus et l’affichage tête haute. |
| `ToggleNameplates`, `ToggleHUD` | Affiche ou masque les étiquettes de nom ou l’affichage tête haute. |
| `SwitchMode` | Commande acceptée, sans effet dans le build actuel du jeu. |
| `ToggleFlightMode` | Active ou désactive le vol. |
| `Respawn` | Fait réapparaître le joueur. |
| `ToggleCamera` | Affiche ou range la caméra portable. |
| `ToggleSeated` | Active ou désactive le mode assis. |
| `PanicButton` | Masque les avatars de tous les autres joueurs et retire tous les props. Il peut être nécessaire de rejoindre à nouveau l’instance pour les retrouver. |
| `QuitGame` | Quitte le jeu. |

### Valeurs [#values]

Une valeur accepte un flottant, un entier ou une chaîne numérique et s’applique uniquement si elle diffère de la dernière valeur envoyée.

| Nom | Type OSCQuery | Effet |
| --- | --- | --- |
| `Emote` | `i` | Joue l’emote de ce numéro (la valeur initiale est `-1`, de sorte que le premier `0` compte également comme un changement). |
| `Toggle` | `i` | Définit l’état de bascule. |
| `GestureLeft`, `GestureRight` | `f` | Définit la valeur de geste de la main correspondante, selon l’échelle décrite dans [Gestes des mains](/avatars/hand-gestures/). |

Les 44 noms de commandes figurent sous `/input` dans OSCQuery sous forme de nœuds en écriture seule.

## ChatBox [#chatbox]

La ChatBox dispose de deux adresses. Toutes deux nécessitent que la ChatBox soit activée et que le réglage Settings > Audio & Comms > ChatBox > Enable OSC Msgs (`ChatBoxOSCMessagesEnabled`, activé par défaut) soit actif. Les joueurs qui désactivent ce réglage ne voient pas non plus les messages OSC des autres, sauf s’ils définissent une exception pour un joueur donné.

| Adresse | Arguments | Effet |
| --- | --- | --- |
| `/chatbox/input` | Message `s`, envoi immédiat `T`/`F`, puis les options facultatives de notification sonore `T`/`F` (désactivée par défaut), d’affichage dans la bulle de la ChatBox `T`/`F` (activé par défaut) et d’affichage dans la fenêtre d’historique `T`/`F` (désactivé par défaut) | Si l’envoi immédiat est désactivé, ouvre le clavier avec le texte prérempli. Si l’envoi immédiat est activé, envoie directement le message. |
| `/chatbox/typing` | Saisie en cours `T`/`F`, puis notification sonore facultative `T`/`F` (désactivée par défaut) | Affiche ou masque l’indicateur de saisie au-dessus du joueur. |

Les indicateurs doivent être de type booléen. Les entiers sont rejetés. Un message ChatBox dont le nombre ou le type d’arguments est incorrect génère un avertissement dans le journal qui commence par `Attempted to send a ChatBox Msg`, `Attempted to set the ChatBox isTyping` ou `Attempted to set ChatBox typing notify value` et précise l’argument incorrect, même lorsque la journalisation détaillée est désactivée. Les messages envoyés de cette manière respectent les limites habituelles de la ChatBox, soit 256 caractères au maximum, 1300 octets au maximum après encodage (un caractère hors ASCII occupe jusqu’à 4 octets) et 4 messages au maximum sur toute période de 10 secondes (les messages supplémentaires sont ignorés sans avertissement). Les caractères de contrôle autres que les sauts de ligne et les tabulations sont retirés, et les autres joueurs voient les messages OSC dans une bulle bleu-vert.

## Exemple d’outil minimal [#a-minimal-tool]

Ce petit exemple en Python utilise le paquet `python-osc`. Il écrit une valeur flottante et une valeur booléenne dans les paramètres de l’avatar et envoie un message dans la ChatBox. `HairColor-r` et `HatOn` représentent des paramètres déclarés par l’avatar.

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

Pour lire les valeurs renvoyées par le jeu, écoutez sur le port de destination.

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## Vérification de la configuration [#testing-your-setup]

Ouvrez le journal du jeu (la page [Journaux du jeu](/logs/) indique où le trouver) et recherchez les lignes suivantes.

| Ligne du journal | Signification |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...` (sic) | Le serveur démarre avec ces ports et ce nom de service. |
| `OSC Server started successfully` | Le serveur est à l’écoute. |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | Un autre programme occupe le port. Fermez-le ou utilisez `--osc-listener-port=`. |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | OSCQuery a découvert une application qui reçoit désormais les messages sortants du jeu. |
| `Ignoring the service <name> because it's another ChilloutVR client` | OSCQuery a découvert un autre client ChilloutVR et ne lui envoie rien. |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | Journalisation détaillée uniquement. Le message a été accepté. |
| `[Receiving] Failed to find a valid handler for <address> ...` | Journalisation détaillée uniquement. Adresse incorrecte ou nombre ou type d’arguments incorrect. |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | Journalisation détaillée uniquement. Le jeu a transmis une valeur. |

Une écriture acceptée par le jeu dans un paramètre absent de l’avatar entraîne tout de même l’affichage de la ligne `[Receiving] Found handler`, puis reste sans effet. Si une écriture acceptée dans un paramètre déclaré n’est pas suivie d’une ligne `[Sending]` pour le même paramètre, ce dernier est en lecture seule (paramètre de base ou piloté par une courbe) ou sa valeur n’a pas changé. Pour vérifier ce que voient les autres joueurs, observez l’avatar depuis un deuxième client. Un deuxième client sur le même PC nécessite son propre `--osc-listener-port=`, car le premier occupe le port 9000. Avec le préfixe de nom de service par défaut, il ne reçoit pas les messages OSC du premier client via OSCQuery.
