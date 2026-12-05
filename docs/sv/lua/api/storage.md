---
title: "Storage"
description: "Den globala variabeln Storage ger varje innehållsresurs ett offentligt lagringsutrymme i JSON och ett krypterat privat lagringsutrymme på den lokala spelarens dator, samt skrivskyddad åtkomst till andra resursers offentliga lagringsutrymmen."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Med `Storage` kan ett skript spara data mellan spelsessioner. `Storage.Public` och `Storage.Private` lagrar nycklar och värden för den aktuella avataren, propen eller världen på den lokala spelarens dator. Bara innehållets ägare får skriva dit. Spelet skriver ändringarna till disk automatiskt, så det finns ingen `Save()`-metod att anropa.

## Så fungerar lagringen

Varje klient har sina egna filer. Ett lagringsutrymme hör till den lokala användaren och ett visst resurs-ID. Varje spelare har därför sin egen kopia av dina data. Tänk på det när du skriver avatarskript. Ett skript på någon annans avatar läser filen för den avataren på den lokala spelarens dator. Den som bär avataren har sin egen kopia.

Filerna ligger i spelets mapp för beständiga data under `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. Det offentliga lagringsutrymmet finns i `public.json` och det privata i `private.dat`.

| Innehåll | Storleksgräns per lagringsutrymme |
| --- | --- |
| Avatar | 100 KiB (102400 byte) |
| Prop | 100 KiB (102400 byte) |
| Värld | 4 MiB (4194304 byte) |

Bara dina data räknas mot gränsen. Filhuvuden och extra utrymme för kryptering räknas bort.

### Spara ändringar

Ändringarna ligger kvar i minnet tills spelet skriver dem till disk. Spelet kontrollerar var femte sekund om något behöver sparas och skriver ett ändrat lagringsutrymme högst en gång var 30:e sekund. Det sparar också när det sista skriptet som använder lagringsutrymmet försvinner och när spelet avslutas.

### Vem får göra vad?

| Åtgärd | Villkor för åtkomst |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Alltid tillåtet. |
| `Set*`, `Clear()` | Skriptets ägare är lokal. Det gäller alla världsskript samt skript på din egen avatar eller prop. |
| `Storage.Private` | Samma regel som för skrivning, så läsning från någon annans avatar eller prop kastar ett undantag. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Lagringsobjektet hör till innehållet som skriptet körs på. |

## Den globala variabeln Storage

| Medlem | Beskrivning |
| --- | --- |
| `Storage.Public` | Det [offentliga lagringsutrymmet](#public-bin). |
| `Storage.Private` | Det [privata lagringsutrymmet](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Ett [skrivskyddat offentligt lagringsutrymme](#read-only-public-bin) för annat innehåll. |

## Lagringsutrymmets medlemmar

Båda lagringsutrymmena har samma medlemmar.

### Egenskaper

| Namn | Typ | Beskrivning |
| --- | --- | --- |
| `HasData` | `bool` | Om filen hittades och lästes in. |
| `SizeAllowed` | `int` | Högsta antal byte för det här lagringsutrymmet (se tabellen ovan). |
| `CurrentSize` | `int` | Antal byte som används just nu. |
| `Path` | `string` | Den fullständiga sökvägen till filen. |
| `IsEncrypted` | `bool` | `true` för det privata lagringsutrymmet och `false` för det offentliga. |

### Metoder

| Namn | Beskrivning |
| --- | --- |
| `GetBoolean(string key) : bool?` | Värdet som ett booleskt värde, eller `nil` om det saknas. |
| `GetNumber(string key) : number?` | Värdet som ett tal, eller `nil` om det saknas. |
| `GetString(string key) : string?` | Värdet som en sträng, eller `nil` om det saknas. |
| `GetTable(string key) : table?` | Värdet som en tabell, eller `nil` om det saknas. |
| `HasValue(string key) : bool` | Om nyckeln finns. |
| `SetBoolean(string key, bool? value) : void` | Anger ett booleskt värde eller tar bort nyckeln om du anger `nil`. |
| `SetNumber(string key, number? value) : void` | Anger ett tal eller tar bort nyckeln om du anger `nil`. |
| `SetString(string key, string? value) : void` | Anger en sträng eller tar bort nyckeln om du anger `nil`. |
| `SetTable(string key, table? value) : void` | Anger en tabell eller tar bort nyckeln om du anger `nil`. |
| `Clear() : void` | Tar bort alla nycklar. |

:::caution
`SetTable` sparar bara `nil`, tal, booleska värden, strängar och tabeller. Det gäller även i nästlade tabeller. Funktionen hoppar över andra värden utan att varna, till exempel funktioner, korutiner och userdata.
:::

## Offentligt lagringsutrymme [#public-bin]

`Storage.Public` sparas som JSON i klartext. Lägg inställningar som användaren kan vilja redigera för hand här, liksom data som du vill att annat innehåll ska kunna läsa.

## Privat lagringsutrymme [#private-bin]

`Storage.Private` sparas i krypterat binärformat. Använd det för tillstånd som du vill göra svårare att redigera för hand, till exempel poäng eller framsteg. Filen ligger fortfarande på användarens dator och går att manipulera (se [Säkerhet](../security#persistence)).

## Skrivskyddat offentligt lagringsutrymme [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` öppnar en annan resurs offentliga lagringsutrymme för läsning. Det returnerade lagringsutrymmet har bara `HasData`, `HasValue` och `Get*`-metoderna. Om filen saknas är `HasData` `false`. En ogiltig GUID-sträng ger ett fel.

`contentType` är ett värde av typen `CVR.CVRContentType`. Läs därför in modulen `CVR` först.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Värdena är `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` och `CVR.CVRContentType.World`.

Ett komplett skript finns i [exemplet på lokal lagring mellan körningar](../examples/persistence).
