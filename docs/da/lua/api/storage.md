---
title: "Lager"
description: "Den globale værdi Storage giver hvert stykke indhold et offentligt JSON-lager og et krypteret privat lager på den lokale spillers computer samt læseadgang til andet indholds offentlige lagre."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Med `Storage` kan et script gemme data mellem spilsessioner. `Storage.Public` og `Storage.Private` gemmer nøgler og værdier for den pågældende avatar, prop eller verden på den lokale spillers computer. Kun indholdets ejer kan skrive til lagrene. Spillet skriver selv ændringerne til disken, så der er ingen `Save()`-metode.

## Sådan fungerer lagring

Hver klient har sine egne filer. Et lager hører til den lokale bruger og ét asset-id, så hver spiller har sin egen kopi af dine data. Det er værd at huske for avatarer. Et script på en anden spillers avatar læser den lokale spillers fil for den pågældende avatar.

Filerne ligger i spillets mappe til vedvarende data under `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. Det offentlige lager ligger i `public.json`, og det private ligger i `private.dat`.

| Indhold | Størrelsesgrænse pr. lager |
| --- | --- |
| Avatar | 100 KiB (102400 byte) |
| Prop | 100 KiB (102400 byte) |
| Verden | 4 MiB (4194304 byte) |

Kun dine data tæller med i grænsen. Filhoveder og ekstra data fra krypteringen tæller ikke med.

### Lagring på disk

Ændringer bliver i hukommelsen, indtil spillet skriver dem til disken. Det tjekker hvert femte sekund, om der er ændringer at skrive, og skriver højst til det samme lager én gang hvert 30. sekund. Spillet gemmer også, når det sidste script, der bruger lageret, forsvinder, og når spillet afsluttes.

### Hvem har adgang til hvad?

| Handling | Hvornår den er tilladt |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Altid. |
| `Set*`, `Clear()` | Scriptet kører i en lokal ejerkontekst (alle verdensscripts samt scripts på din egen avatar eller prop). |
| `Storage.Private` | Samme regel som ved skrivning. Hvis du forsøger at læse det private lager fra en anden spillers avatar eller prop, udløser det en undtagelse. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Lagerobjektet tilhører det indhold, scriptet selv kører på. |

## Den globale værdi Storage

| Medlem | Beskrivelse |
| --- | --- |
| `Storage.Public` | Det [offentlige lager](#public-bin). |
| `Storage.Private` | Det [private lager](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Et [skrivebeskyttet offentligt lager](#read-only-public-bin), der tilhører andet indhold. |

## Lagerets medlemmer [#bin-members]

Begge lagre har de samme medlemmer.

### Egenskaber

| Navn | Type | Beskrivelse |
| --- | --- | --- |
| `HasData` | `bool` | Om spillet fandt og indlæste en fil. |
| `SizeAllowed` | `int` | Det maksimale antal byte i lageret (se tabellen ovenfor). |
| `CurrentSize` | `int` | Det antal byte, lageret bruger lige nu. |
| `Path` | `string` | Den fulde sti til filen. |
| `IsEncrypted` | `bool` | `true` for det private lager, `false` for det offentlige lager. |

### Metoder

| Navn | Beskrivelse |
| --- | --- |
| `GetBoolean(string key) : bool?` | Værdien som en boolesk værdi, eller `nil`, hvis den mangler. |
| `GetNumber(string key) : number?` | Værdien som et tal, eller `nil`, hvis den mangler. |
| `GetString(string key) : string?` | Værdien som en tekststreng, eller `nil`, hvis den mangler. |
| `GetTable(string key) : table?` | Værdien som en tabel, eller `nil`, hvis den mangler. |
| `HasValue(string key) : bool` | Om nøglen findes. |
| `SetBoolean(string key, bool? value) : void` | Sætter en boolesk værdi. Angiv `nil` for at fjerne nøglen. |
| `SetNumber(string key, number? value) : void` | Sætter et tal. Angiv `nil` for at fjerne nøglen. |
| `SetString(string key, string? value) : void` | Sætter en tekststreng. Angiv `nil` for at fjerne nøglen. |
| `SetTable(string key, table? value) : void` | Sætter en tabel. Angiv `nil` for at fjerne nøglen. |
| `Clear() : void` | Fjerner alle nøgler. |

:::caution
`SetTable` gemmer kun `nil`, tal, booleske værdier, tekststrenge og tabeller. Det gælder også i indlejrede tabeller. Funktionen springer funktioner, korutiner og userdata over uden at give besked.
:::

## Offentligt lager [#public-bin]

`Storage.Public` gemmes som JSON i klartekst. Brug det til indstillinger, som brugeren skal kunne redigere i hånden, og til data, som andet indhold skal kunne læse.

## Privat lager [#private-bin]

`Storage.Private` gemmes som krypterede binære data og er beregnet til ting som point eller fremskridt, som brugeren ikke skal kunne redigere uden videre. Filen ligger stadig på brugerens computer og kan derfor manipuleres. Se [Sikkerhed](../security#persistence).

## Skrivebeskyttet offentligt lager [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` åbner et andet assets offentlige lager til læsning. Det lager, du får tilbage, har kun `HasData`, `HasValue` og `Get*`-metoderne. Hvis filen ikke findes, er `HasData` sat til `false`. En ugyldig GUID-streng udløser en fejl.

Parameteren `contentType` er en værdi af typen `CVR.CVRContentType`, så indlæs først modulet `CVR`.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Du kan bruge værdierne `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` og `CVR.CVRContentType.World`.

Du finder et komplet script i eksemplet [Vedvarende lagring](../examples/persistence).
