---
title: "Globaalit muuttujat ja funktiot"
description: "Lua-skriptin kaikki valmiit globaalit ChilloutVR:ssä: require, apufunktiot, kontekstiliput, Bound Objects, pelin rajapinnat ja vakiokirjasto."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "8d13ebf7a767"
---

Jokaisella skriptillä on aluksi käytössään samat globaalit muuttujat ja funktiot: `require`, apufunktiot `cast`, `typeof` ja `IsValid`, skriptin suorituspaikan ilmaisevat liput, skriptin omat objektit `gameObject`, `transform`, `BoundObjects` ja `Script`, paikallinen pysyvä tallennus `Storage` sekä kuusi pelin rajapintaobjektia. Älä käytä näitä nimiä omille muuttujille. Muut toiminnot saa käyttöön kutsulla `require(...)`.

## Moduulit [#modules]

`require(moduleName)` lataa moduulin ja palauttaa sen. Uusi kutsu palauttaa saman moduulin.

| Moduulin nimi | Sisältö | Viite |
| --- | --- | --- |
| `System` | `System.ValueType` | [Sidontaluettelo](./bindings#system) |
| `UnityEngine` | Unityn perustyypit, matemaattiset tietuerakenteet, fysiikka, renderöinti, ääni ja hiukkaset | [UnityEngine-sidonnat](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` ja niihin liittyvät tyypit | [UnityEngine-sidonnat](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-komponentit | [UnityEngine-sidonnat](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [Sidontaluettelo](./bindings#cvr) |
| `CVR.CCK` | CCK-komponentit ja niiden luettelotyypit | [CCK- ja RCC-sidonnat](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Sidontaluettelo](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK- ja RCC-sidonnat](./bindings-cck#rcc-realistic-car-controller) |

Kaikilla muilla nimillä kutsu palauttaa arvon `nil`. Tämä koskee myös nimeä `CVR.Network` ja kaikkia Luan vakiokirjastoja, joita ei ole ladattu. Kun `BoundObjects`-merkintä tarvitsee moduulin (esimerkiksi sidottu `AudioSource`), peli lataa moduulin automaattisesti. Moduulin staattisten jäsenten, luettelotyyppien ja konstruktorien käyttö edellyttää silti `require`-kutsua.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Apufunktiot [#helper-functions]

| Funktio | Kuvaus |
| --- | --- |
| `IsValid(object) : bool` | Palauttaa arvon `false`, jos arvo on `nil`, Unity-objekti on tuhottu tai rajapintaobjekti ei ole enää kelvollinen (esimerkiksi instanssista poistuneen [pelaajan](./player-api#player) objekti). Tarkista tällä funktiolla aiemmin talteen otetut viitteet ennen niiden käyttöä. |
| `typeof(object) : string` | Arvon täydellinen tyyppinimi, esimerkiksi `"UnityEngine.Transform"`. Palauttaa arvon `nil` tuhotuille Unity-objekteille ja rajapintaobjekteille, jotka eivät enää ole kelvollisia. |
| `cast(object, typeName) : value` | Sama objekti toisena tyyppinä, esimerkiksi `cast(component, "UnityEngine.Collider")`. Argumentti `typeName` on tyypin täydellinen nimi. |
| `print(...)` | Kirjoittaa skriptin lokiin tekstin `print: <text>` (katso alla). Rivinvaihdot ja muut ohjausmerkit poistetaan, joten jokainen `print`-kutsu tuottaa yhden rivin. |
| `error(message)`, `assert(value, message)` | Aiheuttavat Lua-virheen. Skripti ei voi siepata virhettä, joten tapahtumafunktiossa tämä pysäyttää skriptin. Katso [Tapahtumat](./events#when-something-goes-wrong). |

Skriptin `print`-tulosteet, pelin varoitukset ja skriptin virheet näkyvät kahdessa paikassa. Pelin `Player.log`-tiedostossa jokainen rivi alkaa merkinnällä `[Lua]`, jota seuraavat skriptin sisältävän objektin polku ja objektin nimi. Pelin päävalikon Lua-konsolissa kaikki käynnissä olevat skriptit näkyvät skriptiresurssien nimillä. Sivulla [Pelin lokit](/logs/) kerrotaan, mistä `Player.log` löytyy.

## Kontekstiliput [#context-flags]

| Globaali muuttuja | Kuvaus |
| --- | --- |
| `RunningOnClient` | `true`, kun peliasiakas suorittaa skriptin. Nykyisin aina `true`. |
| `RunningOnServer` | `true`, kun palvelin suorittaa skriptin. Nykyisin aina `false`. |
| `RunningInAvatar` | Skripti kuuluu avatariin. |
| `RunningInProp` | Skripti kuuluu propiin. |
| `RunningInWorld` | Skripti kuuluu maailmaan. |
| `IsWornByMe` | Avatareissa käyttäjälle `true` ja muille pelaajille `false`. Avatarien ulkopuolella `nil`. |
| `IsSpawnedByMe` | Propeissa propin maailmaan tuoneelle pelaajalle `true` ja muille pelaajille `false`. Propien ulkopuolella `nil`. |

Kun komponentin suoritusta rajoittava vaihtovalinta on käytössä (oletus), avatarin tai propin skripti suoritetaan vain avatarin käyttäjän tai propin maailmaan tuoneen pelaajan peliasiakkaalla. Tällöin `IsWornByMe` ja `IsSpawnedByMe` ovat kyseisissä sisältötyypeissä aina `true`. Lipuilla on merkitystä vasta, kun vaihtovalinta poistetaan käytöstä. Sen toiminta kuvataan sivulla [Konteksti ja käyttöoikeudet](./context-and-permissions#which-players-run-your-script).

## Skriptin omat objektit [#the-scripts-own-objects]

| Globaali muuttuja | Kuvaus |
| --- | --- |
| `gameObject` | GameObject, johon `CVR Lua ClientBehaviour` on liitetty. Se kuuluu skriptin omaan sisältöön, joten skripti voi muuttaa sitä. |
| `transform` | Kyseisen GameObjectin Transform-komponentti. |
| `name` | GameObjectin nimi. |
| `Hash` | Skriptin tekstin SHA-512-tiiviste Base64-koodattuna. |
| `BoundObjects` | Vain luettavissa oleva taulu komponentin Bound Objects -kentässä määritetyistä objekteista. Annetut nimet toimivat avaimina. Katso kuvaus alla. |
| [`Script`](./lua-behaviour) | Skriptiä suorittava `CVRLuaClientBehaviour`. Esimerkiksi `Script.Destroy("done")`. |
| [`Storage`](./storage) | Sisällön paikallinen pysyvä tallennus. |

### Bound Objects [#bound-objects]

Bound Objects -kentän kautta skripti saa viitteet oman sisältönsä muihin objekteihin. Paina komponentissa Add Bound Object -painiketta, kirjoita nimi vasempaan sarakkeeseen ja vedä objekti oikeaan sarakkeeseen. GameObjectin vieressä olevalla C-painikkeella voi valita jonkin sen komponenteista varsinaisen GameObjectin sijaan. Skriptissä merkintää vastaa `BoundObjects.<name>`.

Merkintä voi viitata GameObjectiin, komponenttiin tai muuhun Unity-objektiin, kuten materiaaliin, tekstuuriin tai äänileikkeeseen. Sidottu komponentti välittyy skriptille omalla tyypillään, joten sido itse `MeshRenderer`, kun tarkoitus on käyttää renderöijän jäseniä. Jos kahdella merkinnällä on sama nimi, viimeinen jää voimaan.

Joidenkin merkintöjen arvoksi tulee `nil`. Skriptin loki kertoo syyn.

| Tilanne | Lokin sisältö |
| --- | --- |
| Nimi on tyhjä tai sisältää vain välilyöntejä. | Peli ohittaa merkinnän ja kirjaa varoituksen. |
| Viite on tyhjä. | `Found a null reference assigned to BoundObjects.<name>` |
| GameObject tai komponentti on skriptin oman avatarin tai propin ulkopuolella. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| Objekti on prefab eikä skripti kuulu maailmaan. | Vain maailmaskriptit voivat sitoa prefabeja. Pelin loki kertoo ohitetusta prefabista. |
| Lua ei tue objektin tyyppiä. | `There are currently no bindings for <type>.` |

Tarkista merkintä ennen käyttöä esimerkiksi lauseella `if not BoundObjects.Door then return end`, jotta puuttuva sidonta ei aiheuta virhettä ja pysäytä skriptiä.

## Pelin rajapinnat [#game-apis]

| Globaali muuttuja | Kuvaus | Esimerkki |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Instanssin pelaajat. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Paikallisen pelaajan avatar ja skriptin oma avatar. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Nykyinen instanssi. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Instanssin propit. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Nykyinen maailma. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Ajonaikaiset gizmot. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Vakiokirjasto [#standard-library]

Skriptit suoritetaan MoonSharpissa, joka on Lua 5.2 -tulkki. Skriptien käytössä on osa vakiokirjastosta.

| Käytettävissä | Funktiot |
| --- | --- |
| Perusfunktiot | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| Metataulut | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| Kirjastot | `string`, `table`, `math`, `coroutine`, `bit32` |
| Aika | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| Vakiot | `_G`, `_VERSION` |

Käytettävissä eivät ole `pcall` ja `xpcall`, latausfunktiot (`load`, `loadstring`, `loadfile`, `dofile`), `io`, `os`-moduulin muut toiminnot, `debug` ja `json`. Tavallisen `require`-funktion tilalla on edellä kuvattu moduulilataaja. Ilman `pcall`-funktiota skripti ei voi siepata virhettä, joten tarkista arvot `IsValid`-funktiolla tai `nil`-vertailuilla ennen käyttöä.
