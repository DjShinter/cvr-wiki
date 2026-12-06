---
title: "Säkerhetsråd för Lua-skript"
description: "Hotmodell och regler för Lua-skript i ChilloutVR. Utgå från att klienten är opålitlig, begränsa räckvidden och håll hemligheter utanför skriptet."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Varje klient får skriptet i klartext och kör det på hårdvara som spelaren kontrollerar. Skriptet måste därför räkna med att alla hemligheter går att läsa och att dess tillstånd kan ha ändrats. Körmiljön håller skriptet i sandlådan, medan risken för att skriptet självt läcker data beror på hur det är utformat.

## Hotmodell [#threat-model]

CVR kör Lua på klienten med [MoonSharp](https://moonsharp.org) och kontrollerar åtkomsten enligt modellen med fyra dimensioner som beskrivs i [Kontext och behörigheter](/lua/api/context-and-permissions/). Varje byte av skriptet når alla klienter som läser in innehållet. Eftersom variablerna finns i minne som spelaren råder över kan spelaren läsa eller ändra dem och även ersätta hela skriptet. Den aktuella spelbuilden saknar dessutom en nätverksmodul för Lua, så skript på olika klienter har ingen egen kanal för att kommunicera med varandra.

Av hotmodellen följer tre regler för hur skript bör utformas.

1. Utgå alltid från att klienten är opålitlig. Allt den rapporterar kan förfalskas, däribland inmatning, Animator-parametrar och innehållet i lagringen. Ett exempel finns under [regel 0](#rule-0-never-trust-the-client).
2. Ge variabler och funktioner minsta möjliga räckvidd. Andra skript kan läsa globala variabler och anropa globala funktioner via `CallGlobalFunction`, så använd `local` enligt [regel 1](#rule-1-scope).
3. Anpassa kontrollen efter åtgärden. En rent kosmetisk effekt behöver ingen validering, medan en åtgärd som ger något av värde kräver en tillförlitlig källa utanför skriptet. Lua på klienten saknar en sådan källa.

## Identitet och ägarskap [#identity-and-ownership]

Listor över tillåtna användare och kontroller av vad ägaren får göra bör utgå från `Player.UserID`. Värdet i `Player.Username` kan ändras, och användarnamn är lättare att förväxla.

Kontrollera de globala variablerna `IsWornByMe` och `IsSpawnedByMe` när en del av ett avatar- eller propskript bara får köras för ägaren. API:er som kräver lokal ägarkontext, till exempel `SetFlight`, `Respawn` och `SwitchAvatar` samt skrivning till lagring, kastar redan undantag vid anrop från någon annan än ägaren. Eftersom varje klient gör kontrollerna lokalt kan en modifierad klient hoppa över dem.

## Lokal lagring mellan körningar [#persistence]

`Storage.Public` lagras som en vanlig JSON-fil som spelaren kan redigera. Data i `Storage.Private` krypteras men ligger fortfarande på spelarens dator. Bara den lokala spelare som äger innehållet får skriva till lagringsutrymmena, enligt reglerna i [Storage](/lua/api/storage/). Eftersom spelaren kan radera, kopiera eller återställa sina egna filer går det inte att använda något av utrymmena som bevis.

## Uppgifter som ska hållas utanför skriptet [#what-never-goes-in-a-script]

Hemligheter som nycklar, token och lösenord måste hållas utanför skriptet, eftersom den som extraherar innehållspaketet kan läsa hårdkodade värden. I [regel 0](#rule-0-never-trust-the-client) visas varför det heller inte hjälper att dölja dem i koden.

Utelämna även sådant som skulle vara genant om det blev känt, exempelvis felsökningsflaggor, dolda testlägen eller kommentarer om andra personer.

## Kontroller och begränsningar [#what-does-work]

En kontroll av om spelaren har matat in rätt kod kan göras genom att jämföra hashvärdet för inmatningen med ett sparat hashvärde. Då kan själva koden hållas utanför skriptet.

Håll mängden indata liten och använd fasta format, eftersom en funktions indata blir lättare att validera ju färre format funktionen tar emot.

Sätt också en gräns för hur ofta resurskrävande arbete får utföras. Vilken global funktion som helst kan anropas från ett annat skript.

## Regel 0. Klientens tillförlitlighet [#rule-0-never-trust-the-client]

:::caution
En angripare som är tillräckligt motiverad kan modifiera sin klient. Utgå därför alltid från att spelare kan läsa och ändra skript som körs lokalt.
:::

Ett klassiskt exempel är en dörr som öppnas med en kod på en knappsats.

### Dörrkod i klartext [#the-wrong-way]

I den enklaste varianten står dörrkoden som en konstant i skriptet.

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

När innehållet extraheras går värdet på `KEYCODE` att läsa direkt.

### Dold dörrkod [#slightly-less-wrong]

Konstanten kan verka bättre skyddad om den döljs, till exempel genom att `1234` räknas fram i många led. För en spelare som kan ändra skriptet räcker det ändå att lägga till en rad efter uttrycket för att se värdet.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Samma svaghet finns vid kryptering, eftersom även krypteringsnyckeln måste ingå i skriptet.

### Jämförelse av hashvärden [#better-compare-hashes]

Spara dörrkodens kryptografiska hashvärde och beräkna hashvärdet för spelarens inmatning innan värdena jämförs. Eftersom `require` bara läser in CVR:s egna moduler behöver koden från ett bibliotek för hashning som är helt skrivet i Lua klistras in i skriptet. En av hashmodulerna i [plc](https://github.com/philanc/plc/tree/master) fungerar som exempel.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

På så sätt förblir dörrkoden dold för den som läser skriptet. Eftersom en modifierad klient ändå kan hoppa över kontrollen och öppna dörren lokalt bör inget av värde vara beroende enbart av en kontroll på klienten.

## Regel 1. Minsta möjliga räckvidd [#rule-1-scope]

Andra skript kan anropa globala funktioner och läsa globala variabler enligt beskrivningen i [Lua Behaviour](/lua/api/lua-behaviour/). Funktioner och variabler som ska vara interna måste därför deklareras med `local`.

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

Ge som regel varje funktion och variabel bara den räckvidd som behövs.
