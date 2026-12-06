---
title: "InstancesAPI"
description: "Informations accessibles par la variable globale InstancesAPI, dont le ping, l’état de la connexion, le statut d’instance d’accueil, l’identifiant, le nom et la visibilité de l’instance actuelle."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

La variable globale `InstancesAPI` indique le ping et l’état de la connexion, ainsi que l’identifiant, le nom et la visibilité de l’instance actuelle. Elle précise également s’il s’agit de l’instance d’accueil du joueur local. Pour réagir à un changement de connexion, utilisez-la avec les [événements d’instance](./events#instances-events).

## Propriétés statiques [#static-properties]

| Nom | Description |
| --- | --- |
| `Ping : int` | Ping vers le serveur de jeu. |
| `IsConnected : bool` | Indique si le joueur local est connecté au serveur de jeu. |
| `IsHomeInstance : bool` | Indique si l’instance est celle du monde d’accueil du joueur local. |
| `InstanceID : string` | Identifiant de l’instance actuelle. |
| `InstanceName : string` | Nom de l’instance actuelle (nom affiché et identifiant). |
| `InstancePrivacy : string` | Visibilité de l’instance sous forme de chaîne. Les valeurs possibles sont `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` ou `GroupPublic` (`Invalid` si elle est inconnue). |
