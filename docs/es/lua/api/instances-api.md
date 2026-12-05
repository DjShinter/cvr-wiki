---
title: "InstancesAPI"
description: "La variable global InstancesAPI expone el ping, el estado de la conexión, el indicador de instancia de inicio y el ID, el nombre y la privacidad de la instancia actual."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

Con `InstancesAPI` puedes consultar el ping, el estado de la conexión, el ID, el nombre y la privacidad de la instancia a la que te conectaste, además de saber si es tu instancia de inicio. Combínala con los [eventos de instancia](./events#instances-events) si quieres reaccionar a los cambios en la conexión.

## Propiedades estáticas

| Nombre | Descripción |
| --- | --- |
| `Ping : int` | Ping al servidor del juego. |
| `IsConnected : bool` | Indica si el jugador local tiene conexión con el servidor del juego. |
| `IsHomeInstance : bool` | Indica si esta es la instancia del mundo de inicio del jugador local. |
| `InstanceID : string` | ID de la instancia actual. |
| `InstanceName : string` | Nombre de la instancia actual (nombre visible e ID). |
| `InstancePrivacy : string` | Privacidad de la instancia expresada como cadena. Puede ser `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` o `GroupPublic` (`Invalid` si se desconoce). |
