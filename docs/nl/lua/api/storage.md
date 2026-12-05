---
title: "Opslag"
description: "Met de globale variabele Storage heeft elk stuk content openbare JSON-opslag en versleutelde privéopslag op de computer van de lokale speler, plus leestoegang tot de openbare opslag van andere content."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Met `Storage` kan een script gegevens bewaren tussen sessies. `Storage.Public` en `Storage.Private` bewaren sleutel-waardeparen voor deze avatar, prop of wereld op de computer van de lokale speler. Alleen de eigenaar van de content kan ernaar schrijven. Het spel schrijft wijzigingen zelf naar schijf. Er is dus geen methode `Save()`.

## Hoe opslag werkt

Elke client bewaart zijn eigen bestanden. De opslag is gekoppeld aan de lokale gebruiker en één asset-ID. Elke speler heeft dus een eigen kopie van je gegevens. Let hierop bij avatars. Een script op de avatar van een andere speler leest het bestand van de lokale speler voor die avatar.

De bestanden staan in de map voor permanente spelgegevens onder `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. De openbare opslag staat in `public.json` en de privéopslag in `private.dat`.

| Content | Maximale grootte per opslag |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Prop | 100 KiB (102400 bytes) |
| Wereld | 4 MiB (4194304 bytes) |

Alleen je gegevens tellen mee voor de limiet. Bestandsheaders en extra bytes voor versleuteling tellen niet mee.

### Opslaan

Wijzigingen blijven in het geheugen tot het spel ze naar schijf schrijft. Het spel controleert elke 5 seconden of er wijzigingen klaarstaan en schrijft wijzigingen naar dezelfde opslag hoogstens eens per 30 seconden weg. Het slaat ook op als het laatste script dat de opslag gebruikt verdwijnt en als het spel afsluit.

### Wie mag wat?

| Bewerking | Toegestaan als |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Altijd toegestaan. |
| `Set*`, `Clear()` | De eigenaar van het script lokaal is (elk wereldscript, je eigen avatar of je eigen prop). |
| `Storage.Private` | Aan dezelfde voorwaarde als bij schrijven is voldaan. Als je vanuit de avatar of prop van iemand anders de privéopslag probeert te lezen, krijg je een uitzondering. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Het opslagobject bij de eigen content van het script hoort. |

## De globale variabele Storage

| Lid | Beschrijving |
| --- | --- |
| `Storage.Public` | De [openbare opslag](#public-bin). |
| `Storage.Private` | De [privéopslag](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | De [openbare opslag van andere content met alleen leestoegang](#read-only-public-bin). |

## Leden van de opslagobjecten

Beide opslagobjecten hebben dezelfde leden.

### Eigenschappen

| Naam | Type | Beschrijving |
| --- | --- | --- |
| `HasData` | `bool` | Of er een bestand is gevonden en geladen. |
| `SizeAllowed` | `int` | Het maximale aantal bytes voor deze opslag (zie de tabel hierboven). |
| `CurrentSize` | `int` | Het aantal bytes dat nu in gebruik is. |
| `Path` | `string` | Het volledige pad naar het bestand. |
| `IsEncrypted` | `bool` | `true` voor de privéopslag, `false` voor de openbare opslag. |

### Methoden

| Naam | Beschrijving |
| --- | --- |
| `GetBoolean(string key) : bool?` | De waarde als boolean, of `nil` als die ontbreekt. |
| `GetNumber(string key) : number?` | De waarde als getal, of `nil` als die ontbreekt. |
| `GetString(string key) : string?` | De waarde als tekenreeks, of `nil` als die ontbreekt. |
| `GetTable(string key) : table?` | De waarde als tabel, of `nil` als die ontbreekt. |
| `HasValue(string key) : bool` | Of de sleutel aanwezig is. |
| `SetBoolean(string key, bool? value) : void` | Stelt een boolean in. Geef `nil` mee om de sleutel te verwijderen. |
| `SetNumber(string key, number? value) : void` | Stelt een getal in. Geef `nil` mee om de sleutel te verwijderen. |
| `SetString(string key, string? value) : void` | Stelt een tekenreeks in. Geef `nil` mee om de sleutel te verwijderen. |
| `SetTable(string key, table? value) : void` | Stelt een tabel in. Geef `nil` mee om de sleutel te verwijderen. |
| `Clear() : void` | Verwijdert alle sleutels. |

:::caution
`SetTable` bewaart alleen `nil`, getallen, booleans, tekenreeksen en tabellen. Dat geldt ook voor geneste tabellen. Functies, coroutines en userdata worden zonder melding weggelaten.
:::

## Openbare opslag

`Storage.Public` wordt opgeslagen als onversleutelde JSON. Gebruik deze opslag voor instellingen die de gebruiker zelf moet kunnen aanpassen en voor gegevens die andere content mag lezen.

## Privéopslag

`Storage.Private` wordt versleuteld en in binair formaat opgeslagen. Gebruik deze opslag voor gegevens die de gebruiker minder makkelijk moet kunnen aanpassen, zoals scores of voortgang. Het bestand staat op de computer van de gebruiker en kan daar nog steeds worden gemanipuleerd (zie [Beveiliging](../security#persistence)).

## Openbare opslag met alleen leestoegang

`Storage.GetPublicStorage(contentType, assetGuid)` opent de openbare opslag van een andere asset met alleen leestoegang. Het teruggegeven opslagobject heeft alleen `HasData`, `HasValue` en de `Get*`-methoden. Als het bestand ontbreekt, is `HasData` gelijk aan `false`. Een ongeldige GUID-tekenreeks veroorzaakt een fout.

Omdat `contentType` een waarde van het type `CVR.CVRContentType` is, laad je eerst de module `CVR`.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

De mogelijke waarden zijn `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` en `CVR.CVRContentType.World`.

Zie het [voorbeeld voor permanente lokale opslag](../examples/persistence) voor een compleet script.
