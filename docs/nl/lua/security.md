---
title: "Beveiliging van Lua-scripts"
description: "Het dreigingsmodel en de ontwerpregels voor Lua-scripts in ChilloutVR. Vertrouw de client nooit, beperk de zichtbaarheid van functies en variabelen en laat geheimen buiten het script."
tags: [lua, security]
sourceHash: "12e5c9537102"
---

Elke client ontvangt het script als platte tekst en voert het uit op apparatuur waarover de speler controle heeft. Een script kan daardoor geen geheimen bewaren en kan ook niet vertrouwen op de eigen toestand. Het spel schermt bestanden en het netwerk af voor scripts en blokkeert de meeste wijzigingen aan content van anderen. Een script kan geen eigenschappen instellen op objecten buiten de eigen content en voor de meeste methoden die wijzigingen aanbrengen geldt dezelfde beperking. Enkele handelingen blijven op andere content mogelijk, zoals een `AudioSource` afspelen, een kracht uitoefenen op een `Rigidbody`, een materiaal wijzigen via `renderer.material` en een ander script aanroepen of stoppen (zie [Regel 1](#rule-1-scope)). Het ontwerp van een script kan zelf alsnog gegevens prijsgeven of uitgaan van een onbetrouwbare waarde.

## Dreigingsmodel [#threat-model]

Het script is onderdeel van de avatar, prop of wereld. Elke client die de content laadt, ontvangt het volledige script, tot op de laatste byte, ongeacht of die client het uitvoert. Alle variabelen staan in geheugen waarover de speler controle heeft. De speler kan de waarden dus uitlezen, wijzigen of zelfs het hele script vervangen. De huidige build van het spel biedt geen netwerkcommunicatie voor Lua. Er is dan ook geen communicatiekanaal waarmee de ene client de gegevens van een andere kan controleren.

Daaruit volgen drie regels. Vertrouw de client nooit. Ga ervan uit dat alles wat de client doorgeeft (invoer, Animator-parameters, inhoud van de opslag) vervalst kan zijn, zoals [Regel 0](#rule-0-never-trust-the-client) laat zien. Beperk de zichtbaarheid van functies en variabelen zoveel mogelijk. Andere scripts kunnen globale variabelen uitlezen en globale functies aanroepen, dus gebruik `local` (zie [Regel 1](#rule-1-scope)). Stem de controle af op de handeling. Een cosmetisch effect vereist geen validatie, maar elke handeling die iets van waarde toekent, vereist een gezaghebbende gegevensbron buiten het script. Lua op de client beschikt niet over zo’n bron.

## Identiteit en eigenaarschap [#identity-and-ownership]

Baseer toelatingslijsten en controles op eigenaarsrechten op `Player.UserID` in plaats van `Player.Username`. Gebruikersnamen kunnen veranderen en zijn makkelijker met elkaar te verwarren.

Laat voor code die op avatars en props alleen voor de eigenaar bedoeld is de uitvoeringsschakelaar van de component aanstaan. Daardoor voert uitsluitend de speler die de avatar draagt of de prop heeft gespawnd het script uit. Controleer met de globale variabelen `IsWornByMe` en `IsSpawnedByMe` of de lokale speler die rol heeft als de schakelaar uitstaat. Aanroepen die zijn voorbehouden aan de eigenaar, zoals `SetFlight`, `Respawn`, `SwitchAvatar` en schrijfbewerkingen naar de opslag, veroorzaken voor andere spelers al een fout (zie [Context en rechten](/lua/api/context-and-permissions/)). Elke client voert deze controles lokaal uit, waardoor een aangepaste client ze kan overslaan.

## Permanente lokale opslag [#persistence]

`Storage.Public` is een gewoon JSON-bestand dat de gebruiker kan bewerken. `Storage.Private` is versleuteld, maar staat eveneens op de computer van de gebruiker. Het script mag alleen naar de opslag schrijven als de lokale speler eigenaar is van de content (zie [Opslag](/lua/api/storage/)). Gebruik geen van beide vormen van opslag als bewijs, omdat spelers hun eigen bestanden kunnen verwijderen, kopiëren of terugzetten.

## Geheimen en interne details [#what-never-goes-in-a-script]

Neem geheimen zoals sleutels, tokens en wachtwoorden nooit als vaste waarden op in een script. Wie het contentpakket uitpakt, kan ze uitlezen. Ook het verhullen van die waarden helpt niet, zoals [Regel 0](#rule-0-never-trust-the-client) laat zien.

Laat ook gegevens weg waarvan openbaarmaking gênant zou zijn, zoals debugvlaggen, verborgen testmodi of opmerkingen over anderen.

## Maatregelen voor invoercontrole [#what-does-work]

Gebruik hashes om te controleren of een speler de juiste code heeft ingevoerd. Vergelijk de hash van de invoer met een opgeslagen hash, zodat de code zelf nergens in het script voorkomt.

Houd de invoer klein en beperk die tot vaste vormen. Hoe minder verschillende vormen van gegevens een functie accepteert, hoe eenvoudiger de validatie.

Beperk ook het aantal aanroepen per tijdseenheid. Andere scripts kunnen elke globale functie aanroepen, dus stel een limiet aan hoe vaak rekenintensieve bewerkingen mogen plaatsvinden. Elke aanroep naar het script heeft bovendien een tijdslimiet van 1 seconde. Bij overschrijding stopt het script. Daardoor kan een functie die in een lus de door de aanroeper aangeleverde gegevens verwerkt, worden misbruikt om het script te stoppen.

## Regel 0. De onbetrouwbare client [#rule-0-never-trust-the-client]

:::caution
Een vastberaden aanvaller kan de eigen client aanpassen. Ga er altijd van uit dat spelers scripts op hun client kunnen lezen en wijzigen.
:::

Een klassiek voorbeeld is een deur die met een code op een toetsenpaneel kan worden geopend.

### De code als constante [#the-wrong-way]

De naïeve uitvoering bevat de code als constante in het script.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key's script, for example BoundObjects.Keypad.CallGlobalFunction("Receive", "7")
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

Iedereen die de content uitpakt, kan `KEYCODE` uitlezen.

### Verhulling van de constante [#slightly-less-wrong]

Een constante verhullen door bijvoorbeeld `1234` op te bouwen uit een lange reeks rekenbewerkingen lijkt veiliger, maar is het niet. Een speler die het script kan wijzigen, hoeft na de verhulde uitdrukking slechts één regel toe te voegen.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Bij versleuteling speelt hetzelfde probleem, omdat de sleutel eveneens in het script moet staan.

### Vergelijking van hashes [#better-compare-hashes]

Sla een cryptografische hash van de code op en bereken vóór de vergelijking de hash van de invoer. Omdat `require` alleen modules van het spel laadt, moet een volledig in Lua geschreven hashimplementatie rechtstreeks in het script worden opgenomen. Kies een implementatie voor Lua 5.2 die de bibliotheek `bit32` gebruikt, want de interpreter ondersteunt de bitsgewijze operatoren van Lua 5.3 niet.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Zo blijft de code verborgen voor wie het script leest. Een aangepaste client kan de controle nog steeds overslaan en de deur lokaal openen. Niets van waarde mag daarom uitsluitend afhangen van een controle op de client.

## Regel 1. Zichtbaarheid van functies en variabelen [#rule-1-scope]

Elk script dat een referentie naar de component `CVR Lua ClientBehaviour` krijgt, kan de globale functies ervan aanroepen, de globale variabelen uitlezen, de volledige tabel met globale variabelen ophalen via `Globals` en het script definitief stoppen met `Crash` of `Destroy` (zie [Lua-scriptinstantie](/lua/api/lua-behaviour/)). Geen van deze bewerkingen controleert tot wiens content het aanroepende script behoort. Ook scripts op avatars, props en werelden van anderen kunnen dit dus doen, omdat componenten op elk bereikbaar object kunnen worden opgezocht. Declareer alles wat binnen het eigen script moet blijven met `local`.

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

Beperk bij elke functie en variabele de zichtbaarheid tot waar die nodig is en controleer het type en bereik van elk argument dat een globale functie ontvangt. Omdat een ander script de uitvoering kan stoppen, moet de content ook in dat geval in een veilige toestand blijven, bijvoorbeeld met een deur die gesloten blijft.
