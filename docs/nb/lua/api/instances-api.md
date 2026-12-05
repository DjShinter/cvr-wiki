---
title: "InstancesAPI"
description: "Den globale verdien InstancesAPI gir deg ping, tilkoblingsstatus og informasjon om gjeldende instans, inkludert ID, navn, tilgangsnivå og om det er hjemmeinstansen din."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

Med `InstancesAPI` kan du lese ping og tilkoblingsstatus for instansen du er koblet til, sjekke om det er hjemmeinstansen din og hente ID, navn og tilgangsnivå. Bruk [instanshendelsene](./events#instances-events) hvis skriptet skal reagere på endringer i tilkoblingen.

## Statiske egenskaper

| Navn | Beskrivelse |
| --- | --- |
| `Ping : int` | Ping til spillserveren. |
| `IsConnected : bool` | Om den lokale spilleren er koblet til spillserveren. |
| `IsHomeInstance : bool` | Om dette er instansen av hjemverdenen til den lokale spilleren. |
| `InstanceID : string` | ID-en til gjeldende instans. |
| `InstanceName : string` | Navnet på gjeldende instans (visningsnavn og ID). |
| `InstancePrivacy : string` | Instansens tilgangsnivå som tekststreng. Verdien er `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` eller `GroupPublic` (`Invalid` når nivået er ukjent). |
