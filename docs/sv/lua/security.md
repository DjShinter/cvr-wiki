---
title: "Säkerhetsråd för dig som skriver skript"
description: "Hotmodell och regler för Lua-skript i ChilloutVR. Lita aldrig på klienten, begränsa kodens räckvidd och lägg aldrig hemligheter i skriptet."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Varje klient får ditt skript i klartext och kör det på hårdvara som spelaren kontrollerar. Skriptet kan därför varken hålla något hemligt eller lita på sitt eget tillstånd. Körmiljön hindrar skript från att ta sig ur sandlådan. Du behöver själv se till att skriptet inte avslöjar känsliga uppgifter.

## Hotmodell

CVR kör Lua på klienten med [MoonSharp](https://moonsharp.org). Åtkomsten kontrolleras i fyra dimensioner, som beskrivs i [Kontext och behörigheter](/lua/api/context-and-permissions/). Varje byte i skriptet når varje klient som laddar ditt innehåll, och alla variabler ligger i minne som spelaren kontrollerar. Spelaren kan läsa och ändra dem eller byta ut hela skriptet. Det aktuella spelbygget saknar också en nätverksmodul för Lua, så skript på olika klienter har ingen kanal för att kommunicera med varandra.

Utgå från de här reglerna när du skriver ett skript.

1. Lita aldrig på klienten. Räkna med att allt som klienten rapporterar kan förfalskas, till exempel inmatning, Animator-parametrar och lagrade data. I [Regel 0](#rule-0-never-trust-the-client) ser du ett exempel.
2. Begränsa räckvidden så mycket som möjligt. Andra skript kan läsa dina globala variabler och anropa dina globala funktioner via `CallGlobalFunction`, så använd `local`. Se [Regel 1](#rule-1-scope).
3. Anpassa kontrollen efter vad åtgärden gör. En visuell effekt klarar sig utan validering. Om en åtgärd ger spelaren något av värde måste kontrollen kunna lita på en källa utanför skriptet. Lua på klienten har ingen sådan källa.

## Identitet och ägarskap

Använd `Player.UserID` när du listar godkända användare eller kontrollerar vad en ägare får göra. `Player.Username` kan ändras, och användarnamn är lättare att blanda ihop.

Kontrollera de globala variablerna `IsWornByMe` och `IsSpawnedByMe` när kod på en avatar eller prop bara ska köras för ägaren. Anrop till `SetFlight`, `Respawn` och `SwitchAvatar` samt skrivningar till lagring kastar redan ett undantag om någon annan än ägaren försöker göra dem. Varje klient gör kontrollerna lokalt. En modifierad klient kan hoppa över dem.

## Lokal lagring mellan körningar

`Storage.Public` är en vanlig JSON-fil som användaren kan redigera. `Storage.Private` är krypterat och ligger fortfarande på användarens dator. Skrivning är bara tillåten när den lokala spelaren äger innehållet (se [Storage](/lua/api/storage/)). En spelare kan radera, kopiera eller återställa sina egna filer, så inget av lagringsutrymmena kan användas som bevis för vad som har hänt.

## Vad som aldrig ska ligga i ett skript

Hårdkoda aldrig hemligheter som nycklar, token eller lösenord. Den som extraherar innehållspaketet kan läsa dem. [Regel 0](#rule-0-never-trust-the-client) visar varför det heller inte hjälper att dölja dem i koden.

Utelämna också sådant som du skulle skämmas för om det läckte, till exempel felsökningsflaggor, dolda testlägen eller kommentarer om andra personer.

## Vad som fungerar

Använd hashvärden om du behöver kontrollera att spelaren har slagit in rätt kod. Jämför hashvärdet för inmatningen med ett sparat hashvärde. Då behöver själva koden aldrig stå i skriptet.

Begränsa mängden inmatningsdata och håll formatet fast. Ju färre dataformat en funktion tar emot, desto lättare blir de att validera.

Begränsa också hur ofta resurskrävande kod får köras, eftersom ett annat skript kan anropa vilken global funktion som helst.

## Regel 0. Lita aldrig på klienten

:::caution
En tillräckligt motiverad angripare kan modifiera sin klient. Utgå alltid från att spelare kan läsa och ändra skript som körs på klienten.
:::

En knappsats som öppnar en dörr är ett klassiskt exempel.

### En kod i klartext

Den enklaste varianten lägger koden i skriptet som en konstant.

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

Den som extraherar innehållet kan läsa `KEYCODE`.

### En dold kod

Det kan se säkrare ut att dölja konstanten, till exempel genom att räkna fram `1234` i många led. En spelare som kan ändra skriptet behöver bara lägga till en rad efter uttrycket.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Kryptering har samma problem eftersom nyckeln också måste finnas i skriptet.

### Jämför hashvärden

Spara ett kryptografiskt hashvärde för koden och beräkna hashvärdet för inmatningen före jämförelsen. Eftersom `require` bara laddar CVR:s moduler behöver du klistra in ett bibliotek för hashning skrivet helt i Lua, till exempel en av modulerna i [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Det gör att den som läser skriptet inte ser själva koden. En modifierad klient kan fortfarande hoppa över kontrollen och öppna dörren lokalt. Låt därför aldrig något av värde hänga på en kontroll som bara görs på klienten.

## Regel 1. Räckvidd

Andra skript kan anropa dina globala funktioner och läsa dina globala variabler, som beskrivs i [Lua Behaviour](/lua/api/lua-behaviour/). Använd `local` för sådant som ska stanna i skriptet.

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

Gör det till en vana att ge varje funktion och variabel så liten räckvidd som möjligt.
