---
title: "Opslag"
description: "Storage biedt per avatar, prop of wereld op de computer van de lokale speler openbare JSON-opslag en versleutelde privéopslag, plus leestoegang tot de openbare opslag van andere content."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Met `Storage` kan een script gegevens bewaren tussen sessies. In `Storage.Public` en `Storage.Private` staan de sleutel-waardeparen van de avatar, prop of wereld waarop het script draait. Het spel bewaart die gegevens op de computer van de lokale speler. Alleen de eigenaar van de content mag ernaar schrijven. Omdat het spel wijzigingen automatisch naar schijf schrijft, bestaat er geen methode `Save()`.

## Opslag per gebruiker en asset [#how-storage-works]

Elke client bewaart eigen bestanden. Doordat de opslag aan de lokale gebruiker en aan één asset-ID is gekoppeld, heeft elke speler een eigen kopie van de gegevens. Ook als een script op de avatar van een andere speler draait, leest het dus het bestand van de lokale speler voor die avatar.

Het spel bewaart de bestanden in de map voor permanente spelgegevens onder `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. De openbare opslag staat in `public.json` en de privéopslag in `private.dat`.

| Content | Opslaglimiet per opslagobject |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Prop | 100 KiB (102400 bytes) |
| Wereld | 4 MiB (4194304 bytes) |

Alleen de gegevens zelf tellen mee voor de limiet. De ruimte voor bestandsheaders en versleuteling telt niet mee.

### Opslagmomenten [#saving]

Wijzigingen blijven in het geheugen totdat het spel ze naar schijf schrijft. Het spel controleert elke 5 seconden of er wijzigingen klaarstaan, maar schrijft per gewijzigd opslagobject hoogstens eens per 30 seconden. Het slaat de wijzigingen ook op zodra het laatste script dat de opslag gebruikt verdwijnt of zodra het spel wordt afgesloten.

### Toegangsrechten [#who-can-do-what]

| Bewerking | Voorwaarde |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Altijd toegestaan. |
| `Set*`, `Clear()` | De eigenaar van het script moet lokaal zijn. Dat geldt voor elk wereldscript en voor scripts op een avatar die de lokale speler draagt of een prop die de lokale speler heeft gespawnd. |
| `Storage.Private` | Voor leestoegang geldt dezelfde voorwaarde als voor schrijven. Een leespoging vanuit een avatar of prop van een andere speler leidt dus tot een uitzondering. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Het opslagobject moet bij de eigen content van het script horen. |

## Globale variabele Storage [#storage-global]

| API-element | Beschrijving |
| --- | --- |
| `Storage.Public` | De [openbare opslag](#public-bin). |
| `Storage.Private` | De [privéopslag](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | De [openbare opslag van andere content met alleen leestoegang](#read-only-public-bin). |

## API van de opslagobjecten [#bin-members]

De openbare opslag en de privéopslag bieden dezelfde API-elementen.

### Eigenschappen [#properties]

| Naam | Type | Beschrijving |
| --- | --- | --- |
| `HasData` | `bool` | Geeft aan of het spel een bestand voor deze opslag heeft gevonden en geladen. |
| `SizeAllowed` | `int` | Maximumgrootte in bytes voor dit opslagobject (zie de tabel hierboven). |
| `CurrentSize` | `int` | Aantal bytes dat de opgeslagen gegevens momenteel innemen. |
| `Path` | `string` | Volledig bestandspad. |
| `IsEncrypted` | `bool` | `true` bij privéopslag en `false` bij openbare opslag. |

### Methoden [#methods]

| Naam | Beschrijving |
| --- | --- |
| `GetBoolean(string key) : bool?` | Geeft de opgeslagen waarde terug als boolean, of `nil` als de waarde ontbreekt. |
| `GetNumber(string key) : number?` | Geeft de opgeslagen waarde terug als getal, of `nil` als de waarde ontbreekt. |
| `GetString(string key) : string?` | Geeft de opgeslagen waarde terug als tekenreeks, of `nil` als de waarde ontbreekt. |
| `GetTable(string key) : table?` | Geeft de opgeslagen waarde terug als tabel, of `nil` als de waarde ontbreekt. |
| `HasValue(string key) : bool` | Geeft aan of de opslagsleutel bestaat. |
| `SetBoolean(string key, bool? value) : void` | Slaat een boolean op onder de sleutel. Met `nil` vervalt de sleutel. |
| `SetNumber(string key, number? value) : void` | Slaat een getal op onder de sleutel. Met `nil` vervalt de sleutel. |
| `SetString(string key, string? value) : void` | Slaat een tekenreeks op onder de sleutel. Met `nil` vervalt de sleutel. |
| `SetTable(string key, table? value) : void` | Slaat een tabel op onder de sleutel. Met `nil` vervalt de sleutel. |
| `Clear() : void` | Verwijdert alle opslagsleutels. |

:::caution
`SetTable` bewaart in tabellen en geneste tabellen alleen `nil`, getallen, booleans, tekenreeksen en tabellen. De methode laat functies, coroutines en userdata zonder melding weg.
:::

## Openbare opslag [#public-bin]

Het spel bewaart `Storage.Public` als onversleutelde JSON. Gebruik deze opslag voor instellingen die de gebruiker mogelijk handmatig wil aanpassen en voor gegevens die andere content mag lezen.

## Privéopslag [#private-bin]

Het spel bewaart `Storage.Private` als versleuteld binair bestand. Gebruik deze opslag als de gebruiker gegevens zoals scores of voortgang minder makkelijk moet kunnen wijzigen. Omdat het bestand op de computer van de gebruiker staat, blijft het mogelijk om de gegevens daar te manipuleren (zie [Beveiliging](../security#persistence)).

## Openbare opslag met alleen leestoegang [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` opent de openbare opslag van een andere asset met alleen leestoegang. Het opslagobject dat de methode teruggeeft, biedt alleen `HasData`, `HasValue` en de `Get*`-methoden. Ontbreekt het bestand, dan is `HasData` gelijk aan `false`. Een ongeldige GUID-tekenreeks leidt tot een fout.

`contentType` is een waarde van het type `CVR.CVRContentType`. Laad daarom eerst de module `CVR`.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Geldige waarden zijn `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` en `CVR.CVRContentType.World`.

Het [voorbeeld voor permanente lokale opslag](../examples/persistence) bevat een volledig script.
