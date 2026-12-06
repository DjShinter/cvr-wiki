---
title: "InstancesAPI"
description: "Globalny obiekt InstancesAPI udostępnia ping, stan połączenia, flagę instancji domowej oraz identyfikator, nazwę i poziom prywatności bieżącej instancji."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI` udostępnia ping, stan połączenia oraz informacje o instancji, z którą klient jest połączony. Oprócz identyfikatora, nazwy i poziomu prywatności można odczytać flagę wskazującą, czy jest to instancja domowa lokalnego gracza. Aby skrypt reagował na zmiany połączenia, użyj również [zdarzeń instancji](./events#instances-events).

## Właściwości statyczne [#static-properties]

| Nazwa | Opis |
| --- | --- |
| `Ping : int` | Ping do serwera gry. |
| `IsConnected : bool` | Informacja o tym, czy lokalny gracz ma połączenie z serwerem gry. |
| `IsHomeInstance : bool` | Informacja o tym, czy bieżąca instancja należy do świata domowego lokalnego gracza. |
| `InstanceID : string` | Identyfikator bieżącej instancji. |
| `InstanceName : string` | Nazwa bieżącej instancji, złożona z nazwy wyświetlanej i identyfikatora. |
| `InstancePrivacy : string` | Poziom prywatności instancji wyrażony ciągiem znaków `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` lub `GroupPublic`. Gdy poziom prywatności jest nieznany, właściwość ma wartość `Invalid`. |
