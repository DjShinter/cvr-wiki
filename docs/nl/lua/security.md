---
title: "Veilig Lua-scripts schrijven"
description: "Het dreigingsmodel en de ontwerpregels voor Lua-scripts in ChilloutVR. Vertrouw de client nooit, houd de scope klein en verspreid geen geheimen."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Elke client ontvangt je script als gewone tekst en voert het uit op hardware die de speler beheert. Daardoor kan het script geen geheimen bewaren en kan het zijn eigen toestand niet vertrouwen. De runtime voorkomt dat scripts buiten de sandbox komen. Of er gegevens uitlekken, hangt ook af van hoe je je script ontwerpt.

## Dreigingsmodel

CVR voert Lua op de client uit met [MoonSharp](https://moonsharp.org). Het rechtenmodel werkt met vier assen, zoals beschreven in [Context en rechten](/lua/api/context-and-permissions/). Elke client die je content laadt, ontvangt elke byte van je script. Alle variabelen staan in het geheugen van die client. De speler kan ze uitlezen en aanpassen of zelfs het hele script vervangen. De huidige build van het spel heeft ook geen netwerkmodule voor Lua. Scripts op verschillende clients kunnen dus niet onderling communiceren.

Daaruit volgen een paar regels.

1. Vertrouw de client nooit. Ga ervan uit dat alles wat de client doorgeeft kan zijn vervalst, zoals invoer, Animator-parameters en de inhoud van opslagbestanden. In [Regel 0](#rule-0-never-trust-the-client) zie je een voorbeeld.
2. Houd de scope zo klein mogelijk. Andere scripts kunnen je globale variabelen uitlezen en je globale functies aanroepen via `CallGlobalFunction`. Gebruik daarom `local`. Zie [Regel 1](#rule-1-scope).
3. Stem de controle af op de actie. Voor een cosmetisch effect hoef je niets te valideren. Als je iets van waarde toekent, heb je een gezaghebbende gegevensbron buiten het script nodig. Lua op de client heeft die niet.

## Identiteit en eigenaarschap

Gebruik `Player.UserID` voor toelatingslijsten en voor controles op wat de eigenaar mag doen. Met `Player.Username` kun je spelers makkelijker verwarren en een speler kan die naam wijzigen.

Controleer de globale variabelen `IsWornByMe` en `IsSpawnedByMe` als je op avatars en props code wilt uitvoeren die alleen voor de eigenaar bedoeld is. API's zoals `SetFlight`, `Respawn` en `SwitchAvatar`, en schrijfbewerkingen naar opslag, werpen al een uitzondering op als de speler geen eigenaar is. Elke client voert deze controles lokaal uit. Een aangepaste client kan ze overslaan.

## Permanente lokale opslag

`Storage.Public` is een gewoon JSON-bestand dat de gebruiker kan bewerken. `Storage.Private` is versleuteld en staat ook op de computer van de gebruiker. Schrijven kan alleen als de lokale speler eigenaar is van de content. Zie [Opslag](/lua/api/storage/). Gebruik geen van beide vormen van opslag als bewijs, want een speler kan eigen bestanden verwijderen, kopiëren of terugzetten.

## Wat nooit in een script thuishoort

Zet nooit sleutels, tokens of wachtwoorden rechtstreeks in je script. Iedereen die het contentpakket uitpakt, kan ze lezen. De waarden verbergen in de code helpt ook niet, zoals je ziet in [Regel 0](#rule-0-never-trust-the-client).

Laat ook weg wat je liever niet openbaar ziet, zoals debugvlaggen, verborgen testmodi of opmerkingen over anderen.

## Wat wel werkt

Gebruik hashes om te controleren of de speler de juiste code heeft ingetypt. Vergelijk de hash van de invoer met een opgeslagen hash. Zo staat de code zelf nergens in het script.

Houd invoer klein en leg de vorm ervan vast. Hoe minder vormen van invoer een functie accepteert, hoe eenvoudiger je die kunt valideren.

Beperk ook hoe vaak je functies mogen draaien. Een ander script kan elke globale functie aanroepen. Stel daarom een limiet in voor bewerkingen die veel rekenkracht kosten.

## Regel 0. Vertrouw de client nooit

:::caution
Een aanvaller die genoeg moeite doet, kan zijn eigen client aanpassen. Ga er altijd van uit dat spelers scripts op hun client kunnen lezen en wijzigen.
:::

Een klassiek voorbeeld is een deur die je opent met een cijfercode op een toetsenpaneel.

### De code als constante opslaan

In deze eenvoudige versie staat de code als constante in het script.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key, for example through Script.CallGlobalFunction("Receive", "7")
function Receive(key)
    local t = BoundObjects.Text
    if key == "C" then
        t.text = ""
        BoundObjects.DoorHandle.enabled = false
        return
    end
    if key == "E" and t.text == KEYCODE then
        BoundObjects.DoorHandle.enabled = true
        t.text = ""
        return
    end
    t.text = t.text .. key
end
```

Iedereen die de content uitpakt, kan `KEYCODE` lezen.

### De constante verhullen

De constante verhullen lijkt veiliger, bijvoorbeeld door `1234` met een lange reeks berekeningen op te bouwen. Een speler die het script kan wijzigen, hoeft maar één regel toe te voegen na de berekening.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Versleuteling heeft hetzelfde probleem, want de sleutel moet ook in het script staan.

### Hashes vergelijken

Sla een cryptografische hash van de code op en bereken vóór de vergelijking ook een hash van de invoer. Omdat `require` alleen de CVR-modules laadt, moet je de code van een hashbibliotheek die volledig in Lua is geschreven in je script plakken. Gebruik bijvoorbeeld een van de hashmodules uit [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Wie het script leest, ziet de code zo niet. Een aangepaste client kan de controle nog steeds overslaan en de deur lokaal openen. Laat daarom niets van waarde afhangen van alleen een controle op de client.

## Regel 1. Scope

Andere scripts kunnen je globale functies aanroepen en je globale variabelen uitlezen, zoals beschreven in [Lua Behaviour](/lua/api/lua-behaviour/). Gebruik `local` voor alles wat alleen binnen je script beschikbaar moet zijn.

```lua
-- Any script that has a reference to this behaviour can call this:
function IncrementMoney(amount)
    money = money + amount
end

-- Only code in this file can call this:
local function SaferIncrementMoney(amount)
    money = money + amount
end
```

Geef elke functie en variabele alleen de scope die ze nodig heeft.
