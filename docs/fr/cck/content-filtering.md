---
title: "Filtrage du contenu"
description: "Les traitements que le jeu applique aux avatars, props et mondes au chargement : réglages des filtres et limites de taille, avatars bloqués, Lookalikes et silhouette de secours, traitement côté serveur, filtrage des shaders, gestion du contenu non-SPI et instanciation des matériaux."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "5a91f4b0a537"
---

Chaque avatar, prop et monde passe par le filtre de contenu du jeu avant d’intégrer la scène. Le jeu retire les composants interdits et ceux que le joueur a choisi de masquer, remplace les shaders si nécessaire et duplique certains matériaux pour chaque copie chargée. Le fonctionnement de ce filtre permet de comprendre pourquoi un élément visible dans l’éditeur disparaît en jeu et d’adapter le contenu pour que les autres joueurs le voient tel qu’il a été conçu.

## Déroulement du chargement du contenu [#what-happens-when-content-loads]

1. Si les serveurs de ChilloutVR traitent encore le contenu envoyé, le jeu attend la fin du traitement (voir [Traitement côté serveur](#server-processing)).
2. Avant de télécharger un avatar, le jeu vérifie si son affichage est autorisé pour le joueur, en tenant compte de la modération personnelle, des étiquettes de contenu, du réglage Show Avatars for et des limites de taille au téléchargement et après décompression. Si l’avatar est bloqué, le téléchargement n’a pas lieu. Le joueur voit à sa place le Lookalike du porteur ou la silhouette de secours, et le motif figure dans le statut de son étiquette de nom (voir [Contenu bloqué, Lookalikes et statut sur l’étiquette de nom](#blocked-content-lookalikes-and-the-nameplate-status)). L’avatar du joueur local est toujours téléchargé sans vérification de taille. Au chargement, le réglage du contenu pour adultes s’applique tout de même, ainsi que les filtres d’étiquettes si Filter Own Avatar est activé (voir [Contenu pour adultes et étiquettes de contenu](#mature-content-and-content-tags)). Si ces filtres le bloquent, le joueur local prend l’apparence de la silhouette de secours sous forme d’hologramme rouge.
3. Au chargement du bundle, le jeu vérifie si le contenu envoyé est marqué comme non-SPI. Cette indication ne modifie plus les avatars ni les props. Pour les mondes, elle détermine uniquement le recours au rendu multipasse manuel en VR (voir [Shaders sans prise en charge du rendu single pass instanced](#shaders-without-single-pass-instanced-support)). Le jeu n’applique plus les [correctifs pour le contenu ancien](#legacy-content-fixes) aux anciens bundles.
4. Une fois par bundle, le jeu retire tous les composants dont le type est interdit pour ce contenu (voir les listes dans [Composants autorisés](/cck/allowed-components)), désactive les appels Unity Event interdits, réinitialise le tag de chaque GameObject à `Untagged` et corrige les calques.
5. Le jeu prépare ensuite chaque copie qui apparaît en fonction du joueur qui la voit. Il applique ses filtres, vérifie les limites propres à chaque copie, place les avatars sur les calques des joueurs et duplique les matériaux si nécessaire. Lorsque de nombreux éléments se chargent simultanément, ces opérations sont réparties sur plusieurs images. Le contenu peut donc mettre un peu de temps à apparaître.
6. Si la préparation d’une copie échoue, l’avatar est retiré et les joueurs voient la silhouette de secours sous forme d’hologramme rouge, avec le statut Failed to load sur l’étiquette de nom du porteur. Si un seul composant pose problème, le jeu le retire et poursuit le chargement du reste.

Les mondes passent par les étapes 4 et 5 ensemble au chargement de la scène, puis pour chaque prefab instancié ultérieurement. Les réglages du filtre propres au joueur ne s’appliquent pas aux mondes. Aucun des réglages ci-dessous ne retire d’élément d’un monde.

## Réglages des filtres [#filter-settings]

Chaque joueur configure ses filtres dans l’onglet Content Filters du menu Settings, avec une liste pour les avatars et une pour les props. Certains réglages de collision des avatars se trouvent dans l’onglet Interactions. Chaque filtre propose trois choix.

| Choix | Signification |
|--------|---------|
| Hide (Disable pour les réglages de collision) | Éléments retirés pour tout le monde. |
| Friends | Éléments retirés sauf pour les avatars portés par des amis et les props qu’ils font apparaître. L’avatar et les props du joueur local suivent la règle des amis. |
| Show (Everyone pour les réglages de collision) | Éléments toujours conservés. |

Le tableau indique les éléments que chaque réglage retire et sa valeur par défaut. Une case vide dans la colonne des props indique que le réglage ne concerne pas les props.

| Réglage du menu | Éléments retirés | Valeur par défaut, avatars | Valeur par défaut, props |
|--------------|-----------|----------------|--------------|
| Loud Audio | Tous les composants `AudioSource` et [CVR Particle Sound](/cck/components/cvr-particle-sound), ainsi que tous les filtres audio, quel que soit le volume sonore | Show | Show |
| Audio Filters | Filtres audio de Unity (chorus, distorsion, écho, passe-haut, passe-bas, réverbération) et `SteamAudioSource` | Friends | Friends |
| Long Range Audio | Aucun élément retiré. Les composants `AudioSource` et [CVR Particle Sound](/cck/components/cvr-particle-sound) de l’avatar ou du prop passent en mode courte portée (voir [Audio](#audio)) | Show | Show |
| Particle Systems | `ParticleSystem`, son renderer et ses champs de force | Show | Show |
| Cameras | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light` et désactivation du module Lights des systèmes de particules | Show | Show |
| Collider/Trigger (dans Prop Animator Triggers Interaction pour les props) | Box Collider, Capsule Collider, Sphere Collider et Mesh Collider (ainsi que Wheel Collider sur les avatars) | Show | Show |
| Enable Colliders (onglet Interactions pour les avatars, Prop Physics Intercollision pour les props) | Sur les avatars, tous les colliders sauf les colliders de déclenchement de l’avatar local. Sur les props, les colliders solides. Les colliders de déclenchement et Wheel Collider restent présents mais n’interagissent plus avec le joueur local. | Everyone | Everyone |
| Enable Selfcollision (interrupteur dans l’onglet Interactions) | Colliders solides de l’avatar local lorsque l’option est désactivée | On | |
| Enable Particle Collision (onglet Interactions pour les avatars, Prop Physics Intercollision pour les props) | Collisions des particules avec le calque du joueur local | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone, ainsi que Bone Cloth et Bone Spring de Magica Cloth | Show | Show |
| Cloth Dynamics | Mesh Cloth de Magica Cloth | Show | Show |
| Dynamics Colliders | Colliders de Dynamic Bone et de Magica Cloth | Show | Show |
| Enable Movement Parent (onglet Interactions, réglage commun aux avatars et aux props) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Zones de vent de Unity et de Magica | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | Aucun composant retiré. Les shaders sont remplacés (voir ci-dessous). | Show | Show |
| Scripts | Les scripts Lua ne démarrent pas. Sur la branche avec scripts, les scripts WASM sont également retirés. | Friends | Friends |

Les infobulles du menu manquent parfois de précision. Loud Audio retire toutes les sources audio, même les plus discrètes, et Long Range Audio réduit la portée des sons en conservant les sources.

Sur la branche avec scripts (public-scripting), le filtre Scripts retire les scripts WASM des avatars et des props. Un joueur qui choisit de les masquer ne dispose donc d’aucune copie du script. Avec les réglages par défaut, les scripts fonctionnent pour le porteur de l’avatar ou le joueur qui a fait apparaître le prop, ainsi que pour leurs amis. Les mondes échappent à ce filtre et leurs scripts fonctionnent pour tout le monde.

Dans la liste des joueurs du menu rapide, Avatar Visibility propose Force Hide, Force Lookalike, Use Content Filter (par défaut) et Force Show. Prop Visibility propose Force Hide, Use Content Filter et Force Show. Lorsqu’un joueur sélectionne Force Show dans la modération personnelle (pour le porteur ou pour un avatar en particulier), les caméras, les lumières, les os dynamiques, les maillages dynamiques, les colliders de simulation et les scripts sont conservés même si le filtre les retirerait. Les filtres audio, de particules, de colliders et de shaders continuent de s’appliquer. Sur un prop, Force Show ne protège aucun de ces éléments du filtrage.

Filter Own Avatar, activé par défaut, applique ces filtres à l’avatar local selon la règle des amis. Lorsque cette option est désactivée, le jeu traite l’avatar local comme si Force Show avait été sélectionné. Tenez-en compte lors des essais, car l’apparence de l’avatar local dépend des réglages Friends du joueur.

Sur la branche `public` par défaut, les scripts Lua et WASM sont absents de la liste d’autorisation. Le jeu les retire donc de tous les avatars, props et mondes. Ils fonctionnent uniquement sur la branche avec scripts (public-scripting).

Sur les avatars, chaque collider conservé reçoit un `Rigidbody` cinématique sans gravité s’il n’en possède pas déjà un. Les colliders solides situés sous l’os des hanches de l’avatar local sont toujours retirés pour éviter qu’ils ne repoussent le joueur. Les particules des avatars et des props n’entrent jamais en collision avec le calque 2 (`Ignore Raycast`) et la force de collision est plafonnée à `1000000`.

Show Lookalikes for (Nobody, Friends ou Everyone, avec Everyone par défaut, enregistré sous `ContentFilterLookalikes`) ne retire aucun élément. Ce réglage détermine pour quels joueurs un Lookalike remplace un avatar masqué. Pour les autres, la silhouette de secours apparaît (voir [Lookalikes](/avatars/lookalikes)).

### Limites de taille [#size-limits]

Chaque joueur définit également deux limites de taille pour les avatars comme pour les props. La taille au téléchargement est limitée à `200` Mo par défaut (`ContentFilterMaxDownloadSize`, et `ContentFilterPropsMaxDownloadSize` pour les props), et la taille après décompression à `500` Mo par défaut (`ContentFilterMaxDecompressedSize` et `ContentFilterPropsMaxDecompressedSize`). Un Mo correspond ici à 1 048 576 octets. La taille au téléchargement correspond à la taille du fichier. La taille après décompression est la valeur communiquée par les serveurs de ChilloutVR pour le contenu envoyé. Les notes de version 2026.6.0 la décrivent comme une estimation de la mémoire occupée. Le jeu vérifie d’abord la taille au téléchargement. Une limite de `0` correspond à une taille illimitée, et un contenu dont la taille après décompression n’a pas été communiquée passe toujours cette vérification. Si le joueur avait fixé une limite dans l’ancien réglage unique de taille, cette valeur devient sa limite au téléchargement.

Aucune vérification de taille ne s’applique à l’avatar local, aux avatars Build & Test, aux avatars et props dont le joueur force l’affichage dans la modération personnelle, ni aux mondes. Les props du joueur local restent soumis à ses propres limites tant que leur filtrage est activé (`PlayerLocalPropFiltering`, activé par défaut). Si une limite est dépassée, le jeu refuse de faire apparaître le prop et affiche Prop spawn refused, « Over your max download size » ou « Over your max decompressed size ». Si un prop arrive malgré tout en dépassant une limite, il est retiré avec le message Your prop was removed.

## Limites appliquées au filtrage [#limits-applied-while-filtering]

Certains composants sont comptés pour chaque copie chargée. Au-delà des plafonds, les composants excédentaires sont retirés. Les avatars et les props sont limités à 100 sources audio et 100 filtres audio, et chaque prop à un lecteur vidéo. Les autres plafonds et les limites expérimentales d’Advanced Safety que le joueur peut activer figurent dans [Limites de contenu](/cck/content-limits).

## Audio [#audio]

Lors de la préparation de chaque copie, le jeu dirige chaque `AudioSource` vers le groupe du mixeur audio des avatars, des props ou des mondes et lui attribue une priorité initiale de 64 pour les mondes, 128 pour les avatars et 192 pour les props. Cette priorité est définie une seule fois au chargement et n’est plus réinitialisée par le jeu.

Les sources audio des avatars et des props sont toujours spatialisées par le système de spatialisation du jeu, quelle que soit la valeur de Spatial Blend. Le jeu fixe leur portée maximale à 40 m pour les sources des avatars, 80 m pour celles des props et 15 m pour les sources à courte portée. Une source passe en courte portée si le réglage Long Range Audio du joueur masque les sons à longue portée de cet avatar ou de ce prop. La source elle-même est conservée. Les sources des mondes conservent le réglage Spatialize choisi lors de leur configuration. Les sons du composant [CVR Particle Sound](/cck/components/cvr-particle-sound) suivent les mêmes règles selon le type de contenu auquel ils appartiennent.

## Contenu bloqué, Lookalikes et statut sur l’étiquette de nom [#blocked-content-lookalikes-and-the-nameplate-status]

Lorsqu’un avatar ne peut pas ou ne doit pas être chargé pour un joueur, le jeu n’affiche plus un avatar de remplacement sur lequel est inscrit le motif. Le joueur voit le [Lookalike](/avatars/lookalikes) du porteur ou la silhouette de secours intégrée au jeu, teintée aux couleurs du porteur. Le motif apparaît sur une ligne de statut de son étiquette de nom. Si le porteur utilise un avatar générique, un Lookalike humanoïde ou la silhouette de secours cède la place au modèle générique de remplacement du jeu.

Le Lookalike est utilisé uniquement lorsque tous les motifs de blocage figurent parmi les suivants : contenu incompatible, avatar Build & Test ou aperçu de Lookalike, l’une des deux limites de taille, réglage Show Avatars for, étiquettes Flashing Effects, Screen Effects ou Jumpscare, traitement côté serveur ou Force Lookalike. Si le créateur a indiqué que le Lookalike ne porte aucune des étiquettes de l’avatar, les blocages liés au contenu pour adultes et aux étiquettes Explicit, Suggestive, Violence, Gore et Horror autorisent aussi son affichage. Sauf pour Force Lookalike, le réglage Show Lookalikes for du joueur doit inclure le porteur. Un joueur qui force le masquage d’un avatar voit toujours la silhouette de secours. Si le chargement de sa copie échoue, il voit également cette silhouette, sous forme d’hologramme rouge.

Les anciens textes de l’avatar de remplacement correspondent aux statuts suivants sur l’étiquette de nom.

| Ancien texte sur l’avatar de remplacement | Statut sur l’étiquette de nom |
|---------------------------------|------------------|
| Not Logged In | Not logged in, sur l’étiquette de nom du joueur local dans la salle de connexion |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load, également en cas d’échec du traitement côté serveur ou si le client du porteur ne parvient pas à charger son avatar |
| Content Incompatible | Incompatible, également pour les avatars Build & Test et désormais les aperçus de Lookalike |
| Blocked by Max Size | Download size ou Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation, également en cas de masquage forcé |
| Avatar Blocked by Visibility | Visibility, selon le réglage Show Avatars for |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (nom des étiquettes) | Nom de l’étiquette, suivi de ` +` si plusieurs motifs s’appliquent |

Les nouveaux statuts renseignent sur l’avancement du chargement et la modération personnelle : Queued, Downloading N%, Loading, Waiting for wearer, Processing, Processing paused, Lookalike et Shown. La page [Lookalikes](/avatars/lookalikes#the-nameplate-status) explique la signification de chaque statut.

Si l’avatar local ne peut pas être chargé, le joueur porte lui-même la silhouette de secours sous forme d’hologramme rouge. Un Lookalike ou une silhouette de secours échappe au filtrage et à la préparation propres aux avatars. Son rendu utilise les mêmes calques de joueur : `PlayerLocal` (8) pour le joueur local et `PlayerNetwork` (10) pour les autres.

Les props n’ont pas de modèle de secours. Un prop bloqué n’apparaît tout simplement pas. Si le prop appartient au joueur local, l’affichage tête haute indique Your prop was removed avec le motif (« Prop Blocked by Self Moderation », « Blocked by Download Size », « Blocked by Decompressed Size » ou les noms des étiquettes). Les props du joueur local échappent au filtre de visibilité et les props générés par le système ne sont jamais bloqués.

## Contenu pour adultes et étiquettes de contenu [#mature-content-and-content-tags]

Les étiquettes proviennent des métadonnées définies lors de l’envoi du contenu : `Gore`, `Horror`, `Jumpscare`, `Explicit` (nudité), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` et `LongRangeAudio`. Le jeu effectue les vérifications dans l’ordre suivant.

1. Lorsqu’un avatar est réglé sur Force Lookalike dans la modération personnelle, pour le porteur ou pour cet avatar en particulier, le jeu affiche son Lookalike (ou la silhouette de secours s’il n’en possède pas) avant toute autre vérification, avec le statut Lookalike. Si l’avatar porte l’étiquette `Explicit` ou `Gore` et que le joueur n’a pas activé le contenu pour adultes, il est bloqué pour ce motif (statut Mature). Force Lookalike ne s’applique jamais à l’avatar local.
2. Un avatar ou un prop dont le masquage est forcé est bloqué. Le statut Self Moderation apparaît pour un avatar et le message Prop Blocked by Self Moderation pour un prop.
3. Les contenus portant l’étiquette `Explicit` ou `Gore` sont réservés aux adultes. Si le joueur n’a pas activé le contenu pour adultes (le compte doit avoir débloqué cette possibilité et l’avoir activée), le contenu est bloqué avec le statut Mature (Prop Blocked for Mature Content pour un prop), même si son affichage est forcé dans la modération personnelle.
4. À partir de cette étape, le contenu dont l’affichage est forcé est affiché.
5. Chacune des étiquettes `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` et `Jumpscare` bloque le contenu si le réglage correspondant dans Avatar Tag Blocking ou Prop Tag Blocking prévoit de le masquer pour le porteur ou le joueur qui a fait apparaître le prop. Explicit et Gore, Death, Cruelty sont réglés sur Hide par défaut, les autres sur Show.
6. Le réglage Show Avatars for ou Show Props for s’applique (statut Visibility). L’avatar et les props du joueur local échappent à ce filtre.
7. Les avatars et les props qui ont passé les vérifications précédentes sont soumis à la limite de taille au téléchargement, puis à celle de taille après décompression, à l’exception des contenus dont l’affichage est forcé et de l’avatar local.

Les étapes 5 et 6 peuvent s’appliquer simultanément. Le statut indique alors Visibility en premier, suivi de ` +`. Pour les avatars, les motifs suivants permettent tout de même d’afficher le Lookalike du porteur : Force Lookalike, Visibility, les limites de taille et les étiquettes Flashing Effects, Screen Effects et Jumpscare. Sauf pour Force Lookalike, il faut aussi que le réglage Show Lookalikes for du joueur inclue le porteur. En cas de blocage lié au contenu pour adultes ou aux autres étiquettes, le Lookalike s’affiche uniquement si le créateur a indiqué qu’il ne porte aucune des étiquettes de l’avatar. Un avatar dont le masquage est forcé donne toujours lieu à l’affichage de la silhouette de secours. La page [Lookalikes](/avatars/lookalikes#content-tags-and-filters) détaille ces règles.

Les étiquettes `LoudAudio` et `LongRangeAudio` ne bloquent jamais un avatar ou un prop entier. Les filtres audio du tableau ci-dessus agissent sur les composants, quelles que soient les étiquettes attribuées.

Sur les avatars, [Advanced Tagging](/cck/components/cvr-avatar) permet d’attribuer des étiquettes à des GameObject individuels. Les entrées ne sont prises en compte que si Enable Advanced Tagging (`enableAdvancedTagging`) est activé. Si l’option est désactivée, même une liste renseignée est ignorée lors de toutes les vérifications qui suivent. Lors de la préparation d’une copie, le jeu détruit chaque entrée portant une étiquette que le joueur filtre et active son `fallbackGameObject`. Les entrées portant `Explicit` ou `Gore` sont également retirées si le joueur a désactivé le contenu pour adultes, et dès le chargement du bundle si son compte n’a pas débloqué cette possibilité.

## Traitement côté serveur [#server-processing]

Les serveurs de ChilloutVR traitent les avatars, props et mondes envoyés. Si l’API indique qu’un contenu est encore en cours de traitement, le jeu attend la fin de l’opération avant de télécharger le fichier, sans limite de temps. D’après les notes de version 2026.6.0, ce traitement adapte les contenus à la version actuelle de Unity et corrige les shaders non-SPI pour qu’ils s’affichent en VR. Un bundle Build & Test est chargé depuis le disque local et ne fait jamais l’objet de ce traitement.

| Contenu | Pendant le traitement | Échec du traitement | Traitement suspendu |
|---------|-----------------------|-------------------|-------------------|
| Monde | L’indicateur de chargement affiche Server Processing World. | Alerte dans l’affichage tête haute : World unavailable, « Processing it failed, job <id> ». L’indicateur affiche Processing Failed. | Alerte dans l’affichage tête haute : World unavailable, « Processing is paused for maintenance ». L’indicateur affiche Processing Paused. |
| Avatar local | Le joueur porte la silhouette de secours et le statut de son étiquette de nom indique Processing. | Affichage tête haute : Avatar unavailable, « Processing it failed, job <id> ». Le joueur porte la silhouette de secours sous forme d’hologramme rouge. | Affichage tête haute : Avatar unavailable, « Processing is paused for maintenance ». Le joueur porte la silhouette de secours sous forme d’hologramme rouge. |
| Avatar d’un autre joueur | Son statut indique Processing et le joueur local voit son Lookalike ou la silhouette de secours. | Failed to load, silhouette de secours sous forme d’hologramme rouge | Processing paused, silhouette de secours |
| Prop dans une instance | Le prop reste en cours de chargement pour tous les joueurs et se charge à la fin du traitement. | Le joueur qui a fait apparaître le prop voit Your prop was removed, « Processing it failed, job <id> », et le prop est supprimé. | Le prop ne se charge pas. |
| Prop dont l’apparition est demandée hors ligne | Affichage tête haute : Prop is being processed, « It spawns once it's ready ». Le prop apparaît uniquement si le joueur se trouve encore dans le même monde. | Affichage tête haute : Cannot spawn prop, « Processing it failed, job <id> ». | Affichage tête haute : Cannot spawn prop, « Processing is paused for maintenance ». |

Si le jeu refuse de faire apparaître un prop, il peut aussi afficher Prop spawn refused accompagné de « Prop is being processed », « Processing it failed » ou « Processing is paused for maintenance ». Dans le journal, un échec de traitement d’un monde est signalé par `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>`, une suspension par `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes`, et un échec de traitement d’un prop par `Prop <prop id> (<instance id>) failed processing, job <id>`. Indiquez l’identifiant de l’opération lors du signalement d’un échec de traitement du contenu envoyé.

## Filtrage des shaders personnalisés [#custom-shader-filtering]

Lorsque Custom Shaders est réglé de manière à masquer les shaders d’un avatar ou d’un prop, le jeu crée une instance de chaque matériau de cette copie et recherche à nouveau son shader par son nom avec `Shader.Find`. Si un shader de ce nom est disponible, le matériau l’utilise. À défaut, il utilise le shader `Standard` de Unity. Cela concerne aussi les matériaux utilisés uniquement dans les animations de changement de matériau, ce qui empêche ces animations de rétablir le shader d’origine. L’aperçu de l’avatar dans les menus applique uniquement les filtres de particules et de shaders personnalisés.

Comme `Standard` conserve les valeurs des propriétés portant les mêmes noms, un matériau dont la texture principale est stockée dans `_MainTex` et la couleur dans `_Color` garde une apparence assez proche après le remplacement.

## Shaders sans prise en charge du rendu single pass instanced [#shaders-without-single-pass-instanced-support]

ChilloutVR utilise le rendu stéréoscopique single pass instanced (SPI) en VR. Les shaders prévus pour l’ancien mode de rendu stéréoscopique à double largeur peuvent ne s’afficher que dans un œil. L’API peut toujours signaler un contenu comme non-SPI, mais les pages de détails n’affichent plus d’avertissement à ce sujet. Le jeu ne remplace plus les shaders des avatars et des props non-SPI, quel que soit le monde. D’après les notes de version 2026.6.0, les serveurs de ChilloutVR corrigent désormais ces contenus pour qu’ils s’affichent en SPI.

Un monde que le jeu considère encore comme non-SPI utilise en VR le rendu multipasse manuel de secours. Chaque œil dispose de sa propre caméra et le mot-clé global du shader `CVR_NON_SPI_HACK` est activé. Le journal indique `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.` Le passage en VR dans un tel monde ne nécessite plus de confirmation. Le mode bureau n’est pas concerné. Testez donc les contenus anciens en VR.

## Correctifs pour le contenu ancien [#legacy-content-fixes]

La version actuelle du jeu ne répare plus les anciens bundles au chargement. Un `MeshCollider` dont le maillage n’est pas lisible est conservé tel quel. Le contenu signalé comme non-SPI garde ses shaders. L’herbe des terrains des mondes Unity 2019 ne retrouve plus le shader d’herbe animée du bundle. Les textes TextMeshPro des contenus compilés avant Unity 6 ne reçoivent plus `keepGammaVertexColors`. D’après les notes de version 2026.6.0, les serveurs de ChilloutVR corrigent désormais les contenus envoyés pour les adapter à la version actuelle de Unity (voir [Traitement côté serveur](#server-processing)). Dans les mondes compilés avant Unity 6, les shaders des matériaux TextMeshPro font toujours l’objet d’une nouvelle recherche par nom.

Unity doit pouvoir lire un maillage pour construire un Mesh Collider lorsque ses Cooking Options diffèrent des valeurs par défaut ou que son échelle n’est pas uniforme. Activez donc Read/Write pour ces maillages, car le jeu n’en crée plus de copie lisible.

## Instanciation des matériaux [#material-instancing]

Les avatars et les props ne reçoivent pas systématiquement une copie de chaque matériau. Lorsque Minimal Instancing est activé (Settings, Experimental, Content Filter, activé par défaut), une copie chargée reçoit sa propre instance uniquement des matériaux qui contiennent une texture de rendu. Tous les matériaux sont dupliqués lorsque le contenu possède un script Lua ou WASM, lorsque le filtre des shaders personnalisés remplace ses shaders ou lorsque le joueur désactive le réglage. Les autres matériaux restent partagés et proviennent du bundle utilisé par toutes les copies chargées de cet avatar ou de ce prop.

Les textures de rendu utilisées par les matériaux dupliqués, les cibles des caméras et les sorties des lecteurs vidéo sont également copiées. Le jeu actualise lui-même les Custom Render Texture en temps réel, à la place de Unity. Si un matériau est copié, le contrôleur d’animation l’est également pour que les animations de changement de matériau utilisent les copies. Les mondes ne disposent jamais de matériaux propres à chaque copie.

En pratique, toute modification d’un matériau partagé affecte toutes les copies présentes dans l’instance. Le composant [CVR Material Driver](/cck/components/cvr-material-driver) écrit dans le matériau partagé. Pour obtenir des apparences propres à chaque avatar, animez les propriétés du matériau sur le renderer. Unity applique alors les valeurs à chaque renderer sans modifier la ressource.

## Autres opérations systématiques du filtre [#other-things-the-filter-always-does]

| Contenu | Modification |
|----|--------|
| Tout contenu | Chaque tag de GameObject prend la valeur `Untagged`. Les appels UnityEvent sans cible, vers un type ou une méthode interdits pour ce type de contenu, ou vers des objets extérieurs au contenu sont désactivés. |
| Avatars et props | Les renderers reçoivent un calque de tri `0` et un ordre de tri d’au plus `1`. Chaque `Camera` sans texture cible est retirée et la profondeur des caméras est limitée aux valeurs de `1` à `99`. Toutes les sources audio sont spatialisées (voir [Audio](#audio)). |
| Mondes | Chaque `Camera` sans texture cible est désactivée. Les objets sur les calques réservés passent sur `Default` (voir [Calques](/cck/layers)). |
| Props | Les objets placés sur des calques interdits aux props passent sur `Default` (voir [Calques](/cck/layers)). |
| Avatars | Tous les objets passent sur le calque du joueur local ou distant. |

## Préparation du contenu au filtrage [#making-your-content-survive-the-filter]

| Élément utilisé | Réglage ou précaution |
|------------|---------|
| Audio | Restez sous les 100 sources et concevez des sons adaptés aux limites de portée du système de spatialisation (voir [Audio](#audio)), sans compter sur Spatial Blend pour les rendre audibles partout. Évitez de dépendre des filtres audio, que la plupart des joueurs n’autorisent que pour leurs amis. |
| Caméras et projecteurs | Attribuez une texture de rendu cible à chaque caméra et vérifiez que le contenu conserve une apparence correcte lorsque les caméras sont filtrées. |
| Shaders personnalisés | Renseignez `_MainTex` et `_Color` pour obtenir un résultat correct avec le shader de secours `Standard` et utilisez des shaders compatibles SPI. |
| Contenu envoyé depuis longtemps | Envoyez-le de nouveau avec une version récente du CCK. Le jeu ne corrige plus lui-même le contenu ancien au chargement. |
| Mesh Collider | Activez Read/Write pour les maillages utilisés par un Mesh Collider dont les Cooking Options diffèrent des valeurs par défaut ou dont l’échelle n’est pas uniforme. |
| Parties portant des étiquettes | Attribuez des étiquettes fidèles au contenu de l’avatar et ajoutez des entrées Advanced Tagging avec un `fallbackGameObject` pour remplacer les parties filtrées. |
| Colliders, tissus et lumières | Considérez-les comme facultatifs. Le joueur peut désactiver chacun de ces éléments. |
| Scripts | Prévoyez un contenu utilisable même lorsque ses scripts ne s’exécutent pas. Par défaut, les scripts Lua ne démarrent et les scripts WASM sur la branche avec scripts ne sont présents que pour le porteur ou le joueur qui a fait apparaître le prop, ainsi que pour leurs amis. La branche public retire entièrement les scripts Lua et WASM. |
| Taille du fichier | Gardez les avatars et les props sous les limites par défaut de 200 Mo au téléchargement et 500 Mo après décompression, voire moins pour les joueurs qui abaissent ces limites. |
| Apparence lorsque l’avatar est masqué | Vérifiez le [Lookalike](/avatars/lookalikes) de l’avatar, visible pour les joueurs qui le filtrent, le masquent ou ne l’ont pas encore chargé. |
| Tags des GameObject | Évitez d’en dépendre. Ils sont tous réinitialisés à `Untagged`. |
| UnityEvents | Appelez uniquement les cibles autorisées au sein du même contenu. |
| Matériaux partagés | Prévoyez que les modifications d’un matériau seront visibles sur toutes les copies, sauf si le matériau est instancié (voir ci-dessus). |

## Caméras dont le rendu cible une texture [#cameras-that-render-to-a-texture]

Dès qu’une caméra a produit un rendu dans une `targetTexture`, le jeu lie son comportement à celui de son GameObject. Lorsque ce GameObject est désactivé, la caméra est désactivée si elle était active. À la réactivation du GameObject, la caméra est réactivée même si un script ou une animation l’a désactivée entre-temps. Si le composant de la caméra est désactivé pendant que son GameObject est inactif, attendez-vous donc à ce que la caméra se rallume à la réactivation du GameObject.

## Pages associées [#related]

La page [Composants autorisés](/cck/allowed-components) indique les composants que chaque type de contenu peut conserver et comment voir ceux qui ont été retirés. La page [Limites de contenu](/cck/content-limits) recense les plafonds propres à chaque type de contenu, [Calques](/cck/layers) les règles des calques et [Lookalikes](/avatars/lookalikes) ce que les joueurs voient à la place d’un avatar masqué. Les fiches de la [référence des composants CCK](/cck/components/) indiquent la catégorie de filtrage de chaque composant.
