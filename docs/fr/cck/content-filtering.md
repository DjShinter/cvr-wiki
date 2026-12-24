---
title: "Filtrage du contenu"
description: "Traitement des avatars, des props et des mondes au chargement : réglages du filtre, blocage et avatar de remplacement, filtrage des shaders, compatibilité non-SPI et instances de matériaux."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

Tout avatar, prop ou monde passe par le filtre de contenu avant d’apparaître dans la scène. Le filtre retire les composants interdits et ceux que le joueur a choisi de désactiver, remplace certains shaders et peut créer des copies de matériaux pour chaque instance chargée. Ces opérations expliquent pourquoi un élément visible dans l’éditeur peut disparaître en jeu ou apparaître différemment chez d’autres joueurs.

## Étapes du chargement [#the-load-pipeline]

1. Avant de télécharger un avatar, le jeu vérifie les motifs de blocage liés au porteur (modération personnelle, tags de contenu et visibilité) et la taille maximale de téléchargement du joueur. Si aucun membre de l’instance n’afficherait l’avatar, le jeu ne le télécharge pas et attribue l’avatar de remplacement au porteur.
2. Le jeu monte le bundle et lit la version de compatibilité du contenu via l’API. L’en-tête du bundle indique s’il a été compilé avec Unity 2019. Ces deux informations déterminent les correctifs de compatibilité à appliquer (voir ci-dessous).
3. La **passe sur la source** s’exécute une fois par bundle sur le prefab. Elle retire les composants dont le type n’a pas de règle pour ce contenu (voir [Composants autorisés](/cck/allowed-components)), désactive les appels UnityEvent interdits, réinitialise le tag de chaque GameObject à `Untagged`, corrige les couches et prépare les meshes lisibles des colliders.
4. Chaque copie est instanciée à l’état inactif et passe par la **passe sur l’instance**. Celle-ci applique les réglages du filtre du joueur, vérifie les limites par copie, place les avatars sur les couches des joueurs et duplique les matériaux. Le travail est réparti dans le temps, avec un budget de 3 ms par image partagé par tous les chargements.
5. Si la passe sur l’instance lève une exception, l’avatar de remplacement affiche `Error`. Si l’exception est limitée au filtrage d’un composant, le jeu détruit ce composant et poursuit le chargement.

Pour les mondes, les deux passes sont exécutées ensemble sur la scène, puis sur chaque prefab instancié ultérieurement. Les réglages du filtre du joueur ne s’appliquent pas aux mondes.

## Réglages du filtre [#filter-settings]

Chaque joueur règle les filtres séparément pour les avatars et les props. Les trois valeurs de chaque filtre sont stockées sous forme d’entiers.

| Valeur | Signification |
|-------|---------|
| `0` | Retiré pour tout le monde. |
| `1` | Retiré sauf pour le contenu d’un ami, qu’il s’agisse de l’avatar porté ou d’un prop qu’il a fait apparaître. L’avatar et les props du joueur local suivent la règle des amis. |
| `2` | Jamais retiré. |

Le tableau indique les éléments retirés par chaque filtre, l’indicateur `Removable` correspondant dans la règle du composant et les valeurs par défaut. Sauf indication contraire, les clés sont `ContentFilter<Name>` pour les avatars et `ContentFilterProps<Name>` pour les props.

