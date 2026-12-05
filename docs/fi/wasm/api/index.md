---
title: Rajapintaviite
description: Mitä CVR:n WASM-skripti voi kutsua, miten sen tuonnit nimetään ja mitkä sidonnat ovat käytettävissä maailman, esineiden ja avatarien skripteissä.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

C#-skriptisi kutsuu Unityn tyyppejä ja muutamia CVR:n tyyppejä (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Jokaisesta kutsusta tulee käännöksessä WASM-tuonti. Peli etsii tuontia vastaavan määrittelyn jommastakummasta linkittäjästä. Maailman skriptit käyttävät maailmojen linkittäjää, ja esineiden ja avatarien skriptit käyttävät esineiden linkittäjää. Maailmojen linkittäjässä on kaikki esineiden linkittäjän sidonnat sekä objektien luonti, globaali renderöinti- ja fysiikkatila, laskentatoiminnot, `Input` ja World-, WorldSettings-, WorldPermissions- ja FileStorage-rajapinnat.

Tämä osio koskee CCK:n versiota 4.0.3-Preview.2-WASM (WASM-moduuli 0.0.86) ja pelin public-scripting-koontiversiota 2026-11-28 (koontitunnus 27001621).

## Osion sivut

| Sivu | Sisältö |
| --- | --- |
| [Rajapinnan sidonnat](bindings-surface.mdx) | Kaikki sidotut Unityn tyypit nimiavaruuksittain sekä niiden saatavuus maailmoissa ja esineissä |
| [CVR:n isäntäfunktiot](cvr-bindings.md) | Kaikki `CVR`-moduulin tuonnit rajapinnoittain sekä niiden käyttöoikeustarkistukset |
| [LocalPlayer.CharacterController](character-controller.md) | Paikallisen pelaajan liikkuminen, painovoima, hyppääminen ja teleporttaus |
| [UnityEngine-rajapinta](unity-surface.md) | Käytännön opas skripteissä tarvittaviin Unityn tyyppeihin |
| [Puuttuvat rajapinnat](not-exposed.md) | Mitä hiekkalaatikko jättää pois ja mitä voit käyttää tilalla |
| [Käytettävissä olevat attribuutit](available-attributes.md) | Attribuutit, jotka WASM-työkaluketju tunnistaa |
| [BufferReader ja BufferWriter](buffer-reader-writer.md) | Aputoiminnot verkkoviestien ja tiedostodatan pakkaamiseen binäärimuotoon |
| [CVR:n syötteet](cvr-input.md) | Paikallisen pelaajan syötteiden lukeminen ja korvaaminen `CVR.CVRInput`-rajapinnalla |
| [CVR:n kamerat](cvr-camera.md) | `CVR.CVRCamera`-tyngät ja niiden tila tässä koontiversiossa |
| [Maailman asetukset](world-settings.md) | Esineiden ja pelaajien paikallinen näkyvyys `CVR.WorldSettings`-rajapinnassa |

## Kutsun kulku peliin

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Skriptin käännös käyttää CCK:n WASM-moduulin sovitteita. Ne muuntavat Unityn tai CVR:n jäsenten kutsut WASM-tuonneiksi, esimerkiksi moduulin `UnityEngine` tuonniksi `Transform_set_position_1`. Pelissä tuontia vastaa maailmojen tai esineiden linkittäjän isäntädelegaatti. Se kutsuu ensin metodia `WasmAccessManager.CheckAccess` (omistaja, käyttöalue ja kohteen käyttöalue) ja tekee sitten varsinaisen Unity- tai CVR-kutsun.

Vierasmoduulin sovitteet sisältyvät CCK:n WASM-moduuliin, jonka CCK lataa koonnin yhteydessä. Isännän sidonnat luodaan tyyppikohtaisiksi `WasmScripting.Bindings.<Namespace>.<Type>Links`-luokiksi (esimerkiksi `WasmScripting.Bindings.UnityEngine.TransformLinks`) kokoonpanoon `Assembly-CSharp.dll`. Sekä CCK:ssa että pelissä on oma kopionsa. Muutama Unityn sidonta on kirjoitettu käsin nimiavaruuteen `WasmScripting.Bindings.Manual`. CVR:n rajapinnat ovat sidontaluokissa, kuten `WasmScripting.PlayerBindings`.

## Tuontien nimeäminen

Kukin tuonti kuuluu WASM-moduuliin, joka on nimetty sidotun tyypin C#-nimiavaruuden mukaan. Moduulit ovat `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` ja CVR:n rajapinnoille `CVR`. Tuontien nimet noudattavat samaa kaavaa.

