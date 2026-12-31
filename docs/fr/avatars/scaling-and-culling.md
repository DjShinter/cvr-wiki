---
title: "Échelle et masquage des avatars"
description: "Mise à l’échelle universelle des avatars dans la version actuelle du jeu (plage de hauteurs, application de l’échelle, avatars génériques, animations d’échelle héritées, réglages et OSC), masquage des avatars distants, affichage des Lookalikes, déchargement et réduction du flux de données réseau."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "9139927e76e3"
---

La taille de chaque avatar est modifiable en jeu, même si le créateur n’a prévu aucun menu de mise à l’échelle. Le client de chaque autre joueur peut masquer l’avatar, le remplacer par son Lookalike ou recevoir moins de données réseau à son sujet en fonction de ses besoins. Ces mécanismes déterminent l’échelle de la racine de l’avatar, le fonctionnement de l’Animator et les expressions du visage sur les écrans des autres joueurs.

## Mise à l’échelle universelle [#universal-scaling]

La mise à l’échelle universelle permet au joueur de choisir la hauteur des yeux de l’avatar qu’il porte, en mètres. Au chargement de l’avatar envoyé, le jeu prend la coordonnée Y du champ View Position du composant [CVR Avatar](/cck/components/cvr-avatar) comme hauteur naturelle des yeux. Cette valeur sert de référence à tous les changements d’échelle.

### Plage de hauteurs [#range]

Les limites de hauteur dépendent de l’origine de la demande.

| Source | Plage | Utilisation |
|--------|-------|---------|
| Joueur | De `0.2` m à `5` m | Curseur Avatar Height dans le Main Menu (à partir de `0.25` m), son bouton de réinitialisation, geste de mise à l’échelle et bouton Copy Height sur la page d’un joueur |
| OSC | De `0.01` m à `10000` m | `/avatar/eyeheight`, voir [OSC](/avatars/osc/) |

Dans la version actuelle, les mondes ne peuvent pas limiter la mise à l’échelle. Le jeu prévoit une plage de hauteurs propre au monde et une option permettant de désactiver la mise à l’échelle manuelle. OSC les expose aux adresses `/avatar/eyeheightmin`, `/avatar/eyeheightmax` et `/avatar/eyeheightscalingallowed`. Aucun mécanisme du CCK, de Lua ou de WASM ne permet de les modifier, de sorte que ces adresses renvoient toujours `0.2`, `5` et `true`. Les scripts peuvent lire la hauteur, mais pas la modifier. En Lua, utilisez `Avatar` `GetHeight` et en WASM, les méthodes `GetInitialHeight()` et `GetCurrentHeight()` sur un objet de type `CVR.Player`, par exemple `LocalPlayer.PlayerObject.GetCurrentHeight()` (voir [Liaisons CVR](/wasm/api/cvr-bindings)).

Pour effectuer le geste de mise à l’échelle en VR, fermez les deux mains (commande de préhension), puis rapprochez-les ou écartez-les. Lorsque l’option Invert Scale Gesture est désactivée, rapprocher les mains agrandit l’avatar et les écarter le rétrécit. L’infobulle du réglage dans le menu indique l’inverse. Si Avatar Scale Gesture est réglé sur Grip + Trigger, maintenez également les deux gâchettes enfoncées. Pendant le geste, le jeu affiche la hauteur entre les mains et l’aligne sur la hauteur naturelle de l’avatar au moment de la franchir.

### Application de l’échelle [#how-the-scale-is-applied]

Sur le client du joueur qui porte l’avatar, le jeu définit l’échelle de la racine à chaque image. Sur les trois axes, il applique la composante Y de l’échelle de la racine au moment de l’envoi, multipliée par le rapport entre la hauteur choisie et la hauteur naturelle des yeux. Seule la composante Y de l’échelle initiale intervient dans le calcul. Une échelle non uniforme devient donc uniforme lorsque la mise à l’échelle universelle est active. Après un changement d’échelle, le jeu redimensionne le collider du personnage (au minimum `0.05`), l’espace de jeu, la caméra portable, les menus et les rayons des manettes.

