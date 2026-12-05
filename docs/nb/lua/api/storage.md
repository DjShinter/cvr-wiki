---
title: "Lagring"
description: "Med den globale verdien Storage får du et offentlig JSON-lager og et kryptert privat lager per innholdselement på den lokale spillerens maskin, og lesetilgang til offentlige lagre for annet innhold."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Med `Storage` kan skriptet ditt ta vare på data mellom økter. `Storage.Public` og `Storage.Private` lagrer nøkkel-verdi-par for avataren, rekvisitten eller verdenen på den lokale spillerens maskin. Bare innholdets eier kan skrive til dem. Spillet skriver endringene til disken automatisk, så det finnes ingen `Save()`-metode.

## Slik fungerer lagring

Hver klient beholder sine egne filer. Et lager tilhører den lokale brukeren og én ressurs-ID, så hver spiller har sin egen kopi av dataene dine. Husk dette for avatarer. Et skript på avataren til en annen spiller leser den lokale spillerens fil for den avataren. Spilleren som har den på seg, har sin egen fil.

Filene ligger i spillets mappe for varige data under `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. Det offentlige lageret ligger i `public.json`, og det private i `private.dat`.

| Innhold | Størrelsesgrense per lager |
| --- | --- |
| Avatar | 100 KiB (102400 byte) |
| Rekvisitt | 100 KiB (102400 byte) |
| Verden | 4 MiB (4194304 byte) |

Bare dataene dine teller med i grensen. Plassen som går til filhoder og kryptering, kommer i tillegg.

### Lagring til disk

Endringene blir liggende i minnet til spillet skriver dem til disk. Spillet sjekker hvert femte sekund om det er endringer som venter på å bli lagret. For hvert lager går det minst 30 sekunder mellom skrivingene. Spillet lagrer også når det siste skriptet som bruker lageret, forsvinner, og når spillet avsluttes.

### Hvem kan gjøre hva

| Operasjon | Når den er tillatt |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Alltid. |
| `Set*`, `Clear()` | Skriptets eier er lokal. Det gjelder alle verdensskript, din egen avatar og dine egne rekvisitter. |
| `Storage.Private` | Samme regel som for skriving. Du får et unntak hvis du prøver å lese det private lageret fra en annens avatar eller rekvisitt. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Lagerobjektet tilhører skriptets eget innhold. |

## Den globale verdien Storage

| Medlem | Beskrivelse |
| --- | --- |
| `Storage.Public` | Det [offentlige lageret](#public-bin). |
| `Storage.Private` | Det [private lageret](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Et [skrivebeskyttet offentlig lager](#read-only-public-bin) for annet innhold. |

## Lagermedlemmer [#bin-members]

Begge lagrene har de samme medlemmene.

### Egenskaper

| Navn | Type | Beskrivelse |
| --- | --- | --- |
| `HasData` | `bool` | Om en fil ble funnet og lastet inn. |
| `SizeAllowed` | `int` | Hvor mange byte lageret kan bruke. Se tabellen ovenfor. |
| `CurrentSize` | `int` | Hvor mange byte som er i bruk. |
| `Path` | `string` | Fullstendig filsti. |
| `IsEncrypted` | `bool` | `true` for det private lageret, `false` for det offentlige. |

### Metoder

| Navn | Beskrivelse |
| --- | --- |
| `GetBoolean(string key) : bool?` | Verdien som en boolsk verdi, eller `nil` hvis den mangler. |
| `GetNumber(string key) : number?` | Verdien som et tall, eller `nil` hvis den mangler. |
| `GetString(string key) : string?` | Verdien som en streng, eller `nil` hvis den mangler. |
| `GetTable(string key) : table?` | Verdien som en tabell, eller `nil` hvis den mangler. |
| `HasValue(string key) : bool` | Om nøkkelen finnes. |
| `SetBoolean(string key, bool? value) : void` | Setter en boolsk verdi, eller fjerner nøkkelen med `nil`. |
| `SetNumber(string key, number? value) : void` | Setter et tall, eller fjerner nøkkelen med `nil`. |
| `SetString(string key, string? value) : void` | Setter en streng, eller fjerner nøkkelen med `nil`. |
| `SetTable(string key, table? value) : void` | Setter en tabell, eller fjerner nøkkelen med `nil`. |
| `Clear() : void` | Fjerner alle nøkler. |

:::caution
`SetTable` forkaster verdier uten varsel hvis de er noe annet enn `nil`, tall, boolske verdier, strenger eller tabeller. Det gjelder også verdier i nøstede tabeller. Funksjoner, korutiner og userdata blir ikke lagret.
:::

## Offentlig lager [#public-bin]

`Storage.Public` lagres som JSON i klartekst. Bruk det til innstillinger brukeren kan ønske å redigere for hånd, og til data du vil at annet innhold skal kunne lese.

## Privat lager [#private-bin]

`Storage.Private` lagres som krypterte binærdata. Bruk det til tilstand du vil gjøre vanskeligere å redigere, som poengsummer eller fremdrift. Filen ligger fortsatt på brukerens maskin, så regn med at brukeren kan endre den. Se [Sikkerhet](../security#persistence).

## Skrivebeskyttet offentlig lager [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` åpner det offentlige lageret til en annen ressurs for lesing. Lageret du får tilbake, har bare `HasData`, `HasValue` og `Get*`-metodene. Hvis filen mangler, er `HasData` lik `false`. Hvis GUID-strengen er ugyldig, får du en feil.

Siden `contentType` er en `CVR.CVRContentType`-verdi, må du laste inn modulen `CVR` først.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Verdiene er `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` og `CVR.CVRContentType.World`.

Se [eksemplet på varig lagring](../examples/persistence) for et komplett skript.
