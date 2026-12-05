---
title: "InstancesAPI"
description: "Globalny obiekt InstancesAPI udostępnia ping, stan połączenia, informację o instancji domowej oraz identyfikator, nazwę i poziom prywatności bieżącej instancji."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

Za pomocą `InstancesAPI` sprawdzisz ping i stan połączenia, a także identyfikator, nazwę i poziom prywatności instancji, z którą masz połączenie. Możesz też sprawdzić, czy jest to twoja instancja domowa. Jeśli chcesz reagować na zmiany połączenia, użyj [zdarzeń instancji](./events#instances-events).

## Właściwości statyczne

| Nazwa | Opis |
| --- | --- |
| `Ping : int` | Ping do serwera gry. |
| `IsConnected : bool` | Czy lokalny gracz jest połączony z serwerem gry. |
| `IsHomeInstance : bool` | Czy to instancja świata domowego lokalnego gracza. |
| `InstanceID : string` | Identyfikator bieżącej instancji. |
| `InstanceName : string` | Nazwa bieżącej instancji (nazwa wyświetlana i identyfikator). |
| `InstancePrivacy : string` | Poziom prywatności instancji jako ciąg znaków. Możliwe wartości to `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` lub `GroupPublic` (`Invalid`, gdy poziom prywatności jest nieznany). |
