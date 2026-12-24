---
title: "Échelle et masquage des avatars"
description: "Mise à l’échelle universelle des avatars, plages, application, animations héritées et adresses OSC, ainsi que masquage des avatars distants et réduction de leurs données réseau."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "fc184f350df4"
---

La taille de tout avatar peut être modifiée en jeu, même si aucun menu de mise à l’échelle n’a été prévu. Un client peut aussi masquer les avatars distants ou recevoir moins de données à leur sujet, ce qui influe sur l’échelle de leur racine, leur Animator et leurs expressions faciales à l’écran des autres joueurs.

## Mise à l’échelle universelle [#universal-scaling]

La mise à l’échelle universelle permet au porteur de choisir la hauteur de n’importe quel avatar. Cette valeur correspond à la hauteur des yeux en mètres. Au chargement, le jeu prend la coordonnée Y de View Position dans [CVR Avatar](/cck/components/cvr-avatar) comme hauteur naturelle des yeux et calcule toute mise à l’échelle par rapport à cette référence. Ce traitement relève de `ABI_RC.Systems.AvatarScaling.UniversalScaling` et de `ABI_RC.Core.Player.PlayerSetup` dans `Assembly-CSharp.dll`.

### Plages autorisées [#range]

La plage applicable dépend de la source de la demande.

| Source | Plage | Utilisation |
|--------|-------|---------|
| Joueur | De `0.2` m à `5` m, ou plage plus étroite définie par le monde | Curseur Avatar Scale, geste de mise à l’échelle, réinitialisation de la hauteur et bouton Copy Height sur la page d’un joueur |
| Externe | De `0.01` m à `10000` m, ou plage du monde si elle est définie | OSC `/avatar/eyeheight` et mods |
| Monde | De `0.01` m à `10000` m | Règles du monde |

Une règle du monde peut interdire la mise à l’échelle manuelle ou restreindre la plage du joueur, dont les deux bornes sont limitées à l’intervalle de `0.2` à `5` m. Les règles cessent de s’appliquer à la sortie du monde. Si celui-ci avait imposé une hauteur, le joueur retrouve celle qu’il avait choisie. Dans la version actuelle, seuls les mods peuvent définir ces règles, qui sont inaccessibles depuis le CCK, Lua et WASM. Si la mise à l’échelle manuelle est interdite, les demandes des joueurs et d’OSC sont ignorées. Les scripts peuvent lire la hauteur (en Lua, `Avatar` `GetHeight`, et en WASM, `GetInitialHeight` et `GetCurrentHeight`, voir [Liaisons CVR](/wasm/api/cvr-bindings)), mais ne peuvent pas la définir.

### Application de l’échelle [#how-the-scale-is-applied]

Sur le client local, le jeu écrit la valeur de `localScale` à la racine de l’avatar à chaque image.

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

`InitialScale` désigne l’échelle de la racine au moment de l’envoi de l’avatar. Seule sa composante Y est utilisée, de sorte qu’une échelle non uniforme devient uniforme lorsque la mise à l’échelle universelle est active. Après un changement d’échelle, le jeu redimensionne le collider du personnage (au minimum `0.05`), l’espace de jeu, la caméra portable, les menus et les rayons des manettes.

La hauteur des yeux est transmise dans les données réseau de la racine. Les autres clients redimensionnent leur copie de l’avatar selon la même méthode, à partir de la hauteur des yeux et de l’échelle de la racine de leur copie. Ils redimensionnent aussi la capsule du joueur, avec une hauteur d’au moins `0.5` m et un rayon de `height / 6` (au moins `0.05` m). La mise à l’échelle distante concerne uniquement les avatars humanoïdes, car elle repose sur le rig d’IK réseau.

| Clé de réglage | Valeur par défaut | Signification |
|-------------|---------|---------|
| `AvatarHeight` | `0` (aucune hauteur enregistrée) | Dernière hauteur choisie, en mètres. |
| `AvatarScalingPersistHeight` | `false` | Conserve la hauteur lors d’un changement d’avatar. Si désactivé, chaque avatar reprend sa hauteur des yeux naturelle. |
| `AvatarScalingSmooth` | `false` | Passe progressivement à la nouvelle hauteur. |
| `GestureAvatarScale` | `2` | Geste de mise à l’échelle en VR. `0` désactive le geste, `1` utilise la commande de prise et `2` combine la prise et la gâchette. |
| `GestureAvatarScaleInvert` | `false` | Inverse le sens du mouvement des mains pour agrandir ou réduire l’avatar. |
| `ControlScalingDetectLegacy` | `true` | Détecte les animations d’échelle décrites ci-dessous. |

### Animations d’échelle héritées [#legacy-scaling-animations]

