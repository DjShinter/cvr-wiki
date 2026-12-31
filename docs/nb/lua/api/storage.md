---
title: "Lagring"
description: "Den globale verdien Storage gir hvert innholdselement et offentlig JSON-lager og et kryptert privat lager på den lokale spillerens maskin, samt lesetilgang til offentlige lagre for annet innhold."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

Med `Storage` kan et skript ta vare på innstillinger, poengrekorder eller framdrift i en verden mellom økter. `Storage.Public` og `Storage.Private` er nøkkelverdilagre for den aktuelle avataren, proppen eller verdenen på den lokale spillerens maskin. Bare innholdets eier kan skrive til dem. Spillet skriver selv endringene til disk, så det finnes ingen `Save()`-metode du trenger å kalle.

## Lagringsmodell [#how-storage-works]

Hver spillers maskin har sine egne filer, og ingenting deles over nettverket. Et lager er knyttet til den lokale brukeren og én ressurs-ID, slik at hver spiller har sin egen kopi av dataene. Husk dette for avatarer og propper der innstillingen for å kjøre skriptet bare for eieren er slått av. Et skript på en annen spillers avatar leser den lokale spillerens fil for avataren, uavhengig av hvem som bruker den.

Filene ligger i spillets datamappe, `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` i Windows, under `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\`. Det offentlige lageret ligger i `public.json`, og det private i `private.dat`. Med `Storage.Public.Path` kan skriptet hente hele filstien.

| Innhold | Størrelsesgrense per lager |
| --- | --- |
| Avatar | 100 KiB (102400 byte) |
| Prop | 100 KiB (102400 byte) |
| Verden | 4 MiB (4194304 byte) |

Bare dine egne data teller mot grensen. Filhoder og ekstra plass til kryptering kommer i tillegg.

### Lagring til disk [#saving]

Endringene blir liggende i minnet til spillet skriver dem til disk. Spillet ser etter endringer hvert femte sekund og skriver et endret lager høyst én gang hvert 30. sekund. Spillet lagrer også når det siste skriptet som bruker lageret, forsvinner (proppen slettes eller avataren eller verdenen lastes ut), og når spillet avsluttes. Hvis spillet krasjer, går endringene siden siste skriving tapt.

### Tilgangskrav [#who-can-do-what]

| Operasjon | Når den er tillatt |
| --- | --- |
| `Get*`, `HasValue`, `HasData`, `CurrentSize`, `SizeAllowed`, `Path`, `IsEncrypted` på `Storage.Public` | Alltid. |
| `Set*` og `Clear()` på begge lagre | Den lokale spilleren eier innholdet (alle verdensskript, egen avatar og egen prop). |
| Alle operasjoner på `Storage.Private`, også lesing | Samme krav om eierskap. På en annen spillers avatar eller prop gir selv lesing av `Storage.Private` en feil. |
| `Storage.GetPublicStorage(...)` | Alltid. |

Når innstillingen for å kjøre skriptet bare for eieren er slått på, kjører bare eieren avatar- eller propskriptet. Disse begrensningene får derfor først betydning når du slår av innstillingen. [Kontekst og tillatelser](./context-and-permissions) forklarer innstillingen.

## Den globale verdien Storage [#storage-global]

| Medlem | Beskrivelse |
| --- | --- |
| `Storage.Public` | Det [offentlige lageret](#public-bin). |
| `Storage.Private` | Det [private lageret](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Et [skrivebeskyttet offentlig lager](#read-only-public-bin) for annet innhold. |

## Lagerets medlemmer [#bin-members]

Begge lagrene har de samme medlemmene.

### Egenskaper [#properties]

| Navn | Type | Beskrivelse |
| --- | --- | --- |
| `HasData` | `bool` | Om spillet fant en fil og lastet den inn. |
| `SizeAllowed` | `int` | Tillatt størrelse i byte for dette lageret (se tabellen over). |
| `CurrentSize` | `int` | Størrelsen på lagerets data sist spillet lagret dem. Det offentlige lageret setter også verdien når filen lastes inn. For det private lageret er verdien `0` frem til første lagring. Verdien endres ikke når du kaller `Set*`. |
| `Path` | `string` | Fullstendig filsti. |
| `IsEncrypted` | `bool` | `true` for det private lageret, `false` for det offentlige. |

### Metoder [#methods]

| Navn | Beskrivelse |
| --- | --- |
| `GetBoolean(string key) : bool?` | Verdien som en boolsk verdi, eller `nil` hvis den mangler. |
| `GetNumber(string key) : number?` | Verdien som et tall, eller `nil` hvis den mangler. |
| `GetString(string key) : string?` | Verdien som en streng, eller `nil` hvis den mangler. |
| `GetTable(string key) : table?` | Verdien som en tabell, eller `nil` hvis den mangler. |
| `HasValue(string key) : bool` | Om nøkkelen finnes. |
| `SetBoolean(string key, bool? value) : void` | Setter en boolsk verdi eller fjerner nøkkelen med `nil`. |
| `SetNumber(string key, number? value) : void` | Setter et tall eller fjerner nøkkelen med `nil`. |
| `SetString(string key, string? value) : void` | Setter en streng eller fjerner nøkkelen med `nil`. |
| `SetTable(string key, table? value) : void` | Lagrer en kopi av tabellen eller fjerner nøkkelen med `nil`. |
| `Clear() : void` | Fjerner alle nøkler. |

:::caution
`SetTable` fjerner uten varsel alle verdier i tabellen (og i nøstede tabeller) som ikke er `nil`, tall, boolske verdier, strenger eller tabeller. Funksjoner, korutiner og userdata som vektorer eller GameObjects lagres ikke, så lagre `x`, `y` og `z` som tall i stedet for en `Vector3`.

Hvis en tabell har en oppføring med indeks `1`, beholder `SetTable` bare listedelen (`[1]`, `[2]` og så videre, frem til første hull) og forkaster alle andre nøkler i tabellen, også de navngitte. Samme regel gjelder nøstede tabeller. Hold lister og navngitte felt i hver sin tabell, for eksempel `{ items = {1, 2, 3}, count = 3 }`.
:::

`SetTable` lagrer en kopi, så endringer du gjør i din egen tabell etterpå, påvirker ikke de lagrede dataene. Kall `SetTable` på nytt etter at du har endret tabellen.

## Offentlig lager [#public-bin]

Spillet lagrer `Storage.Public` som JSON i klartekst. Bruk dette lageret til innstillinger brukeren kan ønske å redigere for hånd, og til data annet innhold skal kunne lese.

## Privat lager [#private-bin]

`Storage.Private` lagres som krypterte binærdata og er beregnet på tilstand brukeren ikke skal kunne endre uten videre, som poengsummer eller framdrift. Lageret ligger likevel på brukerens maskin og kan manipuleres (se [Sikkerhet](../security#persistence)).

## Skrivebeskyttet offentlig lager [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` åpner det offentlige lageret til en annen ressurs for lesing, for eksempel slik at en prop kan lese innstillinger en verden har lagret for samme spiller. Lageret som returneres, har bare `HasData`, `HasValue` og `Get*`-metodene. Hvis filen mangler, er `HasData` lik `false`. En streng som ikke er en gyldig GUID, gir en feil og stopper skriptet, så send aldri brukerens inndata direkte til metoden.

