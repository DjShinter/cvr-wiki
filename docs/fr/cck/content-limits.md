---
title: "Limites de contenu"
description: "Limites strictes imposées aux avatars, aux props et aux mondes lors du chargement dans la version actuelle du jeu, avec leurs valeurs et les conséquences d’un dépassement."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "1c1a7abab867"
---

Avant qu’un avatar, un prop ou un monde apparaisse, le jeu retire les composants interdits et applique plusieurs plafonds fixes. Cette page indique les limites propres à chaque type de contenu pour éviter de concevoir des créations qui ne fonctionnent que dans l’éditeur.

Toutes ces limites ont été vérifiées sur le build public 27800784 (31 décembre 2026), sauf celles concernant le démarrage des scripts, qui proviennent de la version avec scripts (public-scripting, build 27800895). La page [Composants autorisés](/cck/allowed-components) recense séparément les composants que le jeu accepte.

## Application des limites [#how-limits-are-applied]

Le jeu vérifie tous les composants sous la racine du contenu, y compris ceux des objets inactifs, dans l’ordre renvoyé par `GetComponentsInChildren` de Unity (parcours en profondeur, dans l’ordre de la hiérarchie). Lorsqu’un composant ne satisfait pas à une vérification, le jeu le retire ainsi que tous les composants du même GameObject qui en dépendent via `[RequireComponent]`. Quand un nombre maximal est atteint, les premiers composants rencontrés sont conservés et les suivants sont retirés. Une source située loin dans la hiérarchie ou sur un enfant qui apparaît tard dans cet ordre risque donc de disparaître.

