---
title: "Storage"
description: "Den globala variabeln Storage ger tillgång till ett offentligt JSON-lagringsutrymme och ett krypterat privat lagringsutrymme per resurs på den lokala spelarens dator samt läsåtkomst till andra resursers offentliga lagringsutrymmen."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

Med `Storage` kan ett skript spara exempelvis inställningar, rekordpoäng eller framsteg i en värld mellan spelsessioner. `Storage.Public` och `Storage.Private` är lagringsutrymmen för nyckel-värdepar som sparas på den lokala spelarens dator för den aktuella avataren, propen eller världen. Bara innehållets ägare får skriva till dem. Spelet skriver automatiskt ändringar till disk, så det finns inget behov av någon metod som `Save()` och någon sådan finns heller inte.

## Lagringens funktion [#how-storage-works]

Varje spelares dator har egna filer och inga data delas över nätverket. Ett lagringsutrymme hör till den lokala användaren och ett enskilt resurs-ID, så varje spelare har en egen kopia av innehållets data. Det är särskilt viktigt för avatarer och props där kryssrutan för skriptkörning bara hos ägaren är avmarkerad. Ett skript på en annan spelares avatar läser filen för avataren på den lokala spelarens dator. Spelaren som bär avataren har en egen fil.

Filerna ligger i spelets datamapp, `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` i Windows, under `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\`. Det offentliga lagringsutrymmet sparas i `public.json` och det privata i `private.dat`. Ett skript kan läsa den fullständiga sökvägen via `Storage.Public.Path`.

| Innehåll | Storleksgräns per lagringsutrymme |
| --- | --- |
| Avatar | 100 KiB (102400 byte) |
| Prop | 100 KiB (102400 byte) |
| Värld | 4 MiB (4194304 byte) |

Bara skriptets data räknas mot gränsen. Filhuvuden och extra utrymme för kryptering tillkommer.

### Sparning [#saving]

Ändringarna finns kvar i minnet tills spelet skriver dem till disk. Spelet letar efter ändringar var femte sekund och sparar ett ändrat lagringsutrymme högst en gång per 30 sekunder. Det sparar även när det sista skriptet som använder lagringsutrymmet försvinner (propen tas bort, avataren eller världen tas ur minnet) och när spelet avslutas. Om spelet kraschar går ändringarna sedan senaste sparningen förlorade.

### Åtkomstvillkor [#who-can-do-what]

| Åtgärd | Villkor för åtkomst |
| --- | --- |
| `Get*`, `HasValue`, `HasData`, `CurrentSize`, `SizeAllowed`, `Path`, `IsEncrypted` på `Storage.Public` | Alltid tillåtet. |
| `Set*` och `Clear()` på något av lagringsutrymmena | Den lokala spelaren äger innehållet. Det gäller alla världsskript, den egna avataren och egna props. |
| Alla åtgärder på `Storage.Private`, inklusive läsning | Samma villkor, bara för ägaren. På en annan spelares avatar eller prop uppstår ett fel även vid läsning av `Storage.Private`. |
| `Storage.GetPublicStorage(...)` | Alltid tillåtet. |

När kryssrutan för skriptkörning bara hos ägaren är markerad kör endast ägaren avatar- eller propskriptet, så dessa begränsningar får praktisk betydelse först när rutan avmarkeras. Inställningen beskrivs under [Kontext och behörigheter](./context-and-permissions).

## Den globala variabeln Storage [#storage-global]

| Medlem | Beskrivning |
| --- | --- |
| `Storage.Public` | Det [offentliga lagringsutrymmet](#public-bin). |
| `Storage.Private` | Det [privata lagringsutrymmet](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Ett [skrivskyddat offentligt lagringsutrymme](#read-only-public-bin) för annat innehåll. |

## Lagringsutrymmenas medlemmar [#bin-members]

Båda lagringsutrymmena har samma medlemmar.

### Egenskaper [#properties]

| Namn | Typ | Beskrivning |
| --- | --- | --- |
| `HasData` | `bool` | Om en fil hittades och lästes in. |
| `SizeAllowed` | `int` | Tillåtet antal byte för lagringsutrymmet (se tabellen ovan). |
| `CurrentSize` | `int` | Storleken på lagringsutrymmets data när spelet senast sparade dem. För det offentliga lagringsutrymmet sätts värdet även när filen läses in. För det privata visas `0` fram till första sparningen. Värdet ändras inte vid anrop till `Set*`. |
| `Path` | `string` | Filens fullständiga sökväg. |
| `IsEncrypted` | `bool` | `true` för det privata lagringsutrymmet och `false` för det offentliga. |

### Metoder [#methods]

| Namn | Beskrivning |
| --- | --- |
| `GetBoolean(string key) : bool?` | Värdet som booleskt värde, eller `nil` om det saknas. |
| `GetNumber(string key) : number?` | Värdet som tal, eller `nil` om det saknas. |
| `GetString(string key) : string?` | Värdet som sträng, eller `nil` om det saknas. |
| `GetTable(string key) : table?` | Värdet som tabell, eller `nil` om det saknas. |
| `HasValue(string key) : bool` | Om nyckeln finns. |
| `SetBoolean(string key, bool? value) : void` | Anger ett booleskt värde eller tar bort nyckeln med `nil`. |
| `SetNumber(string key, number? value) : void` | Anger ett tal eller tar bort nyckeln med `nil`. |
| `SetString(string key, string? value) : void` | Anger en sträng eller tar bort nyckeln med `nil`. |
| `SetTable(string key, table? value) : void` | Sparar en kopia av tabellen eller tar bort nyckeln med `nil`. |
| `Clear() : void` | Tar bort samtliga nycklar. |

:::caution
`SetTable` tar utan varning bort alla värden i tabellen (även i nästlade tabeller) utom `nil`, tal, booleska värden, strängar och tabeller. Funktioner, korutiner och userdata som vektorer eller GameObject sparas inte, så lagra `x`, `y` och `z` som tal i stället för en `Vector3`.

Om en tabell har en post på index `1` behåller `SetTable` bara listdelen (`[1]`, `[2]` och så vidare, fram till den första luckan) och utelämnar alla andra nycklar i tabellen, även namngivna. Samma regel gäller nästlade tabeller. Håll listor och namngivna fält i separata tabeller, exempelvis `{ items = {1, 2, 3}, count = 3 }`.
:::

`SetTable` lagrar en kopia, så senare ändringar i tabellen påverkar inte det sparade värdet. Anropa `SetTable` igen efter en ändring.

## Offentligt lagringsutrymme [#public-bin]

`Storage.Public` sparas som JSON i klartext. Det passar för inställningar som användaren kan vilja redigera för hand och för data som ska kunna läsas av annat innehåll.

## Privat lagringsutrymme [#private-bin]

`Storage.Private` sparas krypterat i binärformat och passar för tillstånd som användaren inte ska kunna ändra lika enkelt, till exempel poäng eller framsteg. Eftersom filen ligger på användarens dator kan den fortfarande manipuleras (se [Säkerhet](../security#persistence)).

## Skrivskyddat offentligt lagringsutrymme [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` öppnar en annan resurs offentliga lagringsutrymme för läsning, exempelvis så att en prop kan läsa inställningar som en värld har sparat för samma spelare. Det lagringsutrymme som returneras har bara `HasData`, `HasValue` och metoderna `Get*`. Om filen saknas är `HasData` `false`. En sträng som inte är ett giltigt GUID ger ett fel och avbryter skriptet, så användarinmatning måste kontrolleras innan den skickas vidare.

