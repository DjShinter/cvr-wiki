---
title: "Lua-skriptin komponentti"
description: "Globaalin Script-muuttujan (CVRLuaClientBehaviour) jäsenet skriptin tunnistamiseen, pysäyttämiseen ja poistamiseen sekä toisen skriptin globaalien muuttujien lukemiseen ja funktioiden kutsumiseen."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Globaali `Script`-muuttuja viittaa `CVRLuaClientBehaviour`-komponenttiin, joka suorittaa skriptin. Komponentin kautta voi pysäyttää skriptin (`Crash`, `Destroy`) ja selvittää sen suorituspaikan (`GetPath`, `GetOwnerID`, `GetObjectID`). Jos skriptillä on viite toiseen skriptiin, se voi myös lukea toisen skriptin globaaleja muuttujia ja kutsua sen globaaleja funktioita.

## Viittaus komponenttiin [#getting-a-behaviour]

`Script` viittaa aina skriptin omaan komponenttiin. Sido toisen skriptin `CVRLuaClientBehaviour`-komponentti editorissa niin, että se näkyy `BoundObjects`-taulussa, tai hae se kutsulla `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` GameObjectista, johon skriptillä on käyttöoikeus. Kumpikin tapa antaa käyttöön samat jäsenet.

Käytettävissä ovat lisäksi komponenttien tavalliset jäsenet `gameObject`, `transform`, `name`, `tag`, `enabled` (arvoa voi muuttaa vain skriptin omaan sisältöön kuuluvissa komponenteissa), `isActiveAndEnabled`, `CompareTag` ja `GetComponent*`-metodit.

## Ominaisuudet [#properties]

| Nimi | Kuvaus |
| --- | --- |
| `Hash : string` | Skriptin tekstin SHA-512-tiiviste Base64-koodattuna. |
| `HashBytes : byte[]` | Sama tiiviste tavumuodossa. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Skriptiresurssin nimi. |
| `PathArray : string[]` | Komponentin sijainnin ilmaisevan hierarkiapolun osat. |
| `IsScriptInitialized : bool` | Tieto siitä, onko skriptin alustus valmis. |
| `Globals : Table` | Taulu, joka sisältää skriptin globaalit muuttujat ja funktiot. |

## Metodit [#methods]

| Metodi | Kuvaus |
| --- | --- |
| `Crash(string message) : void` | Kirjaa viestin `message` lokiin virheenä, näyttää virheilmoituksen ponnahdusikkunassa, poistaa komponentin käytöstä ja vapauttaa tulkin. Komponentti jää GameObjectiin. |
| `Destroy(string message) : void` | Toimii kuten `Crash`, mutta tuhoaa lopuksi myös komponentin. |
| `GetPath() : string` | Palautetun polun alussa on `/`, minkä jälkeen `PathArray`-taulukon osat seuraavat toisiaan merkillä `/` erotettuina. |
| `GetOwnerID() : string` | Palauttaa avatarin käyttäjän tai propin maailmaan tuoneen pelaajan käyttäjätunnisteen. Maailmoissa palauttaa arvon `"SYSTEM"`. |
| `GetObjectID() : string` | Palauttaa skriptin sisältävän avatarin, propin tai maailman resurssitunnisteen. |
| `CallGlobalFunction(string name, ...) : value` | Kutsuu globaalia funktiota `name` annetuilla argumenteilla ja palauttaa sen tuloksen. Argumentteja voi antaa minkä tahansa määrän. Jos nimi kuuluu tapahtumafunktiolle (`Start`, `Update`, `OnTriggerEnter` tai vastaava), kutsu hylätään virheenä. |
| `GetGlobalBoolean(string name) : bool?` | Palauttaa globaalin muuttujan arvon totuusarvona tai `nil`, jos skripti ei ole käynnissä. |
| `GetGlobalNumber(string name) : number?` | Palauttaa globaalin muuttujan arvon lukuna. |
| `GetGlobalString(string name) : string?` | Palauttaa globaalin muuttujan arvon merkkijonona. |
| `GetGlobalTable(string name) : table?` | Palauttaa globaalin muuttujan taulun, jota voi vain lukea. |

Näillä metodeilla voi käyttää ainoastaan globaaleja muuttujia ja funktioita. Avainsana `local` on tärkein tapa rajata muuttujat ja funktiot skriptin sisäiseen käyttöön, sillä toinen skripti ei voi lukea näin määriteltyjä muuttujia eikä kutsua näin määriteltyjä funktioita. Katso myös [Tietoturva](../security#rule-1-scope).

## Esimerkki [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