| Filtre (`Name`) | Indicateur `Removable` | Éléments retirés | Valeur par défaut, avatars | Valeur par défaut, props |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio` (1) et `AudioFilters` | `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound) et tous les filtres audio | 2 | 2 |
| `AudioFilters` | `AudioFilters` (2) | Filtres audio de Unity (chorus, distorsion, écho, passe-haut, passe-bas, réverbération) et `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio` (4) | Tout `AudioSource` dont le Spatial Blend est inférieur à `1` | 2 | 2 |
| `ParticleSystems` | `Particles` (8) | `ParticleSystem`, son renderer et ses champs de force | 2 | 2 |
| `Cameras` | `Cameras` (16) | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights` (32) | `Light`. Le module Lights des systèmes de particules est aussi désactivé. | 2 | 2 |
| `Collider` | `Colliders` (64) | Box Collider, Capsule Collider, Sphere Collider et Mesh Collider, ainsi que Wheel Collider sur les avatars | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`, `InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders` (128) | Sur les avatars, tous les colliders sauf les déclencheurs de l’avatar local. Sur les props, les colliders solides. Les déclencheurs et Wheel Collider sont conservés mais ne touchent plus le joueur local. | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision` (256) | Colliders solides sur l’avatar local | Avatar local uniquement | |
| `InteractionPhysicsCollisionEnabled`, `InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision` (512) | Collision des particules avec la couche du joueur local | 2 | 2 |
| `DynamicBone` | `DynamicBones` (1024) | Dynamic Bone, ainsi que bone cloth et bone spring de Magica Cloth | 2 | 2 |
| `DynamicMesh` | `DynamicMesh` (2048) | Mesh cloth de Magica Cloth | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders` (4096) | Colliders de Dynamic Bone et Magica Cloth | 2 | 2 |
| `InteractionMovementParentEnabled` (partagé) | `MovementParent` (8192) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer` (16384) | [CVR Video Player](/cck/components/cvr-video-player) | Props uniquement | 1 |
| `WindZones` | `WindZone` (32768) | Zones de vent Unity et Magica | Props uniquement | 2 |
| `FluidVolumes` | `FluidVolume` (65536) | [Fluid Volume](/cck/components/fluid-volume) | Props uniquement | 2 |
| `GravityZones` | `GravityZone` (131072) | [Gravity Zone](/cck/components/gravity-zone) | Props uniquement | 1 |
| `CustomShaders` | `CustomShaders` (262144) | Aucun retrait de composant. Les shaders sont remplacés (voir ci-dessous). | 2 | 2 |
| `Scripts` | `Scripts` (524288) | Le démarrage des scripts Lua est bloqué. | 1 | 1 |

Lorsque le joueur sélectionne **Show** pour un avatar dans la modération personnelle, les caméras, les lumières, les composants Dynamic Bones et de maillage dynamique, les colliders de simulation et les scripts sont conservés même si le filtre les retirerait. Les filtres audio, de particules, de colliders et de shaders continuent de s’appliquer.

Le filtre des scripts concerne uniquement les branches qui les prennent en charge. Sur la branche `public` par défaut, les composants Lua et WASM n’ont aucune règle d’autorisation et sont retirés de tous les avatars, props et mondes.

Sur les avatars, les colliders conservés reçoivent un `Rigidbody` cinématique sans gravité s’ils n’en ont pas déjà un. Sur l’avatar local, les colliders solides sous l’os des hanches sont systématiquement retirés pour qu’ils ne puissent pas pousser le joueur. Les particules des avatars et des props n’entrent jamais en collision avec la couche 2 (`Ignore Raycast`) et la force de collision est plafonnée à `1000000`.

## Limites appliquées au filtrage [#limits-applied-while-filtering]

Certains composants sont comptés par copie chargée et retirés au-delà des plafonds. Les avatars et les props sont limités à 100 sources audio et 100 filtres audio. Les props sont également limités à un lecteur vidéo. La page [Limites de contenu](/cck/content-limits) recense les autres plafonds et les limites expérimentales d’Advanced Safety accessibles au joueur.

## Contenu bloqué et avatar de remplacement [#blocked-content-and-the-fallback-avatar]

Lorsqu’un avatar ne peut pas être chargé ou doit être bloqué, le porteur reçoit l’avatar de remplacement du jeu, qui affiche le motif sous forme de texte. Les motifs proviennent des indicateurs de l’énumération `ABI_RC.Systems.ContentLoading.BlockReasons`.

| Motif | Valeur | Texte sur l’avatar de remplacement | Cause |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | Avatar utilisé dans la salle de connexion. |
| `AvatarRemoved` | 2 | Avatar Removed | L’avatar n’est plus disponible. |
| `LoadFailed` | 4 | Failed to load Avatar | La création de l’avatar à partir du bundle a échoué. |
| `BundleLoadFailed` | 8 | Bundle Load Failure | Le chargement de l’asset bundle a échoué. |
| `AsyncError` | 16 | Async Error | Une tâche d’initialisation a échoué après le filtrage. |
| `FilterError` | 32 | Error | Le filtre de contenu a levé une exception. |
| `Incompatible` | 64 | Content Incompatible | L’API indique que l’avatar est incompatible (mauvaise plateforme, version non prise en charge ou clé invalide). |
| `MaxSize` | 128 | Blocked by Max Size | Le fichier dépasse le réglage `ContentFilterMaxDLSize` du joueur (en Mo, `0` signifie sans limite). |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | Le joueur a bloqué le porteur ou cet avatar. |
| `Hidden` | 1024 | Avatar Blocked by Visibility | Le joueur a forcé le masquage de l’avatar. |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | Le contenu porte le tag `Explicit` ou `Gore` et le joueur n’a pas activé le contenu pour adultes. |
| `Visibility` | 4096 | Avatar Blocked by Visibility | Le réglage `ContentFilterVisibility` du joueur masque les avatars des personnes hors de sa liste d’amis ou ceux de tous les joueurs. |
| `Explicit` à `Jumpscare` | 8192 à 1048576 | Avatar Blocked by (noms des tags) | L’avatar porte un tag filtré par le joueur (voir ci-dessous). |

L’avatar de remplacement utilise les mêmes couches qu’un avatar ordinaire et subit la même passe sur l’instance. Un prop bloqué n’a pas de modèle de remplacement. Le jeu ne le fait pas apparaître et affiche le motif sur le HUD (« Prop Blocked by Self Moderation », « Blocked by Max Size » ou le nom du tag). La taille maximale des props est définie par `ContentFilterPropsMaxDLSize`. Les props du joueur local échappent au filtre de visibilité et ceux que le système fait apparaître ne sont jamais bloqués.

## Contenu pour adultes et tags de contenu [#mature-content-and-content-tags]

Les tags proviennent des métadonnées définies à l’envoi du contenu : `Gore`, `Horror`, `Jumpscare`, `Explicit` (nudité), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` et `LongRangeAudio`. Le jeu procède dans l’ordre suivant.