Les avatars anciens modifient leur taille en animant le `localScale` de la racine à partir d’une bascule ou d’un curseur de menu. Pour éviter un conflit avec la mise à l’échelle universelle, le jeu surveille ce changement. Si la détection est activée et qu’une valeur que le jeu n’a pas écrite apparaît plus d’une seconde après la dernière mise à l’échelle universelle, le jeu passe en mode hérité. Il cesse alors de remplacer l’échelle de la racine, laisse l’animation agir et calcule la hauteur enregistrée en conséquence (`initialEyeHeight * animatedScale.y / InitialScale.y`). Comme cette hauteur est transmise sur le réseau, les autres joueurs voient aussi la taille animée.

Le curseur, le geste ou OSC rétablit la mise à l’échelle universelle à la prochaine utilisation, ce qui écrase l’échelle animée. Si la détection est désactivée, la mise à l’échelle universelle reste active et les animations d’échelle de la racine sont sans effet. La détection est aussi suspendue pendant la première seconde qui suit le chargement de l’avatar. Une échelle de racine imposée par l’état par défaut est donc écrasée.

### Adresses OSC [#osc-endpoints]

Le module OSC des avatars expose l’échelle. OSCQuery répertorie aussi les valeurs en lecture seule. Les autres adresses sont décrites dans [Suivi du visage par OSC](/avatars/osc-face-tracking).

| Adresse | Sens | Type | Signification |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | Entrée et sortie | float | Hauteur actuelle des yeux en mètres. L’envoi d’un flottant définit la hauteur par une demande externe. Le jeu l’envoie à chaque changement de hauteur et après un changement d’avatar. |
| `/avatar/eyeheightmin` | Sortie | float | Hauteur minimale que le joueur peut choisir. |
| `/avatar/eyeheightmax` | Sortie | float | Hauteur maximale que le joueur peut choisir. |
| `/avatar/eyeheightscalingallowed` | Sortie | bool | Vaut `false` si une règle du monde interdit la mise à l’échelle. Les écritures dans `/avatar/eyeheight` sont alors ignorées. |

### Réglages de l’avatar [#what-to-do-as-a-creator]

1. Placez View Position dans [CVR Avatar](/cck/components/cvr-avatar) au niveau des yeux. Ce point définit la hauteur de référence. S’il est trop haut, l’avatar sera trop petit quelle que soit la hauteur choisie.
2. Retirez les bascules et les curseurs qui animent l’échelle de la racine. La mise à l’échelle universelle est disponible pour tous les joueurs, et ceux qui désactivent la détection du mode hérité ne voient jamais cette animation.
3. Pour modifier la taille d’une partie de l’avatar, animez un objet enfant. Le jeu écrase uniquement l’échelle de la racine.

## Masquage des avatars distants [#remote-avatar-culling]

Chaque client décide, pour chaque joueur distant, s’il doit afficher l’avatar et combien de données réseau demander. Ce traitement relève de `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem` et de son `CullingJob`, tous deux dans `Assembly-CSharp.dll`.

### Caméras prises en compte [#cameras-that-count]

Le jeu évalue chaque joueur distant en fonction du point de vue du joueur local (l’écouteur audio actif) et de huit caméras importantes au maximum. La caméra portable et la caméra de trajectoire s’enregistrent comme importantes, de sorte que les avatars filmés restent considérés comme visibles même si le joueur regarde ailleurs. Seules les caméras actives et activées comptent. Les miroirs sont exclus.

Un joueur est considéré dans le champ si sa racine est à moins de `3` m d’une de ces caméras ou si l’angle avec l’axe avant de l’une d’elles est inférieur à environ 101 degrés (produit scalaire d’au moins `-0.2`). Ce test utilise un cône large et ignore le frustum de la caméra. Les distances indiquées ci-dessous sont mesurées depuis la caméra prise en compte la plus proche.

### Critères de masquage [#why-an-avatar-gets-culled]

Le masquage des avatars est facultatif. Les trois critères ci-dessous se règlent dans le filtre de contenu du joueur. Quand ils sont tous désactivés, aucun avatar n’est masqué par ce mécanisme.

| Motif | Clé de réglage | Valeur par défaut | Règle |
|--------|-------------|---------|------|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`, distance dans `ContentFilterBlockAvatarsAtDistanceDistance` | Désactivé, `10` m | L’avatar est masqué au-delà de la limite et réapparaît lorsqu’il revient à `0.5` m en deçà. |
| `View` | `ContentFilterBlockAvatarsOutsideView` | Désactivé | L’avatar est masqué tant qu’il est hors champ. |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`, nombre dans `ContentFilterBlockAvatarsMaximumLimit` | Désactivé, `10` | Seuls les avatars les plus proches sont affichés, dans la limite du nombre fixé. Les avatars déjà visibles bénéficient d’un avantage de `1.5` m pour éviter les alternances à la limite. |

