---
title: "Lua-komponenten"
description: "Medlemmer af den globale værdi Script (CVRLuaClientBehaviour) til identifikation, standsning af scripts og adgang til andre scripts' globale værdier og funktioner."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

Den globale værdi `Script` henviser til selve den kørende komponent `CVR Lua ClientBehaviour`. Via den kan du stoppe scriptet (`Crash`, `Destroy`), finde ud af, hvor det kører (`GetPath`, `GetOwnerID`, `GetObjectID`), og med en reference til et andet script læse dets globale værdier eller kalde dets globale funktioner. Det er sådan, scripts kommunikerer med hinanden, da Lua ikke har sin egen beskedudveksling.

## Referencer til Lua-komponenter [#getting-a-behaviour]

`Script` henviser til scriptets egen komponent. For at få adgang til et andet script kan du tilknytte dets `CVR Lua ClientBehaviour` i [Bound Objects](./globals#bound-objects) (brug knappen C til at vælge komponenten frem for selve GameObject) eller finde det med `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` på et GameObject. Begge metoder giver adgang til de samme medlemmer.

Ud over medlemmerne nedenfor har komponenten de sædvanlige komponentmedlemmer: `gameObject`, `transform`, `name`, `tag`, `enabled` (scriptet kan kun ændre værdien på Lua-komponenter i sit eget indhold), `isActiveAndEnabled`, `CompareTag` og metoderne i `GetComponent`-familien.

## Egenskaber [#properties]

| Navn | Beskrivelse |
| --- | --- |
| `Hash : string` | SHA-512-hashværdien af scriptteksten, kodet i Base64. |
| `HashBytes : byte[]` | Den samme hashværdi som bytes. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Scriptassetets navn, som også vises i Lua-konsollen. |
| `PathArray : string[]` | Navnene på GameObjects i hierarkiet fra lige under scenens øverste objekt og ned til det GameObject, hvor komponenten sidder. Selve det øverste objekt er udeladt. En props sti begynder med proppens rodobjekt (objektet med `CVR Spawnable`). En avatars sti begynder med spillets egne objekter over avatarens rodobjekt (`[PlayerAvatar]` hos andre spillere), efterfulgt af avatarens rodobjekt. Hvis komponenten sidder på et objekt på øverste niveau, består stien kun af GameObjectets eget navn. |
| `IsScriptInitialized : bool` | Angiver, om scriptet er færdigindlæst. |
| `Globals : Table` | Scriptets tabel med globale værdier og funktioner. |

## Metoder [#methods]

| Metode | Beskrivelse |
| --- | --- |
| `Crash(string message) : void` | Skriver `message` i loggen som en fejl og stopper scriptet. Komponenten slås fra, og spillet kalder ikke flere hændelsesfunktioner på den. Komponenten bliver siddende på sit GameObject. Spillerne ser ingen meddelelse, men fejlen står i loggen og Lua-konsollen. |
| `Destroy(string message) : void` | Svarer til `Crash` og fjerner derefter komponenten. |
| `GetPath() : string` | Returnerer stien med `/` først og med leddene i `PathArray` adskilt af `/`. |
| `GetOwnerID() : string` | Bruger-id'et for spilleren, der bruger avataren eller spawnede proppen. For verdener returneres `"SYSTEM"`. |
| `GetObjectID() : string` | Asset-id'et for den avatar, prop eller verden, scriptet tilhører. |
| `CallGlobalFunction(string name, ...) : value` | Kalder den globale funktion `name` i det pågældende script med et vilkårligt antal argumenter og returnerer resultatet. Se nedenfor. |
| `GetGlobalBoolean(string name) : bool?` | Den globale værdi som en boolesk værdi eller `nil`, hvis scriptet ikke kører. |
| `GetGlobalNumber(string name) : number?` | Den globale værdi som et tal eller `nil`, hvis scriptet ikke kører. |
| `GetGlobalString(string name) : string?` | Den globale værdi som en streng eller `nil`, hvis scriptet ikke kører. |
| `GetGlobalTable(string name) : table?` | Den globale værdis tabel i skrivebeskyttet form eller `nil`, hvis scriptet ikke kører. |

`Crash` og `Destroy` er nyttige, når et script konstaterer, at det ikke kan udføre sin opgave, f.eks. fordi en post i Bound Objects mangler, eller fordi scriptet kører på den forkerte indholdstype. Uden en meddelelse skriver `Crash` teksten `The Lua Script called the Crash(msg) function.` i loggen, og `Destroy` skriver `The Lua Script called the $Destroy`. Et stoppet script forbliver stoppet, indtil indholdet indlæses igen.

## Kald til andre scripts [#calling-another-script]

`CallGlobalFunction` kører straks funktionen i det andet script og returnerer funktionens resultat. Begge scripts kører på samme klient, og der sendes intet til andre spillere. Følgende regler gælder.

| Situation | Resultat |
| --- | --- |
| Det andet script har ingen global funktion med det navn | Intet kører, og kaldet returnerer `nil`. |
| Det andet script er stoppet | Intet kører, og kaldet returnerer `nil`. |
| Funktionen udløser en fejl eller kører i mere end 1 sekund | Det andet script stopper, præcis som hvis en af dets hændelsesfunktioner var mislykkedes. Det kaldende script fortsætter og får `nil` tilbage. |
| `name` er en af det andet scripts hændelsesfunktioner (`Start`, `Update`, `OnTriggerEnter` osv.) | Kaldet afvises, og det andet script stopper med fejlen `... is a Game Event function, and can't be manually called!` |

Kun globale værdier og funktioner er tilgængelige på denne måde. Andre scripts kan ikke kalde funktioner eller læse variabler, der er erklæret med `local`. Det er den vigtigste måde at holde et scripts interne funktioner og data private på. Ethvert script, der får en reference til din Lua-komponent, også scripts på andre avatarer, props eller i verdenen, kan kalde dens globale funktioner, læse dens globale værdier via `Globals`, stoppe scriptet med `Crash` og fjerne komponenten med `Destroy`. Ingen af disse kald er begrænset til det kaldende scripts eget indhold. Kontrollér derfor de argumenter, scriptet modtager, og opbevar den tilstand, andre scripts ikke skal kunne læse, i `local`-variabler (se [Sikkerhed](../security#rule-1-scope)).

## Eksempel [#example]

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

Eksemplet [Brugerdefinerede hændelser mellem scripts](../examples/sending-events-to-a-script) gennemgår opsætningen trin for trin.
