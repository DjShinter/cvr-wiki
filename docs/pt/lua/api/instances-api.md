---
title: "InstancesAPI"
description: "A variável global InstancesAPI informa o ping, o estado da conexão, se a instância é a do mundo inicial, além do ID, do nome e da privacidade da instância atual."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

Use `InstancesAPI` para consultar o ping, o estado da conexão e o ID, o nome e a privacidade da instância à qual você está conectado. A API também informa se essa instância é a do seu mundo inicial. Para reagir a mudanças na conexão, use também os [eventos de instância](./events#instances-events).

## Propriedades estáticas

| Nome | Descrição |
| --- | --- |
| `Ping : int` | Ping até o servidor do jogo. |
| `IsConnected : bool` | Indica se o jogador local está conectado ao servidor do jogo. |
| `IsHomeInstance : bool` | Indica se esta é a instância do mundo inicial do jogador local. |
| `InstanceID : string` | ID da instância atual. |
| `InstanceName : string` | Nome da instância atual (nome de exibição e ID). |
| `InstancePrivacy : string` | Privacidade da instância em formato de string. Os valores são `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` ou `GroupPublic` (`Invalid` quando desconhecida). |
