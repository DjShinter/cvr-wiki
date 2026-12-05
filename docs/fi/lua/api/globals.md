---
title: "Globaalit muuttujat ja funktiot"
description: "Kaikki ChilloutVR:n Lua-skripteille rekisteröimät globaalit muuttujat ja funktiot. Mukana ovat require, apufunktiot, kontekstiliput, skriptin omat objektit ja pelin rajapinnat."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

`LuaScriptFactory.ForLuaBehaviour` antaa aluksi jokaiselle skriptille samat globaalit muuttujat ja funktiot. Voit käyttää niitä, mutta et voi muuttaa niiden arvoja. Saat funktiot `require`, `cast`, `typeof` ja `IsValid`, kontekstiliput `Running*`, muuttujat `IsWornByMe` ja `IsSpawnedByMe`, skriptin omat objektit (`gameObject`, `transform`, `BoundObjects` ja `Script`), `Storage`-objektin sekä kuusi rajapintaobjektia. Loput saat käyttöön kutsulla `require(...)`.

## Moduulit

`require(moduleName)` palauttaa moduuliobjektin ja rekisteröi sen käärityt tyypit tulkille. Kun kutsut funktiota uudelleen samalla moduulin nimellä, saat saman objektin.

| Moduulin nimi | Sisältö | Viite |
| --- | --- | --- |
| `System` | `System.ValueType` | [Sidontaluettelo](./bindings#system) |
| `UnityEngine` | Unityn perustyypit, matemaattiset tietuerakenteet, fysiikka, renderöinti, ääni ja hiukkaset | [UnityEngine-sidonnat](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` ja niihin liittyvät tyypit | [UnityEngine-sidonnat](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-komponentit | [UnityEngine-sidonnat](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Sidontaluettelo](./bindings#cvr) |
| `CVR.CCK` | CCK-komponentit ja niiden luettelotyypit | [CCK- ja RCC-sidonnat](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Sidontaluettelo](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK- ja RCC-sidonnat](./bindings-cck#rcc-realistic-car-controller) |

Kaikilla muilla nimillä saat arvon `nil`, myös nimellä `CVR.Network`. Jos jokin `BoundObjects`-merkintä tarvitsee moduulin, peli lataa sen automaattisesti. Näin käy esimerkiksi, kun sidot `AudioSource`-komponentin. Tarvitset silti `require`-kutsun, jotta voit käyttää moduulin staattisia jäseniä ja konstruktoreita.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Apufunktiot

| Funktio | Kuvaus |
| --- | --- |
| `IsValid(object) : bool` | Palauttaa `false`, jos arvo on `nil`, Unity-objekti on tuhottu tai rajapintaobjekti ei ole enää kelvollinen. Näin käy esimerkiksi, kun [pelaaja](./player-api#player) poistuu. Funktio käyttää Unityn omaa null-tarkistusta Unity-objekteille. |
| `typeof(object) : string` | Käärityn arvon täydellinen .NET-tyyppinimi, esimerkiksi `"UnityEngine.Transform"`. Palauttaa `nil`, jos Unity-objekti on tuhottu tai rajapintaobjekti ei ole kelvollinen. |
| `cast(wrapper, typeName) : value` | Käärii arvon uudelleen toisena tyyppinä, esimerkiksi `cast(component, "UnityEngine.Collider")`. Anna argumentiksi `typeName` tyypin täydellinen nimi. |
| `print(...)` | Kirjoittaa rivin `print: <text>` pelin lokiin ja skriptin konsoliin. |

## Kontekstiliput

| Globaali muuttuja | Kuvaus |
| --- | --- |
| `RunningOnClient` | `true`, kun skripti ajetaan peliasiakkaassa. Nykyisin aina `true`. |
| `RunningOnServer` | `true`, kun skripti ajetaan palvelimella. Nykyisin aina `false`. |
| `RunningInAvatar` | Skripti on avatarissa. |
| `RunningInProp` | Skripti on esineessä. |
| `RunningInWorld` | Skripti on maailmassa. |
| `IsWornByMe` | Avatarissa `true` avataria käyttävälle pelaajalle ja `false` muille. Avatarin ulkopuolella `nil`. |
| `IsSpawnedByMe` | Esineessä `true` sen maailmaan tuoneelle pelaajalle ja `false` muille. Esineen ulkopuolella `nil`. |

## Skriptin omat objektit

| Globaali muuttuja | Kuvaus |
| --- | --- |
| `gameObject` | GameObject, jossa `CVRLuaClientBehaviour` on (käyttöalue `SELF`). |
| `transform` | Kyseisen GameObjectin Transform-komponentti. |
| `name` | Komponentin nimi. |
| `Hash` | Skriptin tekstin SHA-512-tiiviste Base64-koodattuna. |
| `BoundObjects` | Vain luettavissa oleva taulu, jossa ovat editorin Bound Objects -kentässä määrittämäsi objektit. Antamasi nimet toimivat taulun avaimina. Katso alta tarkemmat tiedot. |
| [`Script`](./lua-behaviour) | Ajossa oleva `CVRLuaClientBehaviour`. Esimerkiksi `Script.Destroy("done")`. |
| [`Storage`](./storage) | Tämän sisällön paikallinen pysyvä tallennus. |

### Bound Objects

Merkintä voi viitata GameObjectiin, komponenttiin tai muuhun Unity-objektiin, kuten materiaaliin tai tekstuuriin. Jos merkinnän nimi on tyhjä, peli ohittaa sen ja kirjaa varoituksen. Merkinnän arvo on `nil` neljässä tapauksessa. Viite voi olla tyhjä, osoittaa skriptin oman sisällön (esimerkiksi avatarisi tai esineesi) ulkopuolelle, osoittaa prefabiin skriptissä, joka ei ole maailmassa (vain maailmaskriptit voivat sitoa prefabeja), tai viitata tyyppiin, jolle ei ole Lua-sidontoja. Skriptin loki kertoo, mistä tapauksesta on kyse.

## Pelin rajapinnat

| Globaali muuttuja | Kuvaus | Esimerkki |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Instanssin pelaajat. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Paikallisen pelaajan avatar ja skriptin oma avatar. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Nykyinen instanssi. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Instanssin esineet. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Nykyinen maailma. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Ajonaikaiset gizmot. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Vakiokirjasto

Skriptit saavat käyttöönsä MoonSharpin perusmoduuleista perusfunktiot, globaalit vakiot, taulujen iteraattorit, metataulut, moduulit `string`, `table`, `math`, `coroutine` ja `bit32` sekä `os`-moduulin aikafunktiot. Peli jättää lataamatta latausfunktiot (`load`, `loadstring`, `dofile`), virheenkäsittelyfunktiot (`pcall`, `xpcall`, `error`), moduulin `io`, loput `os`-moduulista sekä moduulit `debug` ja `json`. Tavallisen `require`-funktion tilalla on yllä kuvattu CVR:n moduulilataaja.