1. Un avatar ou un prop dont le masquage a été forcé est bloqué avec le motif `Hidden`.
2. Le contenu portant `Explicit` ou `Gore` est réservé aux adultes. Le compte doit avoir débloqué ce contenu et l’avoir activé. Dans le cas contraire, le jeu le bloque avec le motif `MatureContent`, même si le joueur force son affichage dans la modération personnelle.
3. À partir de cette étape, le contenu dont l’affichage a été forcé est affiché.
4. Chacun des tags `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` et `Jumpscare` bloque le contenu si le filtre correspondant le retire pour le porteur ou la personne qui a fait apparaître le prop. Pour `Explicit` et `Gore`, la valeur par défaut est `0`. Pour les autres, elle vaut `2`.
5. Le filtre de visibilité s’applique en dernier.

Les tags `LoudAudio` et `LongRangeAudio` ne bloquent jamais un avatar ou un prop entier. Les filtres audio du tableau ci-dessus agissent sur les composants quels que soient les tags.

Sur les avatars, [Advanced Tagging](/cck/components/cvr-avatar) permet d’attribuer des tags à des GameObject individuels. Lors de la passe sur l’instance, le jeu détruit chaque entrée portant des tags filtrés par le joueur et active son `fallbackGameObject`. Les entrées `Explicit` et `Gore` sont aussi retirées si le joueur a désactivé le contenu pour adultes, ou dès la passe sur la source si son compte ne l’a pas débloqué.

## Filtrage des shaders personnalisés [#custom-shader-filtering]

Lorsque `CustomShaders` est filtré pour un avatar ou un prop, chaque matériau de la copie reçoit sa propre instance. Le jeu recherche à nouveau le shader de cette instance par son nom avec `Shader.Find`. S’il en trouve un du même nom, le matériau l’utilise. Sinon, il utilise le shader `Standard` de Unity. Les matériaux utilisés uniquement par des animations de remplacement sont inclus, ce qui empêche ces animations de rétablir le shader d’origine. L’aperçu d’avatar dans les menus applique uniquement les filtres des particules et des shaders personnalisés.