Eftersom `contentType` är ett värde av typen `CVR.CVRContentType` behöver modulen `CVR` läsas in först.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Möjliga värden är `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` och `CVR.CVRContentType.World`.

## Fel vid sparning [#when-saving-goes-wrong]

Problem med sparningen ger aldrig fel i skriptet. Spelet skriver i stället till `Player.log`. Om ett lagringsutrymme överskrider storleksgränsen när spelet försöker spara hoppas sparningen över, filen på disk behåller sitt tidigare innehåll och loggen får en rad som börjar med `Failed to save the persistence file`. Eftersom `CurrentSize` bara ändras när spelet sparar lagringsutrymmet ligger värdet efter ändringarna. Efter en misslyckad sparning behålls den senast sparade storleken, och spelet försöker inte spara igen förrän lagringsutrymmet ändras. Begränsa listornas storlek i skriptet, till exempel genom att sätta ett högsta antal poster.

Om en fil inte kan läsas när innehållet läses in börjar spelet med ett tomt lagringsutrymme, behåller den skadade filen i samma mapp med tillägget `.broken.load` i filnamnet och loggar `Failed to load the persistence file ... The file has been Reset...`. Skriptet får `HasData` som `false`, precis som vid första körningen.

## Testning [#testing]

För att testa en första körning på nytt, ta bort resursens mapp under `Persistence` medan innehållet inte är inläst, exempelvis när spelet är stängt. Annars skriver spelet tillbaka osparade ändringar när innehållet tas ur minnet. Det snabbaste sättet att kontrollera vad skriptet har sparat är att öppna `public.json` i en textredigerare.

Ett komplett skript finns i [exemplet på lokal lagring mellan körningar](../examples/persistence).
