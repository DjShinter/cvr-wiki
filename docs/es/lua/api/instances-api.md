---
title: "InstancesAPI"
description: "La variable global InstancesAPI y los datos que ofrece sobre la instancia actual, desde el ping y el estado de la conexión hasta el indicador de instancia de inicio, el ID, el nombre y la privacidad."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI` permite consultar el ping y el estado de la conexión con la instancia actual, saber si se trata de la instancia de inicio del jugador local y obtener su ID, nombre y nivel de privacidad. Para responder a cambios en la conexión, esta API se usa junto con los [eventos de instancia](./events#instances-events).

## Propiedades estáticas [#static-properties]

| Nombre | Descripción |
| --- | --- |
| `Ping : int` | Ping al servidor del juego. |
| `IsConnected : bool` | Indica si el jugador local está conectado al servidor del juego. |
| `IsHomeInstance : bool` | Indica si la instancia actual es la del mundo de inicio del jugador local. |
| `InstanceID : string` | Identificador de la instancia actual. |
| `InstanceName : string` | Nombre de la instancia actual, compuesto por el nombre visible y el ID. |
| `InstancePrivacy : string` | Cadena que indica el nivel de privacidad de la instancia. Los valores posibles son `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` y `GroupPublic` (`Invalid` si se desconoce el nivel de privacidad). |
