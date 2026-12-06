---
title: "Beveiliging van Lua-scripts"
description: "Het dreigingsmodel en de ontwerpregels voor Lua-scripts in ChilloutVR. Vertrouw de client nooit, beperk de zichtbaarheid van functies en variabelen en laat geheimen buiten het script."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Elke client ontvangt het script als platte tekst en voert het uit op een apparaat dat de speler zelf beheert. Daardoor kan het script geen geheimen bewaren en biedt ook de eigen toestand geen betrouwbare basis voor beslissingen. De runtime houdt scripts binnen de sandbox. Of het script zelf gegevens prijsgeeft, hangt af van het ontwerp.

## Dreigingsmodel [#threat-model]

CVR voert Lua op de client uit met [MoonSharp](https://moonsharp.org) en regelt de toegang via het rechtenmodel met vier assen uit [Context en rechten](/lua/api/context-and-permissions/). Elke client die de content laadt, ontvangt het volledige script, tot op de laatste byte. Doordat alle variabelen in geheugen staan waarover de speler controle heeft, kan die de waarden uitlezen of wijzigen en zelfs het hele script vervangen. Omdat de huidige build van het spel geen netwerkmodule voor Lua heeft, kunnen scripts ook niet terugvallen op een communicatiekanaal tussen clients.

Dat heeft gevolgen voor het ontwerp van een script.

1. Vertrouw de client nooit. Ga ervan uit dat alles wat de client doorgeeft, zoals invoer, Animator-parameters en de inhoud van de opslag, vervalst kan zijn. [Regel 0](#rule-0-never-trust-the-client) laat zien hoe dat kan.
2. Beperk de zichtbaarheid van functies en variabelen zoveel mogelijk. Andere scripts kunnen globale variabelen uitlezen en via `CallGlobalFunction` globale functies aanroepen. Gebruik daarom `local`. Zie [Regel 1](#rule-1-scope).
3. Stem de controle af op de handeling. Een cosmetisch effect vereist geen validatie. Voor een handeling die iets van waarde toekent, is een gezaghebbende gegevensbron buiten het script nodig. Lua op de client beschikt niet over zo’n bron.

## Identiteit en eigenaarschap [#identity-and-ownership]

Baseer toelatingslijsten en controles op eigenaarsrechten op `Player.UserID`. Spelers kunnen hun gebruikersnaam wijzigen en namen zijn makkelijker met elkaar te verwarren, waardoor `Player.Username` voor zulke controles minder geschikt is.

Controleer met de globale variabelen `IsWornByMe` en `IsSpawnedByMe` of de lokale speler de avatar draagt of de prop zelf heeft gespawnd voordat het script code uitvoert die alleen voor de eigenaar bedoeld is. Is de speler geen eigenaar, dan leiden aanroepen van API’s zoals `SetFlight`, `Respawn` en `SwitchAvatar` en schrijfbewerkingen naar de opslag al tot een uitzondering. Omdat elke client deze controles lokaal uitvoert, kan een aangepaste client ze overslaan.

## Permanente lokale opslag [#persistence]

`Storage.Public` gebruikt een gewoon JSON-bestand dat de gebruiker kan bewerken. Ook `Storage.Private` staat op de computer van de gebruiker, in versleutelde vorm. Alleen als de lokale speler eigenaar is van de content mag het script naar de opslag schrijven. Zie [Opslag](/lua/api/storage/). Gebruik geen van beide vormen van opslag als bewijs, aangezien spelers hun eigen bestanden kunnen verwijderen, kopiëren of terugzetten.

## Geheimen en interne details [#what-never-goes-in-a-script]

Laat geheimen zoals sleutels, tokens en wachtwoorden altijd buiten het script. Wie het contentpakket uitpakt, kan zulke waarden uitlezen, ook als de code ze verhult. [Regel 0](#rule-0-never-trust-the-client) laat zien waarom.

Laat ook interne details weg die niet voor anderen bestemd zijn, zoals debugvlaggen, verborgen testmodi of opmerkingen over anderen.

## Maatregelen voor invoercontrole [#what-does-work]

Vergelijk bij een controle op een ingevoerde code de hash van de invoer met een opgeslagen hash, zodat de code zelf buiten het script kan blijven.

Houd de invoer klein en beperk die tot vaste vormen. Een functie die minder vormen van invoer accepteert, kan die invoer eenvoudiger valideren.

Beperk ook hoe vaak het script rekenintensieve bewerkingen uitvoert, want andere scripts kunnen elke globale functie aanroepen.

## Regel 0. De onbetrouwbare client [#rule-0-never-trust-the-client]

:::caution
Een vastberaden aanvaller kan de eigen client aanpassen. Ga er daarom altijd van uit dat spelers scripts op hun client kunnen lezen en wijzigen.
:::

Een deur die opengaat na het invoeren van de juiste code op een toetsenpaneel is een klassiek voorbeeld.

### De code als constante [#the-wrong-way]

In de eenvoudigste uitvoering bevat het script de code als constante.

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

Na het uitpakken van de content kan iedereen `KEYCODE` uitlezen.

### Verhulling van de constante [#slightly-less-wrong]

Een constante verhullen met bijvoorbeeld een lange reeks rekenbewerkingen die samen `1234` opleveren, biedt slechts schijnveiligheid. Een speler die het script kan wijzigen, hoeft na die uitdrukking maar één regel toe te voegen.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Bij versleuteling speelt hetzelfde probleem, omdat de sleutel dan eveneens in het script moet staan.

### Vergelijking van hashes [#better-compare-hashes]

Sla een cryptografische hash van de code op en bereken een hash van de invoer voordat beide waarden worden vergeleken. Voeg de broncode van een hashbibliotheek die volledig in Lua is geschreven rechtstreeks toe aan het script, omdat `require` alleen de CVR-modules laadt. Gebruik bijvoorbeeld een hashmodule uit [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Zo blijft de code verborgen voor wie het script leest. Omdat een aangepaste client de controle nog steeds kan overslaan en de deur lokaal kan openen, mag niets van waarde uitsluitend afhangen van een controle op de client.

## Regel 1. Zichtbaarheid van functies en variabelen [#rule-1-scope]

Andere scripts kunnen globale functies aanroepen en globale variabelen uitlezen, zoals beschreven in [Lua-scriptinstantie](/lua/api/lua-behaviour/). Declareer functies en variabelen die alleen binnen het eigen script beschikbaar mogen zijn daarom met `local`.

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

Maak er een gewoonte van om elke functie en variabele alleen zichtbaar te maken waar die nodig is.
