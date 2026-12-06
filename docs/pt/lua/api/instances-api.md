---
title: "InstancesAPI"
description: "A variável global InstancesAPI informa o ping e o estado da conexão, sinaliza se a instância é a do mundo inicial e fornece o ID, o nome e a privacidade da instância atual."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI` informa o ping, o estado da conexão, o ID, o nome e a privacidade da instância à qual o jogador local está conectado, além de indicar se ela é a instância do mundo inicial desse jogador. Para reagir a mudanças na conexão, use a API em conjunto com os [eventos de instância](./events#instances-events).

## Propriedades estáticas [#static-properties]

| Nome | Descrição |
| --- | --- |
| `Ping : int` | Ping até o servidor do jogo. |
| `IsConnected : bool` | Indica se o jogador local está conectado ao servidor do jogo. |
| `IsHomeInstance : bool` | Indica se esta é a instância do mundo inicial do jogador local. |
| `InstanceID : string` | ID da instância atual. |
| `InstanceName : string` | Nome da instância atual (nome de exibição e ID). |
| `InstancePrivacy : string` | Privacidade da instância em formato de string. Os valores são `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` ou `GroupPublic` (`Invalid` quando desconhecida). |
