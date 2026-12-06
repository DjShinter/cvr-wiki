---
title: "Globaalit muuttujat ja funktiot"
description: "ChilloutVR:n Lua-skripteille rekisteröimät globaalit muuttujat ja funktiot, joihin kuuluvat require, apufunktiot, kontekstiliput, skriptin omat objektit ja pelin rajapinnat."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

`LuaScriptFactory.ForLuaBehaviour` rekisteröi jokaiselle skriptille aluksi samat globaalit muuttujat ja funktiot, joiden arvoja skripti ei voi muuttaa. Näihin kuuluvat funktiot `require`, `cast`, `typeof` ja `IsValid`, `Running*`-kontekstiliput, muuttujat `IsWornByMe` ja `IsSpawnedByMe`, skriptin omat objektit (`gameObject`, `transform`, `BoundObjects` ja `Script`), `Storage`-objekti sekä kuusi rajapintaobjektia. Muut toiminnot ladataan kutsulla `require(...)`.

## Moduulit [#modules]

`require(moduleName)` palauttaa moduuliobjektin ja rekisteröi tulkille moduulin tyypit, joilla on Lua-sidonta. Samalla moduulin nimellä tehty uusi kutsu palauttaa saman objektin.

| Moduulin nimi | Sisältö | Viite |
| --- | --- | --- |
| `System` | `System.ValueType` | [Sidontaluettelo](./bindings#system) |
| `UnityEngine` | Unityn perustyypit ja matemaattiset tietuerakenteet sekä fysiikan, renderöinnin, äänen ja hiukkasten tyypit | [UnityEngine-sidonnat](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` ja muut niihin liittyvät tyypit | [UnityEngine-sidonnat](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-komponentit | [UnityEngine-sidonnat](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Sidontaluettelo](./bindings#cvr) |
| `CVR.CCK` | CCK-komponentit ja niiden luettelotyypit | [CCK- ja RCC-sidonnat](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Sidontaluettelo](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK- ja RCC-sidonnat](./bindings-cck#rcc-realistic-car-controller) |

Muilla nimillä kutsu palauttaa arvon `nil`, myös nimellä `CVR.Network`. Jos `BoundObjects`-merkintä viittaa moduulia tarvitsevaan objektiin, kuten `AudioSource`-komponenttiin, peli lataa moduulin automaattisesti. Sen staattisten jäsenten ja konstruktorien käyttö edellyttää silti `require`-kutsua.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Apufunktiot [#helper-functions]

| Funktio | Kuvaus |
| --- | --- |
| `IsValid(object) : bool` | Palauttaa `false`, jos arvo on `nil`, Unity-objekti on tuhottu tai rajapintaobjekti ei ole enää kelvollinen. Esimerkiksi instanssista poistuneen [pelaajan](./player-api#player) rajapintaobjekti ei enää kelpaa. Unity-objekteille funktio käyttää Unityn omaa null-tarkistusta. |
| `typeof(object) : string` | Palauttaa kääreen sisältämän arvon täydellisen .NET-tyyppinimen, esimerkiksi `"UnityEngine.Transform"`. Jos Unity-objekti on tuhottu tai rajapintaobjekti ei ole kelvollinen, funktio palauttaa arvon `nil`. |
| `cast(wrapper, typeName) : value` | Luo samalle arvolle toisen tyypin kääreen, esimerkiksi kutsulla `cast(component, "UnityEngine.Collider")`. Anna argumentiksi `typeName` tyypin täydellinen nimi. |
| `print(...)` | Kirjoittaa rivin `print: <text>` pelin lokiin ja skriptin konsoliin. |

## Kontekstiliput [#context-flags]

| Globaali muuttuja | Kuvaus |
| --- | --- |
| `RunningOnClient` | `true`, kun peliasiakas suorittaa skriptin. Nykyisessä buildissa arvo on aina `true`. |
| `RunningOnServer` | `true`, kun palvelin suorittaa skriptin. Nykyisessä buildissa arvo on aina `false`. |
| `RunningInAvatar` | Ilmaisee, että skripti kuuluu avatariin. |
| `RunningInProp` | Ilmaisee, että skripti kuuluu propiin. |
| `RunningInWorld` | Ilmaisee, että skripti kuuluu maailmaan. |
| `IsWornByMe` | Avatarin käyttäjälle `true` ja muille pelaajille `false`. Jos skripti ei kuulu avatariin, arvo on `nil`. |
| `IsSpawnedByMe` | Propin maailmaan tuoneelle pelaajalle `true` ja muille pelaajille `false`. Jos skripti ei kuulu propiin, arvo on `nil`. |

## Skriptin omat objektit [#the-scripts-own-objects]

| Globaali muuttuja | Kuvaus |
| --- | --- |
| `gameObject` | GameObject, johon `CVRLuaClientBehaviour` on liitetty (käyttöalue `SELF`). |
| `transform` | Saman GameObjectin Transform-komponentti. |
| `name` | Komponentin nimi. |
| `Hash` | Skriptin tekstin SHA-512-tiiviste Base64-koodattuna. |
| `BoundObjects` | Taulu, jota voi vain lukea ja joka sisältää komponentin Bound Objects -kentässä määritetyt objektit. Editorissa annetut nimet toimivat taulun avaimina. Kentän toiminta kuvataan alla. |
| [`Script`](./lua-behaviour) | Skriptiä suorittava `CVRLuaClientBehaviour`. Esimerkiksi `Script.Destroy("done")`. |
| [`Storage`](./storage) | Paikallinen pysyvä tallennus skriptin omalle sisällölle. |

### Bound Objects [#bound-objects]

Kentän merkintä voi viitata GameObjectiin, komponenttiin tai muuhun Unity-objektiin, esimerkiksi materiaaliin tai tekstuuriin. Peli ohittaa nimettömät merkinnät ja kirjaa niistä varoituksen. Merkinnän arvo on `nil`, jos viite on tyhjä, osoittaa skriptin oman sisällön (esimerkiksi avatarin tai propin) ulkopuolelle tai viittaa tyyppiin, jolle ei ole Lua-sidontaa. Sama koskee prefabia silloin, kun skripti ei kuulu maailmaan, sillä vain maailmaskriptit voivat sitoa prefabeja. Skriptin lokista käy ilmi, mikä näistä neljästä tapauksesta on kyseessä.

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

MoonSharpin perusmoduuleista skriptien käytössä ovat perusfunktiot ja globaalit vakiot, taulujen iteraattorit ja metataulut, moduulit `string`, `table`, `math`, `coroutine` ja `bit32` sekä `os`-moduulin aikafunktiot. Peli ei lataa latausfunktioita (`load`, `loadstring`, `dofile`), virheenkäsittelyfunktioita (`pcall`, `xpcall`, `error`), moduulia `io`, `os`-moduulin muita toimintoja eikä moduuleja `debug` ja `json`. Tavallisen `require`-funktion korvaa edellä kuvattu CVR:n moduulilataaja.

