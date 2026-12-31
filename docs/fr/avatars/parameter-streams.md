---
title: "Flux de paramètres"
description: "Types de CVR Parameter Stream : numéro enregistré, valeurs lues et plages, modes d’application et comportement des flux sur un avatar."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "add4fa130a4f"
---

Le composant [CVR Parameter Stream](/cck/components/cvr-parameter-stream) transmet des données du jeu en temps réel aux paramètres d’un Animator sans nécessiter de script, par exemple l’heure, l’état du micro, le ping ou la vitesse d’un corps rigide. Cette page recense tous les types de flux avec leur identifiant enregistré par le CCK, les données lues et la plage de valeurs, puis les modes d’application. La page du composant décrit les champs, les conditions de mise à jour et les autres composants nécessaires selon la catégorie.

## Flux sur un avatar [#streams-on-an-avatar]

Un composant CVR Parameter Stream sur un avatar s’exécute uniquement sur la copie locale du joueur qui le porte. Le jeu le retire des copies chargées chez les autres joueurs. Pour un avatar, l’Inspector propose deux sorties.

| Sortie | Destination de l’écriture | Visible par les autres joueurs |
| --- | --- | --- |
| Avatar Animator | Un paramètre de l’`Animator` principal de l’avatar, via le même mécanisme d’écriture que le menu Advanced Settings | Oui, si le paramètre dispose d’un emplacement de synchronisation |
| Sub Animator | Un paramètre d’un autre `Animator` dans l’avatar, écrit directement | Non |

La sortie Avatar Animator suit les [règles d’écriture des paramètres](/avatars/parameter-setters/). Les paramètres de base sont ignorés, la valeur est convertie dans le type du paramètre et elle n’atteint les autres joueurs que si le paramètre dispose d’un emplacement de synchronisation ([Synchronisation AAS](/avatars/aas-bookkeeping/)). Faites commencer le nom d’un paramètre par `#` lorsque sa valeur doit rester visible uniquement par le joueur qui porte l’avatar, par exemple pour une icône indiquant que son micro est coupé.

Comme seul le client du joueur qui porte l’avatar exécute le flux, tous les types qui lisent les données du joueur local se rapportent à cette personne. Sur un prop ou dans un monde, chaque client exécute le flux avec ses propres valeurs, sauf si les conditions de mise à jour du composant l’en empêchent. Ainsi, Local Ping sur un prop indique à chaque joueur son propre ping.

La plupart des types sont mis à jour à chaque image. Les entrées qui écrivent dans un composant CVR Variable Buffer ne sont mises à jour que lors du cycle lent, environ deux fois par seconde.

## Temps [#time]

| ID | Nom dans l’Inspector | Valeur |
|----|----------------|-------|
| `0` | Time Seconds | Heure locale du joueur, en secondes écoulées depuis minuit, avec les millisecondes dans la partie décimale. |
| `10` | Time Seconds Utc | Même valeur en UTC. |

## Casque, état de la fenêtre et zoom [#headset-focus-and-zoom]

| ID | Nom dans l’Inspector | Valeur |
|----|----------------|-------|
| `20` | Device Mode | `1` en VR, `0` en mode bureau. |
| `30` | Headset On Head | `1` tant que le capteur de proximité du casque indique que le joueur le porte. |
| `31` | Game Focused | `1` tant que la fenêtre du jeu a le focus. |
| `40` | Zoom Factor | Zoom actuel en mode bureau, `0` sans zoom, avec une transition progressive vers `0.5` au niveau de zoom par défaut. La molette permet de le faire varier entre `0` et `0.9` pendant le zoom. |
| `50` | Zoom Factor Curve | Même valeur que Zoom Factor. |
| `130` | Time Since Headset Removed | Secondes écoulées depuis le retrait du casque, `0` tant qu’il est porté. |
| `131` | Time Since Game Unfocused | Secondes écoulées depuis que le jeu a perdu le focus, `0` tant qu’il l’a. |
| `132` | Time Since AFK | Secondes écoulées depuis le passage en AFK, `0` tant que le joueur n’est pas AFK. |

## Yeux et synchronisation labiale [#eyes-and-lip-sync]

