---
title: "Simulation des mouvements secondaires : Dynamic Bones, Magica Cloth et vent"
description: "Simulation des mouvements secondaires des avatars et des props dans la version actuelle du jeu : Dynamic Bones, Magica Cloth 1 et 2, collisions entre contenus, zones de vent, gravité synchronisée, réinitialisation après téléportation et filtres de contenu qui retirent ces éléments."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "f9a1d757d40c"
---

Les mouvements secondaires regroupent tout ce qui oscille, rebondit ou ondule de manière autonome : cheveux, queues, oreilles, jupes et tissus. ChilloutVR les simule au moyen de trois systèmes, Dynamic Bones, Magica Cloth 1 et Magica Cloth 2. Après le chargement d’un avatar ou d’un prop, le jeu agit sur leurs réglages de masquage, gère les contacts avec les mains des autres joueurs, applique le vent et la gravité et retire certains éléments selon les filtres de contenu de l’observateur.

## Systèmes pris en charge [#supported-systems]

Le CCK ne fournit aucun de ces trois systèmes et ne propose aucun module complémentaire pour eux. Importez le paquet depuis le Unity Asset Store dans le projet et utilisez ses composants comme d’habitude. Le jeu dispose de sa propre copie de chaque système, avec laquelle il exécute les composants enregistrés.

| Système | Contenus autorisés | Remarques |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | Avatars, props, mondes | Le jeu utilise sa propre implémentation, qui diffère sur quelques points de la version de l’Asset Store : les composants à plusieurs racines appliquent leurs courbes de répartition à chaque racine. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | Avatars, props, mondes | Les modes mesh cloth, bone cloth et bone spring fonctionnent tous. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` et ses colliders) | Avatars, props, mondes | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` et les composants de vent de Magica Cloth 1 sont réservés aux mondes. |
| `Cloth` de Unity | Mondes uniquement | Retiré des avatars et des props. |

Magica Cloth 2 est une ressource payante à acheter séparément. Le jeu s’y réfère par son nom d’assembly habituel `MagicaClothV2`. Importez le paquet tel quel et conservez le nom de sa définition d’assembly. Consultez les notes de version pour connaître la version de Magica Cloth 2 intégrée au jeu avant de mettre à jour celle du projet.

## Réglages de masquage imposés par le jeu [#culling-settings-the-game-enforces]

Au chargement d’un avatar ou d’un prop, le jeu modifie les réglages de masquage par caméra des composants Magica. Les réglages de l’Inspector ne sont donc pas toujours ceux utilisés en jeu.

