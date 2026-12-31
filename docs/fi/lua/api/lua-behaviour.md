---
title: "Lua-skriptin komponentti"
description: "Globaalin Script-muuttujan (CVRLuaClientBehaviour) jäsenet: tunnistaminen, skriptin pysäytys, toisen skriptin globaalien arvojen luku ja funktiokutsut."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

Globaali `Script`-muuttuja viittaa skriptiä suorittavaan `CVR Lua ClientBehaviour` -komponenttiin. Sen kautta voi pysäyttää skriptin (`Crash`, `Destroy`) ja selvittää, missä se suoritetaan (`GetPath`, `GetOwnerID`, `GetObjectID`). Jos skriptillä on viite toiseen skriptiin, se voi lukea tämän globaaleja muuttujia ja kutsua sen globaaleja funktioita. Skriptit viestivät keskenään tällä tavalla, sillä Luassa ei ole omaa viestinvälitystä.

## Viittaus komponenttiin [#getting-a-behaviour]

`Script` viittaa skriptin omaan komponenttiin. Sido toisen skriptin `CVR Lua ClientBehaviour` -komponentti [Bound Objects](./globals#bound-objects) -kentässä (valitse C-painikkeella itse komponentti GameObjectin sijaan) tai hae komponentti GameObjectista kutsulla `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")`. Kummallakin tavalla saa käyttöön samat jäsenet.

Alla kuvattujen jäsenten lisäksi käytettävissä ovat komponentin tavalliset jäsenet `gameObject`, `transform`, `name`, `tag`, `enabled` (arvoa voi muuttaa vain skriptin omaan sisältöön kuuluvissa komponenteissa), `isActiveAndEnabled`, `CompareTag` ja `GetComponent`-metodit.

## Ominaisuudet [#properties]

| Nimi | Kuvaus |
| --- | --- |
| `Hash : string` | Skriptin tekstin SHA-512-tiiviste Base64-koodattuna. |
| `HashBytes : byte[]` | Sama tiiviste tavumuodossa. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Skriptiresurssin nimi, joka näkyy Lua-konsolissa. |
| `PathArray : string[]` | GameObjectien nimet skenen ylimmän tason objektin alta komponentin omaan GameObjectiin asti. Ylimmän tason objektin nimi jää pois. Propin polku alkaa propin juuriobjektista, jossa on `CVR Spawnable`. Avatarin polku alkaa pelin omista avatarin juuren yläpuolisista objekteista (muilla pelaajilla `[PlayerAvatar]`), joiden jälkeen tulee avatarin juuriobjekti. Jos komponentti on ylimmän tason objektissa, polku sisältää vain GameObjectin oman nimen. |
| `IsScriptInitialized : bool` | Ilmaisee, onko skripti latautunut. |
| `Globals : Table` | Skriptin globaalit muuttujat ja funktiot sisältävä taulu. |

## Metodit [#methods]

| Metodi | Kuvaus |
| --- | --- |
| `Crash(string message) : void` | Kirjaa viestin `message` lokiin virheenä ja pysäyttää skriptin. Komponentti poistetaan käytöstä, eikä skripti enää vastaanota tapahtumakutsuja. Komponentti jää GameObjectiin. Pelaajille ei näytetä viestiä, vaan virhe näkyy lokissa ja Lua-konsolissa. |
| `Destroy(string message) : void` | Toimii kuten `Crash` ja poistaa lopuksi komponentin. |
| `GetPath() : string` | Palauttaa polun, jonka alussa on `/` ja sen jälkeen `PathArray`-taulukon osat merkillä `/` erotettuina. |
| `GetOwnerID() : string` | Avatarin käyttäjän tai propin maailmaan tuoneen pelaajan käyttäjätunniste. Maailmoissa `"SYSTEM"`. |
| `GetObjectID() : string` | Skriptin sisältävän avatarin, propin tai maailman resurssitunniste. |
| `CallGlobalFunction(string name, ...) : value` | Kutsuu kyseisen skriptin globaalia funktiota `name` vapaalla määrällä argumentteja ja palauttaa sen tuloksen. Katso kuvaus alla. |
| `GetGlobalBoolean(string name) : bool?` | Globaalin muuttujan arvo totuusarvona tai `nil`, jos skripti ei ole käynnissä. |
| `GetGlobalNumber(string name) : number?` | Globaalin muuttujan arvo lukuna tai `nil`, jos skripti ei ole käynnissä. |
| `GetGlobalString(string name) : string?` | Globaalin muuttujan arvo merkkijonona tai `nil`, jos skripti ei ole käynnissä. |
| `GetGlobalTable(string name) : table?` | Globaalin muuttujan taulu, jota voi vain lukea, tai `nil`, jos skripti ei ole käynnissä. |

Metodit `Crash` ja `Destroy` ovat hyödyllisiä, jos skripti ei pysty toimimaan esimerkiksi puuttuvan Bound Objects -viitteen tai väärän sisältötyypin vuoksi. Ilman viestiä `Crash` kirjaa lokiin tekstin `The Lua Script called the Crash(msg) function.` ja `Destroy` tekstin `The Lua Script called the $Destroy`. Pysäytetty skripti ei käynnisty uudelleen ennen kuin sisältö ladataan uudestaan.

## Toisen skriptin funktion kutsuminen [#calling-another-script]

`CallGlobalFunction` suorittaa toisen skriptin funktion heti ja palauttaa sen tuloksen. Molemmat skriptit suoritetaan samalla peliasiakkaalla, eikä muille pelaajille lähetetä mitään. Kutsuihin sovelletaan seuraavia sääntöjä.

| Tilanne | Toiminta |
| --- | --- |
| Toisessa skriptissä ei ole kyseisen nimistä globaalia funktiota | Mitään ei suoriteta ja tuloksena on `nil`. |
| Toinen skripti on pysähtynyt | Mitään ei suoriteta ja tuloksena on `nil`. |
| Funktio aiheuttaa virheen tai sen suoritus kestää yli sekunnin | Toinen skripti pysähtyy aivan kuten sen oman tapahtumafunktion epäonnistuessa. Kutsuva skripti jatkaa toimintaansa ja saa tulokseksi `nil`. |
| `name` on toisen skriptin tapahtumafunktio (`Start`, `Update`, `OnTriggerEnter` tai vastaava) | Kutsu hylätään ja toinen skripti pysähtyy virheeseen `... is a Game Event function, and can't be manually called!` |

Tällä tavalla voi käyttää vain globaaleja muuttujia ja funktioita. Toinen skripti ei voi kutsua eikä lukea avainsanalla `local` määritettyjä funktioita ja muuttujia. Tämä on tärkein tapa pitää skriptin sisäiset tiedot yksityisinä. Mikä tahansa skripti, jolla on viite komponenttiin, voi kutsua sen globaaleja funktioita, lukea sen globaaleja muuttujia jäsenen `Globals` kautta, pysäyttää skriptin kutsulla `Crash` tai poistaa komponentin kutsulla `Destroy`. Tämä koskee myös muiden avatarien ja propien sekä maailman skriptejä. Nämä kutsut eivät rajoitu kutsuvan skriptin omaan sisältöön, joten tarkista vastaanotetut argumentit ja säilytä yksityiseksi tarkoitettu tila `local`-muuttujissa (katso [Tietoturva](../security#rule-1-scope)).

## Esimerkki [#example]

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

Esimerkki [Omien tapahtumien lähettäminen skriptille](../examples/sending-events-to-a-script) opastaa toteutuksen vaihe vaiheelta.
