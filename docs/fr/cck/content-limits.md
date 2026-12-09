---
title: "Limites de contenu"
description: "Limites strictes imposées aux avatars, aux props et aux mondes par la version actuelle du jeu, avec leurs valeurs et les effets d’un dépassement."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "42c587c92313"
---

Avant d’afficher un avatar, un prop ou un monde, le jeu passe son contenu dans un filtre qui retire les composants interdits et applique des limites fixes. Ces limites varient selon le type de contenu et peuvent empêcher en jeu le fonctionnement d’une configuration valide dans l’éditeur.

Les valeurs ont été vérifiées sur la version stable 2026.4.0 (public, build 27217636) et la version avec scripts correspondante (public-scripting, build 27217775). La page [Composants autorisés](/cck/allowed-components) recense les composants que chaque type de contenu peut utiliser.

## Application des limites par le filtre [#how-the-filter-applies-limits]

Le filtre (`ABI_RC.Core.Util.ContentFiltering.ContentFilter`) parcourt les composants sous la racine du contenu dans l’ordre de `GetComponentsInChildren` de Unity, y compris les objets inactifs. Un composant qui échoue à une vérification est détruit, ainsi que tous les composants du même GameObject qui le déclarent comme dépendance via `[RequireComponent]`. Lorsqu’une limite de nombre est atteinte, le filtre conserve les premiers composants rencontrés et retire les suivants. Une source sur un enfant profond ou tardif est donc retirée avant les autres.

Les avatars et les props sont filtrés deux fois, d’abord lors de la préparation du prefab du bundle, puis pour chaque copie créée. Pour un monde, les deux passes ont lieu au chargement de la scène. Le traitement propre à chaque copie, qui comprend la création d’instances de matériaux et les limites de nombre, est réparti sur plusieurs images avec un budget de 3 ms par image partagé entre tous les chargements en cours. Si la journalisation détaillée expérimentale du filtre est activée, le jeu consigne chaque composant détruit et le motif de sa suppression. Activez-la pour déterminer rapidement pourquoi un élément manque en jeu.

## Avatars [#avatars]

| Limite | Valeur | Effet |
|-------|-------|----------------------|
| Sources audio | 100 par avatar | Le 101ᵉ composant `AudioSource` et les suivants sont retirés. |
| Filtres audio | 100 par avatar | Compte les six composants de filtrage audio de Unity et `SteamAudioSource`. Les composants excédentaires sont retirés. |
| Pointeurs et déclencheurs actifs | 256 sur l’avatar local, 64 sur les avatars distants | Le plus ancien élément enregistré sur cet avatar est retiré pour libérer une place. Voir [Pointeurs et déclencheurs](#pointers-and-triggers). |
| Caméras | Target Texture obligatoire | Une caméra sans texture cible est supprimée. La profondeur est bornée de 1 à 99. |
| `RectTransform` | Interdit | Le filtre supprime tout le GameObject, enfants compris, lorsqu’il retire un Transform interdit. |
| Couches | Fixées par le jeu | Tous les objets passent à la couche 8 (PlayerLocal) sur l’avatar local et à la couche 10 (PlayerNetwork) sur les avatars distants. |
| Tags | Réinitialisés | Tous les GameObject passent à `Untagged`. |
| Ordre de rendu | Couche de tri par défaut et ordre de 1 au maximum | Le jeu réinitialise `sortingLayerID` et plafonne `sortingOrder` à 1. |
| Colliders hors déclencheurs | Sous l’os des hanches de l’avatar local | Les colliders qui ne répondent pas à ce critère sont retirés. Les colliders conservés reçoivent un `Rigidbody` cinématique s’ils n’en ont pas. Cette règle ne touche pas les colliders de déclenchement de l’avatar local. |
| Collision des particules | Aucune collision avec la couche 2 (Ignore Raycast) | La couche est retirée de `collidesWith` et `colliderForce` est plafonné à 1 000 000. |
| Démarrage des scripts | 30 secondes | Sur la version avec scripts, les scripts Lua de l’avatar doivent terminer leur démarrage dans le délai `ContentLoadMeta.TaskTimeoutSeconds`. Sinon, le chargement échoue avec « Async Error ». |

Les composants réservés à l’avatar local, par exemple [FPR Exclusion](/cck/components/fpr-exclusion) et [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), sont retirés des copies que voient les autres joueurs.

## Props [#props]

| Limite | Valeur | Effet |
|-------|-------|----------------------|
| Sources audio | 100 par prop | Les composants `AudioSource` suivants sont retirés. |
| Filtres audio | 100 par prop | Même comptage que pour les avatars. |
| Lecteurs vidéo | 1 par prop | Seul le premier [CVR Video Player](/cck/components/cvr-video-player) est conservé. |
| Pointeurs et déclencheurs actifs | 64 par prop | Le plus ancien élément enregistré sur le prop est retiré. |
| Canvas | World Space uniquement | Un `Canvas` en mode Screen Space Overlay ou Screen Space Camera est supprimé avec son GameObject et ses enfants. |
| Caméras | Target Texture obligatoire | Une caméra sans texture cible est supprimée. La profondeur est bornée de 1 à 99. |
| Couches | 0, 1, 2, 4, 5, 6, 7, 11 et 12 | Toute autre couche est remplacée par 0 (Default). |
| Tags | Réinitialisés | Tous les GameObject passent à `Untagged`. |
| Ordre de rendu | Couche de tri par défaut et ordre de 1 au maximum | Même traitement que pour les avatars. |
| Racines de contenu imbriquées | Interdites | Le [CVR Spawnable](/cck/components/cvr-spawnable) racine représente le prop lui-même. Tout autre `CVRSpawnable` et tout `CVRAvatar` qui se trouve dans le prop sont retirés. |
| [CVR Interactable](/cck/components/cvr-interactable) | Déclencheurs de prop uniquement | Les déclencheurs absents de la liste des props sont retirés, toutes les actions passent à Local Not Networked et les opérations Spawn Object sont supprimées. |
| Scripts Lua locaux uniquement | Joueur à l’origine du prop uniquement | Le jeu retire tout `CVRLuaClientBehaviour` réglé sur Local Only pour les autres joueurs. |
| Collision des particules | Même règle que pour les avatars | La couche 2 est retirée et `colliderForce` est plafonné à 1 000 000. |
| Démarrage des scripts | 30 secondes | Comme pour les avatars, le chargement échoue avec « Async Error ». |

Les couches autorisées sont Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) et CameraOnly (12).