| Kaava | Esimerkki | Merkitys |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Metodi. `<n>` numeroi ylikuormitukset. |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Ominaisuuden lukumetodi |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Ominaisuuden kirjoitusmetodi |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Konstruktori |

Sisäkkäisten tyyppien nimet erotetaan alaviivalla (`ParticleSystem_MainModule`). Sovitteet muodostavat nimet puolestasi, joten näet niitä lähinnä koontilokeissa, WASM-suoritusvirheiden ilmoituksissa ja [sidontatiedoissa](bindings-surface.mdx).

## Maailmojen ja esineiden linkittäjät

Käynnistyksen yhteydessä `WasmManager` luo kaksi `Linker`-objektia, joilla on yhteinen `Engine`. `BindingManager.BindWorld` lisää maailmojen sidonnat ja `BindingManager.BindProp` esineiden sidonnat omiin linkittäjiinsä. Kun sisältö latautuu, `WasmScriptingBridge` luo maailman moduulin instanssin linkittäjällä `WasmManager.WorldLinker` ja avatarien ja esineiden moduulien instanssit linkittäjällä `WasmManager.PropLinker`.

| Sidontaryhmä | Maailman skriptit | Esineiden skriptit | Avatarien skriptit |
| --- | --- | --- | --- |
| Luodut Unityn sidonnat (useimmat tyypit) | Kyllä | Kyllä, käyttöoikeustarkistuksen mukaan | Heittää poikkeuksen (katso huomautus) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, `RenderParams`-konstruktorit ja kaikki `Graphics`-kutsut | Kyllä | Ei (tyngät) | Ei (tyngät) |
| Yhteisten tyyppien vain maailmoissa käytettävät jäsenet (objektien konstruktorit, globaalit kirjoitusmetodit, suora renderöinti) | Kyllä | Ei (tyngät) | Ei (tyngät) |
| `Object.Instantiate`, `GameObject.AddComponent` (kirjoitettu käsin) | Kyllä | Ei (tyngät) | Ei (tyngät) |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (kirjoitettu käsin, ei käyttöoikeustarkistusta) | Kyllä | Kyllä | Kyllä |
| `Object.Destroy`, `GameObject.GetComponent*` (kirjoitettu käsin) | Kyllä | Kyllä, käyttöoikeustarkistuksen mukaan | Heittää poikkeuksen |
| `CVR`: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Kyllä | Kyllä | Kyllä (katso huomautus) |
| `CVR`: World, WorldSettings, WorldPermissions, FileStorage | Kyllä (jokainen `World`-jäsen heittää poikkeuksen `NotImplementedException`) | Ei (tyngät) | Ei (tyngät) |

Yhteisten tyyppien vain maailmoissa käytettäviä jäseniä ovat Unityn jäsenet, jotka luovat objekteja tai muuttavat globaalia tilaa. Näitä ovat esimerkiksi `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()`, `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, kaikki `RenderSettings`-kirjoitusmetodit, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, `QualitySettings`-tyypin varjoasetusten kirjoitusmetodit, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` ja komentopuskurin metodit. [Rajapinnan sidonnat](bindings-surface.mdx) luettelee ne tyypeittäin.

Esineen tai avatarin moduuli latautuu, vaikka se toisi vain maailmoissa käytettävän funktion. Ennen instanssin luontia `WasmVM.FillNonLinkedWithEmptyStubs` korvaa jokaisen määrittelemättömän tuonnin paluuarvot nollaavalla tyngällä. Kutsu ei tee mitään eikä heitä poikkeusta. Se palauttaa arvon `0`, arvon `false`, nollatun tietuerakenteen tai tyhjän merkkijonon. Jos kutsun pitäisi palauttaa objekti, tynkä palauttaa kahvan `0`, josta moduuli muodostaa objektin, koska vain `-1` merkitsee null-arvoa. Null-tarkistus menee siis läpi, vaikka tulos ei ole pyytämäsi objekti.

