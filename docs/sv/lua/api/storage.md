---
title: "Storage"
description: "Den globala variabeln Storage ger tillgång till ett offentligt lagringsutrymme i JSON-format och ett krypterat privat lagringsutrymme per resurs på den lokala spelarens dator samt läsåtkomst till andra resursers offentliga lagringsutrymmen."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Med `Storage` kan skript spara data mellan spelsessioner. `Storage.Public` och `Storage.Private` lagrar nyckel-värdepar för den aktuella avataren, propen eller världen på den lokala spelarens dator. Bara innehållets ägare får skriva till lagringsutrymmena. Spelet skriver ändringarna till disk automatiskt, så det finns ingen metod med namnet `Save()`.

## Lokal lagring och storleksgränser [#how-storage-works]

Varje klient sparar sina egna filer. Eftersom ett lagringsutrymme hör till både den lokala användaren och ett visst resurs-ID har varje spelare en egen kopia av innehållets data. När ett skript körs på en avatar som bärs av en annan spelare läser skriptet filen för avataren på den lokala spelarens dator. Spelaren som bär avataren har en separat kopia.

I spelets mapp för beständiga data ligger filerna under `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`, med det offentliga lagringsutrymmet i `public.json` och det privata i `private.dat`.

| Innehåll | Storleksgräns per lagringsutrymme |
| --- | --- |
| Avatar | 100 KiB (102400 byte) |
| Prop | 100 KiB (102400 byte) |
| Värld | 4 MiB (4194304 byte) |

Gränsen gäller bara skriptets data. Filhuvuden och det extra utrymme som krypteringen kräver ingår inte.

### Automatisk sparning [#saving]

Ändringarna ligger kvar i minnet tills spelet skriver dem till disk. Spelet kontrollerar var femte sekund om det finns ändringar att spara och skriver varje ändrat lagringsutrymme högst en gång per 30 sekunder. Ändringarna sparas också när det sista skriptet som använder lagringsutrymmet försvinner eller när spelet avslutas.

### Åtkomstvillkor [#who-can-do-what]

| Åtgärd | Villkor för åtkomst |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Alltid tillåtet. |
| `Set*`, `Clear()` | Skriptet har lokal ägarkontext. Det gäller alla världsskript samt skript på avatarer som den lokala spelaren bär och props som spelaren har spawnat. |
| `Storage.Private` | Samma villkor som för skrivning. Spelet kastar därför ett undantag vid läsning från ett skript på en annan spelares avatar eller prop. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Lagringsobjektet hör till samma innehåll som skriptet. |

## Den globala variabeln Storage [#storage-global]

| Medlem | Beskrivning |
| --- | --- |
| `Storage.Public` | Det [offentliga lagringsutrymmet](#public-bin). |
| `Storage.Private` | Det [privata lagringsutrymmet](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Ett [skrivskyddat offentligt lagringsutrymme](#read-only-public-bin) för annat innehåll. |

## Medlemmar i lagringsutrymmena [#bin-members]

Följande medlemmar finns i både det offentliga och det privata lagringsutrymmet.

### Egenskaper [#properties]

| Namn | Typ | Beskrivning |
| --- | --- | --- |
| `HasData` | `bool` | Om spelet hittade och läste in filen. |
| `SizeAllowed` | `int` | Det högsta tillåtna antalet byte för lagringsutrymmet (se tabellen ovan). |
| `CurrentSize` | `int` | Antal byte som upptas för tillfället. |
| `Path` | `string` | Filens fullständiga sökväg. |
| `IsEncrypted` | `bool` | `true` för det privata lagringsutrymmet och `false` för det offentliga. |

### Metoder [#methods]

| Namn | Beskrivning |
| --- | --- |
| `GetBoolean(string key) : bool?` | Returnerar det booleska värdet, eller `nil` om värdet saknas. |
| `GetNumber(string key) : number?` | Returnerar talet, eller `nil` om värdet saknas. |
| `GetString(string key) : string?` | Returnerar strängen, eller `nil` om värdet saknas. |
| `GetTable(string key) : table?` | Returnerar tabellen, eller `nil` om värdet saknas. |
| `HasValue(string key) : bool` | Om den angivna nyckeln finns. |
| `SetBoolean(string key, bool? value) : void` | Sparar ett booleskt värde. Om värdet som anges är `nil` tas nyckeln bort. |
| `SetNumber(string key, number? value) : void` | Sparar ett tal. Om värdet som anges är `nil` tas nyckeln bort. |
| `SetString(string key, string? value) : void` | Sparar en sträng. Om värdet som anges är `nil` tas nyckeln bort. |
| `SetTable(string key, table? value) : void` | Sparar en tabell. Om värdet som anges är `nil` tas nyckeln bort. |
| `Clear() : void` | Tar bort samtliga nycklar i lagringsutrymmet. |

:::caution
`SetTable` sparar bara `nil`, tal, booleska värden, strängar och tabeller, även i nästlade tabeller. Andra värden, som funktioner, korutiner och userdata, utelämnas utan någon varning.
:::

## Offentligt lagringsutrymme [#public-bin]

`Storage.Public` sparas som JSON i klartext och passar därför för inställningar som användaren kan vilja ändra för hand och för data som ska kunna läsas av annat innehåll.

## Privat lagringsutrymme [#private-bin]

`Storage.Private` sparas i krypterat binärformat och är avsett för tillstånd som ska vara svårare för användaren att ändra, till exempel poäng eller framsteg. Eftersom filen ligger på användarens dator går den fortfarande att manipulera (se [Säkerhet](../security#persistence)).

## Skrivskyddat offentligt lagringsutrymme [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` öppnar en annan resurs offentliga lagringsutrymme för läsning. Skriptet får då bara tillgång till `HasData`, `HasValue` och `Get*`-metoderna. Om filen saknas är `HasData` `false`, medan en ogiltig GUID-sträng ger ett fel.

Eftersom `contentType` är ett värde av typen `CVR.CVRContentType` måste modulen `CVR` läsas in först.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

De möjliga värdena är `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` och `CVR.CVRContentType.World`.

[Exemplet på lokal lagring mellan körningar](../examples/persistence) innehåller ett komplett skript.
