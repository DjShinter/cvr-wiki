---
title: "Lookalikes"
description: "Avatar masqué aux autres joueurs : Lookalike créé pour chaque avatar envoyé, silhouette de secours, paramètres de Lookalike et tests."
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "43b9e84eaffb"
---

Un Lookalike est une copie allégée d’un avatar envoyé, créée par les serveurs de ChilloutVR. Le jeu des autres joueurs l’affiche à la place de l’avatar lorsqu’il est en cours de téléchargement, masqué à distance, bloqué par leurs filtres ou indisponible sur leur plateforme. Aucune configuration dans Unity n’est nécessaire. Le propriétaire de l’avatar décide si les autres joueurs peuvent voir son Lookalike, dont les possibilités d’affichage sont limitées.

## Caractéristiques d’un Lookalike [#what-a-lookalike-is]

Le CCK 4.0.3-Preview.2 ne comporte aucun composant ni paramètre pour les Lookalikes. Les serveurs génèrent le Lookalike à partir de l’avatar envoyé. Lorsqu’un joueur équipe un avatar, le client de chaque joueur susceptible d’afficher son Lookalike le télécharge comme tout autre contenu, afin de pouvoir l’afficher dès que l’avatar lui-même est masqué. Le téléchargement du Lookalike a lieu même si l’avatar dépasse les limites de taille définies par le joueur qui le regarde, car ces limites s’appliquent uniquement à l’avatar.

Un Lookalike comporte jusqu’à trois niveaux de détail. Chaque niveau se compose d’un maillage et d’une texture compressée de 8 192 pixels sur 8 192 au maximum. Pour un avatar humanoïde, le maillage est déformé par les os d’une copie de son armature. Pour un avatar générique, il s’agit d’un modèle statique. Le fichier contient aussi un point de vue et un point vocal.

Le jeu affiche le Lookalike avec son propre shader, sans utiliser les matériaux de l’avatar. Il bénéficie des lumières du monde et des sondes d’éclairage, mais pas des sondes de réflexion. Sur PC, le niveau le plus détaillé bénéficie d’un ombrage complet, projette des ombres en temps réel et en reçoit. Les deux niveaux plus simples, ainsi que tous les niveaux sur Android, utilisent un éclairage par sommet sans ombres. Les Lookalikes des autres joueurs sont affichés sur le calque `PlayerNetwork` (10), comme leurs avatars. Ils apparaissent donc aussi dans les miroirs et les caméras qui montrent les autres joueurs.

## Conditions d’affichage aux autres joueurs [#when-other-players-see-it]

Pour chaque autre joueur dont l’avatar est masqué, le jeu choisit l’une de trois représentations : le Lookalike du joueur, la silhouette de secours ou le modèle générique de remplacement. La silhouette de secours est un modèle de remplacement intégré au jeu. Elle prend les couleurs principale et secondaire du joueur et se déplace de la même manière qu’un Lookalike.

