---
title: "Opslag"
description: "De globale variabele Storage biedt per contentasset openbare JSON-opslag en versleutelde privéopslag op de computer van de lokale speler, plus leestoegang tot de openbare opslag van andere content."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

Met `Storage` kan een script gegevens tussen speelsessies bewaren, zoals instellingen, een topscore of voortgang in een wereld. `Storage.Public` en `Storage.Private` bevatten sleutel-waardeparen die de computer van de lokale speler bewaart voor de betreffende avatar, prop of wereld. Alleen de eigenaar van de content mag ernaar schrijven. Er bestaat geen methode `Save()`, omdat het spel wijzigingen zelf op schijf opslaat.

## Werking van de opslag [#how-storage-works]

De computer van elke speler bewaart eigen bestanden. Er worden geen opslaggegevens via het netwerk gedeeld. Elke opslag behoort toe aan de lokale gebruiker en één asset-ID, zodat iedere speler een eigen kopie van de opgeslagen gegevens heeft. Houd daar rekening mee bij avatars en props waarvan de schakelaar voor uitvoering alleen door de eigenaar uitstaat. Een script op de avatar van een andere speler leest het bestand van de lokale speler voor die avatar, niet dat van de speler die de avatar draagt.

De bestanden staan in de gegevensmap van het spel, op Windows `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`, onder `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\`. Het bestand voor openbare opslag is `public.json` en dat voor privéopslag is `private.dat`. Via `Storage.Public.Path` is het volledige pad vanuit een script op te vragen.

| Content | Groottelimiet per opslag |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Prop | 100 KiB (102400 bytes) |
| Wereld | 4 MiB (4194304 bytes) |

Alleen de gegevens van het script tellen mee voor de limiet. Headers en extra ruimte voor versleuteling tellen niet mee.

### Opslaan [#saving]

Wijzigingen blijven in het geheugen totdat het spel ze naar schijf schrijft. Het spel controleert elke 5 seconden op wijzigingen en schrijft een gewijzigde opslag hoogstens eens per 30 seconden weg. Het schrijft ook wanneer het laatste script dat de opslag gebruikt verdwijnt (de prop wordt verwijderd of de avatar of wereld wordt uit het geheugen verwijderd) en wanneer het spel wordt afgesloten. Als het spel crasht, gaan alle wijzigingen sinds de laatste schrijfactie verloren.

### Toegangsrechten [#who-can-do-what]

| Bewerking | Toegestaan wanneer |
| --- | --- |
| `Get*`, `HasValue`, `HasData`, `CurrentSize`, `SizeAllowed`, `Path`, `IsEncrypted` op `Storage.Public` | Altijd. |
| `Set*` en `Clear()` op beide opslagvormen | De lokale speler is eigenaar van de content: elk wereldscript, de eigen avatar of de eigen prop. |
| Elke bewerking op `Storage.Private`, inclusief lezen | Dezelfde regel: alleen de eigenaar. Bij een avatar of prop van een andere speler leidt zelfs het uitlezen van `Storage.Private` tot een fout. |
| `Storage.GetPublicStorage(...)` | Altijd. |

Als de schakelaar voor uitvoering alleen door de eigenaar aanstaat, voert uitsluitend de eigenaar het avatar- of propscript uit. Deze beperkingen zijn dus pas merkbaar als die schakelaar uitstaat. [Context en rechten](./context-and-permissions) licht de schakelaar toe.

## Globale variabele Storage [#storage-global]

| API-element | Beschrijving |
| --- | --- |
| `Storage.Public` | De [openbare opslag](#public-bin). |
| `Storage.Private` | De [privéopslag](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | De [alleen-lezen openbare opslag](#read-only-public-bin) van andere content. |

## API-elementen van de opslag [#bin-members]

Beide opslagvormen hebben dezelfde API-elementen.

### Eigenschappen [#properties]

| Naam | Type | Beschrijving |
| --- | --- | --- |
| `HasData` | `bool` | Geeft aan of een bestand is gevonden en geladen. |
| `SizeAllowed` | `int` | Toegestane grootte van deze opslag in bytes (zie de tabel hierboven). |
| `CurrentSize` | `int` | Grootte van de gegevens toen het spel ze voor het laatst opsloeg. Voor openbare opslag stelt het spel deze waarde ook in wanneer het bestand wordt geladen. Voor privéopslag is de waarde `0` tot de eerste keer dat het spel de gegevens opslaat. De waarde verandert niet bij een aanroep van `Set*`. |
| `Path` | `string` | Volledig pad naar het bestand. |
| `IsEncrypted` | `bool` | `true` voor privéopslag, `false` voor openbare opslag. |

### Methoden [#methods]

| Naam | Beschrijving |
| --- | --- |
| `GetBoolean(string key) : bool?` | De waarde als booleaanse waarde, of `nil` als de sleutel ontbreekt. |
| `GetNumber(string key) : number?` | De waarde als getal, of `nil` als de sleutel ontbreekt. |
| `GetString(string key) : string?` | De waarde als tekenreeks, of `nil` als de sleutel ontbreekt. |
| `GetTable(string key) : table?` | De waarde als tabel, of `nil` als de sleutel ontbreekt. |
| `HasValue(string key) : bool` | Geeft aan of de sleutel aanwezig is. |
| `SetBoolean(string key, bool? value) : void` | Stelt een booleaanse waarde in of verwijdert de sleutel met `nil`. |
| `SetNumber(string key, number? value) : void` | Stelt een getal in of verwijdert de sleutel met `nil`. |
| `SetString(string key, string? value) : void` | Stelt een tekenreeks in of verwijdert de sleutel met `nil`. |
| `SetTable(string key, table? value) : void` | Slaat een kopie van de tabel op of verwijdert de sleutel met `nil`. |
| `Clear() : void` | Verwijdert alle sleutels. |

:::caution
`SetTable` verwijdert zonder melding alle waarden in de tabel (ook in geneste tabellen) die geen `nil`, getal, booleaanse waarde, tekenreeks of tabel zijn. Functies, coroutines en userdata zoals vectoren of GameObjects worden niet opgeslagen. Sla daarom `x`, `y` en `z` op als getallen in plaats van als `Vector3`.

Als een tabel een item op index `1` bevat, bewaart `SetTable` alleen het lijstgedeelte (`[1]`, `[2]` enzovoort, tot de eerste ontbrekende index) en verwijdert het alle andere sleutels in die tabel, ook benoemde sleutels. Voor geneste tabellen geldt dezelfde regel. Houd lijsten en benoemde velden in afzonderlijke tabellen, bijvoorbeeld `{ items = {1, 2, 3}, count = 3 }`.
:::

`SetTable` slaat een kopie op. Latere wijzigingen in de oorspronkelijke tabel hebben dus geen invloed op de opgeslagen gegevens. Roep na een wijziging opnieuw `SetTable` aan.

## Openbare opslag [#public-bin]

`Storage.Public` wordt opgeslagen als onversleutelde JSON. Deze opslag is bedoeld voor instellingen die de gebruiker eventueel handmatig wil bewerken en voor gegevens die andere content moet kunnen uitlezen.

## Privéopslag [#private-bin]

`Storage.Private` bevat versleutelde binaire gegevens en is bedoeld voor gegevens die de gebruiker niet zomaar moet kunnen bewerken, zoals scores of voortgang. Het bestand staat nog steeds op de computer van de gebruiker, dus manipulatie blijft mogelijk (zie [Beveiliging](../security#persistence)).

## Alleen-lezen openbare opslag [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` opent de openbare opslag van een andere asset om gegevens uit te lezen. Zo kan een prop bijvoorbeeld instellingen uitlezen die een wereld voor dezelfde speler heeft opgeslagen. De teruggegeven opslag biedt alleen `HasData`, `HasValue` en de methoden `Get*`. Als het bestand niet bestaat, is `HasData` gelijk aan `false`. Een tekenreeks die geen geldige GUID bevat, leidt tot een fout en stopt het script. Geef gebruikersinvoer daarom niet rechtstreeks door.

