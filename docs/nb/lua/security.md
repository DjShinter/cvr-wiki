---
title: "Sikkerhetsråd for innholdsskapere"
description: "Trusselmodell og regler for Lua-skript i ChilloutVR. Stol aldri på klienten, begrens virkeområdet mest mulig, og hold hemmeligheter utenfor skriptet."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Hver klient mottar skriptet i klartekst og kjører det på maskinvare som spilleren kontrollerer. Skriptet kan derfor verken holde data hemmelige eller gå ut fra at dets egen tilstand er pålitelig. Selv om kjøremiljøet holder skriptet i sandkassen, kan selve utformingen av løsningen føre til at data lekker.

## Trusselmodell [#threat-model]

CVR bruker [MoonSharp](https://moonsharp.org) til å kjøre Lua på klienten og kontrollerer tilgangen langs de fire aksene som er beskrevet i [Kontekst og tillatelser](/lua/api/context-and-permissions/). Hver klient som laster inn innholdet, mottar hele skriptet, og alle variablene ligger i minne som spilleren kontrollerer. Dermed kan spilleren lese og endre verdiene, eller bytte ut hele skriptet. Det finnes heller ingen nettverksmodul for Lua i gjeldende spillbuild, så løsningen kan ikke falle tilbake på direkte kommunikasjon mellom skript på forskjellige klienter.

Følg disse tre reglene når du skriver skript.

1. Stol aldri på klienten. Regn med at spilleren kan forfalske alt klienten rapporterer, fra inndata og Animator-parametere til innholdet i lageret. [Regel 0](#rule-0-never-trust-the-client) viser et eksempel.
2. Begrens virkeområdet mest mulig. Andre skript kan lese globale verdier og kalle globale funksjoner med `CallGlobalFunction`, så bruk `local`. Se [Regel 1](#rule-1-scope).
3. Tilpass kontrollen til handlingen. En rent visuell effekt trenger ingen validering, mens alt som gir spilleren noe av verdi, krever en pålitelig kilde utenfor skriptet. En slik kilde er ikke tilgjengelig for Lua på klientsiden.

## Identitet og eierskap [#identity-and-ownership]

Bruk `Player.UserID` i tillatelseslister og i kontroller som avgjør om en handling er forbeholdt eieren. Brukernavn (`Player.Username`) kan endres og er lettere å forveksle enn bruker-ID-er.

Sjekk de globale verdiene `IsWornByMe` og `IsSpawnedByMe` når kode på en avatar eller prop bare skal kjøre for eieren. API-er som er forbeholdt eieren, kaster allerede et unntak hvis andre prøver å kalle `SetFlight`, `Respawn` eller `SwitchAvatar`, eller skrive til lageret. Siden hver klient gjør kontrollene lokalt, kan en modifisert klient hoppe over dem.

## Varig lagring [#persistence]

`Storage.Public` er en vanlig JSON-fil som brukeren kan redigere. Filen for `Storage.Private` ligger også på brukerens maskin, men er kryptert. Skrivetilgang til begge lagrene forutsetter at den lokale spilleren eier innholdet, som beskrevet i [lagringsreferansen](/lua/api/storage/). Siden spilleren kan slette, kopiere eller gjenopprette sine egne filer, kan opplysningene i disse lagrene ikke brukes som bevis.

## Opplysninger som må holdes utenfor skriptet [#what-never-goes-in-a-script]

Hold nøkler, tokener, passord og andre hemmeligheter utenfor skriptet. Hardkodede verdier kan leses av alle som pakker ut innholdspakken, også når verdiene er tilslørt. [Regel 0](#rule-0-never-trust-the-client) viser hvorfor.

Utelat også opplysninger du ikke vil at andre skal få se ved en lekkasje, for eksempel feilsøkingsflagg, skjulte testmoduser eller kommentarer om andre personer.

## Hashverdier, inndata og kallfrekvens [#what-does-work]

Når skriptet skal sjekke om spilleren har tastet riktig kode, kan det sammenligne hashverdien av inndataene med en lagret hashverdi. Da står aldri selve koden i skriptet.

Bruk små mengder inndata i faste formater. Jo færre former for inndata funksjonen godtar, desto lettere er det å validere dem.

Sett også en grense for hvor ofte ressurskrevende operasjoner kan kjøres, siden andre skript kan kalle en hvilken som helst global funksjon.

## Regel 0. Tillit til klienten [#rule-0-never-trust-the-client]

:::caution
En tilstrekkelig motivert angriper kan modifisere sin egen klient, så regn alltid med at andre kan lese og endre skript som kjører på klientsiden.
:::

Et kodepanel som åpner en dør, er et klassisk eksempel på problemet.

### Koden som konstant [#the-wrong-way]

Den enkleste løsningen er å legge koden inn som en konstant i skriptet.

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

Dermed kan alle som pakker ut innholdet, lese verdien av `KEYCODE`.

### Tilsløring av konstanten [#slightly-less-wrong]

Det kan virke tryggere å tilsløre konstanten, for eksempel ved å la en lang rekke regneoperasjoner gi `1234`. For en spiller som kan endre skriptet, er det likevel nok å legge til én linje etter uttrykket som skjuler konstanten.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Kryptering har samme svakhet, siden nøkkelen da også må ligge i skriptet.

### Sammenligning av hashverdier [#better-compare-hashes]

Lagre den kryptografisoden, og beregn hashverdien for inndataene før du sammenligner de to. `require` kan bare laste inn CVR-modulene. Lim derfor et bibliotek for hashberegning skrevet i ren Lua inn i skriptet, for eksempel en av hashmodulene i [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Da er koden skjult for den som leser skriptet. En modifisert klient kan fortsatt hoppe over kontrollen og åpne døren lokalt, så ingenting av verdi bør avhenge av en kontroll som bare skjer på klienten.

## Regel 1. Virkeområde [#rule-1-scope]

Andre skript kan både kalle globale funksjoner og lese globale variabler i skriptet, som beskrevet under [Skriptkomponent for Lua](/lua/api/lua-behaviour/). Bruk derfor `local` for alt som skal være internt i skriptet.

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

Gjør det til en vane å gi hver funksjon og variabel så snevert virkeområde som mulig.
