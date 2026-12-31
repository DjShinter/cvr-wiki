---
title: "Lua-scriptinstantie"
description: "API-elementen van de globale variabele Script (CVRLuaClientBehaviour), voor het identificeren en stoppen van scripts en het uitlezen of aanroepen van globale variabelen en functies van andere scripts."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

De globale variabele `Script` verwijst naar de actieve component `CVR Lua ClientBehaviour` zelf. Via deze scriptinstantie kan een script zichzelf stoppen (`Crash`, `Destroy`), opvragen waar het draait (`GetPath`, `GetOwnerID`, `GetObjectID`) en met een referentie naar een ander script de globale variabelen uitlezen of globale functies aanroepen. Via die laatste mogelijkheid communiceren scripts met elkaar, omdat Lua geen eigen berichtensysteem heeft.

## Toegang tot een scriptinstantie [#getting-a-behaviour]

`Script` verwijst naar de eigen scriptinstantie. Koppel voor toegang tot een ander script de bijbehorende component `CVR Lua ClientBehaviour` via [Bound Objects](./globals#bound-objects) (selecteer met de knop C de component in plaats van het GameObject), of zoek de component op een GameObject met `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")`. Beide routes bieden dezelfde API-elementen.

Naast de onderstaande API-elementen beschikt een scriptinstantie over de gebruikelijke component-API-elementen `gameObject`, `transform`, `name`, `tag`, `enabled` (alleen instelbaar voor scriptinstanties binnen de eigen content), `isActiveAndEnabled`, `CompareTag` en de methoden uit de reeks `GetComponent`.

## Eigenschappen [#properties]

| Naam | Beschrijving |
| --- | --- |
| `Hash : string` | De SHA-512-hash van de scripttekst, gecodeerd in Base64. |
| `HashBytes : byte[]` | Dezelfde hash als reeks bytes. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | De naam van de scriptasset, zoals weergegeven in de Lua-console. |
| `PathArray : string[]` | De namen van alle GameObjects op het pad vanaf het niveau direct onder het bovenste object van de scène tot en met het GameObject van de scriptinstantie. Het bovenste object zelf ontbreekt. Bij een prop begint het pad bij het hoofdobject van de prop (het object met `CVR Spawnable`). Bij een avatar begint het pad bij de objecten die het spel boven het hoofdobject van de avatar plaatst (`[PlayerAvatar]` bij andere spelers), gevolgd door het hoofdobject van de avatar. Als de scriptinstantie op een object op het hoogste niveau staat, bevat het pad alleen de naam van dat GameObject. |
| `IsScriptInitialized : bool` | Geeft aan of het script volledig is geladen. |
| `Globals : Table` | De tabel met de globale variabelen van het script. |

## Methoden [#methods]

| Methode | Beschrijving |
| --- | --- |
| `Crash(string message) : void` | Schrijft `message` als fout naar het logbestand en stopt het script. De component wordt uitgeschakeld en ontvangt geen gebeurtenissen meer. De component blijft op het GameObject staan. Spelers zien geen melding. De fout verschijnt in het logbestand en de Lua-console. |
| `Destroy(string message) : void` | Werkt als `Crash` en verwijdert vervolgens de component. |
| `GetPath() : string` | `/` gevolgd door de delen van `PathArray`, gescheiden door `/`. |
| `GetOwnerID() : string` | De gebruikers-ID van de speler die de avatar draagt of de prop heeft gespawnd. Voor werelden `"SYSTEM"`. |
| `GetObjectID() : string` | De asset-ID van de avatar, prop of wereld waartoe het script behoort. |
| `CallGlobalFunction(string name, ...) : value` | Roept de globale functie `name` van dat script aan met een willekeurig aantal argumenten en geeft het resultaat terug. Zie hieronder. |
| `GetGlobalBoolean(string name) : bool?` | De globale waarde als boolean, of `nil` als het script niet draait. |
| `GetGlobalNumber(string name) : number?` | De globale waarde als getal, of `nil` als het script niet draait. |
| `GetGlobalString(string name) : string?` | De globale waarde als tekenreeks, of `nil` als het script niet draait. |
| `GetGlobalTable(string name) : table?` | De globale tabel, die alleen-lezen is, of `nil` als het script niet draait. |

`Crash` en `Destroy` zijn handig als een script vaststelt dat het zijn taak niet kan uitvoeren, bijvoorbeeld omdat een Bound Object ontbreekt of het script op het verkeerde contenttype draait. Zonder opgegeven bericht schrijft `Crash` de melding `The Lua Script called the Crash(msg) function.` naar het logbestand en `Destroy` de melding `The Lua Script called the $Destroy`. Een gestopt script blijft gestopt totdat de content opnieuw wordt geladen.

## Aanroepen van andere scripts [#calling-another-script]

`CallGlobalFunction` voert de functie van het andere script direct uit en geeft de retourwaarde van die functie terug. Beide scripts draaien op dezelfde client. Er worden geen gegevens naar andere spelers verzonden. De volgende regels gelden.

| Situatie | Gevolg |
| --- | --- |
| Het andere script heeft geen globale functie met die naam. | Er wordt niets uitgevoerd en de retourwaarde is `nil`. |
| Het andere script is gestopt. | Er wordt niets uitgevoerd en de retourwaarde is `nil`. |
| De functie veroorzaakt een fout of draait langer dan 1 seconde. | Het andere script stopt, net als bij een fout in een eigen gebeurtenisfunctie. Het aanroepende script blijft draaien en ontvangt `nil`. |
| `name` is een gebeurtenisfunctie van het andere script (`Start`, `Update`, `OnTriggerEnter` enzovoort). | De aanroep wordt geweigerd en het andere script stopt met de foutmelding `... is a Game Event function, and can't be manually called!` |

Alleen globale variabelen en functies zijn op deze manier bereikbaar. Andere scripts kunnen functies en variabelen die met `local` zijn gedeclareerd niet aanroepen of uitlezen. Dat is de belangrijkste manier om interne functies en gegevens af te schermen. Elk script dat een referentie naar een scriptinstantie krijgt, ook op andere avatars, props of de wereld, kan de globale functies ervan aanroepen, de globale variabelen via `Globals` uitlezen, het script met `Crash` stoppen en de component met `Destroy` verwijderen. Geen van deze aanroepen is beperkt tot de eigen content van het aanroepende script. Controleer daarom ontvangen argumenten en bewaar gegevens die afgeschermd moeten blijven in `local` variabelen (zie [Beveiliging](../security#rule-1-scope)).

## Voorbeeld [#example]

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

Het voorbeeld [Eigen gebeurtenissen naar een script sturen](../examples/sending-events-to-a-script) laat stap voor stap zien hoe dit wordt ingesteld.