| Situation sur le client qui affiche le joueur | Représentation affichée |
| --- | --- |
| L’avatar est en file d’attente, en cours de téléchargement ou de préparation, ou la copie attend que le client du joueur qui le porte soit prêt | Son Lookalike |
| Avatar Distance Disabling masque l’avatar (Disable Avatars at Distance ou Max Shown Avatar Limit), y compris après son déchargement par Unload Hidden Avatars After | Son Lookalike, tant que le joueur se trouve dans le champ de vision ou que Cull Avatars by View est désactivé |
| Cull Avatars by View masque le joueur parce qu’il se trouve hors du champ de vision | Rien |
| Le paramètre Show Avatars for, la limite de taille au téléchargement ou après décompression, ou le filtre des étiquettes Flashing Effects, Screen Effects ou Jumpscare bloque l’avatar | Son Lookalike |
| Aucune version utilisable n’existe pour le client (par exemple, un avatar réservé au PC sur Android), l’avatar envoyé est incompatible ou les serveurs le traitent encore | Son Lookalike |
| L’option Force Lookalike a été choisie pour le joueur ou pour son avatar | Son Lookalike |
| Aucun Lookalike n’est disponible, soit parce qu’aucun n’a été envoyé pour cet avatar (par exemple si le propriétaire a désactivé son affichage), soit parce que son fichier n’a pas pu être téléchargé ou lu | Silhouette de secours |
| Le paramètre Show Lookalikes for exclut le joueur | Silhouette de secours |
| L’avatar a été masqué de force | Silhouette de secours |
| Le contenu pour adultes ou l’étiquette Explicit, Suggestive, Violence, Gore ou Horror de l’avatar entraîne son blocage, et le propriétaire n’a pas indiqué que le résultat de la génération ne reprend aucune des étiquettes de l’avatar | Silhouette de secours |
| L’avatar a été retiré ou son traitement par les serveurs est suspendu | Silhouette de secours |
| Le joueur porte un avatar Build & Test ou prévisualise son propre Lookalike | Silhouette de secours (Lookalike uniquement si le serveur en envoie un) |
| Le chargement de la copie a échoué, le traitement par les serveurs a échoué ou le client du joueur a signalé qu’il n’a pas pu charger l’avatar | Silhouette de secours sous forme d’hologramme rouge |

Tant que l’avatar se charge et qu’aucun Lookalike ne le remplace (le joueur est exclu par les paramètres d’affichage, aucun Lookalike n’existe pour cet avatar ou le Lookalike lui-même est en cours de chargement), la silhouette de secours apparaît sous forme d’hologramme.

Si un joueur porte un avatar générique, ou un avatar pour lequel son propre client n’a pas pu configurer la cinématique inverse (IK), les autres clients remplacent le Lookalike humanoïde ou la silhouette de secours par le modèle générique du jeu, mis à l’échelle selon la taille du joueur (voir [Échelle et masquage des avatars](/avatars/scaling-and-culling)). Un Lookalike généré à partir d’un avatar générique reste tel quel, de même que l’hologramme rouge en cas d’échec.

Si le Lookalike devient disponible alors que le joueur porte déjà l’avatar, les autres clients l’affichent dès que le serveur le leur envoie. Tant que leurs réglages de masquage cachent le joueur, ils diffèrent aussi le téléchargement de l’avatar. Le Lookalike reste donc affiché jusqu’à ce que le joueur revienne à portée.

## Mouvements du Lookalike [#how-it-moves]

À chaque image, le jeu calcule la pose du Lookalike à partir des données de cinématique inverse (IK) synchronisées sur le réseau. Les os humanoïdes, y compris ceux des doigts, suivent la pose reçue par le client qui affiche le joueur. Les hanches suivent également la pose transmise, sauf pendant un bref instant après le changement de corps sur le client du joueur, où elles restent en position de repos. Les os extérieurs au rig humanoïde (cheveux, queue, oreilles, jupe, accessoires) conservent leur pose de repos.

Un Lookalike ne possède aucun blendshape. Il ne reproduit donc ni les expressions du visage, ni les visèmes, ni les clignements ou mouvements des yeux. Aucun élément de l’avatar ne fonctionne sur lui : bascules, animations de matériaux, particules, lumières, son, Dynamic Bones, Magica Cloth, contraintes ou scripts.

Ses doigts reproduisent la pose des doigts de l’avatar à partir de l’IK synchronisée sur le réseau. Les mouvements produits par les animations de gestes ou le suivi des doigts de l’avatar y sont donc visibles, à condition que le client qui affiche le joueur reçoive les données des doigts. Le joueur doit pour cela se trouver dans le champ de vision et être assez proche. Lorsqu’un joueur est masqué en raison de sa distance ou de son rang et représenté par un Lookalike, le client qui l’affiche demande uniquement les données du corps, et les doigts cessent de suivre les mouvements de l’avatar. La page [Gestes des mains](/avatars/hand-gestures) décrit le fonctionnement des gestes.

