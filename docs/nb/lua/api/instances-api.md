---
title: "InstancesAPI"
description: "Den globale verdien InstancesAPI gir tilgang til ping, tilkoblingsstatus og instansens ID, navn og tilgangsnivå, og angir om instansen er en hjemmeinstans."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI` gir tilgang til ping, tilkoblingsstatus, ID, navn og tilgangsnivå for instansen den lokale spilleren er koblet til, og viser om det er spillerens hjemmeinstans. Kombiner API-et med [instanshendelsene](./events#instances-events) hvis skriptet skal reagere på endringer i tilkoblingen.

## Statiske egenskaper [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `Ping : int` | Ping til spillserveren. |
| `IsConnected : bool` | Angir om den lokale spilleren er koblet til spillserveren. |
| `IsHomeInstance : bool` | Angir om dette er hjemmeinstansen til den lokale spilleren. |
| `InstanceID : string` | Gjeldende instans-ID. |
| `InstanceName : string` | Navnet på gjeldende instans, satt sammen av visningsnavn og ID. |
| `InstancePrivacy : string` | Instansens tilgangsnivå som tekststreng. Mulige verdier er `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` og `GroupPublic` (`Invalid` hvis nivået er ukjent). |
