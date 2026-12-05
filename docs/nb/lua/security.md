---
title: "Sikkerhetsråd for innholdsskapere"
description: "Trusselmodell og regler for Lua-skript i ChilloutVR. Stol aldri på klienten, begrens virkeområdet og hold hemmeligheter utenfor skriptet."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Hver klient mottar skriptet ditt som ren tekst og kjører det på maskinvare spilleren kontrollerer. Skriptet kan derfor verken holde på hemmeligheter eller stole på sin egen tilstand. Kjøremiljøet holder skriptene inne i sandkassen. Du må selv sørge for at løsningen din ikke lekker data.

## Trusselmodell

CVR kjører Lua på klienten med [MoonSharp](https://moonsharp.org). Tilgangen styres av de fire aksene som er beskrevet i [Kontekst og tillatelser](/lua/api/context-and-permissions/). Hver klient som laster inn innholdet ditt, mottar hele skriptet. Alle variablene ligger i minne spilleren kontrollerer. Spilleren kan lese og endre dem eller bytte ut hele skriptet. Gjeldende spillbygg har heller ingen nettverksmodul for Lua, så skript på ulike klienter kan ikke kommunisere direkte med hverandre.

Dette gir noen regler for hvordan du bør skrive skript.

1. Stol aldri på klienten. Gå ut fra at alt en klient rapporterer, kan forfalskes. Det gjelder blant annet inndata, Animator-parametere og lagrede data. [Regel 0](#rule-0-never-trust-the-client) viser et eksempel.
2. Hold virkeområdet så lite som mulig. Andre skript kan lese de globale verdiene dine og bruke `CallGlobalFunction` til å kalle globale funksjoner. Bruk derfor `local`. Se [Regel 1](#rule-1-scope).
3. Tilpass kontrollen til det handlingen gir tilgang til. En visuell effekt trenger ingen validering. Hvis handlingen gir spilleren noe av verdi, må du kunne kontrollere den mot en pålitelig kilde utenfor skriptet. Lua på klientsiden har ingen slik kilde.

## Identitet og eierskap

Bruk `Player.UserID` til tillatelseslister og til å sjekke om en handling er forbeholdt eieren. `Player.Username` kan endres, og brukernavn er lettere å forveksle.

Hvis du vil kjøre kode bare for eieren av en avatar eller rekvisitt, sjekker du de globale verdiene `IsWornByMe` og `IsSpawnedByMe`. Kall som er forbeholdt eieren, som `SetFlight`, `Respawn`, `SwitchAvatar` og skriving til lageret, gir allerede et unntak for andre. Hver klient gjør disse sjekkene lokalt, og en modifisert klient kan hoppe over dem.

## Varig lagring

`Storage.Public` er en vanlig JSON-fil som brukeren kan redigere. `Storage.Private` er kryptert, men ligger fortsatt på brukerens maskin. Bare den lokale spilleren kan skrive til lagrene, og bare hvis spilleren eier innholdet (se [Lagring](/lua/api/storage/)). Data i disse lagrene fungerer ikke som bevis, siden spilleren kan slette, kopiere eller gjenopprette sine egne filer.

## Hva du må holde utenfor skriptet

Hold hemmeligheter som nøkler, tokener og passord utenfor skriptet. Hvis du hardkoder dem, kan alle som pakker ut innholdet, lese dem. Å tilsløre dem hjelper heller ikke. [Regel 0](#rule-0-never-trust-the-client) viser hvorfor.

Utelat også ting du helst vil unngå at andre får se, som feilsøkingsflagg, skjulte testmoduser eller kommentarer om andre personer.

## Hva som fungerer

Bruk hashverdier hvis du skal sjekke om spilleren tastet riktig kode. Sammenlign hashverdien av inndataene med en lagret hashverdi. Da trenger du aldri å legge selve koden inn i skriptet.

Begrens mengden inndata og bruk faste formater. Jo færre dataformater funksjonen tar imot, desto lettere er det å validere dem.

Sett også en grense for hvor ofte ressurskrevende arbeid kan kjøres. Andre skript kan kalle alle globale funksjoner.

## Regel 0. Stol aldri på klienten [#rule-0-never-trust-the-client]

:::caution
En angriper som er villig til å gjøre en innsats, kan modifisere sin egen klient. Regn alltid med at andre kan lese og endre skript som kjører på klientsiden.
:::

Et kodepanel som åpner en dør, er et klassisk eksempel.

### Slik bør du ikke gjøre det

I den enkleste varianten ligger koden som en konstant i skriptet.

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

Alle som pakker ut innholdet, kan lese `KEYCODE`.

### Tilsløring gir liten gevinst

Det kan se sikrere ut å skjule konstanten, for eksempel ved å regne seg fram til `1234` gjennom en lang rekke regneoperasjoner. En spiller som kan endre skriptet, trenger likevel bare å legge til én linje etter uttrykket som skjuler konstanten.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Kryptering har samme problem, for da må nøkkelen også ligge i skriptet.

### Sammenlign hashverdier

Lagre en kryptografisk hashverdi av koden, og beregn hashverdien av inndataene før du sammenligner. `require` laster bare inn CVR-modulene, så du må lime inn et bibliotek skrevet i ren Lua som beregner hashverdier. Du kan for eksempel bruke en av modulene i [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Dette skjuler koden for dem som leser skriptet. En modifisert klient kan fortsatt hoppe over sjekken og åpne døra lokalt. Derfor bør ingenting av verdi avhenge av en sjekk som bare gjøres på klienten.

## Regel 1. Begrens virkeområdet [#rule-1-scope]

Andre skript kan kalle de globale funksjonene dine og lese de globale variablene dine, som beskrevet i [Lua Behaviour](/lua/api/lua-behaviour/). Bruk `local` på alt som skal holdes inne i skriptet.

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

Gjør det til en vane å gi hver funksjon og variabel så lite virkeområde som mulig.