Les limites de nombre s’appliquent à chaque copie d’un avatar ou d’un prop au moment de son apparition, sur tous les clients. Les mêmes plafonds s’appliquent ainsi à chaque joueur. Aucun message ne signale le retrait d’un composant. Pour déterminer ce qui a été retiré, activez Enable Verbose Logging sous Content Filter dans les paramètres Experimental et consultez le journal, comme indiqué dans [Identification des éléments retirés](/cck/allowed-components#finding-out-what-was-removed).

## Avatars [#avatars]

| Limite | Valeur | Conséquence d’un dépassement |
|-------|-------|----------------------|
| Sources audio | 100 par avatar | Le 101ᵉ composant `AudioSource` et tous les suivants sont retirés. |
| Filtres audio | 100 par avatar | Le jeu compte les six composants de filtrage audio de Unity ainsi que `SteamAudioSource` et retire les composants excédentaires. |
| Pointeurs et déclencheurs actifs | 256 sur l’avatar local, 64 sur les avatars distants | Le plus ancien élément enregistré sur l’avatar est désenregistré pour libérer une place. Voir [Pointeurs et déclencheurs](#pointers-and-triggers). |
| Caméras | Target Texture obligatoire | Toute caméra sans texture cible est retirée. Sa profondeur est bornée entre 1 et 99. |
| `RectTransform` | Interdit | Le GameObject entier est supprimé, enfants compris, car le filtre détruit le GameObject pour retirer un Transform interdit. |
| Calques | Imposés par le jeu | Tous les objets passent au calque 8 (PlayerLocal) sur l’avatar local et au calque 10 (PlayerNetwork) sur les avatars distants. |
| Tags | Réinitialisés | Chaque GameObject reçoit le tag `Untagged`. |
| Tri des renderers | Calque de tri par défaut, ordre de 1 au maximum | Le jeu réinitialise `sortingLayerID` et plafonne `sortingOrder` à 1. |
| Colliders hors déclencheurs | Sous l’os des hanches de l’avatar local | Les colliders qui ne respectent pas ce critère sont retirés. Ceux qui restent reçoivent un `Rigidbody` cinématique s’ils n’en ont pas. Les colliders de déclenchement de l’avatar local échappent à cette règle. |
| Collisions des particules | Aucune collision avec le calque 2 (Ignore Raycast) | Le calque est exclu de `collidesWith` et `colliderForce` est plafonné à 1 000 000. |
| Démarrage des scripts | 30 secondes | Dans la version avec scripts, les scripts Lua et WASM de l’avatar doivent terminer leur initialisation en 30 secondes. Passé ce délai, le chargement de l’avatar échoue sur ce client et le journal indique `Async tasks of ... did not finish in 30 seconds`. Le joueur qui observe l’avatar voit alors la silhouette de secours sous forme d’hologramme rouge, avec l’état Failed to load sur l’étiquette de nom. Si l’échec survient sur le client du porteur, ce dernier porte lui-même cette silhouette rouge. Une exception pendant l’initialisation d’un script Lua empêche également le chargement de l’avatar. Une erreur d’initialisation WASM est simplement consignée dans le journal et l’avatar se charge avec ses scripts WASM à l’arrêt. |
| Paramètres synchronisés | 3200 bits | Les paramètres qui dépassent le budget restent locaux, sans avertissement. Voir [Synchronisation AAS](/avatars/aas-bookkeeping/). |

Les composants réservés à l’avatar local, comme [FPR Exclusion](/cck/components/fpr-exclusion) et [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), sont retirés des copies visibles par les autres joueurs.

## Props [#props]

| Limite | Valeur | Conséquence d’un dépassement |
|-------|-------|----------------------|
| Sources audio | 100 par prop | Les composants `AudioSource` excédentaires sont retirés. |
| Filtres audio | 100 par prop | Même méthode de comptage que pour les avatars. |
| Lecteurs vidéo | 1 par prop | Le jeu conserve uniquement le premier composant [CVR Video Player](/cck/components/cvr-video-player). |
| Pointeurs et déclencheurs actifs | 64 par prop | Le plus ancien élément enregistré sur le prop est désenregistré. |
| Canvas | World Space uniquement | Un `Canvas` en mode Screen Space Overlay ou Screen Space Camera est supprimé avec son GameObject et les enfants de celui-ci. |
| Caméras | Target Texture obligatoire | Toute caméra sans texture cible est retirée. Sa profondeur est bornée entre 1 et 99. |
| Calques | 0, 1, 2, 4, 5, 6, 7, 11 et 12 | Les objets des autres calques passent au calque 0 (Default). |
| Tags | Réinitialisés | Chaque GameObject reçoit le tag `Untagged`. |
| Tri des renderers | Calque de tri par défaut, ordre de 1 au maximum | Même traitement que pour les avatars. |
| Racines de contenu imbriquées | Interdites | Le composant [CVR Spawnable](/cck/components/cvr-spawnable) racine représente le prop lui-même. Tout autre `CVRSpawnable` ou `CVRAvatar` à l’intérieur du prop est retiré. |
| [CVR Interactable](/cck/components/cvr-interactable) | Déclencheurs propres aux props | Les déclencheurs qui ne figurent pas dans la liste autorisée pour les props sont retirés, toutes les actions passent à Local Not Networked et les opérations Spawn Object sont supprimées. |
| Scripts Lua locaux uniquement | Joueur qui a fait apparaître le prop uniquement | Un composant [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) dont l’option Local Only est activée est retiré sur les clients de tous les autres joueurs. |
| Collisions des particules | Même règle que pour les avatars | Le calque 2 est exclu des collisions et `colliderForce` est plafonné à 1 000 000. |
| Démarrage des scripts | 30 secondes | Même règle que pour les avatars, vérifiée sur chaque client. Si le chargement échoue sur le client du joueur qui a fait apparaître le prop, l’affichage tête haute indique Prop Failed to Load avec le motif Async Error et le prop est supprimé pour tous. Sur le client d’un autre joueur, le prop n’apparaît tout simplement pas et aucun joueur ne reçoit de message. La liste des props du menu rapide le signale par `Prop failed to load` lorsqu’elle est configurée pour afficher tous les props connus, y compris ceux qui ne sont pas apparus. |
| Valeurs synchronisées et synchronisations secondaires | 160 octets, au plus 160 entrées dans chaque liste | Le jeu compte d’abord les valeurs synchronisées, puis les synchronisations secondaires. Dès qu’une entrée ne tient plus dans le budget, ni cette entrée ni les suivantes ne sont synchronisées et le journal indique `<prop name> is over the sync limit, only the first <n> of its <total> sync values will sync` (ou le message correspondant aux synchronisations secondaires). Une liste de plus de 160 entrées est entièrement ignorée. Voir [CVR Spawnable](/cck/components/cvr-spawnable). |

Les calques autorisés sont Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) et CameraOnly (12).

## Mondes [#worlds]

| Limite | Valeur | Conséquence d’un dépassement |
|-------|-------|----------------------|
| Sources audio, filtres et lecteurs vidéo | Aucun plafond | Aucun nombre maximal n’est fixé pour ces composants dans les mondes. |
| Pointeurs et déclencheurs actifs | Places restantes sur 4096 | Les mondes n’ont pas de plafond propre et partagent le total de la scène avec tous les avatars et les props. |
| Calques réservés | 9, 13, 14 et 15 | Les objets des calques PlayerClone (9), des deux calques CVR réservés (13, 14) ou du calque UIInternal (15) passent au calque 0. Les prefabs d’arbres d’un `Terrain` subissent le même traitement. |
| Tags | Réinitialisés | Chaque GameObject reçoit le tag `Untagged`. |
| Caméras | Profondeur de 1 à 99 | La profondeur est bornée. Une caméra sans Target Texture est conservée, mais désactivée. |
| `CVRWorld` | Exactement un, obligatoire | Si la scène ne contient aucun composant [CVR World](/cck/components/cvr-world), le chargement échoue et le journal indique `The world scene has no CVRWorld!`. |
| [Game Instance Controller](/cck/components/game-instance-controller) | 5 par monde, 16 équipes chacun | Un contrôleur de plus de 16 équipes est retiré au chargement du monde. Une fois cinq contrôleurs enregistrés, le jeu ignore les suivants et consigne `Ignoring game instance controller <id>, the world already has 5`. |
| Biais de LOD | 2 pour un champ de vision de 60 degrés | À chaque chargement de monde, le jeu fixe cette valeur à `2 * tan(fov / 2) / tan(30)` en fonction du champ de vision de la caméra active. |
| Taille au téléchargement et après décompression | Aucune limite | Les limites de taille définies par les joueurs s’appliquent uniquement aux avatars et aux props. |

## Sons ponctuels [#one-shot-sounds]

Les composants [CVR Particle Sound](/cck/components/cvr-particle-sound) et [Gun Controller](/cck/components/gun-controller) jouent leurs clips sous forme de sons ponctuels. Le jeu limite le nombre de ces sons qui peuvent être joués simultanément pour l’ensemble du contenu chargé, par catégorie.

| Catégorie | Sons simultanés |
|----------|----------------|
| Avatars | 10 |
| Props | 25 |
| Mondes | 50 |

Lorsqu’une catégorie atteint son plafond, le jeu cherche dans cette catégorie un autre avatar, prop ou monde qui occupe plus de places que le demandeur n’en occuperait après l’ajout du nouveau son. S’il en trouve un, il arrête le son le plus ancien du contenu qui occupe le plus de places et joue le nouveau son. Sinon, le nouveau son est ignoré. Un son compte déjà dans le total pendant le délai de propagation du son. Sa place est libérée dès que la lecture s’arrête ou que le temps écoulé depuis le début de lecture prévu atteint la durée du clip divisée par la valeur absolue de son facteur de hauteur (ramenée à 0,1 si elle est inférieure), augmentée d’une seconde, selon ce qui survient en premier. La destruction du composant de son de particules ou de l’arme qui a lancé un son arrête ce dernier.

Un avatar ne peut donc pas monopoliser toutes les places au détriment des autres, mais chaque client joue au maximum 10 sons ponctuels d’avatars à la fois, tous avatars chargés confondus. Privilégiez les clips courts et évitez d’en déclencher beaucoup simultanément, sous peine de voir certains sons interrompus ou ignorés.

## Pointeurs et déclencheurs [#pointers-and-triggers]

Le composant [CVR Pointer](/cck/components/cvr-pointer) et les composants de déclenchement n’utilisent plus les colliders de Unity. Le jeu suit les pointeurs et déclencheurs activés dans son propre système de contacts, dont la capacité est fixe.

| Limite | Valeur | Conséquence d’un dépassement |
|-------|-------|----------------------|
| Contacts dans la scène | 4096 | Une fois le plafond de la scène atteint, les pointeurs et déclencheurs nouvellement activés ne sont plus enregistrés. |
| Avatar local | 256 | À l’activation d’un contact supplémentaire, le jeu désenregistre le plus ancien contact enregistré sur cet avatar. |
| Avatars distants | 64 chacun | Même règle de désenregistrement. |
| Chaque prop | 64 | Même règle de désenregistrement. |
| Monde | Aucun plafond propre | Seul le total de 4096 s’applique. |
| Pointeurs ajoutés aux joueurs par le jeu | Hors quota par avatar | Les pointeurs automatiques Head, Hand, Finger, Foot, Torso et Mouth appartiennent au joueur. Ils comptent dans le total de 4096, mais pas dans les quotas de 256 ou 64 par avatar. |
| Types par déclencheur | 16 | Seules les 16 premières entrées des types autorisés du déclencheur sont utilisées. Si une liste de pointeurs autorisés est définie, elle remplace les types et est elle aussi limitée aux 16 premières entrées. |
| Pointeurs à particules | 2 contacts chacun | Un pointeur sur un composant Particle System peut toucher les déclencheurs avec deux particules au maximum à la fois. Pour chaque événement de déclenchement Enter du système de particules, il sélectionne au plus deux particules, place une sphère à la position de chacune, dimensionnée selon sa taille multipliée par le paramètre Radius Scale du module Trigger, et maintient cette sphère active pendant 10 images. |
| Chevauchements vérifiés | 512 par image | Le jeu vérifie au maximum 512 chevauchements entre pointeurs et déclencheurs par image dans l’ensemble de la scène. Les chevauchements déjà en cours conservent leur place. Les nouveaux chevauchements qui dépassent le plafond ne sont pas détectés pendant cette image. |

Seuls les contacts activés sont comptabilisés. Un pointeur désenregistré ne peut être enregistré à nouveau qu’après désactivation puis réactivation de son GameObject ou de son composant. La comparaison des tags se fait en minuscules, de sorte que `Hand` et `hand` correspondent.

## Rendu et textures [#rendering-and-textures]

| Paramètre | Valeur | Effet |
|---------|-------|--------|
| Poids de déformation | 4 os par sommet | Les deux niveaux de qualité fournis par le jeu (Low PC et High PC) utilisent quatre poids par sommet. Les poids au-delà du quatrième sont ignorés. |
| Streaming des mipmaps | Activé par défaut | Le budget de textures correspond à 80 % de la mémoire de la carte graphique en Mo. Si ce budget est inférieur à 2048 Mo, le streaming est désactivé. Les joueurs peuvent le désactiver dans les paramètres expérimentaux. |
| Réduction des niveaux mip | 2 au maximum | Les paramètres de qualité du jeu permettent au système de streaming de réduire la résolution d’une texture de deux niveaux mip au maximum. |
| File de rendu des étiquettes de nom | 3010 | Le texte des étiquettes de nom, les plaques d’indicateurs et les bulles de discussion sont rendus dans la file 3010. Un matériau dont la file de rendu est supérieure est rendu après eux et peut les masquer. |
| Profondeur de caméra | 1 à 99 | S’applique aux caméras de tous les types de contenu. |

Le streaming des mipmaps concerne uniquement les textures importées avec l’option Streaming Mipmaps activée. Les poids de déformation et la réduction des niveaux mip relèvent des paramètres de qualité du jeu et sont indépendants des scripts.

## Mise à l’échelle des joueurs et limites du monde [#player-scaling-and-world-bounds]

| Limite | Valeur | Conséquence d’un dépassement |
|-------|-------|----------------------|
| Hauteur de l’avatar définie par son porteur | De 0,2 m à 5 m | La mise à l’échelle par geste ou depuis le menu est bornée à cet intervalle. |
| Hauteur de l’avatar définie par toute autre source | De 0,01 m à 10 000 m | Les hauteurs définies via OSC et par le jeu lui-même sont bornées à cet intervalle. |
| Distance à l’origine du monde | 50 000 m | Le jeu refuse toute téléportation ou tout déplacement qui aboutirait au-delà de cette distance. Une tentative de s’asseoir sur un siège situé au-delà reste sans effet, et tout joueur qui se retrouve au-delà de cette distance réapparaît. |

La hauteur de réapparition fait l’objet d’une vérification distincte, décrite dans [CVR World](/cck/components/cvr-world).

## Limites définies par les joueurs [#limits-viewers-set]

Le retrait de certains éléments dépend du joueur qui observe le contenu. Les paramètres de son filtre de contenu déterminent, séparément pour ses amis et pour les autres joueurs, si certaines catégories sont retirées des avatars et des props, comme l’audio, les filtres audio, l’audio longue portée, les particules, les caméras, les lumières, les colliders, les os dynamiques, les scripts ou les shaders personnalisés. La page [Composants autorisés](/cck/allowed-components) indique à quelle catégorie appartient chaque composant. La catégorie de l’audio longue portée ne retire aucun composant. Elle fait passer l’audio des avatars et des props en courte portée, comme indiqué dans [Filtrage du contenu](/cck/content-filtering#audio).

Chaque joueur dispose aussi de deux limites de taille, réglables séparément pour les avatars et les props : la taille au téléchargement, de 200 Mo par défaut, et la taille après décompression, de 500 Mo par défaut. La taille au téléchargement correspond à la taille du fichier. La taille après décompression est la valeur que les serveurs de ChilloutVR renvoient pour le contenu envoyé et que les notes de version de la 2026.6.0 décrivent comme une estimation de la mémoire utilisée. Le jeu vérifie d’abord la taille au téléchargement. Un contenu envoyé pour lequel aucune taille après décompression n’est renseignée passe toujours la seconde vérification. Une limite réglée sur 0 équivaut à une absence de limite. Les joueurs qui avaient défini une taille maximale dans l’ancien paramètre unique (Max Avatar Size ou Max Prop Size) conservent cette valeur comme limite de taille au téléchargement. Pour les autres joueurs, cette limite est initialement de 200 Mo. La limite de taille après décompression est initialement de 500 Mo pour tous.

Certains contenus échappent à ces limites. Les limites d’un joueur ne sont jamais appliquées à son propre avatar, y compris aux avatars Build & Test, ni aux avatars ou props dont il force l’affichage via la modération personnelle. Aucune limite de taille ne s’applique aux mondes.

Si un avatar dépasse l’une des limites définies par un autre joueur, le client de ce dernier ne le télécharge pas. Ce joueur voit son [Lookalike](/avatars/lookalikes) si l’avatar en possède un et que le joueur autorise l’affichage des Lookalikes pour le porteur, ou à défaut la silhouette de secours. L’étiquette de nom du porteur affiche l’état Download size ou Decompressed size. Pour déterminer quelle limite a bloqué un avatar, recherchez `Blocked download for <avatar id> - MaxDownloadSize` (ou `MaxDecompressedSize`) dans le journal du joueur concerné.

Un prop qui dépasse une limite n’apparaît pas sur le client du joueur concerné. La liste des props de son menu rapide indique `Prop was filtered: Blocked by Download Size` (ou `Blocked by Decompressed Size`) lorsqu’elle affiche tous les props connus, y compris ceux qui ne sont pas apparus. Les props d’un joueur sont soumis à ses propres limites tant que le filtrage de ses propres props est activé (`PlayerLocalPropFiltering`, activé par défaut). La demande d’apparition du prop contient alors les limites définies par ce joueur. Si le prop dépasse l’une d’elles, la demande est refusée et l’affichage tête haute indique Prop spawn refused accompagné de « Over your max download size » ou « Over your max decompressed size ». Si un prop du joueur parvient tout de même à son client alors qu’il dépasse une limite, il est retiré et l’affichage tête haute indique Your prop was removed avec le motif Blocked by Download Size ou Blocked by Decompressed Size. Lorsque le filtrage des propres props du joueur est désactivé, ses props échappent aux deux limites.

L’option expérimentale Advanced Safety (désactivée par défaut, et qui ne s’applique aux amis que si le joueur le demande) impose ses propres plafonds aux avatars et aux props. Les valeurs par défaut sont les suivantes.

| Limite Advanced Safety | Valeur par défaut |
|-----------------------|---------|
| Transform | 3000 |
| Profondeur de la hiérarchie | 50 |
| Sources audio | 128 |
| Rigidbody | 32 |
| Contraintes | 512 |
| Colliders | 256 |
| Animator | 64 |
| Lumières (hors Not Important) | 2 |
| Particules | 1 000 000 |
| Rubans de particules | 10 000 |
| Maillages | 100 |
| Polygones | 2 000 000 |
| Projector | 20 |

Lorsque Advanced Safety est activé, le jeu plafonne aussi les salves de particules à 10 000, les formes de collision des particules à 256, les polygones des particules à maillage à 100 000, les matériaux à 750 et les valeurs des joints à ressort à 512 000. Il conserve en priorité les composants des objets actifs les plus proches de la racine de la hiérarchie et retire les autres.

## Limites des anciennes notes de version [#limits-from-older-release-notes]

Certaines limites annoncées dans les versions précédentes ont disparu. Le plafond de 1000 renderers par avatar et par prop (2025r181) ne s’applique plus. Dans la version actuelle, les renderers sont uniquement limités par les plafonds facultatifs d’Advanced Safety décrits ci-dessus. La règle relative à RectMask2D sur les props (un par prop avec au plus 250 renderers sous celui-ci, depuis 2022r170) a également disparu. Le composant `RectMask2D` est désormais autorisé sur les props et dans les mondes. La limite de 256 pointeurs annoncée pour les avatars dans la version 2026r181 concerne uniquement l’avatar local. Les avatars distants disposent de 64 pointeurs chacun.

## Pages associées [#related]

La page [Composants autorisés](/cck/allowed-components) recense les composants acceptés par le jeu. La page [Filtrage du contenu](/cck/content-filtering) décrit les paramètres de filtrage des joueurs et [Limites WASM](/wasm/limits) précise les budgets des scripts.