| ID | Nom dans l’Inspector | Valeur |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | Direction du regard de l’œil gauche de l’avatar, de l’intérieur vers l’extérieur (X) et du bas vers le haut (Y), de `-1` à `1` selon les limites angulaires de l’œil. |
| `80`, `90` | Eye Movement Right X, Right Y | Même principe pour l’œil droit. |
| `100`, `110` | Eye Blinking Left, Right | Degré de fermeture de l’œil correspondant, de `0` à `1`. |
| `120` | Viseme Level | Intensité de la synchronisation labiale du joueur, identique à la valeur du paramètre de base `VisemeLoudness`. |

## Avatar et joueur local [#avatar-and-local-player]

| ID | Nom dans l’Inspector | Valeur |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | Secondes écoulées depuis la dernière attribution d’un corps au joueur par le jeu. Cela comprend la fin du chargement de l’avatar, la mise en place de la silhouette de secours au début de tout changement d’avatar et le port du Lookalike en prévisualisation. Sur l’avatar du joueur local, le compteur démarre au chargement de cet avatar. Sur un prop ou dans un monde, il redémarre dès le début du changement, de sorte qu’une valeur faible ne garantit pas que le nouvel avatar soit prêt. |
| `150` | Local World Download Percentage | De `0` à `1` pendant le téléchargement du monde que le joueur rejoint, sinon `0`. |
| `160` | Local FPS | Fréquence d’images du joueur, calculée à partir de la durée de la dernière image. |
| `170` | Local Ping | Ping actuel du joueur vers le serveur de jeu de l’instance, `0` en l’absence de connexion. |
| `180` | Local Player Count | Nombre de joueurs dans l’instance, joueur local compris. |
| `190` | Local Time Since First World Join | Secondes écoulées depuis la première arrivée dans un monde au cours de la session. |
| `200` | Local Time Since World Join | Secondes écoulées depuis l’arrivée dans le monde actuel. |
| `210` | Local Player Muted | `1` tant que le micro du joueur est coupé ou que la synthèse vocale prépare ou lit son message. |
| `220` | Local Player Hud Enabled | `1` tant que l’affichage tête haute est visible. |
| `230` | Local Player Nameplates Enabled | `1` tant que les étiquettes de nom des autres joueurs sont visibles. |
| `240` | Local Player Height | Valeur du réglage Player Height du joueur en mètres, divisée par `1.084`. |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | Identifiant numérique de la manette dans la main correspondante. La page du composant en donne la liste. |
| `260` | Local Player Full Body Enabled | `1` tant que le suivi du corps entier est actif. |
| `265` | Local Player Eye Tracking | `1` tant que le jeu dispose de données de suivi oculaire pour le joueur. |
| `266` | Local Player Mouth Tracking | `1` tant que le jeu dispose de données de suivi de la bouche pour le joueur. |
| `400` | Avatar Height | Hauteur du point de vue de l’avatar (hauteur des yeux) en mètres, mise à l’échelle comprise. |
| `401` | Avatar Upright | Hauteur actuelle du point de vue du joueur divisée par sa hauteur en position debout, de `0` à `1`. La valeur diminue lorsque le joueur s’accroupit, s’allonge ou se penche. |

## Mains et commandes [#hands-and-input]

