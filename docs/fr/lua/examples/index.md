---
title: "Exemples de scripts Lua"
description: "Des scripts Lua complets pour ChilloutVR, avec le type de contenu auquel ils sont destinés, leur configuration et les étapes de test."
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

Chaque exemple comprend un script complet pour un composant `CVR Lua ClientBehaviour`, sa configuration et les résultats attendus lors des tests. Chaque script est destiné à un type de contenu précis, car les actions autorisées dépendent de son emplacement sur un avatar, un prop ou un monde (voir [Contexte et autorisations](/lua/api/context-and-permissions/)). Consultez les indications de chaque exemple avant de le réutiliser dans un autre contexte.

| Exemple | Contenu | Fonctionnement |
|---------|---------|--------------|
| [Cube farceur](/lua/examples/funny-cube/) | Prop | Fait tourner un prop autour d’un axe aléatoire et le déplace. |
| [Désactivation d’un GameObject dans l’instance d’accueil](/lua/examples/instances-disable-go-in-home/) | Tous | Masque un objet dans l’instance d’accueil du joueur. |
| [Téléportation hors de l’eau](/lua/examples/player-teleport-away-from-water/) | Monde | Téléporte le joueur lorsqu’il est entièrement immergé. |
| [Propulsion du joueur avec les pouces levés](/lua/examples/player-thumbs-up-launch/) | Monde | Propulse le joueur vers le haut lorsqu’il lève les deux pouces. |
| [Lancer de rayon depuis le point de vue du joueur](/lua/examples/viewpoint-raycast/) | Avatar | Lance un rayon depuis le point de vue du joueur qui porte l’avatar. |
| [Images de profil et d’avatar](/lua/examples/player-profile-picture/) | Tous | Affiche les images de profil et d’avatar du joueur sur deux plans. |
| [Stockage persistant](/lua/examples/persistence/) | Monde | Enregistre et charge les paramètres et la progression sur l’ordinateur du joueur. |
| [Génération d’un maillage en jeu (cube oscillant)](/lua/examples/runtime-mesh-gen/) | Monde | Crée et anime un maillage par le code. |
| [Envoi d’événements personnalisés à un script](/lua/examples/sending-events-to-a-script/) | Tous | Appelle une fonction d’un autre script. |

Pour tester un exemple, envoyez le contenu avec le CCK et chargez-le en jeu sur la branche public-scripting ou public-nightly. Les messages produits par `print` et les erreurs du script apparaissent dans la console Lua du menu principal et dans `Player.log`. Un script interrompu par une erreur reste arrêté jusqu’à la réapparition du prop, au rechargement de l’avatar ou au retour dans l’instance du monde.
