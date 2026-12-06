---
title: "Lagring"
description: "Den globale verdien Storage gir hvert innholdselement et offentlig JSON-lager og et kryptert privat lager på den lokale spillerens maskin, med lesetilgang til offentlige lagre for annet innhold."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

`Storage` lar skript ta vare på data mellom økter. For hver avatar, prop eller verden ligger `Storage.Public` og `Storage.Private` på den lokale spillerens maskin, der de lagrer data som nøkkel-verdi-par. Bare innholdets eier kan skrive til lagrene. Spillet skriver selv endringene til disk, så API-et har ingen `Save()`-metode.

## Lagringsmodell [#how-storage-works]

Klienten lagrer filene lokalt og knytter hvert lager til den lokale brukeren og én ressurs-ID. Hver spiller har derfor sin egen kopi av dataene som skriptet lagrer. For avatarer betyr det at et skript på en annen spillers avatar leser den lokale spillerens fil for avataren. Spilleren som bruker avataren, har sin egen fil.

I spillets mappe for varige data ligger lagrene under `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`, med det offentlige lageret i `public.json` og det private i `private.dat`.

| Innhold | Størrelsesgrense per lager |
| --- | --- |
| Avatar | 100 KiB (102400 byte) |
| Prop | 100 KiB (102400 byte) |
| Verden | 4 MiB (4194304 byte) |

Størrelsesgrensen gjelder bare dataene skriptet lagrer. Plassen som går med til filhoder og kryptering, kommer i tillegg.

### Lagring til disk [#saving]

Endringene ligger i minnet frem til spillet skriver dem til disk. Spillet ser etter ventende endringer hvert femte sekund og skriver hvert endrede lager til disk høyst én gang per 30 sekunder. Spillet lagrer også når det siste skriptet som bruker lageret, forsvinner, og når spillet avsluttes.

### Tilgangskrav [#who-can-do-what]

| Operasjon | Når den er tillatt |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Alltid. |
| `Set*`, `Clear()` | Skriptet har lokal eierkontekst. Det gjelder alle verdensskript, skript på avataren den lokale spilleren bruker, og skript på propper spilleren har satt ut. |
| `Storage.Private` | Samme krav som for skriving. Forsøk på å lese det private lageret fra en annen spillers avatar eller prop kaster et unntak. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Lagerobjektet hører til innholdet skriptet er knyttet til. |

## Den globale verdien Storage [#storage-global]

| Medlem | Beskrivelse |
| --- | --- |
| `Storage.Public` | Det [offentlige lageret](#public-bin). |
| `Storage.Private` | Det [private lageret](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Et [skrivebeskyttet offentlig lager](#read-only-public-bin) for annet innhold. |

## Lagerets medlemmer [#bin-members]

Det offentlige og det private lageret har de samme medlemmene.

### Egenskaper [#properties]

| Navn | Type | Beskrivelse |
| --- | --- | --- |
| `HasData` | `bool` | Om spillet fant en fil og lastet den inn. |
| `SizeAllowed` | `int` | Lagerets størrelsesgrense i byte, som oppgitt i tabellen over. |
| `CurrentSize` | `int` | Antall byte som er i bruk. |
| `Path` | `string` | Fullstendig filsti. |
| `IsEncrypted` | `bool` | `true` for det private lageret, `false` for det offentlige. |

### Metoder [#methods]

| Navn | Beskrivelse |
| --- | --- |
| `GetBoolean(string key) : bool?` | Returnerer en boolsk verdi, eller `nil` hvis verdien mangler. |
| `GetNumber(string key) : number?` | Returnerer et tall, eller `nil` hvis verdien mangler. |
| `GetString(string key) : string?` | Returnerer en streng, eller `nil` hvis verdien mangler. |
| `GetTable(string key) : table?` | Returnerer en tabell, eller `nil` hvis verdien mangler. |
| `HasValue(string key) : bool` | Om nøkkelen finnes. |
| `SetBoolean(string key, bool? value) : void` | Lagrer en boolsk verdi eller fjerner nøkkelen hvis du angir `nil`. |
| `SetNumber(string key, number? value) : void` | Lagrer et tall eller fjerner nøkkelen hvis du angir `nil`. |
| `SetString(string key, string? value) : void` | Lagrer en streng eller fjerner nøkkelen hvis du angir `nil`. |
| `SetTable(string key, table? value) : void` | Lagrer en tabell eller fjerner nøkkelen hvis du angir `nil`. |
| `Clear() : void` | Fjerner alle nøkler. |

:::caution
`SetTable` godtar bare `nil`, tall, boolske verdier, strenger og tabeller, også i nøstede tabeller. Metoden forkaster alle andre verdier uten varsel, så funksjoner, korutiner og userdata blir ikke lagret.
:::

## Offentlig lager [#public-bin]

Spillet lagrer `Storage.Public` som JSON i klartekst, slik at lageret passer til innstillinger brukeren kan ønske å redigere for hånd, og til data du vil gjøre lesbare for annet innhold.

## Privat lager [#private-bin]

Spillet lagrer `Storage.Private` som krypterte binærdata. Bruk det til poengsummer, framdrift eller andre data som brukeren ikke skal kunne redigere uten videre. Siden filen ligger på brukerens maskin, kan den likevel manipuleres. Se [Sikkerhet](../security#persistence).

## Skrivebeskyttet offentlig lager [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` åpner det offentlige lageret til en annen ressurs for lesing. Det returnerte lageret gir bare tilgang til `HasData`, `HasValue` og `Get*`-metodene. Hvis filen mangler, er `HasData` lik `false`, mens en ugyldig GUID-streng fører til at kallet mislykkes.

Verdien for `contentType` er av typen `CVR.CVRContentType`, så last inn modulen `CVR` først.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

De gyldige verdiene er `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` og `CVR.CVRContentType.World`.

[Eksemplet på varig lagring](../examples/persistence) viser et komplett skript.