`Standard` conserve les propriétés de même nom. Un matériau qui stocke sa texture principale dans `_MainTex` et sa couleur dans `_Color` garde donc une apparence proche après le remplacement.

## Shaders sans prise en charge du rendu single pass instanced [#shaders-without-single-pass-instanced-support]

En VR, ChilloutVR utilise un rendu stéréoscopique single pass instanced (SPI). Les shaders écrits pour l’ancien rendu stéréoscopique double largeur peuvent n’apparaître que dans un œil. L’API attribue une version de compatibilité à chaque avatar, prop et monde. Le contenu marqué `NotSpi` reçoit le correctif `ShaderReplacement`. Le traitement qui suit dépend du monde actif et relève de `ABI_RC.Core.LegacyMitigation.NonSpiHelper`.

| Monde actuel | Mode du joueur | Stratégie | Effet |
|---------------|-----------|----------|--------|
| Non-SPI | VR ou Desktop | Rendu multipasse manuel | En VR, une caméra dessine chaque œil et le mot-clé global `CVR_NON_SPI_HACK` est activé. Les avatars et les props non-SPI conservent leurs shaders. Les shaders du monde ne sont jamais remplacés. |
| SPI | VR | Remplacement des shaders | Les avatars et les props non-SPI utilisent la même recherche par nom que le filtre des shaders personnalisés. |
| SPI | Desktop | Aucune | Aucun changement. |

Un changement entre Desktop et VR sélectionne de nouveau la stratégie et remplace les shaders dont le traitement était en attente. L’API peut aussi indiquer qu’un bundle non-SPI doit ignorer les correctifs de compatibilité, par exemple après un traitement côté serveur. Le jeu le traite alors comme du contenu récent. Ces correctifs étant inutiles en mode Desktop, testez toujours le contenu non-SPI en VR dans un monde récent.

## Correctifs pour le contenu ancien [#legacy-content-fixes]

Chaque bundle reçoit des indicateurs `ContentFixes` au montage.

| Correctif | Valeur | Contenu concerné | Effet |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | Tous les bundles | Un `MeshCollider` dont le mesh est illisible reçoit une copie lisible, sauf s’il utilise les options de préparation par défaut et une échelle uniforme. |
| `ShaderReplacement` | 2 | Version de compatibilité `NotSpi` | Autorise le remplacement des shaders décrit ci-dessus. |
| `TerrainFoliage` | 4 | Bundles compilés avec Unity 2019 | Dans les mondes dotés d’un terrain, l’herbe chargée avec `Legacy Shaders/Diffuse` retrouve le shader `Hidden/TerrainEngine/Details/WavingDoublePass` du bundle. |

Dans les mondes compilés avant Unity 6, le jeu recherche aussi de nouveau les shaders des matériaux TextMeshPro par leur nom.

## Instances de matériaux [#material-instancing]

Les avatars et les props ne reçoivent pas systématiquement une copie de chaque matériau. Avec `ExperimentalContentFilterMinimalInstancing` activé, comme c’est le cas par défaut, une copie chargée reçoit sa propre instance des matériaux qui contiennent une texture de rendu. Tous les matériaux sont copiés si le contenu possède un script Lua ou WASM, si ses shaders sont remplacés (filtre des shaders personnalisés ou remplacement non-SPI) ou si le joueur désactive ce réglage. Dans les autres cas, toutes les copies chargées de l’avatar ou du prop utilisent le même matériau du bundle.

Le jeu copie aussi les textures de rendu utilisées par les matériaux dupliqués, les caméras et les sorties des lecteurs vidéo. Il actualise lui-même les Custom Render Texture en temps réel à la place de Unity. Lorsqu’un matériau est copié, le contrôleur de l’Animator est lui aussi copié pour que les animations de remplacement de matériau visent les copies. Les mondes ne reçoivent jamais de matériaux propres à chaque copie.

Une écriture dans un matériau partagé modifie toutes les copies de l’instance. Le [CVR Material Driver](/cck/components/cvr-material-driver) écrit dans le matériau partagé. Pour personnaliser chaque avatar, animez les propriétés du matériau sur le renderer. Unity applique alors ces valeurs à chaque renderer, sans modifier l’asset.

## Autres opérations systématiques du filtre [#other-things-the-filter-always-does]

