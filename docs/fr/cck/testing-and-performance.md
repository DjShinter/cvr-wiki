---
title: "Outils d’essai et de mesure des performances"
description: "Outils en jeu pour tester et optimiser le contenu, notamment Shader Performance Viewer, le rendu de secours non-SPI, MockHMD, les gizmos en jeu, les journaux, les essais locaux, l’aperçu du Lookalike, les props hors ligne et les options de lancement utiles."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

ChilloutVR dispose de plusieurs outils qui permettent de vérifier le contenu directement en jeu, en complément de l’éditeur Unity. Cette page indique où les trouver, quelles informations ils affichent, quels journaux consulter pour comprendre ce qui est arrivé au contenu et ce que voient les autres joueurs pendant les essais.

La plupart des outils de rendu se trouvent dans la catégorie Developer Tools de l’onglet Toolbox du Quick Menu. Elle contient Toggle MockHMD, Force Multi-Pass et la page Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer affiche directement sur la scène une carte thermique du coût des shaders, en mode bureau comme en VR. Ouvrez le Quick Menu, accédez à Toolbox, puis à Developer Tools et ouvrez la page Shader Performance Viewer. Le grand interrupteur en haut permet d’activer ou de désactiver l’outil.

Le monde actuel se recharge à chaque activation ou désactivation et l’interrupteur reste verrouillé pendant 5 secondes après chaque appui. Lors de la première activation d’une session, le jeu prépare tous les shaders avant de charger le monde. Ce premier rechargement peut donc être sensiblement plus long. Le journal indique la durée de l’opération dans une ligne commençant par `Shader warmup completed in`.

L’outil propose quatre vues, dont une seule est active à la fois. Le bouton correspondant à la vue active est grisé. Instructions est sélectionnée par défaut.

| Vue | Information affichée pour chaque pixel | Plage par défaut de la carte thermique |
| --- | --- | --- |
| Instruction Visualizer | Nombre total d’instructions de shader exécutées pour le pixel, cumulé sur tous les appels de rendu qui l’ont affecté. | 8192 |
| Texture Fetch Visualizer | Nombre d’opérations d’échantillonnage de texture effectuées par les shaders pour ce pixel. | 256 |
| Overdraw Visualizer | Nombre de fois où le pixel a été écrit. | 128 |
| Surface Instruction Visualizer | Nombre d’instructions du dernier appel de rendu ayant écrit dans le pixel, ce qui permet de mesurer le coût du shader de la surface visible sans y ajouter celui des surfaces situées derrière. | 2048 |

Le curseur Heatmap Range définit la valeur maximale de la carte thermique. Son échelle est exponentielle, selon la formule `2^(16 × slider)`. La valeur varie donc de 16 à 65536 et le texte au-dessus du curseur indique le nombre actuel. Les valeurs hors plage s’affichent en cyan. Le choix d’une vue rétablit la valeur par défaut correspondante du tableau.

Une mesure en conditions habituelles peut se dérouler comme suit.

1. Chargez l’avatar ou le monde et placez-vous là où il est normalement observé.
2. Activez l’outil et attendez que le monde se recharge.
3. Commencez avec la vue Surface Instruction pour identifier le matériau le plus coûteux à lui seul, puis passez à Instructions pour observer le coût cumulé des effets transparents superposés.
4. Examinez Overdraw sur les particules, les plans de cheveux, les couches de fourrure et les plans transparents superposés, qui sont généralement à l’origine des écritures répétées dans un pixel.
5. Désactivez l’outil à la fin de l’essai. Le monde se recharge une nouvelle fois.

## Contenu sans prise en charge du rendu single pass instanced [#content-without-single-pass-instanced-support]