Siden `contentType` er en verdi av typen `CVR.CVRContentType`, må du først laste inn modulen `CVR`.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Verdiene er `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` og `CVR.CVRContentType.World`.

## Feil ved lagring [#when-saving-goes-wrong]

Ved problemer med lagring skriver spillet til `Player.log` uten å utløse en feil i skriptet. Hvis et lager er større enn grensen når spillet prøver å lagre det, hopper spillet over lagringen. Filen på disk beholder det gamle innholdet, og loggen får en linje som begynner med `Failed to save the persistence file`. `CurrentSize` oppdateres bare når spillet lagrer lageret. Verdien gjenspeiler derfor ikke endringene med én gang, og ved mislykket lagring beholder den størrelsen fra siste vellykkede lagring. Spillet prøver heller ikke på nytt før du endrer lageret. Sett selv en grense for lister som vokser, for eksempel ved å begrense antall oppføringer.

Hvis en fil ikke kan leses når innholdet lastes inn, starter spillet med et tomt lager, beholder den skadede filen i samme mappe med `.broken.load` lagt til i filnavnet, og logger `Failed to load the persistence file ... The file has been Reset...`. Skriptet leser `HasData` som `false`, akkurat som ved første kjøring.

## Testing [#testing]

For å teste første kjøring på nytt, slett mappen til ressursen din under `Persistence` mens innholdet ikke er lastet inn, for eksempel når spillet er avsluttet. Ellers skriver spillet eventuelle ulagrede endringer tilbake når innholdet lastes ut. Den raskeste måten å sjekke hva skriptet har lagret, er å åpne `public.json` i et tekstredigeringsprogram.

Se [eksemplet på varig lagring](../examples/persistence) for et komplett skript.