Omdat `contentType` een waarde van het type `CVR.CVRContentType` is, moet eerst de module `CVR` worden geladen.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

De mogelijke waarden zijn `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` en `CVR.CVRContentType.World`.

## Problemen bij het opslaan [#when-saving-goes-wrong]

Bij een opslagprobleem veroorzaakt het spel nooit een fout in het script, maar schrijft het een melding naar `Player.log`. Als de opslag bij een schrijfpoging groter is dan de toegestane limiet, slaat het spel de schrijfactie over. Het bestand op schijf behoudt zijn vorige inhoud en in het logbestand verschijnt een regel die begint met `Failed to save the persistence file`. Omdat `CurrentSize` alleen verandert wanneer het spel de opslag wegschrijft, loopt de waarde achter op wijzigingen in het script. Na een mislukte schrijfactie blijft de laatst succesvol opgeslagen grootte staan. Het spel probeert pas opnieuw te schrijven als de opslag weer verandert. Begrens groeiende lijsten in het script, bijvoorbeeld door het aantal items te beperken.

Als het spel een bestand niet kan lezen bij het laden van de content, begint het met lege opslag. Het bewaart het beschadigde bestand ernaast met `.broken.load` achter de bestandsnaam en schrijft `Failed to load the persistence file ... The file has been Reset...` naar het logbestand. Voor het script is `HasData` dan `false`, net als bij de eerste uitvoering.

## Testen [#testing]

Verwijder de map van de asset onder `Persistence` terwijl de content niet geladen is, bijvoorbeeld wanneer het spel afgesloten is, om de eerste uitvoering opnieuw te testen. Anders schrijft het spel bij het verwijderen van de content uit het geheugen eventuele niet-opgeslagen wijzigingen alsnog terug. Open `public.json` in een teksteditor om snel te controleren welke gegevens het script heeft opgeslagen.

Zie het [voorbeeld voor permanente lokale opslag](../examples/persistence) voor een volledig script.
