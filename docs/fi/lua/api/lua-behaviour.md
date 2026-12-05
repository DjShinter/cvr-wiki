---
title: "Lua Behaviour"
description: "Globaalin Script-muuttujan (CVRLuaClientBehaviour) jäsenet. Tunnistetiedot, pysäytys ja poisto sekä toisen skriptin globaalien muuttujien lukeminen ja funktioiden kutsuminen."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Globaali `Script`-muuttuja viittaa itse ajossa olevaan `CVRLuaClientBehaviour`-komponenttiin. Sen kautta voit pysäyttää skriptin (`Crash`, `Destroy`) tai selvittää, missä se ajetaan (`GetPath`, `GetOwnerID`, `GetObjectID`). Jos sinulla on viite toiseen skriptiin, voit lukea sen globaaleja muuttujia ja kutsua sen globaaleja funktioita.

## Viittaus komponenttiin

`Script` viittaa oman skriptisi komponenttiin. Jos haluat käyttää toista skriptiä, sido sen `CVRLuaClientBehaviour`-komponentti `BoundObjects`-tauluun tai etsi se kutsulla `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` sellaisesta GameObjectista, johon sinulla on käyttöoikeus. Kummallakin tavalla saat käyttöösi samat jäsenet.

Komponentilla on lisäksi tavalliset komponenttijäsenet `gameObject`, `transform`, `name`, `tag`, `enabled` (voit muuttaa arvoa vain omassa sisällössäsi oleville komponenteille), `isActiveAndEnabled`, `CompareTag` ja `GetComponent*`-metodit.

## Ominaisuudet

| Nimi | Kuvaus |
| --- | --- |
| `Hash : string` | Skriptin tekstin SHA-512-tiiviste Base64-koodattuna. |
| `HashBytes : byte[]` | Sama tiiviste tavuina. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Skriptiresurssin nimi. |
| `PathArray : string[]` | Komponentin hierarkiapolun osat. |
| `IsScriptInitialized : bool` | Onko skripti alustettu loppuun. |
| `Globals : Table` | Skriptin globaalien muuttujien ja funktioiden taulu. |

## Metodit

| Metodi | Kuvaus |
| --- | --- |
| `Crash(string message) : void` | Kirjaa viestin `message` virheenä lokiin, näyttää virheilmoituksen, poistaa komponentin käytöstä ja vapauttaa tulkin. Komponentti jää GameObjectiin. |
| `Destroy(string message) : void` | Toimii kuten `Crash` ja poistaa lopuksi komponentin. |
| `GetPath() : string` | Alussa on `/`, jonka jälkeen tulevat taulukon `PathArray` osat merkillä `/` erotettuina. |
| `GetOwnerID() : string` | Avataria käyttävän tai esineen maailmaan tuoneen pelaajan käyttäjätunniste. Maailmoissa arvo on `"SYSTEM"`. |
| `GetObjectID() : string` | Sen avatarin, esineen tai maailman resurssitunniste, johon skripti kuuluu. |
| `CallGlobalFunction(string name, ...) : value` | Kutsuu globaalia funktiota `name` haluamallasi määrällä argumentteja ja palauttaa sen tuloksen. Tapahtumafunktion nimi (`Start`, `Update`, `OnTriggerEnter` tai vastaava) aiheuttaa virheen. |
| `GetGlobalBoolean(string name) : bool?` | Globaalin muuttujan arvo totuusarvona tai `nil`, jos skripti ei ole ajossa. |
| `GetGlobalNumber(string name) : number?` | Globaalin muuttujan arvo lukuna. |
| `GetGlobalString(string name) : string?` | Globaalin muuttujan arvo merkkijonona. |
| `GetGlobalTable(string name) : table?` | Globaalin muuttujan taulu, vain luettavissa. |

Näin pääset käsiksi vain globaaleihin muuttujiin ja funktioihin. Kun määrität muuttujan tai funktion avainsanalla `local`, toinen skripti ei voi lukea muuttujan arvoa tai kutsua funktiota. Käytä tätä tapaa, kun haluat pitää skriptin sisäiset tiedot ja toiminnot yksityisinä (katso [Tietoturva](../security#rule-1-scope)).

## Esimerkki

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