| ID | Nom dans l’Inspector | Valeur |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | Degré d’enfoncement de la gâchette, de `0` à `1`. La valeur de gauche reste à `0` en mode bureau. |
| `290`, `300` | Grip Left Value, Grip Right Value | Degré d’actionnement de la commande de préhension, de `0` à `1`. La valeur de gauche reste à `0` en mode bureau. |
| `310`, `320` | Gripped Object Left, Gripped Object Right | `1` tant que la main correspondante tient un objet. En mode bureau, seule la valeur de droite indique si le joueur tient un objet, et celle de gauche reste à `0`. |
| `1000` à `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | Commandes du véhicule actionnées par le joueur. |
| `1100`, `1101` | Input Movement X, Y | Commandes de déplacement du joueur, latéral (X) et vers l’avant (Y). |
| `1110`, `1111` | Input Look X, Y | Valeurs brutes des commandes d’orientation du regard. |
| `1120` | Input Jump | `1` tant que la commande de saut est maintenue. |
| `1150`, `1151` | Input Gesture Left, Right | Geste de la main correspondante, identique à la valeur de `GestureLeft` et de `GestureRight` (voir [Gestes des mains](/avatars/hand-gestures/)). |

## Transform [#transform]

Ces sources lisent le composant Transform du GameObject qui porte le composant CVR Parameter Stream.

| ID | Nom dans l’Inspector | Valeur |
|----|----------------|-------|
| `500` à `502` | Transform Global Position X, Y, Z | Position dans le repère du monde. |
| `510` à `512` | Transform Global Rotation X, Y, Z | Angles d’Euler dans le repère du monde, de `0` à `360`. |
| `513` à `515` | Transform Global Scale X, Y, Z | Échelle globale approximative. |
| `520` à `522` | Transform Local Position X, Y, Z | Position dans le repère local. |
| `530` à `532` | Transform Local Rotation X, Y, Z | Angles d’Euler dans le repère local, de `0` à `360`. |
| `533` à `535` | Transform Local Scale X, Y, Z | Échelle locale. |

## Volumes de fluide [#fluid-volumes]

Sur un avatar, ces sources lisent les données du joueur qui le porte. Sur un prop, elles lisent celles du composant [Physics Influencer](/cck/components/physics-influencer) situé sur le GameObject du flux ou sur un de ses parents.

| ID | Nom dans l’Inspector | Valeur |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | `1` tant que le joueur est immergé jusqu’aux épaules (avatar) ou que le prop se trouve dans un fluide. |
| `601` | Fluid Volume Depth | Profondeur d’immersion du joueur ou du prop. |
| `602` | Fluid Volume Time Since Entered | Secondes écoulées depuis l’entrée dans un fluide. |
| `603` | Fluid Volume Time Since Exit | Secondes écoulées depuis la sortie d’un fluide. |

## Instance et menus [#instance-and-menus]

| ID | Nom dans l’Inspector | Valeur |
|----|----------------|-------|
| `1400` | Current Instance Type | Identifiant numérique du type de confidentialité de l’instance. La page du composant en donne la liste. |
| `1401` | Is Private Instance | `1` dans une instance privée. |
| `1402` | Is Public Instance | `1` si l’instance n’est pas privée. |
| `1403` | Is Group Instance | `1` dans une instance de groupe. |
| `3000` | Is Any Menu Open | `1` tant qu’un menu du jeu est ouvert. |
| `3001` | Is Main Menu Open | `1` tant que le menu principal est ouvert. |
| `3002` | Is Quick Menu Open | `1` tant que le menu rapide est ouvert. |
| `10000` | ChatBox Is Typing | `1` tant que l’indicateur de saisie du joueur est visible. |

## Physique, véhicules, combat et navigation [#physics-vehicles-combat-and-navigation]

Chacune de ces sources lit les données d’un composant situé sur le GameObject du flux ou sur un de ses parents. Sa valeur reste à `0` en l’absence du composant.

| ID | Nom dans l’Inspector | Composant source | Valeur |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | Vitesse en mètres par seconde. |
| `1601` à `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | Composantes de la vitesse dans le repère du monde. |
| `1604` à `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | Vitesse dans le repère local du corps rigide. |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | Norme de la variation de vitesse par seconde. |
| `1611` à `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | Accélération dans le repère du monde. |
| `1614` à `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | Accélération dans le repère local. |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | Vitesse longitudinale. |
| `1701` | WheelHubController/Speed Factor | Contrôleur de véhicule | Facteur de vitesse. |
| `1710` | WheelHubController/Is Grounded | Contrôleur de véhicule | `1` tant qu’au moins une roue touche le sol. |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | `1` tant que cette roue touche le sol. |
| `1721` | WheelController/RPM | Contrôleur de roue | Vitesse de rotation de cette roue en tours par minute. |
| `1800` à `1802` | Current Health, Current Armor, Current Shield | Le composant [Combat System](/cck/components/combat-system) du monde pour un avatar, un composant [Object Health](/cck/components/object-health) pour un prop | Quantité actuelle de points de vie, d’armure ou de bouclier. |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | Vitesse. |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | Distance restante sur le trajet. |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | `1` tant que l’agent dispose d’un trajet. |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | `1` tant que l’agent se trouve sur un lien hors maillage. |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | Type du lien actuel, tant qu’un lien est actif. |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | `1` tant que ce pied touche le sol. |

## Propriétaire, graines et couleurs du joueur [#owner-seeds-and-player-colours]

Ces sources fonctionnent sur les avatars et les props, et renvoient toujours `0` dans un monde. Le propriétaire est le joueur qui porte l’avatar ou celui qui a fait apparaître le prop.

| ID | Nom dans l’Inspector | Valeur |
|----|----------------|-------|
| `90000` | Seed Owner | CRC32 de l’identifiant utilisateur du propriétaire, identique sur tous les clients. |
| `90001` | Seed Instance | CRC32 de l’identifiant d’instance du prop. Réservé aux props. |
| `90010` | Is Owner | `1` sur les props que le joueur local a fait apparaître, `0` sur ceux des autres joueurs. Sur un avatar, la valeur est toujours `1`, car le flux s’exécute uniquement sur la copie du joueur qui le porte. |
| `90100` à `90102` | Owner Primary Color R, G, B | Couleur principale du propriétaire, de `0` à `1` par canal. |
| `90103` à `90105` | Owner Secondary Color R, G, B | Couleur secondaire du propriétaire. |
| `90106` à `90108` | Owner Emission Color R, G, B | Couleur d’émission du propriétaire, qui correspond à sa couleur principale s’il a choisi de l’utiliser pour l’émission, sinon à sa couleur secondaire. |

Un CRC32 est un entier pouvant atteindre environ 4,3 milliards. Un float ne représente exactement les entiers que jusqu’à environ 16,7 millions, et la moitié des valeurs CRC32 ne tiennent pas du tout dans un paramètre Int. Utilisez donc les graines avec le mode `Mod` ci-dessous, qui effectue le calcul sur l’entier. Seed Owner associé à `Mod` et à une valeur constante de `4` attribue à chaque joueur un nombre stable de `0` à `3`. Si le propriétaire est absent de l’instance, les sources de couleur renvoient les couleurs par défaut de ChilloutVR.

## Modes d’application [#application-modes]

Chaque entrée combine la valeur du flux avec une constante (Static Value) ou avec la valeur actuelle de la cible avant d’écrire le résultat.

| ID | Mode | Résultat |
|----|------|--------|
| `0` | Override | `value` |
| `10` | AddToCurrent | `current + value` |
| `21` | AddToStatic | `static + value` |
| `30` | SubtractFromCurrent | `current - value` |
| `41` | SubtractFromStatic | `static - value` |
| `50` | SubtractWithCurrent | `value - current` |
| `61` | SubtractWithStatic | `value - static` |
| `70` | MultiplyWithCurrent | `value * current` |
| `81` | MultiplyWithStatic | `value * static` |
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1` lorsque `value` est strictement inférieure, inférieure ou égale, égale, supérieure ou égale ou strictement supérieure à `static`, sinon `0` |
| `141` | Mod | `value % static`, avec la valeur absolue de `static` ramenée au minimum à `0.0001`. Pour Seed Owner et Seed Instance, le modulo est calculé sur des entiers avec la valeur absolue de `static` tronquée à l’entier, ramenée au minimum à `1`. |
| `151` | Pow | `value` élevée à la puissance `static` |

Le CCK affiche le champ Static Value uniquement pour les modes dont l’identifiant se termine par `1`. Les quatre modes `Current` lisent la valeur actuelle de la cible à chaque mise à jour. Ils lisent le paramètre de l’avatar pour Avatar Animator (un booléen sous la forme `1` ou `0`), la valeur flottante du paramètre nommé pour un `Animator`, la valeur du tampon pour Variable Buffer et la valeur synchronisée pour un Custom Float. Avant le build 27541677 (2026-12-20), les cibles `Animator` renvoyaient toujours `0` lors de cette lecture, et SubtractWithCurrent lisait `0` quelle que soit la cible.