Les autres clients reçoivent la hauteur des yeux du joueur et calculent l’échelle de leur copie de l’avatar de la même façon, à partir de cette hauteur et de l’échelle de la racine de leur copie. Ils redimensionnent également la capsule de collision du joueur, avec une hauteur d’au moins `0.5` m et un rayon de `height / 6` (au minimum `0.05` m).

Ce mécanisme s’applique aussi aux avatars génériques. Les autres clients calculent l’échelle de leur racine à partir de la hauteur des yeux du joueur et de la hauteur du champ View Position de l’avatar, à condition que cette dernière soit strictement positive. La pose par IK synchronisée sur le réseau nécessite toujours un avatar humanoïde. Si le client local ne parvient pas à configurer l’IK de l’avatar (en pratique, lorsque son `Animator` ne possède pas d’Avatar humanoïde), il le signale aux autres clients comme générique. Leur copie ne reçoit alors aucune IK réseau et, dans les situations où ils afficheraient normalement un Lookalike humanoïde ou la silhouette de secours, ils affichent le modèle générique de remplacement du jeu (voir [Lookalikes](/avatars/lookalikes)).

Les réglages suivants sont accessibles dans Settings > Interactions > Avatar Scaling.

| Réglage (clé) | Par défaut | Signification |
|---------------|---------|---------|
| Detect Legacy Scaling (`ControlScalingDetectLegacy`) | Activé | Permet à une animation d’échelle de l’avatar de prendre le relais, voir ci-dessous. |
| Persistent Height (`AvatarScalingPersistHeight`) | Désactivé | Conserve la hauteur choisie lors des changements d’avatar et des redémarrages du jeu. Si l’option est désactivée, chaque avatar reprend sa propre hauteur des yeux. |
| Invert Scale Gesture (`GestureAvatarScaleInvert`) | Désactivé | Inverse le sens du geste. Écarter les mains agrandit alors l’avatar. |
| Smooth Scaling (`AvatarScalingSmooth`) | Désactivé | Applique progressivement la nouvelle hauteur. |
| Avatar Scale Gesture (`GestureAvatarScale`) | Grip + Trigger | Disabled, Grip ou Grip + Trigger. |

La dernière hauteur choisie est enregistrée dans `AvatarHeight` (`0` si aucune hauteur n’est enregistrée).

### Animations d’échelle héritées [#legacy-scaling-animations]

Les avatars plus anciens peuvent changer de taille au moyen d’une animation de l’échelle de leur racine, commandée par une bascule ou un curseur dans leur menu. Le jeu détecte ce mécanisme pour éviter que la mise à l’échelle universelle interfère avec l’animation. Si Detect Legacy Scaling est activé et que l’échelle de la racine prend une valeur que le jeu n’a pas écrite, plus d’une seconde après le dernier changement d’échelle universelle, le jeu passe en mode hérité. Il cesse de remplacer l’échelle de la racine, laisse l’animation se dérouler et actualise la hauteur enregistrée en conséquence. Les autres clients reçoivent cette hauteur et reproduisent donc eux aussi la taille animée.

À la prochaine utilisation du curseur, du geste ou d’OSC, la mise à l’échelle universelle reprend le dessus sur l’animation. Si Detect Legacy Scaling est désactivé, elle reste active en permanence et les animations d’échelle de la racine sont sans effet. La détection est également suspendue pendant la première seconde suivant le chargement de l’avatar. Une valeur d’échelle définie par l’état par défaut de l’Animator est donc écrasée.

### Adresses OSC [#osc-endpoints]

La hauteur est accessible par OSC. Les valeurs en lecture seule figurent aussi dans OSCQuery. La page [OSC](/avatars/osc/) présente les autres fonctionnalités OSC.

