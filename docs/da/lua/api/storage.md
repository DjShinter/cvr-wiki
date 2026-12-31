---
title: "Lager"
description: "Den globale værdi Storage giver hvert asset et offentligt JSON-lager og et krypteret privat lager på den lokale spillers computer samt læseadgang til andet indholds offentlige lagre."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

Med `Storage` kan et script huske data mellem spilsessioner, f.eks. indstillinger, en rekord eller fremskridt i en verden. `Storage.Public` og `Storage.Private` er nøgle-værdi-lagre for den pågældende avatar, prop eller verden på den lokale spillers computer. Kun indholdets ejer har skriveadgang. Spillet skriver selv ændringerne til disken, så der findes ingen `Save()`-metode, du skal kalde.

## Lagerets opbygning [#how-storage-works]

Hver spiller har sine egne filer på computeren, og der deles ingen data over netværket. Et lager er knyttet til den lokale bruger og til ét asset-id, så hver spiller har sin egen kopi af dine data. Vær opmærksom på dette for avatarer og props, hvor indstillingen for kun at køre scriptet hos ejeren er slået fra. Et script på en anden spillers avatar læser den lokale spillers fil for avataren frem for filen hos den spiller, der bruger den.

Filerne ligger i spillets datamappe, `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` i Windows, under `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\`. Det offentlige lager ligger i `public.json`, og det private lager ligger i `private.dat`. Scriptet kan få den fulde sti via `Storage.Public.Path`.

| Indhold | Størrelsesgrænse pr. lager |
| --- | --- |
| Avatar | 100 KiB (102400 byte) |
| Prop | 100 KiB (102400 byte) |
| Verden | 4 MiB (4194304 byte) |

Kun dine data tæller med i grænsen. Filhoveder og ekstra data fra krypteringen tæller ikke med.

### Lagring på disk [#saving]

Ændringerne bliver i hukommelsen, indtil spillet skriver dem til disken. Spillet kontrollerer for ændringer hvert femte sekund og skriver et ændret lager højst én gang hvert 30. sekund. Det skriver også, når det sidste script, der bruger lageret, fjernes (proppen slettes, avataren eller verdenen fjernes fra klienten), og når spillet afsluttes. Hvis spillet går ned, går ændringer siden sidste skrivning tabt.

### Adgang til lageret [#who-can-do-what]

| Handling | Tilladt når |
| --- | --- |
| `Get*`, `HasValue`, `HasData`, `CurrentSize`, `SizeAllowed`, `Path`, `IsEncrypted` på `Storage.Public` | Altid. |
| `Set*` og `Clear()` på begge lagre | Den lokale spiller ejer indholdet: alle verdensscripts, din egen avatar eller din egen prop. |
| Alle handlinger på `Storage.Private`, også læsning | Samme regel, kun ejeren. På en anden spillers avatar eller prop udløser selv læsning af `Storage.Private` en fejl. |
| `Storage.GetPublicStorage(...)` | Altid. |

Når indstillingen for kun at køre scriptet hos ejeren er slået til, kører avatarscripts og propscripts kun hos ejeren. Reglerne får derfor først betydning, når du slår indstillingen fra. Se [Kontekst og tilladelser](./context-and-permissions) for en forklaring på indstillingen.

## Den globale værdi Storage [#storage-global]

| Medlem | Beskrivelse |
| --- | --- |
| `Storage.Public` | Det [offentlige lager](#public-bin). |
| `Storage.Private` | Det [private lager](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Et [skrivebeskyttet offentligt lager](#read-only-public-bin) for andet indhold. |

## Lagrenes medlemmer [#bin-members]

Begge lagre har de samme medlemmer.

### Egenskaber [#properties]

| Navn | Type | Beskrivelse |
| --- | --- | --- |
| `HasData` | `bool` | Om spillet har fundet og indlæst en fil. |
| `SizeAllowed` | `int` | Antal tilladte byte i lageret (se tabellen ovenfor). |
| `CurrentSize` | `int` | Størrelsen på lagerets data, da spillet sidst gemte dem. Spillet sætter også værdien for det offentlige lager, når det indlæser filen, mens værdien for det private lager er `0` frem til første lagring. Værdien ændres ikke ved kald til `Set*`. |
| `Path` | `string` | Filens fulde sti. |
| `IsEncrypted` | `bool` | `true` for det private lager, `false` for det offentlige lager. |

### Metoder [#methods]

| Navn | Beskrivelse |
| --- | --- |
| `GetBoolean(string key) : bool?` | Værdien som en boolesk værdi, eller `nil`, hvis den mangler. |
| `GetNumber(string key) : number?` | Værdien som et tal, eller `nil`, hvis den mangler. |
| `GetString(string key) : string?` | Værdien som en streng, eller `nil`, hvis den mangler. |
| `GetTable(string key) : table?` | Værdien som en tabel, eller `nil`, hvis den mangler. |
| `HasValue(string key) : bool` | Om nøglen findes. |
| `SetBoolean(string key, bool? value) : void` | Sætter en boolesk værdi eller fjerner nøglen med `nil`. |
| `SetNumber(string key, number? value) : void` | Sætter et tal eller fjerner nøglen med `nil`. |
| `SetString(string key, string? value) : void` | Sætter en streng eller fjerner nøglen med `nil`. |
| `SetTable(string key, table? value) : void` | Gemmer en kopi af tabellen eller fjerner nøglen med `nil`. |
| `Clear() : void` | Fjerner alle nøgler. |

:::caution
`SetTable` udelader uden besked alle værdier i tabellen (også i indlejrede tabeller), der hverken er `nil`, et tal, en boolesk værdi, en streng eller en tabel. Metoden gemmer ikke funktioner, korutiner eller userdata som vektorer og GameObjects. Gem derfor `x`, `y` og `z` som tal frem for en `Vector3`.

Hvis en tabel har en post ved indeks `1`, beholder `SetTable` kun listedelen (`[1]`, `[2]` osv., frem til det første hul i listen) og udelader alle andre nøgler i tabellen, også navngivne nøgler. Samme regel gælder for indlejrede tabeller. Hold lister og navngivne felter i hver sin tabel, f.eks. `{ items = {1, 2, 3}, count = 3 }`.
:::

`SetTable` gemmer en kopi, så efterfølgende ændringer af din tabel påvirker ikke de gemte data. Kald `SetTable` igen, når du har ændret tabellen.

## Offentligt lager [#public-bin]

`Storage.Public` gemmes som JSON i klartekst. Lageret egner sig til indstillinger, som brugeren måske vil redigere manuelt, og til data, du vil give andet indhold læseadgang til.

## Privat lager [#private-bin]

`Storage.Private` gemmes som krypterede binære data og er beregnet til tilstand, som brugeren ikke uden videre skal kunne ændre, f.eks. point eller fremskridt. Filen ligger stadig på brugerens computer, så regn med, at dataene kan manipuleres (se [Sikkerhed](../security#persistence)).

## Skrivebeskyttet offentligt lager [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` åbner et andet assets offentlige lager til læsning, så en prop f.eks. kan læse indstillinger, som en verden har gemt for samme spiller. Det returnerede lager har kun `HasData`, `HasValue` og `Get*`-metoderne. Hvis filen ikke findes, er `HasData` lig med `false`. En streng, der ikke er et gyldigt GUID, udløser en fejl og stopper scriptet, så send ikke brugerinput direkte videre til metoden.

