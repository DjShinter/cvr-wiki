---
title: "InstancesAPI"
description: "La variable globale InstancesAPI donne accès au ping, à l’état de la connexion, à l’indicateur d’instance d’accueil ainsi qu’à l’identifiant, au nom et à la visibilité de l’instance actuelle."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI` vous renseigne sur l’instance à laquelle vous êtes connecté. Vous pouvez lire le ping, l’état de la connexion, l’identifiant, le nom et la visibilité de l’instance, et vérifier s’il s’agit de votre instance d’accueil. Pour réagir aux changements de connexion, utilisez aussi les [événements d’instance](./events#instances-events).

## Propriétés statiques

| Nom | Description |
| --- | --- |
| `Ping : int` | Ping vers le serveur de jeu. |
| `IsConnected : bool` | Indique si le joueur local est connecté au serveur de jeu. |
| `IsHomeInstance : bool` | Indique si l’instance est celle du monde d’accueil du joueur local. |
| `InstanceID : string` | Identifiant de l’instance actuelle. |
| `InstanceName : string` | Nom de l’instance actuelle (nom affiché et identifiant). |
| `InstancePrivacy : string` | Visibilité de l’instance sous forme de chaîne. Les valeurs possibles sont `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` ou `GroupPublic` (`Invalid` si elle est inconnue). |
