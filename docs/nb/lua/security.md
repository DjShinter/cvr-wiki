---
title: "Sikkerhetsråd for innholdsskapere"
description: "Trusselmodell og regler for utforming av Lua-skript til ChilloutVR: ikke stol på klienten, begrens virkeområdet og hold hemmeligheter utenfor skriptet."
tags: [lua, security]
sourceHash: "12e5c9537102"
---

Alle klienter mottar skriptet ditt som ren tekst og kjører det på maskinvare spilleren kontrollerer. Skriptet kan derfor verken holde opplysninger hemmelige eller stole på sin egen tilstand. Spillet hindrer skript i å få tilgang til filer og nettverket og i å gjøre de fleste endringer i andre spilleres innhold. Skript kan ikke sette egenskaper på objekter utenfor sitt eget innhold, og de fleste metoder som endrer noe, har samme begrensning. Noen virker likevel på annet innhold, som å spille av lyd med en `AudioSource`, påføre kraft på en `Rigidbody`, endre et materiale via `renderer.material` og kalle eller stoppe et annet skript (se [Regel 1](#rule-1-scope)). Du må selv utforme skriptet slik at det ikke lekker data eller stoler på upålitelige verdier.

## Trusselmodell [#threat-model]

Skriptet følger med avataren, proppen eller verdenen, så hver eneste byte når alle klienter som laster inn innholdet, uansett om klienten kjører skriptet. Alle variabler ligger i minne spilleren kontrollerer. Spilleren kan lese og endre dem eller erstatte hele skriptet. Gjeldende spillbuild har ingen Lua-funksjoner for nettverkskommunikasjon, så det finnes ingen kanal mellom klientene som kan brukes til å kontrollere én klient mot en annen.

Dette gir tre regler. Stol aldri på klienten. Regn med at alt klienten rapporterer (inndata, Animator-parametere og innholdet i lagrene), kan forfalskes, som [Regel 0](#rule-0-never-trust-the-client) viser. Begrens virkeområdet mest mulig. Andre skript kan lese globale variabler og kalle globale funksjoner i skriptet ditt, så bruk `local` (se [Regel 1](#rule-1-scope)). Tilpass kontrollen til handlingen. En kosmetisk effekt krever ingen validering, mens alt som gir spilleren noe av verdi, krever en pålitelig kilde utenfor skriptet. Lua på klientsiden har ingen slik kilde.

## Identitet og eierskap [#identity-and-ownership]

Bruk `Player.UserID` i tillatelseslister og i kontroller som avgjør om en handling er forbeholdt eieren, i stedet for `Player.Username`. Brukernavn kan endres og er lettere å forveksle.

Når kode på avatarer og propper bare skal kjøre for eieren, lar du komponentens innstilling for å kjøre skriptet bare for eieren stå på, slik at bare spilleren som bruker avataren eller satte ut proppen, kjører skriptet. Hvis innstillingen er av, kontrollerer du de globale verdiene `IsWornByMe` og `IsSpawnedByMe`. Kall som er forbeholdt eieren, for eksempel `SetFlight`, `Respawn`, `SwitchAvatar` og skriving til lageret, fører allerede til en feil for alle andre (se [Kontekst og tillatelser](/lua/api/context-and-permissions/)). Husk at hver klient utfører kontrollene lokalt, og at en modifisert klient kan hoppe over dem.

## Varig lagring [#persistence]

`Storage.Public` er en vanlig JSON-fil som brukeren kan redigere. `Storage.Private` er kryptert, men ligger fortsatt på brukerens maskin. Skriving er bare tillatt når den lokale spilleren eier innholdet (se [Lagring](/lua/api/storage/)). Ingen av lagrene bør brukes som bevis, ettersom spilleren kan slette, kopiere eller gjenopprette sine egne filer.

## Opplysninger som må holdes utenfor skriptet [#what-never-goes-in-a-script]

Hardkodede hemmeligheter (nøkler, tokener og passord) hører aldri hjemme i skriptet, siden alle som pakker ut innholdspakken, kan lese dem. Tilsløring hjelper heller ikke, som [Regel 0](#rule-0-never-trust-the-client) viser.

Utelat også opplysninger du ville synes det var pinlig om andre fikk se ved en lekkasje, som feilsøkingsflagg, skjulte testmoduser eller kommentarer om andre personer.

## Hashverdier, inndata og kallfrekvens [#what-does-work]

Bruk hashverdier når skriptet skal sjekke om spilleren har tastet inn riktig kode. Sammenlign hashverdien av inndataene med en lagret hashverdi, slik at selve koden aldri står i skriptet.

Hold mengden inndata liten og bruk faste formater. Jo færre former for data en funksjon godtar, desto lettere er det å validere dem.

Begrens også hvor ofte ressurskrevende operasjoner kan kjøres, siden andre skript kan kalle en hvilken som helst global funksjon. Hvert kall til skriptet har dessuten en tidsgrense på 1 sekund. Hvis et kall overskrider grensen, stopper skriptet. Andre kan derfor stoppe skriptet ditt ved å kalle en funksjon som går gjennom mottatte inndata i en løkke.

## Regel 0. Ingen tillit til klienten [#rule-0-never-trust-the-client]

:::caution
Enhver angriper med tilstrekkelig motivasjon kan modifisere sin egen klient. Regn alltid med at andre kan lese og endre skript på klientsiden.
:::

Et kodepanel som åpner en dør, er et klassisk eksempel.

### Koden som konstant [#the-wrong-way]

Den enkleste løsningen legger koden inn som en konstant i skriptet.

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

Alle som pakker ut innholdet, kan lese `KEYCODE`.

### Tilsløring av konstanten [#slightly-less-wrong]

Det kan virke tryggere å tilsløre konstanten, for eksempel ved å la en lang rekke regneoperasjoner gi `1234`, men løsningen er ikke sikrere. En spiller som kan endre skriptet, trenger bare å legge til én linje etter uttrykket som skjuler konstanten.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Kryptering har samme problem fordi nøkkelen også må ligge i skriptet.

### Sammenligning av hashverdier [#better-compare-hashes]

Lagre en kryptografisk hashverdi av koden, og beregn hashverdien av inndataene før du sammenligner dem. Siden `require` bare laster inn spillets egne moduler, må du lime inn en implementasjon av en hashfunksjon skrevet i ren Lua i skriptet. Velg en implementasjon skrevet for Lua 5.2 som bruker biblioteket `bit32`, ettersom tolken ikke støtter bitoperatorene i Lua 5.3.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Da er koden skjult for dem som leser skriptet. En modifisert klient kan fortsatt hoppe over kontrollen og åpne døren lokalt. Derfor bør ingenting av verdi avhenge utelukkende av en kontroll på klientsiden.

## Regel 1. Virkeområde [#rule-1-scope]

Alle skript som får en referanse til din `CVR Lua ClientBehaviour`, kan kalle skriptets globale funksjoner, lese de globale variablene, hente selve tabellen med globale verdier via `Globals` og stoppe skriptet for godt med `Crash` eller `Destroy` (se [Skriptkomponent for Lua](/lua/api/lua-behaviour/)). Ingen av disse operasjonene kontrollerer hvem som eier innholdet som det kallende skriptet tilhører. Dette gjelder dermed også skript på andre spilleres avatarer, propper og verdener, fordi komponentoppslag fungerer på alle objekter skriptet kan nå. Bruk `local` for alt som skal være internt i skriptet.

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

Gjør det til en vane å gi hver funksjon og variabel så lite virkeområde som nødvendig, og kontroller typen og verdiområdet til hvert argument en global funksjon mottar. Siden andre skript kan stoppe skriptet ditt, bør du utforme det slik at innholdet blir stående i en trygg tilstand hvis skriptet stopper, for eksempel at en lukket dør forblir lukket.