Da `contentType` er en værdi af typen `CVR.CVRContentType`, skal modulet `CVR` indlæses først:

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

De mulige værdier er `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` og `CVR.CVRContentType.World`.

## Fejl ved lagring [#when-saving-goes-wrong]

Ved problemer med lagring udløser spillet ingen fejl i scriptet, men skriver i `Player.log`. Hvis lageret overskrider størrelsesgrænsen, når spillet forsøger at gemme det, springer spillet lagringen over. Filen på disken beholder sit tidligere indhold, og loggen får en linje, der begynder med `Failed to save the persistence file`. `CurrentSize` ændres kun, når spillet gemmer lageret, så værdien afspejler først ændringerne efter lagring. Hvis lagringen mislykkes, beholder værdien den senest gemte størrelse. Spillet forsøger først at gemme igen, når scriptet ændrer lageret. Sæt selv en grænse for lister, der vokser, f.eks. et maksimalt antal poster.

Hvis en fil ikke kan læses, når indholdet indlæses, starter spillet med et tomt lager, gemmer den beskadigede fil i samme mappe med `.broken.load` føjet til navnet og skriver `Failed to load the persistence file ... The file has been Reset...` til loggen. Scriptet ser `HasData` som `false`, ligesom ved første kørsel.

## Test [#testing]

Hvis du vil teste den første kørsel igen, så slet assetets mappe under `Persistence`, mens indholdet ikke er indlæst, f.eks. med spillet lukket. Ellers skriver spillet eventuelle ikke-gemte ændringer tilbage, når indholdet fjernes. Den hurtigste måde at kontrollere, hvad scriptet har gemt, er at åbne `public.json` i en teksteditor.

Se eksemplet [Vedvarende lagring](../examples/persistence) for et komplet script.