| Contenu | Modification |
|----|--------|
| Tout contenu | Tous les tags de GameObject passent à `Untagged`. Les appels UnityEvent sans cible, vers un type ou une méthode que le contenu n’autorise pas, ou vers un objet extérieur au contenu sont désactivés. |
| Avatars et props | Les renderers passent à la couche de tri `0` avec un ordre de tri d’au plus `1`. Une `Camera` sans texture cible est retirée et la profondeur des caméras est bornée de `1` à `99`. Les sources audio dont le Spatial Blend vaut `1` sont spatialisées. |
| Mondes | Une `Camera` sans texture cible est désactivée. Les objets sur des couches réservées passent à `Default` (voir [Couches](/cck/layers)). Tous les appels UnityEvent d’une scène sans `CVRWorld` sont désactivés. |
| Props | Les objets sur des couches interdites aux props passent à `Default` (voir [Couches](/cck/layers)). |
| Avatars | Tous les objets passent à la couche du joueur local ou distant. |

## Préparation du contenu au filtrage [#making-your-content-survive-the-filter]

| Élément utilisé | Réglage ou précaution |
|------------|---------|
| Audio | Réglez Spatial Blend sur `1`, sauf si le son doit être audible partout, et restez sous les 100 sources. Évitez de dépendre des filtres audio, car la plupart des joueurs les autorisent uniquement pour leurs amis. |
| Caméras et projecteurs | Attribuez une texture de rendu cible à chaque caméra et vérifiez que le contenu garde une apparence correcte lorsque les caméras sont filtrées. |
| Shaders personnalisés | Renseignez `_MainTex` et `_Color` pour que le shader de remplacement `Standard` donne un résultat correct et utilisez des shaders compatibles SPI. |
| Contenu ancien | Renvoyez-le avec une version actuelle du CCK. Le contenu marqué non-SPI ou compilé avec Unity 2019 suit les traitements de compatibilité ci-dessus. |
| Parties portant des tags | Attribuez des tags fidèles au contenu et ajoutez des entrées Advanced Tagging avec un `fallbackGameObject` pour remplacer les parties filtrées. |
| Colliders, tissus et lumières | Considérez-les comme facultatifs. Le joueur peut désactiver chacun de ces éléments. |
| Scripts | Prévoyez un contenu utilisable en l’absence de scripts, car le réglage par défaut les réserve aux amis et la branche stable les retire. |
| Taille du fichier | Limitez la taille du bundle. Les joueurs peuvent définir une taille maximale de téléchargement. |
| Tags des GameObject | Évitez d’en dépendre. Ils sont tous réinitialisés à `Untagged`. |
| UnityEvents | Appelez uniquement des cibles autorisées au sein du même contenu. |
| Matériaux partagés | Prévoyez que les modifications apparaîtront sur toutes les copies, sauf si le matériau est instancié comme décrit ci-dessus. |

## Caméras dont le rendu cible une texture [#cameras-that-render-to-a-texture]

La première fois qu’une caméra produit un rendu dans une `targetTexture`, le jeu ajoute `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` (dans `Assembly-CSharp.dll`) à son GameObject. À la désactivation de ce GameObject, le composant désactive la caméra si elle était activée. À la réactivation du GameObject, il réactive la caméra, même si un script ou une animation l’a désactivée entre-temps. Si le composant caméra est désactivé pendant que son GameObject est inactif, la caméra se rallume donc à la réactivation du GameObject.

## Pages associées [#related]

[Composants autorisés](/cck/allowed-components) indique les composants conservés selon le type de contenu, [Limites de contenu](/cck/content-limits) les plafonds par type et [Couches](/cck/layers) les règles de couches. Les fiches de la [référence des composants CCK](/cck/components/) indiquent la catégorie de filtrage de chaque composant.

## Source [#source]

`ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ContentPermissions`, `ContentProfiles`, `Removable`, `ContentFixes`, `ABI_RC.Systems.ContentLoading.BlockReasons`, `ABI_RC.Systems.ContentLoading.AvatarLoader` et `ABI_RC.Core.LegacyMitigation.NonSpiHelper` dans `Assembly-CSharp.dll`.