Le jeu utilise le rendu stéréoscopique single pass instanced (SPI) en VR. Les contenus créés avant l’adoption de ce mode peuvent présenter des défauts d’affichage, par exemple n’apparaître que dans un œil. L’API peut encore signaler un contenu envoyé comme non-SPI, mais le jeu n’affiche plus d’avertissement et ne remplace plus ses shaders. Les notes de version 2026.6.0 indiquent que les serveurs de ChilloutVR corrigent désormais ces contenus pour qu’ils soient compatibles avec le SPI (voir [Filtrage du contenu](/cck/content-filtering#shaders-without-single-pass-instanced-support)). L’indicateur provient de l’envoi du contenu, sans inspection des shaders par le jeu.

| Situation | Comportement |
| --- | --- |
| Monde non-SPI en VR | Le jeu utilise son mode de rendu multipasse manuel de secours. Le passage en VR dans ce monde ne demande plus de confirmation. |
| Mode bureau | Aucune mesure corrective ne s’applique. |

L’option Force Multi-Pass de Developer Tools impose le rendu multipasse manuel de secours à tous les mondes, comme s’ils étaient non-SPI. Elle agit uniquement en VR, double la charge de rendu et demande une confirmation à la première activation. Utilisez cette option pour comparer le rendu du contenu avec et sans ce mode de secours.

## MockHMD [#mockhmd]

MockHMD simule en mode bureau le rendu stéréoscopique de la VR, avec un œil gauche et un œil droit, pour vérifier le bon fonctionnement des shaders en stéréo sans mettre de casque. Cliquez sur Toggle MockHMD dans la catégorie Developer Tools. Le jeu demande une confirmation, puis une seconde si le joueur est en VR, car ce changement de mode quitte la VR. Cliquez de nouveau sur le bouton pour revenir au mode bureau normal.

Lorsque MockHMD est actif, le joueur conserve les commandes et menus du mode bureau. Les mesures correctives pour les contenus non-SPI décrites dans la section précédente ne s’appliquent pas. L’outil permet ainsi d’observer précisément le rendu stéréoscopique des shaders du contenu. Certains contenus anciens d’autres créateurs peuvent donc également présenter des défauts d’affichage pendant son utilisation.

Il est aussi possible de lancer directement le jeu en mode MockHMD avec l’option de lancement `--xrloader=mockhmd`. Le type `CVRCameraRenderingMode` que propose le CCK dans Unity, avec sa valeur `MockHMD`, est absent de l’API utilisée pour compiler les scripts WASM. Un script qui utilise ce type ne peut donc pas être compilé (voir [CVR Camera](/wasm/api/cvr-camera)).

## Gizmos en jeu [#runtime-gizmos]

Les gizmos en jeu représentent la forme et l’état de plusieurs composants du CCK, comme les volumes de déclenchement, les formes des pointeurs, les zones de saisie des objets, les portées d’interaction, les parents de déplacement, les zones d’influence physique et les rayons de dégâts. Ils sont désactivés par défaut. Activez-les dans Settings, sous Runtime Gizmos dans l’onglet Experimental, où chaque type de gizmo dispose également de son propre interrupteur.

| Réglage | Valeur par défaut | Effet |
| --- | --- | --- |
| Enable Gizmos | Désactivé | Interrupteur général. Aucun gizmo n’apparaît lorsqu’il est désactivé. |
| Render on Top | Désactivé | Affiche les gizmos par-dessus la géométrie qui pourrait les masquer. |
| Show Text | Activé | Affiche les libellés ajoutés par certains gizmos, comme les tags de pointeurs et de déclencheurs. |
| Show Own Gizmos | Activé | Affiche les gizmos des objets de l’avatar local. Désactivez cette option si les pointeurs ou déclencheurs de l’avatar gênent l’observation. |

Les interrupteurs propres à chaque type sont tous activés par défaut.

| Réglage du type de gizmo | Éléments concernés |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | Tous les pointeurs, y compris ceux que le jeu ajoute aux joueurs (voir [CVR Pointer](/cck/components/cvr-pointer)) |
| Advanced Avatar Trigger | Déclencheurs d’avatar ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| Spawnable Trigger | Déclencheurs de prop ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), ainsi que l’affichage des dégâts des composants [Object Health](/cck/components/object-health) |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) et [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | Scripts Lua qui dessinent leurs propres gizmos, voir [DebugAPI](/lua/api/debug-api) |

Les gizmos de pointeurs et de déclencheurs s’affichent uniquement à moins de 15 mètres de la caméra. Pour les déclencheurs, cet affichage est réservé à ceux des avatars et des props, à l’exclusion de ceux des mondes.

L’option Show Own Gizmos agit sur les calques. Lorsqu’elle est désactivée, le jeu omet les gizmos du calque du joueur local (calque 8, où se trouve son avatar).

### Masquage du gizmo d’un objet [#hiding-one-objects-gizmo]

Insérez `[NoGizmo]` à n’importe quel endroit du nom d’un GameObject pour empêcher le jeu de dessiner les gizmos des composants de cet objet. La vérification du nom est sensible à la casse et se produit une seule fois, lors de la première activation du composant. Un changement de nom en jeu reste donc sans effet. Ce mécanisme s’applique aux objets interactifs et saisissables, aux parents de déplacement, aux composants d’influence physique et d’application de force, aux composants de lancer de rayon de dégâts, aux jambes, aux roues et aux composants de script Lua. Les gizmos des pointeurs et des déclencheurs ne consultent pas le nom de l’objet et restent visibles malgré `[NoGizmo]`.

## Journaux permettant d’identifier les contenus manquants [#logs-that-explain-missing-content]

Deux autres options de l’onglet Experimental ajoutent des lignes à `Player.log` (voir [Journaux du jeu](/logs/) pour localiser le fichier). Elles génèrent beaucoup de messages dans une instance fréquentée. Désactivez-les à la fin des vérifications.

| Réglage | Informations consignées |
| --- | --- |
| Content Filter, Enable Verbose Logging | Chaque composant retiré par le jeu d’un avatar, d’un prop ou d’un monde, et chaque appel de Unity Event désactivé, avec le motif et la durée de vérification de chaque chargement. La page [Identification des éléments retirés](/cck/allowed-components#finding-out-what-was-removed) répertorie ces lignes. |
| Synced Objects, Enable Verbose Logging | Lignes commençant par `[sync]` concernant les props et objets de monde synchronisés, leur propriétaire et les prises de possession, les mises à jour manquées (`missed 1 relay(s), asking for a resync`) et les valeurs synchronisées qui diffèrent de leur paramètre de l’Animator, signalées par un message se terminant par « so something is writing the parameter without going through the spawnable ». |

D’autres lignes sont systématiquement inscrites dans le journal. Recherchez-les lorsqu’un avatar ou son Lookalike ne s’affiche pas.

| Ligne du journal | Signification |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | Les filtres du joueur ont bloqué le téléchargement d’un avatar. Les motifs portent des noms comme `Visibility`, `Explicit`, `MaxDownloadSize` ou `MaxDecompressedSize`. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | Le serveur a annoncé l’avatar d’un joueur. La ligne se termine par `, failed job <id>` en cas d’échec du traitement côté serveur. |
| `Lookalike for avatar <id> could not be read: <reason>` | Un fichier de Lookalike téléchargé n’a pas pu être lu (en cas d’échec du téléchargement, le journal indique plutôt `Unable to finish download job for lookalike/<id>`). Si cela se produit lors du premier chargement, le client affiche la silhouette de secours pour ce joueur. |
| `Lookalike for avatar <id> could not be created: <reason>` | Le fichier du Lookalike a été lu, mais un niveau de détail n’a pas pu être configuré. La même règle de remplacement s’applique. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (ou `its rig could not be built`) | Échec de Wear Lookalike. |

La page [Lookalikes](/avatars/lookalikes#log-lines) répertorie les motifs, et la section [Traitement côté serveur](/cck/content-filtering#server-processing) présente les lignes relatives aux contenus envoyés dont le traitement a échoué.

## Essai de builds locaux [#testing-local-builds]

Le bouton Build & Test du CCK compile le contenu et transmet le bundle au jeu en cours d’exécution à l’aide d’un lien `chilloutvr://test/...`, pour permettre un essai sans envoi. Ce mécanisme fonctionne pour les avatars et les mondes, et le HUD affiche « Loading local test avatar » ou « Loading local test world ». Dans la version actuelle du jeu, il ne fonctionne pas avec les props. Le HUD indique « Loading local test prop », mais le prop n’apparaît jamais et les autres joueurs ne reçoivent rien. Envoyez donc le prop et faites-le apparaître en jeu (cela fonctionne aussi hors ligne, voir [Apparition de props hors ligne](#spawning-props-offline)).

Le chargement d’un monde de test local commence par déconnecter le joueur de son instance. Il se retrouve seul dans une instance de test locale, dont la page de détails indique simplement qu’aucune information n’est disponible.

### Avatars de test locaux et autres joueurs [#local-test-avatars-and-other-players]

Lorsqu’un avatar de test local est chargé dans une instance en ligne, le jeu annonce au serveur un changement d’avatar pour un essai local sans lui envoyer le bundle. Les autres joueurs ne téléchargent jamais le build de test. Leur client affiche à la place la silhouette de secours aux couleurs du joueur (ou son Lookalike si le serveur en envoie un), avec l’état Incompatible sous son étiquette de nom.

Tant que le joueur porte un avatar de test local, le jeu ne transmet pas ses Advanced Avatar Settings. Personne ne reçoit donc les valeurs de ses paramètres. La fréquence des changements d’avatar est limitée. En cas de compilations et d’essais trop rapprochés, le HUD affiche « Switching avatar too fast » accompagné de « Others still see your previous avatar ».

Le rechargement d’un avatar de test local reprend le même fichier sur disque sans télécharger le dernier avatar envoyé. Si le fichier a disparu (le CCK supprime le bundle de test précédent lorsqu’il en crée un nouveau), aucun rechargement n’a lieu et le journal le signale. Le jeu distingue les bundles de test locaux par leur nom de fichier, leur taille et la date de leur dernière modification. Une nouvelle compilation qui produit un fichier de taille identique est donc tout de même chargée comme un nouveau bundle.

### Aperçu du Lookalike [#previewing-your-lookalike]

Le bouton Wear Lookalike, dans le panneau Lookalike de la page de détails d’un avatar envoyé, permet de porter le Lookalike de cet avatar sur le client local (voir [Lookalikes](/avatars/lookalikes#wearing-your-lookalike)). Pour les autres joueurs, cet aperçu équivaut à un essai local. Ils voient la silhouette de secours avec l’état Incompatible et le jeu ne leur transmet aucun paramètre de l’avatar. Reload Avatar met fin à l’aperçu en rechargeant l’avatar porté auparavant. Un changement d’avatar met également fin à l’aperçu.

## Apparition de props hors ligne [#spawning-props-offline]

Il est possible de faire apparaître ses props envoyés sans être connecté à une instance, par exemple dans un monde de test local. Le jeu récupère alors les détails du prop auprès de l’API et le fait apparaître sur le client local uniquement. Aucune synchronisation n’a lieu et les traitements réservés au propriétaire s’exécutent pour le joueur qui a fait apparaître le prop.

Si les serveurs de ChilloutVR n’ont pas encore terminé le traitement du prop, le HUD affiche Prop is being processed. Le prop apparaît une fois le traitement terminé, à condition que le joueur soit encore dans le même monde. Si le traitement a échoué ou a été mis en pause, le HUD affiche Cannot spawn prop avec le motif (voir [Traitement côté serveur](/cck/content-filtering#server-processing)).

Les vérifications habituelles restent applicables. Le monde doit autoriser les props, le filtre de contenu du joueur doit les laisser passer, le monde ne doit pas masquer les props pour ce joueur et sa limite de props par joueur tient également compte des props hors ligne.

Les props apparus hors ligne et ceux d’une instance ne coexistent jamais. Les premiers sont détruits dès la connexion du joueur à une instance, et les seconds à sa déconnexion de cette instance.

## Options de lancement pour les essais [#launch-options-for-testing]

Renseignez les options de lancement dans les propriétés du jeu sur Steam. La page [ChilloutVR sous Linux](/linux) répertorie les options vidéo et VR.

| Option de lancement | Effet |
| --- | --- |
| `--xrloader=mockhmd` | Lance le jeu en mode MockHMD. |
| `--safe-mode` | Charge l’avatar et le monde d’accueil par défaut à la place de ceux du joueur et désactive le réglage du serveur OSC. Utilisez cette option si l’avatar ou le monde d’accueil provoque un plantage du jeu. Pour charger uniquement l’avatar et le monde d’accueil par défaut sans cette option, maintenez Left Ctrl, Left Shift et S lorsque le jeu entre dans le monde après la connexion. |
| `--profile=<name>` | Conserve les informations de connexion dans un fichier séparé pour le nom de profil indiqué, ce qui permet de rester connecté à un compte de test en parallèle du compte principal. Les caractères interdits dans les noms de fichiers sont supprimés. |
| `--videoplayer-debug` | Active la journalisation détaillée du moteur vidéo VLC, utile pour diagnostiquer le mauvais fonctionnement du lecteur vidéo d’un monde. |