Tässä koontiversiossa `CVRScriptContext` tunnistaa juuriobjekteiksi vain `CVRSpawnable`-tyypin (esine) ja `CVRWorld`-tyypin (maailma). Avatarin juuriobjektin objekti- ja omistajakontekstiksi tulee siksi `None`. `CheckAccess` edellyttää, että omistajamaskilla ja skriptin omistajakontekstilla on yhteinen arvo. Arvo `None` ei täsmää mihinkään. Jokainen käyttöoikeustarkistuksen tekevä sidonta heittää avatarin skriptissä poikkeuksen `WasmAccessDeniedException`, vaikka tarkistus sallisi minkä tahansa kohteen. Tämä koskee kaikkia Unityn jäseniä lukuun ottamatta jäseniä `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` ja `Object.ToString`. Sama koskee kaikkia CVR:n muuttavia metodeja. Tarkistuksettomat jäsenet toimivat edelleen. Näitä ovat tyyppien `Player`, `Avatar`, `AvatarPoint`, `Prop` ja `Portal` lukumetodit, `LocalPlayer.CharacterController`-lukumetodit, `Networking.SendMessage` ja muut `Networking`-kutsut sekä `WasmUtils.GetOwnerContext`. Noin 137 sidottua jäsentä toimii avatareissa. [Tyyppiviite](types/) merkitsee ne kaikki. Esimerkiksi tyyppien `Vector3`, `Quaternion` ja `Mathf` laskutoimitukset suoritetaan moduulin sisällä ilman isäntäkutsuja, joten ne toimivat kaikkialla.

## Käyttöoikeustarkistukset

`CheckAccess` ottaa kolme argumenttia. Ne ovat vaadittu omistajamaski, vaadittu käyttöaluemaski ja kohdeobjektin käyttöalue. Objektikontekstia ei tarkisteta erikseen, koska linkittäjien jako hoitaa sen jo.

| Tarkistuksen osa | Arvot | Mistä arvo tulee |
| --- | --- | --- |
| Omistaja | `Self`, `Other`, `Any` | Esineissä `Self` esineen maailmaan tuoneen pelaajan peliasiakkaalla ja `Other` muilla. Maailmoissa `Any`. Avatareissa `None`. |
| Käyttöalue | `Self`, `ExternalContent`, `GameInternal`, `Any` | Kahvakohtainen. Omassa sisällössä `Self`, muualla `ExternalContent` ja prefab-resursseilla `None`. |

Unityn lukumetodit vaativat yleensä käyttöalueen `Self | ExternalContent` ja kirjoitusmetodit käyttöalueen `Self`. Voit siis lukea muuta sisältöä ja muuttaa vain omaasi. Staattisilla jäsenillä ja arvotyyppien jäsenillä ei yleensä ole kohdeobjektia. Niiden tarkistus koskee vain omistajakontekstia, joten se onnistuu kaikissa maailman ja esineiden skripteissä. Avatareissa se heittää edelleen poikkeuksen. Tyyppisivuilla näille jäsenille sallitaan mikä tahansa kohde. Katso [Käyttöoikeudet](../permissions.md).

## Taulukoiden lukeminen

| Sarake | Merkitys |
| --- | --- |
| Tuonti | Nimi `CVR`-moduulissa ilman moduulin etuliitettä. |
| Omistaja / Käyttöalue | Metodille `CheckAccess` annettavat maskit. Arvo `none` tarkoittaa, ettei sidonta kutsu metodia `CheckAccess` lainkaan. |

Allekirjoitukset käyttävät WASM-tyyppejä. `i32` on 32-bittinen arvo, jota käytetään myös vierasmoduulin muistin osoittimiin ja pituuksiin. `i64` on 64-bittinen arvo, jota käytetään objektikahvoihin. `f32` ja `f64` ovat liukulukuja.

## Kahvat ja muisti

Isännän objektit välitetään vierasmoduulille 64-bittisinä kahvoina. Kahvan 32 alinta bittiä sisältävät paikan indeksin ja 32 ylintä bittiä version. Kahvat objekteihin yhdistävä taulukko on luokassa `WasmAccessManager`.

Käsittele kahvaa sellaisenaan ilman laskutoimituksia tai pysyvää tallennusta. Kun kahvan paikka vapautetaan, versio vaihtuu ja vanhan kahvan käyttö heittää poikkeuksen `WasmInvalidHandleException` ("Handle ... is stale"). Arvo `-1` on null-kahva.

Kun tulos on vaihtuvapituinen, kuten merkkijono tai taulukko, isäntä kutsuu vierasmoduulin vientifunktiota `scripting_alloc(size)`. Isäntä kirjoittaa tuloksen saamaansa puskuriin ja palauttaa osoittimen ja pituuden. Isännän poikkeukset nostetaan vierasmoduulissa funktion `scripting_raise_exception` kautta, joten voit käsitellä ne C#:ssa rakenteella `try`/`catch`.

## Lähdekoodi

| Tyyppi | Olennaiset jäsenet |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Sisältötyypin käyttämän linkittäjän valinta. |
| `CVRScriptContext` | Objekti- ja omistajakontekstin määritys. |
| `WasmAccessManager` | Kahvat, käyttöalueen määritys ja `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` ja `RegisterProp`. |

## Katso myös

Katso [Arkkitehtuuri](../architecture.md), [Käyttöoikeudet](../permissions.md) ja [Rajat](../limits.md).