Les amis échappent au masquage par distance et par rang, sauf si le joueur active `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`. Les amis exemptés ne comptent pas dans la limite du classement.

Les étiquettes de nom sont traitées séparément. Une étiquette reste visible si le joueur correspondant est dans le champ et à moins de `25` m.

### Effets du masquage [#what-happens-when-an-avatar-is-culled]

1. À l’image où l’avatar est masqué, le jeu fixe le paramètre de base `IsAnimatorEnabled` à `false`, puis l’Animator s’évalue encore une fois avec cette valeur. Utilisez-la pour placer l’avatar dans un état adapté à son immobilisation (voir [Paramètres de l’Animator](/avatars/animator-parameters)).
2. À l’image suivante, le jeu désactive le GameObject racine de l’avatar. L’Animator conserve son état pendant la désactivation.
3. Tant que l’avatar est masqué, le client cesse d’appliquer les paramètres de base du paquet de mouvement et se désabonne du flux [Advanced Avatar Settings](/avatars/aas-bookkeeping) du joueur.
4. Lorsque l’avatar réapparaît, le jeu réactive la racine, remet `IsAnimatorEnabled` à `true`, applique les valeurs AAS en attente, réécrit tous les paramètres de base et force `CancelEmote` pendant une image.

Lorsque la racine est inactive, tous les traitements portés par l’avatar s’arrêtent, notamment l’Animator, Dynamic Bones et Magica Cloth (voir [Simulation des mouvements secondaires](/avatars/dynamics)), les contraintes Unity, les particules, les sources audio, les lumières, les scripts Lua et les mises à jour de Custom Render Texture. Les éléments hébergés hors de l’avatar continuent de fonctionner : la voix, le collider en capsule du joueur (toujours redimensionné selon la hauteur reçue), l’étiquette de nom, la position de la racine et les données réseau avec un niveau d’intérêt réduit.

Si l’avatar reste masqué à cause de la distance ou du rang au-delà de `ExperimentalDormantAvatarSeconds` (`60` par défaut), le jeu le décharge entièrement, puis le télécharge et le reconstruit à son retour dans la plage. Le masquage hors champ ne provoque jamais de déchargement.

Les avatars distants visibles restent soumis au culling de Unity. Le jeu règle leurs Animator sur Cull Update Transforms. La machine à états continue donc hors champ, tandis que les os ne sont plus mis à jour lorsque tous les renderers de l’avatar sont invisibles.

## Niveau d’intérêt pour l’IK réseau [#network-ik-interest]

Indépendamment du masquage, chaque client signale au serveur son niveau d’intérêt pour chaque joueur distant. Cette valeur dépend de la distance à la caméra prise en compte la plus proche, de l’affichage de l’avatar et de sa présence dans le champ. Une hystérésis de `0.5` m évite les changements incessants. Les changements sont envoyés au maximum toutes les `0.15` s et le serveur réduit en conséquence la taille et la fréquence des paquets d’IK de ce joueur, selon un principe comparable à la régulation du flux vocal.

Les données de suivi du visage, des yeux et des doigts sont demandées uniquement pour les joueurs dans le champ. À mesure que le niveau d’intérêt baisse, le suivi du visage et des yeux disparaît en premier, puis celui des doigts. Aux niveaux les plus bas, le paquet contient essentiellement la racine et la fréquence des mises à jour des muscles du corps est limitée. Les avatars masqués ont un niveau réduit qui leur est propre. Les seuils exacts de distance relèvent du protocole serveur et ne sont pas exposés dans `Assembly-CSharp.dll`.

Lorsque le niveau d’intérêt d’un avatar distant ne comprend plus les données du visage, le jeu désactive la synchronisation labiale et les mouvements des yeux sur cette copie. Les visèmes, le clignement, les mouvements oculaires et les valeurs de [suivi du visage par OSC](/avatars/osc-face-tracking) cessent donc d’être actualisés tant que le joueur n’est pas de nouveau proche et dans le champ. Tenez-en compte pour les effets liés à ces paramètres, dont les mouvements ne seront pas visibles pour un avatar distant ou derrière l’observateur.

## Pages associées [#related]

La page [Paramètres de l’Animator](/avatars/animator-parameters) recense `IsAnimatorEnabled` et les autres paramètres de base. [Suivi du visage par OSC](/avatars/osc-face-tracking) décrit les autres fonctionnalités OSC, et [CVR Avatar](/cck/components/cvr-avatar) permet de régler View Position.
