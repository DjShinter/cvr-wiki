---
title: "Simulation des mouvements secondaires : Dynamic Bones, Magica Cloth et vent"
description: "Simulation des mouvements secondaires des avatars et des props dans la version actuelle du jeu : Dynamic Bones, Magica Cloth 1 et 2, collisions entre contenus, vent CVRWindZone, gravité réseau, réinitialisation après téléportation et filtres de contenu."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

Les mouvements secondaires sont les oscillations, les rebonds et les ondulations des cheveux, des queues, des oreilles, des jupes ou des tissus. ChilloutVR les simule avec Dynamic Bones, Magica Cloth 1 et Magica Cloth 2. Une fois l’avatar ou le prop chargé, le jeu ajuste les réglages de masquage, gère les contacts avec les mains des autres joueurs et applique le vent, la gravité et les filtres de contenu.

## Systèmes pris en charge [#supported-systems]

Aucun des trois systèmes n’est fourni avec le CCK, qui ne propose pas non plus de module complémentaire pour eux. Importez le package depuis le Unity Asset Store dans le projet et utilisez ses composants comme d’habitude. Le jeu possède sa propre copie de chaque système pour exécuter les composants sérialisés.

| Système | Contenus autorisés | Remarques |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | Avatars, props, mondes | Le jeu utilise sa propre implémentation fondée sur des jobs (`Zettai.DbJobsAvatarManager`). Les composants à plusieurs racines appliquent leurs courbes de répartition à chaque racine. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | Avatars, props, mondes | Pris en charge sans module CCK. Les modes mesh cloth, bone cloth et bone spring fonctionnent tous. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` et ses colliders) | Avatars, props, mondes | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` et les composants de vent de Magica Cloth 1 sont réservés aux mondes. |
| `Cloth` de Unity | Mondes uniquement | Retiré des avatars et des props. |

Magica Cloth 2 est un asset payant vendu séparément. Le jeu le référence sous son nom d’assembly habituel `MagicaClothV2`. Importez le package tel quel et conservez le nom de sa définition d’assembly. La version actuelle du jeu ne consigne pas la version de Magica Cloth 2 qu’elle inclut. Consultez les notes de version avant de mettre à jour le package dans le projet.

## Réglages de masquage imposés par le jeu [#culling-settings-the-game-enforces]

Au chargement d’un avatar ou d’un prop, le jeu réécrit les réglages de masquage par caméra de certains composants Magica. Les valeurs de l’Inspector peuvent donc différer de celles utilisées en jeu.