| Composant | Avatar local | Toutes les autres copies (avatars des autres joueurs et tous les props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, mesh cloth | Masquage par caméra `Off` | Masquage par caméra `Keep` (suspension pendant le masquage), méthode `ManualRenderer`, avec les renderers sources du tissu comme références de visibilité |
| Magica Cloth 2, bone cloth et bone spring | Masquage par caméra `Off` | Réglage d’origine conservé |
| Magica Cloth 1, tous les tissus | Mode de masquage remplacé | Mode de masquage remplacé pour mesh cloth, réglage d’origine conservé pour les autres tissus |

La simulation des tissus de l’avatar local ne s’interrompt jamais, même lorsque le joueur regarde ailleurs ou utilise un miroir. Avec le mode de masquage par défaut `AnimatorLinkage`, le bone cloth de Magica Cloth 2 suit l’`Animator` de l’avatar. Le jeu règle tous les composants `Animator` des avatars, y compris ceux des copies distantes, sur Always Animate. Magica le traduit en masquage `Off`. Le bone cloth des avatars distants continue donc d’être simulé même si aucun de ses renderers n’est visible. Le masquage par distance, champ de vision ou rang désactive toujours l’avatar entier, tissus compris (voir [Échelle et masquage des avatars](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)).

Sur les avatars, le jeu désactive également la gestion des téléportations propre à Magica (il règle `teleportMode` de Magica Cloth 2 sur none et décoche `ResetAfterTeleport` de Magica Cloth 1), car il réinitialise lui-même les tissus, comme expliqué dans la section [Téléportations](#teleports).

## Collisions entre contenus [#intercollision]

Les collisions entre contenus permettent aux colliders d’un joueur de repousser les Dynamic Bones et les tissus Magica Cloth 2 d’un autre joueur. Elles dépendent entièrement des réglages de chaque observateur dans Settings > Interactions > Dynamic Bone Interaction. L’avatar ne peut donc ni les imposer ni les désactiver. Magica Cloth 1 n’y participe pas.

| Réglage (clé) | Valeurs | Valeur par défaut | Effet |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | Activé, désactivé | Activé | Interrupteur général. |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None, Friends, Everyone | Friends | Joueurs dont les éléments simulés peuvent être touchés par les colliders du joueur local. |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None, Friends, Everyone | Friends | Joueurs dont les colliders peuvent toucher les éléments simulés du joueur local. |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None, Friends, Everyone | None | Collisions entre deux autres participants. Avec Friends, les deux doivent être amis avec le joueur local. |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands, HandAndFingers, Everything | Hands | Colliders partagés selon l’os humanoïde dont ils dépendent. |

Le jeu détermine l’emplacement d’un collider en remontant sa hiérarchie de parents jusqu’à l’os humanoïde le plus proche (20 niveaux au maximum). Hands partage les colliders sous l’os de la main gauche ou droite, HandAndFingers y ajoute les os des doigts et Everything partage tous les colliders, y compris ceux qui ne dépendent d’aucun os humanoïde.

Seuls les avatars des joueurs sont considérés comme appartenant au joueur local lui-même ou à un ami. Pour les props, le jeu tient compte du statut d’ami du joueur qui les a fait apparaître. Un prop apparu à l’initiative du joueur local n’entre dans aucune de ces deux catégories. Avec les réglages Friends par défaut, les mains du joueur local ne touchent donc pas les tissus de ses propres props. Cette interaction nécessite Everyone.

### Colliders de main par défaut [#default-hand-colliders]

Pour que les mains fonctionnent sur chaque avatar humanoïde, le jeu ajoute un collider Dynamic Bone et un collider en capsule Magica Cloth 2 sur les deux os des mains lorsqu’il ne trouve pas de collider correspondant sous la main concernée. Leurs dimensions dépendent de la longueur mesurée des os de la main. Si un collider de ce type existe déjà à un emplacement quelconque sous une main, le jeu le conserve et le désigne comme collider de main. Placez des colliders de main personnalisés pour contrôler le volume des mains qui agit sur les éléments simulés des autres joueurs.

### Colliders partagés [#which-colliders-are-shared]

Certains colliders sont exclus du partage. Dans Dynamic Bones, le jeu ignore un collider dont le champ `Bound` vaut `Inside`, un collider plan ou un collider dont la taille dépasse `0.5` (la plus grande composante de son échelle dans le repère du monde multipliée par la plus grande valeur entre son rayon, son second rayon et sa hauteur). Dans Magica Cloth 2, les colliders plans ne sont jamais partagés.

Pour réserver un collider Dynamic Bone à son propre contenu, ajoutez `NIC` entre crochets dans le nom de son GameObject, par exemple `HandCollider [NIC]`. Lorsque le collider démarre, le jeu recherche le motif `\[.*NIC.*\]` (sensible à la casse) et désactive ses collisions avec les autres contenus. Le collider continue ainsi d’agir sur les os de son propre contenu, mais sur aucun autre. Aucun marqueur de nom équivalent n’existe pour les colliders Magica Cloth 2.

### Collisions globales de Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Depuis la version 2026.4.0, Magica Cloth 2 gère les collisions entre contenus au moyen d’un ensemble commun de colliders. Auparavant, chaque collider autorisé était ajouté à chaque tissu. Chaque tissu reçoit uniquement les colliders des avatars et des props dont le point de référence se trouve à 3 m ou moins du sien, et le jeu actualise cet ensemble environ une fois par seconde. Cela évite les saccades dans les instances très peuplées lorsque Global Interaction est activé. Les collisions entre contenus de Dynamic Bones ne sont soumises à aucune limite de distance de ce type.

## Vent [#wind]

Placez une seule source de vent dans un prop ou un monde, un `WindZone` de Unity ou un `MagicaWindZone` de Magica Cloth 2 (les composants de vent de Magica Cloth 1 ne fonctionnent que dans les mondes). Cette source agit sur tous les systèmes : le vent d’Unity (arbres du terrain et tout autre élément qui utilise les zones de vent Unity), Magica Cloth 1, Magica Cloth 2 et Dynamic Bones. Au chargement du contenu, le jeu ajoute sur le même objet le vent correspondant pour les autres systèmes, avec les réglages du tableau ci-dessous. Une seule source suffit donc. Le vent issu d’une source Magica fait également tourner le vent d’Unity avec l’objet.

Les sources de vent sont réservées aux props et aux mondes. Les zones de vent Unity et `MagicaWindZone` sont interdites sur les avatars, qui ne peuvent donc pas créer du vent pour leurs propres cheveux. L’ancien réglage de vent de Dynamic Bones a disparu. Le vent agit toujours sur Dynamic Bones, et un observateur qui souhaite s’en passer peut retirer les zones de vent des props avec le filtre de contenu Wind Zones.

| Composant placé | Mode obtenu | Réglages copiés du composant | Réglages non copiés |
|-----------|---------|----------------------------|------------|
| `WindZone` de Unity, Directional | Directionnel global | Main, Turbulence, Pulse Magnitude, Pulse Frequency. La direction correspond à l’avant de l’objet. | |
| `WindZone` de Unity, Spherical | Sphérique radial | Main, Turbulence, Pulse Magnitude, Pulse Frequency | Radius. La zone reçoit toujours un rayon de `10`, et le jeu fixe aussi le champ Radius de la zone Unity à `10`. |
| `MagicaWindZone` | Même mode : global, sphere, box ou sphere radial | Main, turbulence, angles de direction, atténuation, indicateur de vent additif et rayon ou dimensions de la boîte | Amplitude et fréquence des pulsations |
| Vent directionnel de Magica Cloth 1 | Directionnel global | Main, turbulence, fréquence, direction | Amplitude des pulsations |
| Vent de zone de Magica Cloth 1 | Boîte directionnelle ou sphère directionnelle | Main, turbulence, fréquence, direction, rayon et dimensions de la zone | Atténuation |

Les valeurs qui ne sont pas copiées conservent les réglages par défaut du jeu : intensité `5` (plage de `0` à `30`), turbulence `1`, rayon `10`, dimensions de la boîte de `10` sur chaque axe, angles de direction `0`, amplitude des pulsations `0.5`, fréquence des pulsations `0.5`, courbe d’atténuation progressive de `1` au centre à `0` au bord et mode additif désactivé. Dynamic Bones mesure une zone sphérique en multipliant son rayon par l’échelle X de l’objet, et une zone en boîte dans le repère local de l’objet. La mise à l’échelle de l’objet modifie donc celle de la zone.

| Mode | Zone de vent Unity | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| Directionnel global | Directional | Global | Vent directionnel |
| Sphère directionnelle | Directional | Sphere | Vent de zone avec le rayon |
| Boîte directionnelle | Directional | Box | Vent de zone avec les dimensions de la boîte |
| Sphère radiale | Spherical | Sphere radial | Vent de zone avec le rayon |

### Combinaison des zones pour Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones combine les forces du vent de la même manière que Magica Cloth 2. À chaque image, le jeu échantillonne le vent en un seul point par ensemble de Dynamic Bones (le centre des os de l’avatar ou du prop), et non pour chaque os.

1. Le jeu retient toutes les zones qui exercent une force perceptible en ce point. Une zone globale est considérée comme infiniment grande.
2. Parmi les zones non additives, celle de plus petit volume fournit la force de base. Une petite zone de rafales au sein d’une brise qui souffle sur l’ensemble du monde remplace donc cette brise.
3. Le jeu y ajoute la force de trois zones additives au maximum, dans l’ordre de leur activation. Les autres zones additives sont ignorées.

## Gravité [#gravity]

Les zones de gravité et les modifications de la gravité du monde influencent également les mouvements secondaires. La direction est synchronisée par le réseau : le client local inclut la gravité qu’il applique au joueur dans ses données de mouvement, puis tous les autres clients appliquent cette direction aux Dynamic Bones, à Magica Cloth 1 et à Magica Cloth 2 sur leur copie de l’avatar. Tous les joueurs voient ainsi les cheveux tomber dans la même direction. La page [Gravity Zone](/cck/components/gravity-zone) décrit les zones elles-mêmes.

## Téléportations [#teleports]

Lors d’une téléportation sans interpolation (par exemple à la réapparition), le client local et tous les clients distants réinitialisent Dynamic Bones, Magica Cloth 1 et Magica Cloth 2 sur l’avatar tout en conservant leur pose actuelle. Les cheveux et les tissus rejoignent immédiatement la nouvelle position sans s’étirer à travers le décor ni trembler. C’est pour cette raison que le jeu désactive la détection des téléportations propre à Magica sur les avatars.

## Désactivation de Dynamic Bones [#disabling-dynamic-bones]

Lorsqu’un composant `DynamicBone` déjà en cours de simulation est désactivé, par exemple par une animation qui active ou désactive le composant ou son GameObject, le jeu rétablit la position et la rotation locales de ses os telles qu’elles étaient à l’initialisation du composant. L’os racine conserve sa position et ne retrouve sa rotation initiale que s’il ne se divise pas en plusieurs enfants. Avant le build 27541677 (2026-12-20), les os conservaient la dernière pose simulée.

## Filtres de contenu [#content-filters]

Les filtres de contenu d’un observateur peuvent retirer des éléments de simulation d’un avatar ou d’un prop avant son affichage. Chaque entrée de Removables dans Settings > Content Filters peut être réglée sur Hide, Friends ou Show. La page [Filtrage du contenu](/cck/content-filtering) indique les valeurs par défaut. Le tableau ci-dessous détaille les éléments retirés de chaque système.

| Filtre | Éléments retirés |
|--------|---------|
| Bone Dynamics | `DynamicBone`, bone cloth et bone spring de Magica Cloth 2, `MagicaBoneCloth` et `MagicaBoneSpring` de Magica Cloth 1 |
| Cloth Dynamics | Mesh cloth de Magica Cloth 2, `MagicaMeshCloth` de Magica Cloth 1 |
| Bone Dynamics et Cloth Dynamics ensemble | `MagicaMeshSpring`, `MagicaRenderDeformer` et `MagicaVirtualDeformer` de Magica Cloth 1 |
| Dynamics Colliders | `DynamicBoneCollider`, `DynamicBonePlaneCollider` et tous les colliders de Magica Cloth 1 et 2 |
| Wind Zones (props uniquement) | `WindZone` de Unity et `MagicaWindZone`, ainsi que le vent que le jeu leur a ajouté |

Avant la version 2026.4.0, le filtre Cloth Dynamics retirait le mesh cloth de Magica Cloth 2 uniquement si Bone Dynamics était également filtré. Chaque filtre retire désormais indépendamment le type de tissu qui lui correspond.

Concevez l’avatar de façon à ce qu’il conserve une apparence correcte même sans mouvements secondaires. Une jupe dont la forme dépend entièrement de la simulation du tissu semblera déformée aux joueurs qui la filtrent. Pour vérifier le résultat, réglez Bone Dynamics et Cloth Dynamics sur Hide en laissant Filter Own Avatar activé (ce réglage applique les filtres à l’avatar local et est activé par défaut), rechargez l’avatar et observez-le dans un miroir.

## Pages associées [#related]

La page [Échelle et masquage des avatars](/avatars/scaling-and-culling) explique ce qui arrive aux mouvements secondaires des avatars distants masqués. [CVR Avatar](/cck/components/cvr-avatar) est le composant racine et [CVR Pointer](/cck/components/cvr-pointer) explique pourquoi il faut éviter de placer des pointeurs sous Magica Cloth.
