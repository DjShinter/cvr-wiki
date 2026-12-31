---
title: "Säkerhetsråd för Lua-skript"
description: "Hotmodell och regler för Lua-skript i ChilloutVR. Utgå från att klienten är opålitlig, begränsa räckvidden och håll hemligheter utanför skriptet."
tags: [lua, security]
sourceHash: "12e5c9537102"
---

Varje klient får skriptet i klartext och kör det på hårdvara som spelaren kontrollerar. Skriptet kan därför varken skydda hemligheter eller lita på sitt eget tillstånd. Spelet hindrar skript från att komma åt filer och nätverket och blockerar de flesta ändringar av andra spelares innehåll. Ett skript kan inte ändra egenskaper på objekt utanför det egna innehållet, och samma begränsning gäller de flesta metoder som ändrar något. Några fungerar ändå på annat innehåll, som att spela upp ljud via en `AudioSource`, tillföra kraft till en `Rigidbody`, ändra ett material via `renderer.material` och anropa eller stoppa ett annat skript (se [regel 1](#rule-1-scope)). Spelet kan inte hindra att skriptet genom sin egen utformning läcker data eller litar på ett värde som kan ha manipulerats.

## Hotmodell [#threat-model]

Skriptet ingår i avataren, propen eller världen vid uppladdningen. Varje byte når därmed alla klienter som läser in innehållet, oavsett om klienten kör skriptet eller inte. Alla variabler ligger i minne som spelaren kontrollerar, så spelaren kan läsa och ändra dem eller ersätta hela skriptet. Den aktuella spelbuilden saknar nätverksstöd för Lua och därmed en kanal där klienterna skulle kunna kontrollera varandras uppgifter.

Av detta följer tre regler. Utgå alltid från att klienten är opålitlig. Allt som klienten rapporterar (inmatning, Animator-parametrar, innehåll i lagringen) kan förfalskas, vilket visas i [regel 0](#rule-0-never-trust-the-client). Begränsa räckvidden så långt som möjligt. Andra skript kan läsa globala variabler och anropa globala funktioner, så använd `local` (se [regel 1](#rule-1-scope)). Anpassa kontrollen till åtgärden. En kosmetisk effekt behöver ingen validering, men en åtgärd som ger något av värde kräver en tillförlitlig källa utanför skriptet, vilket Lua på klienten saknar.

## Identitet och ägarskap [#identity-and-ownership]

Använd `Player.UserID` i stället för `Player.Username` för listor över tillåtna användare och kontroller av vad ägaren får göra. Användarnamn kan ändras och är lättare att förväxla.

Låt komponentens kryssruta för skriptkörning vara markerad om logiken på en avatar eller prop bara får köras för ägaren. Då körs skriptet enbart av spelaren som bär avataren eller har spawnat propen. Om kryssrutan är avmarkerad, kontrollera i stället de globala variablerna `IsWornByMe` och `IsSpawnedByMe`. Anrop som är förbehållna ägaren, exempelvis `SetFlight`, `Respawn`, `SwitchAvatar` och skrivning till lagring, orsakar redan ett fel för alla andra (se [Kontext och behörigheter](/lua/api/context-and-permissions/)). Varje klient utför dock kontrollerna lokalt, och en modifierad klient kan hoppa över dem.

## Lokal lagring mellan körningar [#persistence]

`Storage.Public` är en vanlig JSON-fil som spelaren kan redigera. `Storage.Private` är krypterad men finns fortfarande på spelarens dator. Skrivning är bara tillåten när den lokala spelaren äger innehållet (se [Storage](/lua/api/storage/)). Inget av lagringsutrymmena kan användas som bevis, eftersom spelaren kan radera, kopiera eller återställa sina egna filer.

## Uppgifter som ska hållas utanför skriptet [#what-never-goes-in-a-script]

Hårdkodade hemligheter (nycklar, token, lösenord) hör aldrig hemma i ett skript, eftersom alla som extraherar innehållspaketet kan läsa dem. Det hjälper inte heller att dölja dem i koden, vilket visas i [regel 0](#rule-0-never-trust-the-client).

Utelämna också sådant som vore genant om det läckte ut, exempelvis felsökningsflaggor, dolda testlägen och kommentarer om andra personer.

## Kontroller och begränsningar [#what-does-work]

Använd hashvärden för att kontrollera om spelaren har matat in rätt kod. Jämför inmatningens hashvärde med ett lagrat hashvärde, så behöver själva koden aldrig finnas i skriptet.

Håll mängden indata liten och använd fasta format. Ju färre dataformat en funktion tar emot, desto lättare blir det att validera dem.

Begränsa också anropsfrekvensen. Varje global funktion kan anropas från ett annat skript, så sätt en gräns för hur ofta resurskrävande arbete får utföras. Varje anrop till skriptet har dessutom en tidsgräns på 1 sekund. Om gränsen överskrids stoppas skriptet, så en funktion som går igenom indata från den som anropar den i en loop kan utnyttjas för att stoppa skriptet.

## Regel 0. Klientens tillförlitlighet [#rule-0-never-trust-the-client]

:::caution
En tillräckligt motiverad angripare kan modifiera sin klient. Utgå alltid från att spelare kan läsa och ändra skript som körs på klienten.
:::

Ett klassiskt exempel är en dörr som öppnas med en kod på en knappsats.

### Dörrkod i klartext [#the-wrong-way]

I den enklaste varianten finns koden som en konstant i skriptet:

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

Alla som extraherar innehållet kan läsa `KEYCODE`.

### Dold dörrkod [#slightly-less-wrong]

Att dölja konstanten, exempelvis genom att räkna fram `1234` med en lång följd av aritmetiska operationer, kan verka säkrare men ger inget bättre skydd. En spelare som kan ändra skriptet behöver bara lägga till en rad efter uttrycket som döljer värdet:

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Kryptering har samma problem eftersom nyckeln också måste finnas i skriptet.

### Jämförelse av hashvärden [#better-compare-hashes]

Spara dörrkodens kryptografiska hashvärde och beräkna inmatningens hashvärde före jämförelsen. Eftersom `require` bara läser in spelets moduler behöver en implementation av hashfunktionen som är helt skriven i Lua klistras in i skriptet. Välj en implementation för Lua 5.2 som använder biblioteket `bit32`, eftersom tolken saknar stöd för bitoperatorerna i Lua 5.3.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Detta döljer dörrkoden för den som läser skriptet. En modifierad klient kan ändå hoppa över kontrollen och öppna dörren lokalt. Därför bör inget av värde vara beroende enbart av en kontroll på klienten.

## Regel 1. Minsta möjliga räckvidd [#rule-1-scope]

Alla skript som får en referens till komponenten `CVR Lua ClientBehaviour` kan anropa dess globala funktioner, läsa dess globala variabler, hämta själva tabellen med globala variabler via `Globals` och stoppa skriptet permanent med `Crash` eller `Destroy` (se [Lua Behaviour](/lua/api/lua-behaviour/)). Inget av dessa anrop kontrollerar vem som äger det anropande skriptets innehåll. Det gäller därmed även skript på andra spelares avatarer, props och i deras världar, eftersom komponentsökning fungerar på alla objekt som ett skript kan nå. Allt som ska stanna inom skriptet behöver deklareras med `local`:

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

Ge varje funktion och variabel minsta möjliga räckvidd och kontrollera typen och värdeintervallet för varje argument som en global funktion tar emot. Eftersom andra skript kan stoppa skriptet behöver det utformas så att innehållet förblir i ett säkert tillstånd vid stopp, exempelvis genom att en dörr förblir stängd.
