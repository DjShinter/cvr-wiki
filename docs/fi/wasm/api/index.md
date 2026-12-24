---
title: Rajapintaviite
description: CVR:n WASM-skriptien rajapinnat ja tuontien nimeäminen sekä maailmojen, propien ja avatarien sidontojen erot.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

C#-skripti voi käyttää Unityn tyyppejä ja muutamia CVR:n tyyppejä, kuten `CVR.Player`, `CVR.Prop` ja `WasmScripting.Networking`. Niiden jäsenten kutsuista tulee käännöksessä WASM-tuonteja, joille peli hakee vastineet sisältötyypin mukaisesta linkittäjästä. Maailmaskripteille on maailman linkittäjä, kun taas propien ja avatarien skriptit käyttävät propin linkittäjää.

Maailman linkittäjä sisältää propin linkittäjän kaikki sidonnat. Lisäksi se tarjoaa sidonnat objektien luomiseen, globaalin renderöinti- ja fysiikkatilan käsittelyyn ja GPU-laskentaan sekä rajapinnat `Input`, World, WorldSettings, WorldPermissions ja FileStorage.

Osio koskee CCK:n versiota 4.0.3-Preview.2-WASM (WASM-moduuli 0.0.86) ja pelin public-scripting-haaran 8.12.2026 päivättyä buildia (koontitunnus 27217775, skriptausta tukeva vakaa 2026.4.0-julkaisu).

## Osion sivut [#pages-in-this-section]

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

## Kutsun kulku peliin [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Kun skripti käännetään, CCK:n WASM-moduulin sovitteet muuntavat Unityn ja CVR:n jäsenten kutsut WASM-tuonneiksi. Esimerkiksi moduulissa `UnityEngine` yksi tuonneista on nimeltään `Transform_set_position_1`. Pelissä tuonnin käsittelee maailman tai propin linkittäjän isäntädelegaatti, joka tarkistaa omistajan, käyttöalueen ja kohteen käyttöalueen metodilla `WasmAccessManager.CheckAccess` ennen varsinaista Unity- tai CVR-kutsua.

CCK lataa koonnin aikana oman WASM-moduulinsa, joka sisältää vierasmoduulin sovitteet. Isäntää varten kullekin tyypille luodaan `WasmScripting.Bindings.<Namespace>.<Type>Links`-luokka, esimerkiksi `WasmScripting.Bindings.UnityEngine.TransformLinks`. Nämä luokat ovat kokoonpanossa `Assembly-CSharp.dll`, josta sekä CCK:lla että pelillä on oma kopionsa. Joitakin Unityn sidontoja on kirjoitettu käsin nimiavaruuteen `WasmScripting.Bindings.Manual`. CVR:n rajapinnat on toteutettu sidontaluokissa, kuten `WasmScripting.PlayerBindings`.

## Tuontien nimeäminen [#import-naming]

Tuonnin WASM-moduulin nimi määräytyy sidotun tyypin C#-nimiavaruuden mukaan. Käytössä ovat `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation` ja `TMPro` sekä CVR:n rajapinnoille `CVR`. Tuontien nimet noudattavat taulukon kaavaa.

| Kaava | Esimerkki | Merkitys |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Metodi. `<n>` numeroi ylikuormitukset. |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Ominaisuuden lukumetodi |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Ominaisuuden kirjoitusmetodi |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Konstruktori |

Sisäkkäisten tyyppien nimien väliin tulee alaviiva, kuten nimessä `ParticleSystem_MainModule`. Sovitteet muodostavat tuontien nimet automaattisesti, joten nimet tulevat vastaan vain koontilokeissa, WASM-suoritusvirheiden ilmoituksissa tai [sidontatiedoissa](bindings-surface.mdx).

## Maailman ja propin linkittäjät [#world-linker-versus-prop-linker]

Pelin käynnistyessä `WasmManager` luo kaksi `Linker`-objektia, jotka käyttävät samaa `Engine`-objektia. `BindingManager.BindWorld` rekisteröi sidonnat maailman linkittäjään ja `BindingManager.BindProp` propin linkittäjään. Sisällön latautuessa `WasmScriptingBridge` luo maailman moduulin instanssin linkittäjällä `WasmManager.WorldLinker` sekä propien ja avatarien moduulien instanssit linkittäjällä `WasmManager.PropLinker`.

