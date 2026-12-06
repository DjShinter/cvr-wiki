---
title: "Sikkerhed for indholdsskabere"
description: "Trusselsmodel og designregler for Lua-scripts i ChilloutVR. Stol aldrig på klienten, begræns gyldighedsområdet, og hold hemmeligheder ude af de scripts, du udgiver."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Hver klient modtager dit script som almindelig tekst og kører det på en enhed, som spilleren selv styrer. Scriptet kan derfor hverken holde oplysninger hemmelige eller stole på sin egen tilstand. Kørselsmiljøet holder scriptet inden for sandboxen, men kan ikke forhindre datalæk, der skyldes den måde, scriptet er bygget op på.

## Trusselsmodel [#threat-model]

CVR kører Lua på klienten med [MoonSharp](https://moonsharp.org) og styrer adgangen efter tilladelsesmodellens fire akser, som er beskrevet under [Kontekst og tilladelser](/lua/api/context-and-permissions/). Hver klient, der indlæser dit indhold, modtager hele scriptet, og alle variabler ligger i hukommelse, som spilleren selv råder over. Det betyder, at spilleren kan læse og ændre variablerne eller helt udskifte scriptet. Det nuværende klientbuild har intet netværksmodul til Lua, så der er heller ingen direkte kanal mellem scripts på forskellige klienter.

Trusselsmodellen giver tre regler for udformningen af scripts.

1. Stol aldrig på klienten, da alt, hvad den rapporterer, kan forfalskes. Det gælder blandt andet brugerinput, Animator-parametre og indholdet af lagrene. Under [Regel 0](#rule-0-never-trust-the-client) gennemgås et eksempel.
2. Begræns gyldighedsområdet så meget som muligt. Andre scripts kan læse globale værdier og kalde globale funktioner via `CallGlobalFunction`, så brug `local` som beskrevet under [Regel 1](#rule-1-scope).
3. Tilpas kontrollen til det, handlingen gør. En kosmetisk effekt kræver ingen validering, men en handling, der giver noget af værdi, kræver en pålidelig kilde uden for scriptet. Lua-scripts på klienten har ingen sådan kilde.

## Identitet og ejerskab [#identity-and-ownership]

Brug `Player.UserID` til tilladelseslister og til at afgøre, om spilleren er ejer og dermed har adgang til en handling. Værdien i `Player.Username` kan ændre sig, og brugernavne er lettere at forveksle.

Kontrollér de globale værdier `IsWornByMe` og `IsSpawnedByMe`, når kode på henholdsvis en avatar eller en prop kun skal køre for ejeren. Kald til funktioner som `SetFlight`, `Respawn` og `SwitchAvatar` samt skrivning til et lager udløser i forvejen en undtagelse, hvis spilleren ikke er ejer. Da hver klient udfører kontrollerne lokalt, kan en ændret klient springe dem over.

## Vedvarende lagring [#persistence]

`Storage.Public` er en almindelig JSON-fil, som brugeren kan redigere, mens `Storage.Private` er krypteret, men stadig ligger på brugerens enhed. Spillet giver kun skriveadgang, når den lokale spiller ejer indholdet, som beskrevet under [Lager](/lua/api/storage/). Brug aldrig indholdet af de to lagre som bevis, da spilleren selv kan slette, kopiere eller gendanne sine filer.

## Oplysninger, der skal holdes ude af scripts [#what-never-goes-in-a-script]

Hold nøgler, tokens, adgangskoder og andre hemmeligheder ude af selve koden, da enhver med adgang til den udpakkede indholdspakke kan læse dem. Sløring beskytter heller ikke oplysningerne, som eksemplet under [Regel 0](#rule-0-never-trust-the-client) viser.

Udelad også alt, som det ville være pinligt at få offentliggjort, f.eks. fejlfindingsflag, skjulte testtilstande eller kommentarer om andre personer.

## Validering og begrænsning af kald [#what-does-work]

Brug hashværdier, når scriptet skal afgøre, om spilleren har indtastet den rigtige kode. Ved at sammenligne hashværdien af det indtastede med en gemt hashværdi kan scriptet kontrollere koden uden at indeholde den.

Begræns mængden af inputdata, og brug faste formater. Det er lettere at validere input, når funktionen kun accepterer få dataformater.

Sæt også en grænse for, hvor ofte scriptet må udføre ressourcekrævende arbejde, da andre scripts kan kalde enhver global funktion.

## Regel 0. Klienten som upålidelig kilde [#rule-0-never-trust-the-client]

:::caution
En målrettet angriber kan ændre sin egen klient, så gå altid ud fra, at andre kan læse og ændre scripts, der kører på klienten.
:::

Et klassisk eksempel er en dør, der åbner, når spilleren indtaster en kode på et tastatur.

### Koden som konstant i scriptet [#the-wrong-way]

I den naive løsning står koden direkte i scriptet som en konstant.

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

Enhver med adgang til den udpakkede indholdspakke kan læse værdien af `KEYCODE`.

### Sløring af konstanten [#slightly-less-wrong]

En sløret konstant kan se sikrere ud, f.eks. hvis scriptet beregner `1234` gennem en lang række regneoperationer. Det giver dog ingen sikkerhed, da en spiller, der kan ændre scriptet, kun behøver at tilføje én linje efter det slørede udtryk.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Det samme gælder kryptering, da scriptet i så fald også skal indeholde nøglen.

### Sammenligning af hashværdier [#better-compare-hashes]

Gem en kryptografisk has og sammenlign den med hashværdien af det, spilleren indtaster. Da `require` kun indlæser CVR-modulerne, skal et hashbibliotek skrevet i ren Lua kopieres ind i scriptet. Et af hashmodulerne i [plc](https://github.com/philanc/plc/tree/master) kan bruges.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Når scriptet kun indeholder hashværdien, kan den oprindelige kode ikke læses direkte i scriptet. En ændret klient kan stadig åbne døren lokalt ved at springe kontrollen over, så lad aldrig noget af værdi afhænge af en kontrol på klienten alene.

## Regel 1. Gyldighedsområde [#rule-1-scope]

Som beskrevet under [Lua-komponenten](/lua/api/lua-behaviour/) kan andre scripts kalde globale funktioner og læse globale variabler. Brug derfor `local` til funktioner og variabler, som kun skal være tilgængelige i dit eget script.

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

Giv som fast praksis hver funktion og variabel det mindst mulige gyldighedsområde.