## Mondes [#worlds]

| Limite | Valeur | Effet |
|-------|-------|----------------------|
| Sources audio, filtres et lecteurs vidéo | Aucune limite | Le profil des mondes ne fixe aucun nombre maximal. |
| Pointeurs et déclencheurs actifs | Places disponibles sur 4096 | Les mondes n’ont pas de limite propre et partagent le total de la scène avec les avatars et les props. |
| Couches réservées | 9, 13, 14 et 15 | Les objets sur PlayerClone (9), les deux couches CVR réservées (13 et 14) ou UIInternal (15) passent à la couche 0. Les prefabs d’arbres d’un `Terrain` suivent la même règle. |
| Tags | Réinitialisés | Tous les GameObject passent à `Untagged`. |
| Caméras | Profondeur de 1 à 99 | La profondeur est bornée. Une caméra sans Target Texture est conservée, mais désactivée. |
| `CVRWorld` | Exactement un, obligatoire | Le chargement échoue si la scène ne contient aucun [CVR World](/cck/components/cvr-world). |
| Biais de LOD | 2 pour un champ de vision de 60 degrés | Fixé à `2 * tan(fov / 2) / tan(30)` à chaque chargement de monde, en fonction du champ de vision de la caméra active. |

## Pointeurs et déclencheurs [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) et les composants de déclenchement n’utilisent plus les colliders Unity. Chacun devient un émetteur ou un récepteur de contact dans `NAK.Contacts.ContactManager`, dont les capacités sont fixées par `NAK.Contacts.ContactLimits`.

| Limite | Valeur | Effet |
|-------|-------|----------------------|
| Contacts dans la scène | 4096 | Une fois la scène pleine, le jeu n’enregistre plus les pointeurs et déclencheurs qui viennent d’être activés. |
| Avatar local | 256 | À l’activation d’un contact supplémentaire, le jeu retire le contact le plus ancien enregistré sur l’avatar. |
| Avatars distants | 64 chacun | Même règle de retrait. |
| Chaque prop | 64 | Même règle de retrait. |
| Monde | Pas de limite propre | Seul le total de 4096 s’applique. |
| Pointeurs ajoutés aux joueurs par le jeu | Hors quota par avatar | Les pointeurs automatiques Head, Hand, Finger, Foot, Torso et Mouth appartiennent au joueur. Ils ne comptent donc pas dans les limites de 256 ou 64 par avatar, mais comptent dans le total de 4096. |
| Types par déclencheur | 16 | Seules les 16 premières entrées des types autorisés sont utilisées. Si le déclencheur dispose d’une liste de pointeurs autorisés, elle remplace les types et est tronquée de la même façon. |
| Pointeurs à particules | 2 contacts chacun | Un pointeur sur un Particle System utilise deux émetteurs sphériques réutilisables. Il prend au plus 2 particules entrantes par événement de déclenchement et chaque émetteur reste actif pendant 10 images. |
| Nouvelles paires en collision | 512 par image | Les paires au-delà de 512 ne sont pas relevées à cette image. |

Seuls les contacts activés sont comptabilisés. Un pointeur écarté reste désenregistré jusqu’à ce que son GameObject ou son composant soit désactivé puis réactivé. Les tags sont comparés en minuscules, de sorte que `Hand` et `hand` correspondent.

## Rendu et textures [#rendering-and-textures]

