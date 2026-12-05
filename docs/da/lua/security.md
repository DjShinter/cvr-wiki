---
title: "Sikkerhedsråd til indholdsskabere"
description: "Trusselsmodel og sikkerhedsregler for Lua-scripts i ChilloutVR. Stol aldrig på klienten, begræns gyldighedsområdet, og udgiv aldrig hemmeligheder i et script."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Hver klient modtager dit script som almindelig tekst og kører det på en computer, som spilleren selv styrer. Spilleren kan derfor både læse scriptet og ændre dets tilstand. Kørselsmiljøet holder scripts inden for sandkassen. Du skal selv sørge for, at dit script ikke lækker data.

## Trusselsmodel

CVR kører Lua på klienten med [MoonSharp](https://moonsharp.org). Adgangen styres efter de fire akser, der er beskrevet under [Kontekst og tilladelser](/lua/api/context-and-permissions/). Alle klienter, der indlæser dit indhold, får hele scriptet. Dets variabler ligger i hukommelse, som spilleren selv råder over. Spilleren kan derfor læse og ændre dem eller helt udskifte scriptet. Det nuværende build af spillet har intet netværksmodul til Lua, så scripts på forskellige klienter kan heller ikke kommunikere direkte med hinanden.

Det giver dig tre regler at arbejde efter.

1. Stol aldrig på klienten. Gå ud fra, at alt, hvad en klient rapporterer, kan forfalskes. Det gælder f.eks. brugerinput, Animator-parametre og lagrenes indhold. Se eksemplet under [Regel 0](#rule-0-never-trust-the-client).
2. Hold gyldighedsområdet så lille som muligt. Andre scripts kan læse dine globale værdier og kalde dine globale funktioner via `CallGlobalFunction`, så brug `local`. Se [Regel 1](#rule-1-scope).
3. Tilpas kontrollen til handlingen. En kosmetisk effekt kræver ingen validering. Hvis en handling giver spilleren noget af værdi, kræver det en pålidelig kontrol uden for scriptet. Det har du ingen mulighed for med Lua på klienten.

## Identitet og ejerskab

Brug `Player.UserID` til tilladelseslister og til at tjekke, om en handling er forbeholdt ejeren. `Player.Username` kan ændre sig, og brugernavne er lettere at forveksle.

Brug de globale værdier `IsWornByMe` og `IsSpawnedByMe`, når kode på en avatar eller prop kun skal køre for ejeren. Kald til `SetFlight`, `Respawn` og `SwitchAvatar` samt forsøg på at skrive til et lager udløser allerede en undtagelse for andre end ejeren. Hver klient udfører kontrollerne lokalt, så en ændret klient kan springe dem over.

## Vedvarende lagring [#persistence]

`Storage.Public` er en almindelig JSON-fil, som brugeren kan redigere. `Storage.Private` er krypteret, men ligger stadig på brugerens computer. Der er kun skriveadgang, når den lokale spiller ejer indholdet (se [Lager](/lua/api/storage/)). Brug aldrig et af lagrene som bevis for noget. Spilleren kan selv slette, kopiere og gendanne sine filer.

## Hvad du aldrig bør lægge i et script

Undlad at skrive nøgler, tokens, adgangskoder eller andre hemmeligheder direkte i scriptet. Enhver, der pakker indholdet ud, kan læse dem. Du får heller ingen beskyttelse af at sløre koden, som eksemplet under [Regel 0](#rule-0-never-trust-the-client) viser.

Udelad også alt, hvad du ville være flov over at få lækket, f.eks. fejlfindingsflag, skjulte testtilstande eller kommentarer om andre mennesker.

## Hvad der virker

Brug hashværdier til at tjekke, om spilleren har tastet den rigtige kode. Sammenlign hashværdien af den indtastede kode med en gemt hashværdi. Så behøver selve koden aldrig stå i scriptet.

Hold input små og giv dem faste formater. Jo færre dataformater en funktion accepterer, desto lettere er det at validere dem.

Sæt også en øvre grænse for, hvor ofte krævende arbejde må køre. Andre scripts kan kalde enhver global funktion.

## Regel 0. Stol aldrig på klienten [#rule-0-never-trust-the-client]

:::caution
En tilstrækkeligt ihærdig angriber kan ændre sin klient. Gå altid ud fra, at andre kan læse og ændre scripts, der kører på klienten.
:::

Et tastatur, der åbner en dør med en kode, er et klassisk eksempel.

### Koden som konstant

Den enkleste udgave lægger koden direkte i scriptet som en konstant.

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

Enhver, der pakker indholdet ud, kan læse `KEYCODE`.

### Sløring af konstanten

Det kan se sikrere ud at sløre konstanten, f.eks. ved at regne sig frem til `1234` med en lang række regneoperationer. En spiller, der kan ændre scriptet, behøver kun at tilføje én linje efter det slørede udtryk.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Kryptering har samme problem, fordi nøglen også skal ligge i scriptet.

### Sammenlign hashværdier

Gem en kryptografisk hashværdi af koden, og beregn hashværdien af det, spilleren indtaster, før du sammenligner. Da `require` kun indlæser CVR-modulerne, skal du kopiere et hashbibliotek skrevet i ren Lua ind i dit script. Du kan f.eks. bruge et af hashmodulerne i [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Så kan folk ikke læse selve koden i scriptet. En ændret klient kan stadig springe kontrollen over og åbne døren lokalt. Lad derfor aldrig noget af værdi afhænge af en kontrol, der kun kører på klienten.

## Regel 1. Gyldighedsområde [#rule-1-scope]

Andre scripts kan kalde dine globale funktioner og læse dine globale variabler, som beskrevet under [Lua-komponenten](/lua/api/lua-behaviour/). Brug `local` til alt, der skal blive i dit eget script.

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

Gør det til en vane at give hver funktion og variabel det mindst mulige gyldighedsområde.