| Composant | Avatar local | Autres copies (avatars des autres joueurs et tous les props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, mesh cloth | Masquage par caméra `Off` | Masquage par caméra `Keep` (suspension hors champ), méthode `ManualRenderer`, avec les renderers sources du tissu comme références de visibilité |
| Magica Cloth 2, bone cloth et bone spring | Masquage par caméra `Off` | Réglage d’origine conservé |
| Magica Cloth 1, tous les tissus | Mode de masquage remplacé | Mode remplacé pour mesh cloth, réglage d’origine conservé pour les autres tissus |

La simulation des tissus de l’avatar local continue même lorsque le joueur regarde ailleurs ou utilise un miroir. Avec le mode de masquage par défaut `AnimatorLinkage`, le bone cloth de Magica Cloth 2 suit l’`Animator` de l’avatar. Le jeu règle les Animator des avatars distants sur Cull Update Transforms, ce qui correspond à `Reset`. Le bone cloth de ces avatars est donc réinitialisé dès qu’aucun de ses renderers n’est visible.

Sur les avatars, le jeu désactive aussi le traitement des téléportations de Magica. Il désactive `teleportMode` dans Magica Cloth 2 et décoche `ResetAfterTeleport` dans Magica Cloth 1, car il réinitialise lui-même les tissus (voir [Téléportations](#teleports)).

## Collisions entre contenus [#intercollision]

Ce mécanisme permet aux colliders d’un joueur d’agir sur les Dynamic Bones et sur Magica Cloth 2 d’un autre joueur. Il relève de `CVRDynamicsManager` et dépend entièrement des réglages du joueur qui observe le contenu. Un avatar ne peut donc ni l’imposer ni le désactiver. Magica Cloth 1 n’y participe pas.

| Clé de réglage | Valeurs | Valeur après migration des réglages | Effet |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | Activé, désactivé | Activé | Interrupteur général. |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`, `Friends`, `Everyone` | `Friends` | Personnes dont les éléments simulés peuvent être touchés par les colliders du joueur local. |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`, `Friends`, `Everyone` | `Friends` | Personnes dont les colliders peuvent toucher les éléments simulés du joueur local. |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`, `Friends`, `Everyone` | `None` | Collisions entre deux autres participants. Avec `Friends`, tous deux doivent être amis avec le joueur local. |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`, `HandAndFingers`, `Everything` | `Hands` | Colliders partagés selon l’os humanoïde dont ils dépendent. |

Le jeu détermine l’emplacement d’un collider en remontant ses parents sur 20 niveaux au maximum, jusqu’au premier os humanoïde. `Hands` partage les colliders sous les os des mains. `HandAndFingers` ajoute les os des doigts et `Everything` partage tous les colliders, y compris ceux qui ne dépendent d’aucun os humanoïde.

Le jeu classe uniquement les avatars des joueurs dans les catégories « soi-même » ou « ami ». Un prop est classé selon le statut d’ami de la personne qui l’a fait apparaître. Si c’est le joueur local, le prop n’entre dans aucune de ces deux catégories. Avec le réglage par défaut `Friends`, les mains du joueur local n’agissent donc pas sur le tissu de ses propres props. Cette interaction nécessite `Everyone`.

### Colliders de main par défaut [#default-hand-colliders]

Pour que les mains fonctionnent sur chaque avatar humanoïde, le jeu ajoute un collider Dynamic Bone et un collider en capsule Magica Cloth 2 sur chacun des os des mains s’il ne trouve pas déjà de collider du type correspondant sous la main. Leurs dimensions sont calculées à partir de la longueur des os de la main. Lorsqu’un collider du type demandé existe déjà sous la main, le jeu le réutilise et le marque comme collider de main. Placez des colliders de main personnalisés pour contrôler le volume des mains qui agit sur les éléments simulés des autres joueurs.

### Colliders partagés [#which-colliders-are-shared]

Pour Dynamic Bones, un collider est ignoré si son `Bound` vaut `Inside`, s’il s’agit d’un collider plan ou si sa taille dépasse `0.5`. Cette taille est le produit de la plus grande composante de son échelle dans le monde par la plus grande valeur entre son rayon, son second rayon et sa hauteur. Les colliders plans de Magica Cloth 2 ne sont jamais partagés.

Pour réserver un collider Dynamic Bone à son contenu, ajoutez `NIC` entre crochets dans le nom de son GameObject, par exemple `HandCollider [NIC]`. Au démarrage du collider, le jeu recherche le motif `\[.*NIC.*\]` en tenant compte de la casse et désactive ses collisions avec les autres contenus. Le collider continue ainsi d’agir sur les os de son propre contenu. Magica Cloth 2 ne propose pas d’équivalent.

### Collisions globales de Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Depuis la version 2026.4.0, Magica Cloth 2 utilise un ensemble commun de colliders plutôt que d’ajouter chaque collider autorisé à chaque tissu. Chaque tissu reçoit uniquement les colliders des avatars et des props dont le point de référence est à moins de 3 m du sien. Le jeu actualise cet ensemble environ une fois par seconde pour éviter les saccades dans les instances chargées lorsque les collisions globales sont activées. Les collisions entre Dynamic Bones n’ont pas cette limite de distance.

## Vent [#wind]

Tout le vent du jeu passe par `ABI.CCK.Components.CVRWindZone` dans `Assembly-CSharp.dll`. Le composant n’est pas fourni par le CCK. Lorsqu’un monde ou un prop se charge, le jeu ajoute un `CVRWindZone` à côté de chaque `WindZone` de Unity, `MagicaWindZone` de Magica Cloth 2 et composant de vent de Magica Cloth 1. Il en copie les réglages et crée les équivalents manquants sur le même objet. Une seule zone pilote ainsi le vent de Unity (arbres du terrain et autres éléments qui lisent les zones de vent Unity), Magica Cloth 1, Magica Cloth 2 et Dynamic Bones.

Les sources de vent sont réservées aux props et aux mondes. Les zones de vent Unity, `MagicaWindZone` et `CVRWindZone` ne sont plus autorisées sur les avatars. Un avatar ne peut donc pas créer de vent pour ses propres cheveux. L’ancien réglage du vent de Dynamic Bones a disparu. Le vent s’y applique toujours, et le joueur peut retirer les zones de vent des props à l’aide du filtre de contenu correspondant.

| Champ de `CVRWindZone` | Valeur par défaut | Plage | Remarques |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` | | Valeurs ci-dessous. |
| `windMain` | `5` | De `0` à `30` | Intensité. |
| `windTurbulence` | `1` | De `0` à `1` | |
| `radius` | `10` | | Modes sphériques. |
| `boxSize` | `(10, 10, 10)` | | Mode boîte. |
| `directionAngleX`, `directionAngleY` | `0` | De `-180` à `180` | Direction des modes directionnels, relative à l’objet. |
| `windPulseMagnitude` | `0.5` | De `0` à `1` | Transmis au vent de Unity. |
| `windPulseFrequency` | `0.5` | De `0` à `10` | Transmis au vent de Unity et à Magica Cloth 1. |
| `attenuation` | Courbe lissée aux deux extrémités, de `1` à `0` | | Atténuation du centre de la zone vers son bord. |
| `isAddition` | `false` | | Zone additive, voir ci-dessous. |

| Mode | Zone de vent Unity | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `MagicaAreaWind` avec `radius` |
| `BoxDirectional` | Directional | Box | `MagicaAreaWind` avec `boxSize` |
| `SphereRadial` | Spherical | Sphere radial | `MagicaAreaWind` avec `radius` |

Lors de la conversion, une zone de vent Unity en mode Directional devient `GlobalDirectional` et une zone en mode Spherical devient `SphereRadial`. L’intensité, la turbulence et les deux valeurs de pulsation sont conservées. Un `MagicaWindZone` conserve son mode, son intensité, sa turbulence, sa direction, son atténuation, ses dimensions et son réglage additif. Le vent directionnel de Magica Cloth 1 devient `GlobalDirectional`, et son vent de zone devient `BoxDirectional` ou `SphereDirectional`. Les réglages absents du composant d’origine conservent les valeurs par défaut indiquées ci-dessus.

### Combinaison des zones pour Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones combine les zones de vent comme Magica Cloth 2. À chaque image, le jeu échantillonne le vent en un seul point par ensemble de Dynamic Bones, au centre des os de l’avatar ou du prop.

1. Le jeu retient toutes les zones qui exercent une force sensible à ce point et considère qu’une zone globale a un volume infini.
2. Parmi les zones non additives, celle de plus petit volume fournit la force de base. Une petite zone de rafales située dans une brise mondiale remplace donc cette brise.
3. Le jeu ajoute la force d’au plus trois zones additives, dans leur ordre d’activation. Les zones additives suivantes sont ignorées.

## Gravité [#gravity]

Les zones de gravité et les changements de gravité du monde influencent aussi les mouvements secondaires. Le client local inclut la direction de la gravité appliquée au joueur dans son paquet de mouvement. Chaque client distant applique cette direction à Dynamic Bones, Magica Cloth 1 et Magica Cloth 2 sur sa copie de l’avatar. Les clients n’ont donc plus à échantillonner la gravité de chaque avatar de l’instance, et tous les joueurs voient les cheveux tomber dans la même direction. Voir [Gravity Zone](/cck/components/gravity-zone) pour le fonctionnement des zones.

## Téléportations [#teleports]

Lors d’une téléportation sans interpolation, par exemple à la réapparition, le client local incrémente un compteur de continuité transmis dans le paquet de mouvement. Le client local et les clients distants réinitialisent alors Dynamic Bones, Magica Cloth 1 et Magica Cloth 2 sur l’avatar tout en conservant leur pose actuelle. Les cheveux et les tissus rejoignent immédiatement la nouvelle position, sans s’étirer à travers la scène ni vibrer. C’est pour cette raison que le jeu désactive la détection des téléportations de Magica sur les avatars.

## Filtres de contenu [#content-filters]

Le filtre de contenu d’un joueur peut retirer des éléments de simulation d’un avatar ou d’un prop avant son affichage. La page [Filtrage du contenu](/cck/content-filtering) indique les filtres et leurs valeurs par défaut. Le tableau précise leur effet sur les systèmes de simulation.

| Indicateur `Removable` | Éléments retirés |
|------------------|---------|
| `DynamicBones` | `DynamicBone`, bone cloth et bone spring de Magica Cloth 2, `MagicaBoneCloth` et `MagicaBoneSpring` de Magica Cloth 1 |
| `DynamicMesh` | Mesh cloth de Magica Cloth 2 et `MagicaMeshCloth` de Magica Cloth 1 |
| `DynamicBones` et `DynamicMesh` ensemble | `MagicaMeshSpring`, `MagicaRenderDeformer` et `MagicaVirtualDeformer` de Magica Cloth 1 |
| `DynamicsColliders` | `DynamicBoneCollider`, `DynamicBonePlaneCollider` et tous les colliders de Magica Cloth 1 et 2 |
| `WindZone` | `WindZone` de Unity, `MagicaWindZone` et `CVRWindZone` sur les props |

Avant la version 2026.4.0, le filtre Dynamic Mesh retirait le mesh cloth de Magica Cloth 2 uniquement si Dynamic Bones était aussi filtré. Chaque filtre retire désormais indépendamment le type de tissu qui lui correspond.

Concevez l’avatar pour qu’il garde une apparence correcte après la suppression des mouvements secondaires. Une jupe dont la forme dépend de la simulation du tissu paraîtra incorrecte aux joueurs qui la filtrent.

## Pages associées [#related]

La page [Échelle et masquage des avatars](/avatars/scaling-and-culling) décrit l’effet du masquage des avatars distants sur leur simulation. [CVR Avatar](/cck/components/cvr-avatar) est le composant racine, et [CVR Pointer](/cck/components/cvr-pointer) explique pourquoi il faut éviter de placer des pointeurs sous Magica Cloth.