| Réglage | Valeur | Effet |
|---------|-------|--------|
| Poids de skinning | 4 os par sommet | Les deux niveaux de qualité du jeu, Low PC et High PC, utilisent quatre poids. Les poids à partir du cinquième sont ignorés. |
| Streaming des mipmaps | Activé par défaut | Le budget de textures correspond à 80 % de la mémoire de la carte graphique en Mo. Si ce budget est inférieur à 2048 Mo, le streaming est désactivé. Les joueurs peuvent le désactiver dans les réglages expérimentaux. |
| Réduction des niveaux de mipmap | 2 au maximum | Les paramètres de qualité permettent de réduire la résolution d’une texture d’au plus deux niveaux de mipmap. |
| File de rendu des étiquettes de nom | 3010 | Le texte des étiquettes de nom, les indicateurs et les bulles de discussion sont dessinés dans la file 3010. Un matériau dans une file supérieure est rendu après et peut les masquer. |
| Profondeur de caméra | 1 à 99 | S’applique à tous les types de contenu. |

Le streaming concerne uniquement les textures importées avec Streaming Mipmaps activé. Les poids de skinning et la réduction des niveaux de mipmap proviennent des réglages de qualité du jeu et sont indépendants des scripts.

## Échelle des joueurs et limites du monde [#player-scaling-and-world-bounds]

| Limite | Valeur | Effet |
|-------|-------|----------------------|
| Hauteur d’avatar définie par le joueur | De 0,2 m à 5 m | La mise à l’échelle par geste ou par menu est bornée par `UniversalScaling.UserMinHeight` et `UserMaxHeight`. |
| Hauteur d’avatar provenant d’une autre source | De 0,01 m à 10 000 m | `AbsoluteMinHeight` et `AbsoluteMaxHeight` bornent les hauteurs définies par OSC et par le jeu lui-même. |
| Distance à l’origine du monde | 50 000 m | `CVRTools.MaxWorldBounds`. Le jeu refuse une téléportation ou un déplacement qui aboutirait au-delà de cette limite. Un joueur qui s’assoit au-delà de cette limite ou s’y retrouve réapparaît. |

La hauteur de réapparition fait l’objet d’une vérification distincte, décrite dans [CVR World](/cck/components/cvr-world).

## Limites définies par les joueurs [#limits-viewers-set]

Le retrait de certains composants dépend du joueur qui observe le contenu. Les réglages de son filtre déterminent séparément pour ses amis et pour les autres joueurs quelles catégories retirer des avatars et des props, notamment les sources et filtres audio, l’audio longue portée, les particules, les caméras, les lumières, les colliders, Dynamic Bones, les scripts et les shaders personnalisés. La page [Composants autorisés](/cck/allowed-components) indique la catégorie de chaque composant. Les sources audio dont le Spatial Blend est inférieur à 1 relèvent de l’audio longue portée.

Le joueur peut aussi définir une taille maximale de téléchargement. Cette limite est désactivée par défaut (0) et concerne uniquement les avatars distants. Au-delà de la taille maximale, l’avatar apparaît comme « Blocked by Max Size ».

L’option expérimentale Advanced Safety ajoute ses propres plafonds aux avatars et aux props. Elle est désactivée par défaut et épargne les amis sauf si le joueur choisit de les inclure. Les valeurs par défaut sont les suivantes.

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
| Meshes | 100 |
| Polygones | 2 000 000 |
| Projector | 20 |

Avec Advanced Safety activé, le jeu plafonne aussi les rafales de particules à 10 000, les formes de collision des particules à 256, les polygones de particules de type mesh à 100 000, les matériaux à 750 et les valeurs des joints à ressort à 512 000. Il conserve en priorité les composants des objets actifs peu profonds dans la hiérarchie et retire les autres.

## Limites des anciennes notes de version [#limits-from-older-release-notes]

Certaines limites annoncées dans des versions précédentes ne figurent pas dans la version actuelle. Le plafond de 1000 renderers par avatar et par prop (2025r181) a disparu. Le chargement et le filtrage ne comptent plus les renderers. La règle des RectMask2D pour les props (un par prop avec au plus 250 renderers sous celui-ci, depuis 2022r170) a aussi disparu. `RectMask2D` est autorisé sur les props et dans les mondes. La limite de 256 pointeurs annoncée pour les avatars en 2026r181 s’applique uniquement à l’avatar local, contre 64 pour chaque avatar distant.

## Pages associées [#related]

Ces limites relèvent de `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ABI_RC.Core.Util.ContentFiltering.ContentPermissions`, `ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`, `ABI_RC.Systems.ContentLoading.ContentLoadMeta`, `NAK.Contacts.ContactManager`, `NAK.Contacts.ContactLimits`, `ABI_RC.Systems.AvatarScaling.UniversalScaling` et `ABI_RC.Core.CVRTools` dans `Assembly-CSharp.dll`. La page [Composants autorisés](/cck/allowed-components) décrit les composants conservés et [Limites WASM](/wasm/limits) indique les budgets des scripts.