| Adresse | Sens | Type | Signification |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | Entrée et sortie | float | Hauteur actuelle des yeux en mètres. L’envoi d’un flottant définit la hauteur. Le jeu transmet cette valeur à chaque changement de hauteur et après un changement d’avatar. |
| `/avatar/eyeheightmin` | Sortie | float | Hauteur minimale que le joueur peut choisir. |
| `/avatar/eyeheightmax` | Sortie | float | Hauteur maximale que le joueur peut choisir. |
| `/avatar/eyeheightscalingallowed` | Sortie | bool | Indique si la mise à l’échelle manuelle est autorisée. Vaut toujours `true` dans la version actuelle, voir [Plage de hauteurs](#range). |

### Réglages de l’avatar [#what-to-do-as-a-creator]

1. Placez le point View Position du composant [CVR Avatar](/cck/components/cvr-avatar) à hauteur des yeux. Il sert de référence à tous les changements d’échelle. Si le point de vue est trop haut, l’avatar sera trop petit quelle que soit la hauteur choisie. Cela concerne aussi les avatars génériques, que les autres clients ne redimensionnent que si la hauteur du champ View Position est strictement positive.
2. Supprimez les bascules et les curseurs de taille qui animent l’échelle de la racine. Tous les joueurs disposent de la mise à l’échelle universelle, et l’animation reste sans effet chez ceux qui désactivent Detect Legacy Scaling.
3. Pour créer un effet de taille sur une partie de l’avatar, animez un objet enfant. Le jeu remplace uniquement l’échelle de la racine. Procédez de même pour la position et la rotation. Après l’exécution de l’`Animator`, le jeu rétablit la position et la rotation locales de la racine sur le client local et sur ceux des autres joueurs (voir [Emplacements de remplacement et couches](/avatars/override-slots-and-layers)). Seul un objet enfant, comme l’armature, peut donc être déplacé par une animation.

Pour vérifier le résultat, déplacez le curseur Avatar Height devant un miroir, puis vérifiez depuis un second client que les autres joueurs voient l’avatar à la même taille.

## Masquage des avatars distants [#remote-avatar-culling]

Chaque client décide pour chaque joueur distant s’il faut afficher son avatar et quelle quantité de données réseau demander à son sujet.

### Caméras prises en compte [#cameras-that-count]

Le jeu évalue chaque joueur distant à partir du point de vue du joueur local ainsi que de la caméra portable et de son mode trajectoire lorsqu’ils sont actifs. Les joueurs filmés sont ainsi considérés comme visibles même lorsque le joueur local regarde ailleurs. Les miroirs et les caméras des mondes ou des props sont exclus du calcul, comme toutes les autres caméras. Lorsque Cull Avatars by View est activé, un joueur situé hors du champ de vision (voir ci-dessous) est également masqué dans les miroirs et sur les écrans des caméras du monde.

Un joueur est considéré dans le champ de vision lorsque sa racine se trouve à moins de `3` m d’une des caméras prises en compte ou forme avec l’axe avant de l’une d’elles un angle inférieur à environ 101 degrés (produit scalaire supérieur ou égal à `-0.2`). Le test porte sur un cône large, sans tenir compte du volume de vision de la caméra. Toutes les distances indiquées ci-dessous sont mesurées depuis la caméra prise en compte la plus proche.

### Critères de masquage [#why-an-avatar-gets-culled]

Chaque joueur peut régler les trois critères de masquage dans Settings > Content Filters > Avatar Distance Disabling. Lorsque les trois sont désactivés, aucun avatar n’est masqué par ce mécanisme. Le masquage par distance est toutefois activé par défaut. Un fichier de paramètres créé ou réinitialisé contient les réglages Disable Avatars at Distance activé avec une limite de `25` m et Filter Friends activé. Le jeu enregistre tous les réglages, y compris les valeurs par défaut. Les joueurs qui disposaient déjà d’un fichier de paramètres avant la version 2026.6.0 conservent donc leurs valeurs enregistrées. Ceux qui n’ont jamais modifié ces réglages gardent les anciennes valeurs par défaut, soit le masquage par distance désactivé avec une limite de `10` m et les amis exemptés. Le tableau ci-dessous indique les valeurs par défaut dans la version actuelle du jeu.

| Motif | Réglage (clé) | Par défaut | Règle |
|--------|---------------|---------|------|
| Distance | Disable Avatars at Distance (`ContentFilterBlockAvatarsAtDistance`), avec la distance définie dans Avatars Disable Distance (`ContentFilterBlockAvatarsAtDistanceDistance`, de `5` à `50` m) | Activé, `25` m | L’avatar est masqué au-delà de la distance définie. Il réapparaît lorsqu’il revient à `0.5` m en deçà de cette limite. |
| Champ de vision | Cull Avatars by View (`ContentFilterBlockAvatarsOutsideView`) | Désactivé | L’avatar est masqué tant que le joueur se trouve hors du champ de vision. |
| Rang | Use Max Avatar Limit (`ContentFilterBlockAvatarsUseMaximumLimit`), avec le nombre défini dans Max Shown Avatar Limit (`ContentFilterBlockAvatarsMaximumLimit`, de `5` à `50`) | Désactivé, `10` | Seuls les avatars les plus proches sont affichés, dans la limite du nombre fixé. Les avatars déjà affichés bénéficient d’un avantage de `1.5` m dans le classement pour éviter des apparitions et disparitions répétées à la limite. |

Filter Friends (`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`) est activé par défaut. Les amis sont donc soumis aux mêmes critères de distance et de rang que les autres joueurs. En désactivant cette option, le joueur exempte ses amis de ces deux critères de masquage. Les amis exemptés n’occupent aucune place dans le décompte des avatars affichés selon leur rang. L’ancienne option d’affichage d’un avatar de remplacement à distance a disparu. Le jeu affiche désormais le Lookalike à la place de l’avatar masqué.

Les étiquettes de nom sont soumises à un masquage distinct. Elles restent affichées tant que le joueur correspondant se trouve dans le champ de vision et à moins de `25` m.

### Effets du masquage [#what-happens-when-an-avatar-is-culled]

Lorsqu’un avatar est masqué en raison de sa distance ou de son rang, le client qui affiche le joueur dessine à sa place son [Lookalike](/avatars/lookalikes) ou la silhouette de secours, dont la pose suit l’IK réseau, tant que le joueur se trouve dans le champ de vision ou que Cull Avatars by View est désactivé. Le jeu n’affiche aucune représentation d’un joueur masqué par Cull Avatars by View.

1. À l’image où commence le masquage de l’avatar, le jeu règle le paramètre de base `IsAnimatorEnabled` sur `false`. L’Animator effectue encore un cycle d’évaluation avec cette valeur. Utilisez-la pour placer l’avatar dans un état adapté à son immobilisation (voir [Paramètres de l’Animator](/avatars/animator-parameters)).
2. À l’image suivante, le GameObject racine de l’avatar est désactivé et le Lookalike apparaît à sa place. L’Animator conserve son état pendant sa désactivation.
3. Pendant le masquage, le client cesse d’appliquer les paramètres de base issus des données de mouvement du joueur et de recevoir ses valeurs [Advanced Avatar Settings](/avatars/aas-bookkeeping).
4. Lorsque l’avatar redevient visible, il réapparaît en fin d’image, après l’application de la pose réseau de cette image. Le Lookalike disparaît au même instant. La racine est réactivée, `IsAnimatorEnabled` repasse à `true`, les dernières valeurs d’Advanced Avatar Settings sont appliquées, toutes les valeurs des paramètres de base sont réécrites et `CancelEmote` est forcé à l’état actif pendant une image.

La désactivation de la racine interrompt tous les traitements de l’avatar, y compris l’Animator, Dynamic Bones et Magica Cloth (voir [Simulation des mouvements secondaires](/avatars/dynamics)), les contraintes Unity, les particules, les sources audio, les lumières, les scripts Lua, les mises à jour des Custom Render Texture et tout autre traitement qui nécessite un GameObject actif. Les éléments extérieurs à l’avatar continuent de fonctionner, notamment la voix du joueur, son collider en capsule (toujours redimensionné selon sa hauteur), son étiquette de nom, la position de sa racine, le Lookalike affiché à la place de l’avatar et les données réseau (voir [Niveau d’intérêt pour l’IK réseau](#network-ik-interest)).

Si l’avatar reste masqué par distance ou par rang durant un délai supérieur à celui défini par Unload Hidden Avatars After (Settings > Experimental > Remote Avatar Optimizations, `ExperimentalDormantAvatarSeconds`, `60` par défaut, `0` pour le garder chargé), le jeu le décharge entièrement, puis le télécharge et le reconstruit lorsqu’il revient à portée. Le masquage hors du champ de vision ne provoque jamais de déchargement. Le Lookalike reste affiché tant que l’avatar est déchargé. Lorsque le joueur revient à portée, son étiquette de nom affiche les états Queued, Downloading N% et Loading jusqu’à la réapparition de l’avatar. Un avatar rechargé repart de son état initial et ses composants sont configurés de nouveau. Tant qu’un joueur reste masqué pour l’un des trois motifs, le téléchargement de son avatar est différé. Un joueur qui arrive au loin reste donc représenté par son Lookalike jusqu’à ce qu’il revienne à portée.

Un avatar distant non masqué continue à s’animer même si aucun de ses renderers n’apparaît à l’écran. Le jeu règle l’`Animator` de chaque avatar sur Always Animate, qu’il s’agisse de l’avatar local ou des copies des autres joueurs. La machine à états continue donc son exécution et les poses des os restent actualisées. Seul le masquage par distance, champ de vision ou rang propre au jeu l’interrompt en désactivant l’avatar entier.

Lorsque l’option Dehumanize Remote Avatars est activée (dans la même rubrique, désactivée par défaut), le client retire le rig humanoïde des avatars des autres joueurs qui comportent au maximum 256 couches et 1024 paramètres pendant qu’il les anime à partir de l’IK réseau. Il rétablit le rig en conservant l’état de l’Animator lorsque ces avatars jouent une emote. Le menu avertit que les emotes risquent de provoquer des saccades et de réinitialiser les transitions en cours.

## Niveau d’intérêt pour l’IK réseau [#network-ik-interest]

Indépendamment du masquage, la quantité de données de suivi qu’un client reçoit pour chaque joueur diminue à mesure que celui-ci s’éloigne des caméras prises en compte. Elle diminue encore lorsque l’avatar est masqué ou hors du champ de vision. Les seuils exacts de distance sont définis par le serveur.

Les données de suivi du visage, de suivi oculaire et des doigts sont demandées uniquement pour les joueurs dans le champ de vision. À mesure que le niveau d’intérêt baisse, les données du visage et des yeux disparaissent en premier, puis celles des doigts. Aux niveaux les plus bas, le client ne reçoit guère plus que les données de la racine, avec une fréquence de mise à jour du corps limitée. Pour un joueur masqué et représenté par un Lookalike, le client continue de recevoir les données du corps à la fréquence habituelle pour sa distance, sans les données du visage, des yeux ou des doigts. Seuls les joueurs masqués qui n’ont aucune représentation à l’écran (hors du champ de vision lorsque Cull Avatars by View est activé) sont soumis au niveau d’intérêt réduit des avatars masqués.

Sur une copie distante dont le niveau d’intérêt ne comprend plus les données du visage, le jeu désactive la synchronisation labiale et les mouvements des yeux. Les visèmes, les clignements, les mouvements des yeux et les valeurs de [suivi du visage par OSC](/avatars/osc-face-tracking) cessent donc d’être actualisés jusqu’à ce que le joueur soit de nouveau proche et dans le champ de vision. Tenez-en compte lors de la création d’effets qui dépendent des paramètres de suivi du visage. Les joueurs éloignés ou ceux dont le point de vue est tourné dans la direction opposée ne verront pas ces effets s’animer.

## Pages associées [#related]

La page [Paramètres de l’Animator](/avatars/animator-parameters) répertorie `IsAnimatorEnabled` et les autres paramètres de base. [Lookalikes](/avatars/lookalikes) décrit ce qui s’affiche à la place d’un avatar masqué, [OSC](/avatars/osc) présente les autres fonctionnalités OSC et [CVR Avatar](/cck/components/cvr-avatar) permet de régler le champ View Position.
