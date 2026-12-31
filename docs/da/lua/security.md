---
title: "Sikkerhed for indholdsskabere"
description: "Trusselsmodel og designregler for Lua-scripts i ChilloutVR. Stol aldrig på klienten, begræns gyldighedsområdet, og hold hemmeligheder ude af udgivet indhold."
tags: [lua, security]
sourceHash: "12e5c9537102"
---

Hver klient modtager dit script som almindelig tekst og kører det på hardware, som spilleren selv styrer. Scriptet kan derfor hverken holde oplysninger hemmelige eller stole på sin egen tilstand. Spillet afskærer scripts fra filer og netværket og blokerer de fleste ændringer af andre spilleres indhold. Et script kan ikke skrive egenskaber på objekter uden for sit eget indhold, og de fleste metoder, der ændrer noget, har samme begrænsning. Enkelte virker stadig på andet indhold, f.eks. afspilning via en `AudioSource`, påvirkning af en `Rigidbody` med en kraft, ændring af et materiale via `renderer.material` samt kald til eller standsning af et andet script (se [Regel 1](#rule-1-scope)). Spillet kan dog ikke forhindre, at scriptets egen udformning fører til datalæk, eller at scriptet stoler på en upålidelig værdi.

## Trusselsmodel [#threat-model]

Scriptet følger med din avatar, prop eller verden. Hver klient, der indlæser indholdet, modtager derfor hver eneste byte af scriptet, uanset om klienten kører det. Alle variabler ligger i hukommelse, som spilleren selv råder over, så spilleren kan læse og ændre dem eller helt udskifte scriptet. Det nuværende klientbuild har ingen netværksfunktioner til Lua, så der findes ingen kanal mellem klienterne, som scriptet kan bruge til at kontrollere én klient mod en anden.

Det giver tre regler for udformningen af scripts. Stol aldrig på klienten. Betragt alle værdier, som klienten rapporterer (input, Animator-parametre og indholdet af lagrene), som mulige at forfalske, som vist under [Regel 0](#rule-0-never-trust-the-client). Begræns gyldighedsområdet så meget som muligt. Andre scripts kan læse globale værdier og kalde globale funktioner, så brug `local` (se [Regel 1](#rule-1-scope)). Tilpas kontrollen til handlingen. En kosmetisk effekt kræver ingen validering, men alt, der giver spilleren noget af værdi, kræver en pålidelig kilde uden for scriptet. Lua på klienten har ingen sådan kilde.

## Identitet og ejerskab [#identity-and-ownership]

Brug `Player.UserID` i stedet for `Player.Username` til tilladelseslister og til at kontrollere, om en spiller er ejer og dermed har adgang til en handling. Brugernavne kan ændre sig og er lettere at forveksle.

Hvis kode på avatarer og props kun skal være tilgængelig for ejeren, så behold komponentens indstilling for kun at køre scriptet hos ejeren slået til. Dermed kører kun spilleren, der bruger avataren eller har spawnet proppen, scriptet. Hvis indstillingen er slået fra, skal du kontrollere de globale værdier `IsWornByMe` og `IsSpawnedByMe`. Kald, der er forbeholdt ejeren, f.eks. `SetFlight`, `Respawn`, `SwitchAvatar` og skrivning til lageret, udløser allerede en fejl for alle andre (se [Kontekst og tilladelser](/lua/api/context-and-permissions/)). Hver klient udfører kontrollerne lokalt, og en ændret klient kan springe dem over.

## Vedvarende lagring [#persistence]

`Storage.Public` er en almindelig JSON-fil, som brugeren kan redigere. `Storage.Private` er krypteret, men ligger stadig på brugerens computer. Spillet giver kun skriveadgang, når den lokale spiller ejer indholdet (se [Lager](/lua/api/storage/)). Brug aldrig et af lagrene som bevis for noget, da spilleren selv kan slette, kopiere eller gendanne sine filer.

## Oplysninger, der skal holdes ude af scripts [#what-never-goes-in-a-script]

Hemmeligheder som nøgler, tokens og adgangskoder må aldrig indgå direkte i koden, da enhver, der udpakker indholdspakken, kan læse dem. Sløring hjælper heller ikke, som [Regel 0](#rule-0-never-trust-the-client) viser.

Udelad også oplysninger, som du ville være flov over at få offentliggjort, f.eks. fejlfindingsflag, skjulte testtilstande eller kommentarer om andre personer.

## Validering og begrænsning af kald [#what-does-work]

Brug hashværdier til at kontrollere, om spilleren har indtastet den rigtige kode. Sammenlign hashværdien af det indtastede med en gemt hashværdi, så selve koden aldrig optræder i scriptet.

Begræns mængden af inputdata, og brug faste formater. Jo færre dataformater en funktion accepterer, desto lettere er det at validere inputtet.

Begræns også kaldfrekvensen. Andre scripts kan kalde enhver global funktion, så sæt en grænse for, hvor ofte ressourcekrævende arbejde må udføres. Hvert kald til scriptet har desuden en tidsgrænse på 1 sekund. Hvis den overskrides, stopper scriptet, så en funktion, der gennemløber inputdata fra kalderen, kan bruges til at stoppe dit script.

## Regel 0. Klienten som upålidelig kilde [#rule-0-never-trust-the-client]

:::caution
En tilstrækkeligt motiveret angriber kan ændre sin klient. Gå altid ud fra, at andre kan læse og ændre scripts, der kører på klienten.
:::

En dør, der åbner via et kodetastatur, er det klassiske eksempel.

### Koden som konstant i scriptet [#the-wrong-way]

I den naive løsning står koden direkte i scriptet som en konstant.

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

Enhver, der udpakker indholdet, kan læse `KEYCODE`.

### Sløring af konstanten [#slightly-less-wrong]

Sløring af konstanten kan se mere sikker ud, f.eks. ved at beregne `1234` gennem en lang række regneoperationer, men giver ingen yderligere sikkerhed. En spiller, der kan ændre scriptet, behøver kun at tilføje én linje efter det slørede udtryk.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Kryptering har samme problem, fordi nøglen også skal være til stede i scriptet.

### Sammenligning af hashværdier [#better-compare-hashes]

Gem en kryptografisk hashværdi af koden, og beregn hashværdien af inputtet inden sammenligningen. Da `require` kun indlæser spillets egne moduler, skal du kopiere en implementering af hashfunktionen i ren Lua ind i scriptet. Vælg en implementering skrevet til Lua 5.2, der bruger biblioteket `bit32`, fordi fortolkeren ikke understøtter bitoperatorerne fra Lua 5.3.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Det skjuler koden for dem, der læser scriptet. En ændret klient kan dog stadig springe kontrollen over og åbne døren lokalt. Lad derfor aldrig noget af værdi afhænge af en kontrol på klienten alene.

## Regel 1. Gyldighedsområde [#rule-1-scope]

Ethvert script, der får en reference til din `CVR Lua ClientBehaviour`, kan kalde dine globale funktioner, læse dine globale variabler, hente selve den globale tabel via `Globals` og stoppe scriptet helt med `Crash` eller `Destroy` (se [Lua-komponenten](/lua/api/lua-behaviour/)). Ingen af disse funktioner kontrollerer, hvem der ejer indholdet med det kaldende script. Da komponentopslag virker på alle objekter, som et script kan nå, gælder det også scripts på andre spilleres avatarer og props samt i deres verdener. Brug `local` til alt, der skal forblive inden for dit eget script.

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

Giv som fast praksis alle funktioner og variabler det mindst mulige gyldighedsområde, og kontrollér typen og værdiområdet for hvert argument, som en global funktion modtager. Da andre scripts kan stoppe dit script, skal det udformes, så indholdet forbliver i en sikker tilstand, når scriptet stopper, f.eks. en dør, der forbliver lukket.
