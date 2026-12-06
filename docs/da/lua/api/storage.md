---
title: "Lager"
description: "Den globale værdi Storage giver hvert asset et offentligt JSON-lager og et krypteret privat lager på den lokale spillers computer samt læseadgang til andre assets offentlige lagre."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

`Storage` gør det muligt for et script at gemme data fra én spilsession til den næste. `Storage.Public` og `Storage.Private` gemmer nøgler og værdier for den pågældende avatar, prop eller verden på den lokale spillers computer, og kun indholdets ejer kan skrive til lagrene. Spillet skriver selv ændringerne til disken, så API'et har ingen `Save()`-metode.

## Lagerets opbygning [#how-storage-works]

Hver klient gemmer sine egne filer, og fordi et lager er knyttet til både den lokale bruger og ét asset-id, har hver spiller sin egen kopi af dataene. Et script på en anden spillers avatar læser derfor kun den lokale spillers fil for den pågældende avatar.

Filerne ligger under `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/` i spillets mappe til vedvarende data. Det offentlige lager ligger i `public.json`, mens det private ligger i `private.dat`.

| Indhold | Størrelsesgrænse pr. lager |
| --- | --- |
| Avatar | 100 KiB (102400 byte) |
| Prop | 100 KiB (102400 byte) |
| Verden | 4 MiB (4194304 byte) |

Kun selve dataene tæller med i lagerkvoten, som hverken omfatter filhoveder eller de ekstra data fra krypteringen.

### Lagring på disk [#saving]

Ændringerne bliver i hukommelsen, indtil spillet skriver dem til disken. Spillet kontrollerer hvert femte sekund, om der er ændringer, og skriver højst til det enkelte lager én gang hvert 30. sekund. Spillet gemmer også, når det sidste script holder op med at bruge lageret, og når spillet afsluttes.

### Adgang til lageret [#who-can-do-what]

| Handling | Betingelse for adgang |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Altid. |
| `Set*`, `Clear()` | Scriptet kører i en lokal ejerkontekst, dvs. i en verden, på den lokale spillers avatar eller på en prop, som den lokale spiller har spawnet. |
| `Storage.Private` | Samme adgangskrav som ved skrivning. Et forsøg på at læse det private lager fra en anden spillers avatar eller prop udløser derfor en undtagelse. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Lagerobjektet tilhører det samme indhold som scriptet. |

## Den globale værdi Storage [#storage-global]

| Medlem | Beskrivelse |
| --- | --- |
| `Storage.Public` | Det [offentlige lager](#public-bin). |
| `Storage.Private` | Det [private lager](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Et [skrivebeskyttet offentligt lager](#read-only-public-bin) fra andet indhold. |

## Lagerets medlemmer [#bin-members]

Begge lagre har de samme medlemmer.

### Egenskaber [#properties]

| Navn | Type | Beskrivelse |
| --- | --- | --- |
| `HasData` | `bool` | Angiver, om spillet fandt og indlæste lagerfilen. |
| `SizeAllowed` | `int` | Det antal byte, lageret højst må fylde. Se tabellen ovenfor. |
| `CurrentSize` | `int` | Antal byte i brug. |
| `Path` | `string` | Den fulde sti til lagerfilen. |
| `IsEncrypted` | `bool` | `true` for det private lager og `false` for det offentlige. |

### Metoder [#methods]

| Navn | Beskrivelse |
| --- | --- |
| `GetBoolean(string key) : bool?` | Den booleske værdi for nøglen eller `nil`, hvis nøglen mangler. |
| `GetNumber(string key) : number?` | Tallet for nøglen eller `nil`, hvis nøglen mangler. |
| `GetString(string key) : string?` | Strengen for nøglen eller `nil`, hvis nøglen mangler. |
| `GetTable(string key) : table?` | Tabellen for nøglen eller `nil`, hvis nøglen mangler. |
| `HasValue(string key) : bool` | Angiver, om nøglen findes. |
| `SetBoolean(string key, bool? value) : void` | Gemmer en boolesk værdi under nøglen eller fjerner nøglen, hvis værdien er `nil`. |
| `SetNumber(string key, number? value) : void` | Gemmer et tal under nøglen eller fjerner nøglen, hvis værdien er `nil`. |
| `SetString(string key, string? value) : void` | Gemmer en streng under nøglen eller fjerner nøglen, hvis værdien er `nil`. |
| `SetTable(string key, table? value) : void` | Gemmer en tabel under nøglen eller fjerner nøglen, hvis værdien er `nil`. |
| `Clear() : void` | Fjerner alle nøgler fra lageret. |

:::caution
`SetTable` gemmer kun `nil`, tal, booleske værdier, strenge og tabeller. Det gælder også værdier i indlejrede tabeller. Metoden udelader andre værdier, herunder funktioner, korutiner og userdata, uden at give besked.
:::

## Offentligt lager [#public-bin]

`Storage.Public` gemmes som JSON i klartekst og egner sig til indstillinger, som brugeren kan have brug for at redigere manuelt, og til data, du vil gøre tilgængelige for andet indhold.

## Privat lager [#private-bin]

`Storage.Private` gemmes som krypterede binære data og er beregnet til at gemme f.eks. point eller fremskridt, som brugeren ikke skal kunne ændre uden videre. Filen ligger dog på brugerens computer, så den kan stadig manipuleres. Se [Sikkerhed](../security#persistence).

## Skrivebeskyttet offentligt lager [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` åbner et andet assets offentlige lager med læseadgang, og det returnerede lager har kun `HasData`, `HasValue` og `Get*`-metoderne. Mangler filen, er `HasData` lig med `false`, mens et ugyldigt GUID angivet som streng udløser en fejl.

Da `contentType` skal være en værdi af typen `CVR.CVRContentType`, skal modulet `CVR` være indlæst først.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

De mulige værdier er `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` og `CVR.CVRContentType.World`.

Eksemplet [Vedvarende lagring](../examples/persistence) viser et komplet script.
