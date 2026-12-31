---
title: "Lua Behaviour"
description: "Medlemmarna i den globala variabeln Script (CVRLuaClientBehaviour) för att identifiera och stoppa ett skript samt läsa eller anropa ett annat skripts globala variabler och funktioner."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

Den globala variabeln `Script` avser själva komponenten `CVR Lua ClientBehaviour` som kör skriptet. Via komponenten går det att stoppa skriptet (`Crash`, `Destroy`), ta reda på var det körs (`GetPath`, `GetOwnerID`, `GetObjectID`) samt läsa eller anropa globala variabler och funktioner i ett annat skript som det finns en referens till. Det senare är sättet för skript att kommunicera med varandra, eftersom Lua saknar ett eget system för meddelanden.

## Åtkomst till skriptkomponenter [#getting-a-behaviour]

`Script` avser det egna skriptets komponent. För åtkomst till ett annat skript kan dess `CVR Lua ClientBehaviour` bindas i [Bound Objects](./globals#bound-objects) (använd knappen C för att välja komponenten i stället för hela objektet) eller hämtas med `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` på ett GameObject. Båda sätten ger åtkomst till samma medlemmar.

Utöver medlemmarna nedan finns även de vanliga komponentmedlemmarna: `gameObject`, `transform`, `name`, `tag`, `enabled` (kan bara ändras för skriptkomponenter inom det anropande skriptets eget innehåll), `isActiveAndEnabled`, `CompareTag` och metodfamiljen `GetComponent`.

## Egenskaper [#properties]

| Namn | Beskrivning |
| --- | --- |
| `Hash : string` | SHA-512-hashvärde för skripttexten, kodat i Base64. |
| `HashBytes : byte[]` | Samma hashvärde som en följd av byte. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Skriptresursens namn, vilket också visas i Lua-konsolen. |
| `PathArray : string[]` | Namnen på alla GameObject från nivån direkt under scenens översta objekt ned till skriptkomponentens eget GameObject. Själva det översta objektet utelämnas. En props sökväg börjar med propens rotobjekt (det med `CVR Spawnable`). En avatars sökväg börjar med spelets egna objekt ovanför avatarens rotobjekt (`[PlayerAvatar]` för andra spelare), följt av avatarens rotobjekt. Om skriptkomponenten sitter på ett objekt på översta nivån består sökvägen bara av objektets eget namn. |
| `IsScriptInitialized : bool` | Anger om skriptet har lästs in färdigt. |
| `Globals : Table` | Skriptets tabell över globala variabler och funktioner. |

## Metoder [#methods]

| Metod | Beskrivning |
| --- | --- |
| `Crash(string message) : void` | Loggar `message` som ett fel och stoppar skriptet. Komponenten inaktiveras och inga fler händelser anropas i skriptet. Komponenten sitter kvar på sitt GameObject. Spelarna ser inget meddelande, men felet finns i loggen och Lua-konsolen. |
| `Destroy(string message) : void` | Fungerar som `Crash` och tar sedan bort komponenten. |
| `GetPath() : string` | Ett inledande `/` följt av delarna i `PathArray` sammanfogade med `/`. |
| `GetOwnerID() : string` | Användar-ID för spelaren som bär avataren eller spelaren som spawnade propen. För världar returneras `"SYSTEM"`. |
| `GetObjectID() : string` | Resurs-ID för den avatar, prop eller värld som skriptet tillhör. |
| `CallGlobalFunction(string name, ...) : value` | Anropar den globala funktionen `name` i skriptet som anropet riktas till med valfritt antal argument och returnerar resultatet. Se nedan. |
| `GetGlobalBoolean(string name) : bool?` | Den globala variabelns värde som booleskt värde, eller `nil` om skriptet inte körs. |
| `GetGlobalNumber(string name) : number?` | Den globala variabelns värde som tal, eller `nil` om skriptet inte körs. |
| `GetGlobalString(string name) : string?` | Den globala variabelns värde som sträng, eller `nil` om skriptet inte körs. |
| `GetGlobalTable(string name) : table?` | Den globala tabellen i skrivskyddad form, eller `nil` om skriptet inte körs. |

`Crash` och `Destroy` är användbara när ett skript upptäcker att det inte kan utföra sin uppgift, till exempel för att ett objekt saknas under Bound Objects eller för att skriptet körs på fel innehållstyp. Utan ett meddelande loggar `Crash` texten `The Lua Script called the Crash(msg) function.` och `Destroy` texten `The Lua Script called the $Destroy`. Ett stoppat skript förblir stoppat tills innehållet läses in igen.

## Anrop till andra skript [#calling-another-script]

`CallGlobalFunction` kör funktionen i det andra skriptet direkt och returnerar funktionens returvärde. Båda skripten körs på samma klient. Ingenting skickas till andra spelare. Följande regler gäller.

| Situation | Resultat |
| --- | --- |
| Det andra skriptet saknar en global funktion med det namnet | Ingenting körs och anropet returnerar `nil`. |
| Det andra skriptet har stoppats | Ingenting körs och anropet returnerar `nil`. |
| Funktionen utlöser ett fel eller körs längre än 1 sekund | Det andra skriptet stoppas precis som vid ett fel i en av dess egna händelser. Det anropande skriptet fortsätter att köras och får `nil` som returvärde. |
| `name` avser en av det andra skriptets händelsefunktioner (`Start`, `Update`, `OnTriggerEnter` och så vidare) | Anropet nekas och det andra skriptet stoppas med felet `... is a Game Event function, and can't be manually called!` |

På det här sättet går det bara att komma åt globala variabler och funktioner. Andra skript kan inte anropa eller läsa funktioner och variabler som deklarerats med `local`. Det är det främsta sättet att hålla skriptets interna delar privata. Alla skript som får en referens till skriptkomponenten, inklusive skript på andra avatarer, props eller i världen, kan anropa dess globala funktioner, läsa dess globala variabler via `Globals`, stoppa skriptet med `Crash` och ta bort komponenten med `Destroy`. Inget av dessa anrop är begränsade till det anropande skriptets eget innehåll. Kontrollera därför inkommande argument och lagra tillstånd som ska hållas privat i `local`-variabler (se [Säkerhet](../security#rule-1-scope)).

## Exempel [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if not IsValid(other) then return end
    other.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```

Exemplet [Egna händelser mellan skript](../examples/sending-events-to-a-script) visar hur detta konfigureras steg för steg.