La taille du Lookalike suit la hauteur actuelle des yeux du joueur, de sorte que la mise à l’échelle universelle s’applique aussi à lui. Le Lookalike d’un avatar générique est un modèle statique mis à l’échelle selon la taille du joueur. Lorsqu’un Lookalike est affiché, l’étiquette de nom du joueur se trouve au-dessus de sa tête, que suivent également sa voix et son point de vue.

## Niveaux de détail [#detail-levels]

Le niveau de détail affiché dépend de la hauteur apparente du Lookalike à l’écran, exprimée par le rapport entre sa hauteur totale et celle de l’écran, depuis la caméra la plus proche prise en compte pour le masquage (voir [Caméras prises en compte](/avatars/scaling-and-culling#cameras-that-count)).

| | PC | Android |
| --- | --- | --- |
| Niveau le plus détaillé | À partir d’environ 6 % de la hauteur de l’écran | À partir d’environ 18 % |
| Niveau intermédiaire | À partir d’environ 2 % | À partir d’environ 6 % |
| Niveau le plus simple | En dessous de ce seuil | En dessous de ce seuil |
| Lookalikes simultanés au niveau le plus détaillé | Sans limite | 20 |
| Ombrage complet et ombres en temps réel | Niveau le plus détaillé | Aucun |
| Temps alloué à la construction des Lookalikes par image | 2 ms | 1 ms |

Le jeu charge d’abord les deux niveaux les plus simples, puis le plus détaillé uniquement lorsque la taille du Lookalike à l’écran le justifie. Il décharge ce dernier environ 10 secondes après sa dernière utilisation. Un Lookalike peut mettre un instant à devenir plus net lorsqu’un joueur s’en approche. Dans une instance très fréquentée, l’apparition de nouveaux Lookalikes peut prendre quelques images.

## Étiquettes et filtres de contenu [#content-tags-and-filters]

Le jeu n’affiche le Lookalike que si toutes les raisons qui empêchent l’affichage de l’avatar figurent parmi les suivantes : avatar en cours de chargement ou masqué par Avatar Distance Disabling, paramètre Show Avatars for, limite de taille au téléchargement ou après décompression, filtre des étiquettes Flashing Effects, Screen Effects ou Jumpscare, avatar envoyé incompatible ou encore en cours de traitement, avatar Build & Test ou prévisualisation du Lookalike, ou option Force Lookalike. Le paramètre Show Lookalikes for doit aussi inclure le joueur qui porte l’avatar, sauf si l’affichage de son Lookalike a été forcé.

Le filtre de contenu pour adultes (avatar portant l’étiquette `Explicit` ou `Gore` lorsque le contenu pour adultes est désactivé pour le joueur qui le regarde) et les filtres des étiquettes `Explicit`, `Suggestive`, `Violence`, `Gore` et `Horror` masquent également le Lookalike, sauf si le propriétaire a indiqué que le résultat de la génération actuelle ne reprend aucune des étiquettes de l’avatar. Lorsque cette option est activée, ces motifs de blocage permettent eux aussi l’affichage du Lookalike. Un joueur qui a forcé le masquage ou dont la copie de l’avatar n’a pas pu se charger voit toujours la silhouette de secours.

La page officielle consacrée aux Lookalikes indique que le blocage de n’importe quelle étiquette de contenu masque le Lookalike. Dans la version actuelle du jeu, cela vaut pour Explicit, Suggestive, Violence, Gore et Horror, mais le Lookalike reste visible pour un joueur qui bloque Flashing Effects, Screen Effects ou Jumpscare. La page [Filtrage du contenu](/cck/content-filtering#mature-content-and-content-tags) indique l’ordre complet des contrôles.

## Choix des joueurs [#what-players-choose]

| Choix | Emplacement | Effet |
| --- | --- | --- |
| Show Lookalikes for | Settings, Content Filters (enregistré sous `ContentFilterLookalikes`) | Nobody, Friends ou Everyone (par défaut). Friends désigne les joueurs qui figurent dans la liste d’amis, quel que soit le propriétaire de l’avatar porté. Pour chaque joueur exclu, la silhouette de secours remplace le Lookalike partout où celui-ci aurait été affiché. Toute modification du réglage ou de la liste d’amis s’applique immédiatement à l’ensemble de l’instance. |
| Avatar Visibility | Quick Menu, sur la page d’un joueur | Force Hide, Force Lookalike, Use Content Filter (par défaut) ou Force Show. |
| Choix de modération personnelle d’un avatar | Paramètre de modération personnelle de l’avatar | Propose la même option Lookalike, qui s’applique alors à tous les joueurs portant cet avatar. Le choix effectué pour un joueur prime sur celui effectué pour l’avatar. |
| Avatar Distance Disabling | Settings, Content Filters | Les avatars masqués par ce réglage sont représentés par des Lookalikes. Avec des paramètres nouvellement créés, l’option est active à 25 m, amis compris (voir [Échelle et masquage des avatars](/avatars/scaling-and-culling#why-an-avatar-gets-culled)). |
| Highlight Players As Capsule | Paramètre du joueur (`GeneralPlayerHighlightCapsule`, désactivé par défaut, toujours activé sur Android) | Pointer vers un joueur met en surbrillance une capsule à la place de son avatar. La capsule est systématiquement utilisée pour un joueur représenté par un Lookalike ou une silhouette de secours. |

Force Lookalike affiche systématiquement le Lookalike du joueur concerné avec l’état Lookalike, même si le paramètre Show Lookalikes for l’exclut, et son avatar n’est jamais téléchargé sur le client. Seul le contenu pour adultes fait exception. Si l’avatar porte l’étiquette `Explicit` ou `Gore` alors que le contenu pour adultes est désactivé, l’état affiché est Mature et le Lookalike n’apparaît que si le propriétaire a indiqué que le résultat de sa génération ne reprend aucune des étiquettes de l’avatar et que Show Lookalikes for inclut le joueur. Dans le cas contraire, la silhouette de secours apparaît. Force Hide affiche la silhouette de secours avec l’état Self Moderation, tandis que Force Show ajoute l’état Shown une fois l’avatar chargé.

## État sur l’étiquette de nom [#the-nameplate-status]

Le motif de masquage de l’avatar d’un joueur et sa progression de chargement figurent sur une courte ligne d’état de son étiquette de nom. Cette ligne n’apparaît que si l’étiquette de nom elle-même est visible, ce qui exige que le joueur se trouve dans le champ de vision et dans un rayon de 25 m. Aucun état ne s’affiche lorsque l’avatar chargé est masqué par la distance, sauf si son affichage a été forcé (Shown) ou si le Lookalike qui le remplace est encore en cours de chargement (Loading). Le tableau reprend les textes tels qu’ils apparaissent en jeu.

| État | Condition |
| --- | --- |
| Queued | Le téléchargement de l’avatar attend son tour ou attend que le joueur revienne à portée. |
| Downloading N% | L’avatar est en cours de téléchargement. |
| Loading | L’avatar est téléchargé et en cours de préparation, ou le Lookalike qui le remplace est encore en cours de chargement. |
| Waiting for wearer | La copie est prête et attend que le client du joueur qui porte l’avatar ait chargé celui-ci et envoyé sa pose et ses paramètres d’avatar (voir [Synchronisation AAS](/avatars/aas-bookkeeping#how-values-reach-other-players)). |
| Processing | Les serveurs de ChilloutVR traitent encore l’avatar. |
| Processing paused | Le traitement par les serveurs est suspendu pour maintenance. |
| Failed to load | Le bundle n’a pas pu être chargé, sa préparation a échoué (par exemple si un script Lua ou WASM n’a pas terminé son initialisation en 30 secondes), le traitement par les serveurs a échoué ou le client du joueur qui porte l’avatar a signalé un échec de chargement. |
| Removed | L’avatar n’est plus disponible. |
| Incompatible | Aucune version utilisable n’est disponible pour le client (plateforme différente, version non prise en charge, absence de clé valide), ou le joueur porte un avatar Build & Test ou prévisualise son Lookalike. |
| Download size, Decompressed size | L’avatar dépasse la limite de taille au téléchargement ou après décompression fixée par le joueur qui regarde. |
| Mature | L’avatar porte l’étiquette `Explicit` ou `Gore` et le joueur qui regarde a désactivé le contenu pour adultes. |
| Lookalike | Le joueur qui regarde a choisi Force Lookalike. |
| Self Moderation | Le joueur qui regarde a forcé le masquage du joueur ou de l’avatar. |
| Visibility | Le paramètre Show Avatars for du joueur qui regarde masque l’avatar. |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | Une étiquette filtrée par le joueur qui regarde. |
| Shown | Le joueur qui regarde a choisi Force Show et l’avatar est chargé. |
| Not logged in | Étiquette de nom du joueur local dans la salle de connexion. |

Lorsque plusieurs motifs s’appliquent, l’état affiche le premier selon l’ordre Self Moderation, Visibility, puis les étiquettes dans l’ordre indiqué ci-dessus, et ajoute ` +`, par exemple `Visibility +`.

## Paramètres du Lookalike [#your-lookalike-settings]

Un panneau Lookalike figure sur la page de détails des avatars envoyés par le joueur lui-même. Il est absent de la page des avatars d’autres personnes. Le panneau affiche le Lookalike dans sa pose de repos, au niveau de détail le plus élevé que le jeu a pu charger en environ 5 secondes. Il suffit de faire glisser le modèle pour le faire pivoter. Deux options sont enregistrées sur les serveurs de ChilloutVR pour cet avatar. Les libellés ci-dessous sont ceux de la documentation officielle.

| Option | Effet |
| --- | --- |
| Show my Lookalike to others | Détermine si les autres joueurs reçoivent le Lookalike. Si l’option est désactivée, ils ne le reçoivent pas et voient la silhouette de secours chaque fois que le Lookalike aurait dû apparaître. |
| My Lookalike has none of my avatar's tags | Autorise l’affichage du Lookalike aux joueurs qui verraient autrement la silhouette de secours en raison du contenu pour adultes de l’avatar ou de son étiquette Explicit, Suggestive, Violence, Gore ou Horror. L’option s’applique à un résultat de génération précis. |

L’enregistrement affiche l’un des messages suivants.

| Message | Signification |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | Paramètres enregistrés. Les joueurs déjà présents dans l’instance recevront la modification après un changement d’avatar ou une reconnexion à l’instance. |
| This lookalike was replaced. Check the new preview before confirming. | Une génération plus récente a remplacé le Lookalike consulté. Le panneau affiche désormais le nouveau résultat. |
| Could not save lookalike settings. | L’enregistrement a échoué. |
| Unable to load your lookalike settings. Try again. | Le panneau n’a pas pu récupérer les paramètres. |

Le jeu ne permet pas de demander une nouvelle génération. La page officielle [Lookalikes](https://docs.chilloutvr.net/cck/avatar/lookalikes/) explique comment les serveurs génèrent les Lookalikes, comment demander une nouvelle génération sur le Community Hub et quels matériaux se prêtent mal à cette opération.

## Port de son propre Lookalike [#wearing-your-lookalike]

Le bouton Wear Lookalike du panneau permet de porter le Lookalike de l’avatar sur le client local uniquement, afin de l’observer dans un miroir et de se déplacer avec lui. Il faut porter un avatar envoyé dont le chargement est terminé. Le jeu récupère à nouveau les paramètres du Lookalike, attend jusqu’à 5 secondes pour obtenir le niveau de détail le plus élevé, puis remplace l’avatar par le Lookalike sur un rig humanoïde piloté par la cinématique inverse (IK) locale (le Lookalike d’un avatar générique est porté sous forme de modèle statique) et affiche « Wearing lookalike locally ».

| Message | Signification |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | Le joueur ne porte pas d’avatar envoyé, l’avatar se charge encore, le joueur porte un avatar Build & Test ou une prévisualisation est déjà en cours. |
| No owner preview is available for this avatar on this platform. | Le jeu n’a pas pu récupérer les paramètres du Lookalike ou il n’existe aucun Lookalike de cet avatar pour la plateforme utilisée. |
| The lookalike changed. Review the new bake first. | Le résultat de la génération a changé depuis l’ouverture du panneau. Le panneau affiche désormais le nouveau résultat. |
| Could not load the owner preview. | Une erreur est survenue au démarrage de la prévisualisation. |
| Failed to wear the lookalike. | Le fichier n’a pas pu être chargé ou le rig n’a pas pu être construit. Dans le second cas, l’avatar est chargé à nouveau. |

Pendant la prévisualisation, les autres joueurs voient le joueur comme s’il effectuait un test local : la silhouette de secours à ses couleurs, avec l’état Incompatible. Ils ne reçoivent aucun paramètre de son avatar. Le bouton Reload Avatar met fin à la prévisualisation en rechargeant l’avatar porté précédemment. Un changement d’avatar met aussi fin à la prévisualisation.

## Avatar local pendant son chargement [#your-own-avatar-while-it-loads]

Pendant le téléchargement et le chargement de l’avatar local, le joueur porte la silhouette de secours à ses couleurs sous forme d’hologramme, sur un rig humanoïde piloté par son IK. La taille choisie est conservée lors du changement de corps. L’étiquette de nom du joueur local affiche les états Queued, Downloading N% et Loading. Si son avatar ne peut pas se charger ou est bloqué sur son propre client, pour quelque raison que ce soit hors de la salle de connexion, le joueur porte la silhouette de secours sous forme d’hologramme rouge. Dans la salle de connexion, il porte la silhouette de secours ordinaire, avec l’état Not logged in. Le client local n’applique jamais ses propres limites de taille à son propre avatar.

En mode bureau, la vue conserve son décalage par rapport à l’ancien point de vue tant que la silhouette de chargement est portée, puis rejoint progressivement le point de vue du nouvel avatar une fois celui-ci chargé.

## Possibilités de rendu à la génération [#what-a-bake-can-show]

L’apparence d’un Lookalike dépend entièrement du résultat de sa génération : une texture par niveau de détail, affichée avec le shader du jeu. Tout ce qui dépend des shaders de l’avatar en jeu, de ses blendshapes ou de ses animations ne peut pas y apparaître, pas plus que les particules ou les éléments affichés par un script. Les avatars génériques bénéficient eux aussi de Lookalikes, sous forme de modèles statiques.

L’option relative aux étiquettes est enregistrée pour chaque résultat de génération. Elle concerne donc le Lookalike affiché dans le panneau au moment du réglage. Si le Lookalike est absent, indisponible ou endommagé, la silhouette de secours le remplace. Un joueur dont la plateforme ne dispose d’aucune version de l’avatar voit tout de même son Lookalike lorsqu’il est disponible.

## Pointeurs, surbrillance et scripts [#pointers-highlighting-and-scripts]

Lorsqu’un joueur est représenté par un Lookalike ou une silhouette de secours sur un client, aucun collider, pointeur ou contact de son avatar n’y est présent. Le jeu n’en ajoute pas au modèle de remplacement. Seule la capsule du joueur subsiste. Ses mains et sa tête ne peuvent donc pas activer de déclencheurs ou de contacts sur ce client tant que son avatar n’est pas affiché. La silhouette de secours que le joueur local porte pendant le chargement de son propre avatar est dotée d’un rig humanoïde et reçoit les contacts générés par le jeu.

Pour les scripts, un joueur dont l’avatar n’est pas chargé sur le client ne porte aucun avatar. En WASM, `Player.GetWornAvatar()` renvoie `null` tant que l’avatar est en cours de chargement, attend que le client du joueur qui le porte soit prêt, est bloqué ou filtré, est forcé en mode Lookalike ou a été déchargé après être resté masqué trop longtemps. Pour un joueur représenté par un Lookalike uniquement en raison de sa distance ou de son rang, la méthode renvoie encore son avatar, dont la racine est inactive, jusqu’à son déchargement (voir [Paramètres de l’Animator](/avatars/animator-parameters#scripting-view)). Les événements Lua de chargement et de retrait d’avatar ne se déclenchent que pour les véritables avatars, jamais pour un Lookalike ou la silhouette de secours. Le point de vue et le point vocal d’un joueur distant (WASM `Player.GetViewPoint()` et `GetVoicePoint()`) suivent la tête du Lookalike tant que celui-ci est affiché.

## Lignes du journal [#log-lines]

Les lignes suivantes de `Player.log` (voir [Journaux du jeu](/logs/)) permettent de comprendre pourquoi un Lookalike n’a pas pu être affiché ou porté.

| Ligne du journal | Signification |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | Le fichier téléchargé n’a pas pu être déchiffré ou lu (si le téléchargement du Lookalike a échoué, le journal indique plutôt `Unable to finish download job for lookalike/<id>`). Les motifs possibles comprennent `Not a lookalike file`, `Lookalike file is cut short`, `Lookalike file is damaged`, `Lookalike file has a broken header`, `Lookalike file has a broken level <n>` et `Lookalike file ended early`. Si l’erreur survient au chargement initial du Lookalike, le client qui l’a journalisée affiche la silhouette de secours. Si elle survient plus tard pour le niveau le plus détaillé, le Lookalike reste affiché à ses niveaux plus simples. |
| `Lookalike for avatar <id> could not be created: <reason>` | Le fichier a été lu, mais un niveau de détail n’a pas pu être préparé. La même règle s’applique. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (ou `its rig could not be built`) | L’opération Wear Lookalike a échoué. |
| `Lookalike of avatar <id> cannot be worn: <reason>` | Le rig nécessaire à Wear Lookalike n’a pas pu être construit, par exemple `its file has no usable humanoid`. |
| `Could not display lookalike: <reason>` | La prévisualisation dans le panneau Lookalike a échoué. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | Le serveur a annoncé un avatar dont le traitement a échoué. Indiquez l’identifiant de la tâche lors du signalement. |

## Tests [#testing]

1. Ouvrez la page de détails de l’avatar envoyé, ouvrez son panneau Lookalike et faites pivoter l’aperçu pour vérifier le résultat de la génération.
2. Appuyez sur Wear Lookalike et observez les déformations du Lookalike dans un miroir pendant que vous bougez.
3. Rechargez l’avatar, puis rejoignez une instance avec un second client ou un ami. Sur le Quick Menu de cet autre client, réglez Avatar Visibility sur Force Lookalike pour votre joueur et vérifiez que le Lookalike apparaît avec l’état Lookalike. Faites des gestes à proximité de l’autre joueur. Les doigts du Lookalike suivent ceux de l’avatar, et son visage reste immobile.
4. Si l’avatar porte des étiquettes de contenu, vérifiez le résultat depuis un compte qui les bloque, avant et après avoir modifié l’option relative aux étiquettes. Gardez à l’esprit que les autres joueurs ne reçoivent une modification enregistrée qu’après un changement d’avatar ou une reconnexion à l’instance.
5. Rétablissez Avatar Visibility sur Use Content Filter.

## Pages associées [#related]

La page [Échelle et masquage des avatars](/avatars/scaling-and-culling) traite du masquage à distance et des avatars génériques, [Filtrage du contenu](/cck/content-filtering) décrit les filtres et l’ordre de leurs contrôles, et [Outils d’essai et de mesure des performances](/cck/testing-and-performance#local-test-avatars-and-other-players) explique ce que voient les autres joueurs pendant un test.