| Sidontaryhmä | Maailman skriptit | Esineiden skriptit | Avatarien skriptit |
| --- | --- | --- | --- |
| Luodut Unityn sidonnat (useimmat tyypit) | Kyllä | Kyllä, käyttöoikeustarkistuksen mukaan | Heittää poikkeuksen (katso huomautus) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, `RenderParams`-konstruktorit ja kaikki `Graphics`-kutsut paitsi 12 argumentin `DrawMeshInstanced`-ylikuormitus | Kyllä | Ei (tyngät) | Ei (tyngät) |
| Yhteisten tyyppien vain maailmoissa käytettävät jäsenet (objektien konstruktorit, globaalit kirjoitusmetodit, suora renderöinti) | Kyllä | Ei (tyngät) | Ei (tyngät) |
| `Object.Instantiate`, `GameObject.AddComponent` (kirjoitettu käsin) | Kyllä | Ei (tyngät) | Ei (tyngät) |
| Unity 2022:n yhteensopivuustuonnit (`Rigidbody.velocity`, `drag`, `PhysicMaterial`, `Object.GetInstanceID` ja muut, katso [Yhteensopivuustuonnit](unity-surface.md#compatibility-imports)) | Kyllä | Kyllä, käyttöoikeustarkistuksen mukaan | Heittää poikkeuksen |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (kirjoitettu käsin, ei käyttöoikeustarkistusta) | Kyllä | Kyllä | Kyllä |
| `Object.Destroy`, `GameObject.GetComponent*` (kirjoitettu käsin) | Kyllä | Kyllä, käyttöoikeustarkistuksen mukaan | Heittää poikkeuksen |
| `CVR`: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Kyllä | Kyllä | Kyllä (katso huomautus) |
| `CVR`: World, WorldSettings, WorldPermissions, FileStorage | Kyllä (jokainen `World`-jäsen heittää poikkeuksen `NotImplementedException`) | Ei (tyngät) | Ei (tyngät) |

Vaikka Unityn tyyppi olisi käytettävissä useassa sisältötyypissä, sen objekteja luovia tai globaalia tilaa muuttavia jäseniä voi kutsua vain maailmaskripteistä. Esimerkkejä ovat `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()` (kaikki ylikuormitukset yhtä lukuun ottamatta), `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, kaikki `RenderSettings`-tyypin kirjoitusmetodit, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, `QualitySettings`-tyypin varjoasetusten kirjoitusmetodit, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` ja komentopuskurin metodit. Luettelo jäsenistä Unityn tyypeittäin on sivulla [Rajapinnan sidonnat](bindings-surface.mdx).

Propin tai avatarin moduuli latautuu, vaikka sen tuonneissa olisi vain maailmoissa käytettävä funktio. Ennen instanssin luontia `WasmVM.FillNonLinkedWithEmptyStubs` määrittelee paluuarvot nollaavan tyngän jokaiselle tuonnille, jolle ei löydy sidontaa. Kutsu palauttaa arvon `0`, arvon `false`, nollatun tietuerakenteen tai tyhjän merkkijonon tekemättä muuta tai heittämättä poikkeusta. Jos kutsun pitäisi palauttaa objekti, tynkä palauttaa kahvan `0`. Moduuli muodostaa kahvasta objektin, sillä vain `-1` merkitsee tyhjää kahvaa. Null-arvon tarkistus hyväksyy näin tuloksen, vaikka moduuli ei saanut pyydettyä objektia.

Tässä buildissa `CVRScriptContext` tunnistaa vain propin `CVRSpawnable`-juuriobjektin ja maailman `CVRWorld`-juuriobjektin, joten avatarin juuriobjektin objekti- ja omistajakontekstiksi tulee `None`. `CheckAccess` edellyttää, että omistajamaskissa ja skriptin omistajakontekstissa on vähintään yksi yhteinen bitti. Arvolla `None` ei ole yhteisiä bittejä minkään maskin kanssa, joten jokainen käyttöoikeustarkistuksen tekevä sidonta heittää avatarin skriptissä poikkeuksen `WasmAccessDeniedException`, vaikka tarkistus hyväksyisi minkä tahansa kohdeobjektin. Tämä koskee kaikkia CVR:n tilaa muuttavia metodeja ja kaikkia Unityn jäseniä viittä poikkeusta lukuun ottamatta. Nämä viisi ovat `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` ja `Object.ToString`.

Jäsenet, jotka eivät tee käyttöoikeustarkistusta, toimivat avatareissa edelleen. Niihin kuuluvat tyyppien `Player`, `Avatar`, `AvatarPoint`, `Prop` ja `Portal` lukumetodit, `LocalPlayer.CharacterController`-tyypin lukumetodit, `Networking.SendMessage` ja muut `Networking`-kutsut sekä `WasmUtils.GetOwnerContext`. Avatareissa toimii noin 137 sidottua jäsentä, ja [tyyppiviite](types/) merkitsee ne kaikki. Kokonaan moduulin sisällä suoritettava koodi toimii kaikissa sisältötyypeissä, koska se ei tee isäntäkutsuja. Tähän kuuluvat esimerkiksi tyyppien `Vector3`, `Quaternion` ja `Mathf` laskutoimitukset.

## Käyttöoikeustarkistukset [#access-checks]

`CheckAccess` saa argumenteikseen vaaditun omistajamaskin, vaaditun käyttöaluemaskin ja kohdeobjektin käyttöalueen. Objektikontekstia ei tarvitse tarkistaa erikseen, sillä sisältötyyppi määrää jo käytettävän linkittäjän.

| Tarkistuksen osa | Arvot | Mistä arvo tulee |
| --- | --- | --- |
| Omistaja | `Self`, `Other`, `Any` | Esineissä `Self` esineen maailmaan tuoneen pelaajan peliasiakkaalla ja `Other` muilla. Maailmoissa `Any`. Avatareissa `None`. |
| Käyttöalue | `Self`, `ExternalContent`, `GameInternal`, `Any` | Kahvakohtainen. Omassa sisällössä `Self`, muualla `ExternalContent` ja prefab-resursseilla `None`. |

Unityn lukumetodit vaativat yleensä käyttöalueen `Self | ExternalContent` ja kirjoitusmetodit käyttöalueen `Self`, joten skripti voi lukea tietoja muusta sisällöstä mutta muuttaa vain omaa sisältöään. Staattisilla jäsenillä ja arvotyyppien jäsenillä ei yleensä ole kohdeobjektia. Tällöin riittää omistajakontekstin tarkistus, jonka kaikki maailmojen ja propien skriptit läpäisevät mutta joka heittää avatareissa edelleen poikkeuksen. Tyyppisivuilla nämä jäsenet on merkitty sallituiksi mille tahansa kohteelle. Lisätietoja on sivulla [Käyttöoikeudet](../permissions.md).

## Taulukoiden lukeminen [#reading-the-tables]

| Sarake | Merkitys |
| --- | --- |
| Tuonti | Nimi `CVR`-moduulissa ilman moduulin etuliitettä. |
| Omistaja / Käyttöalue | Metodille `CheckAccess` annettavat maskit. Arvo `none` tarkoittaa, ettei sidonta kutsu metodia `CheckAccess` lainkaan. |

Allekirjoituksissa käytetään WASM-tyyppejä. `i32` on 32-bittinen tyyppi, jolla ilmaistaan myös osoittimet vierasmoduulin muistiin ja pituudet. Objektikahvoihin käytetään 64-bittistä tyyppiä `i64`, ja `f32` ja `f64` ovat liukulukutyyppejä.

## Kahvat ja muisti [#handles-and-memory]

Isäntä välittää objektinsa vierasmoduulille 64-bittisinä kahvoina. Kahvan 32 alinta bittiä ilmaisevat paikan indeksin ja 32 ylintä sen version. `WasmAccessManager` ylläpitää taulukkoa, jonka avulla kahva yhdistetään sitä vastaavaan objektiin.

Kahva ei ole osoitin. Älä käytä sitä laskutoimituksissa äläkä tallenna sitä pysyvästi. Kun kahvalle varattu paikka vapautetaan, paikan versio vaihtuu. Sen jälkeen vanhan kahvan käyttö aiheuttaa poikkeuksen `WasmInvalidHandleException` ("Handle ... is stale"). Arvo `-1` merkitsee tyhjää kahvaa.

Jos tulos on vaihtuvapituinen, esimerkiksi merkkijono tai taulukko, isäntä kutsuu vierasmoduulin vientifunktiota `scripting_alloc(size)`, kirjoittaa tuloksen saamaansa puskuriin ja palauttaa osoittimen sekä pituuden. Funktio `scripting_raise_exception` laukaisee isännän poikkeukset vierasmoduulissa, joten ne voi käsitellä C#-koodissa `try`/`catch`-rakenteella.

## Lähdekoodi [#source]

| Tyyppi | Olennaiset jäsenet |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Sisältötyypin käyttämän linkittäjän valinta. |
| `CVRScriptContext` | Objekti- ja omistajakontekstin määritys. |
| `WasmAccessManager` | Kahvat, käyttöalueen määritys ja `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` ja `RegisterProp`. |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Unity 2022:n yhteensopivuustuonnit, jotka rekisteröidään kumpaankin linkittäjään. |

## Aiheesta lisää [#related]

Skriptausympäristöä kuvaa [Arkkitehtuuri](../architecture.md), kutsujen ehtoja [Käyttöoikeudet](../permissions.md) ja skriptien rajoituksia [Rajat](../limits.md).
