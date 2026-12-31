---
title: "Konteksti ja käyttöoikeudet"
description: "Ketkä pelaajat suorittavat ChilloutVR:n Lua-skriptin, mitä skripti voi lukea ja muuttaa avatareissa, propeissa ja maailmoissa sekä millaisia virheitä estetyt kutsut aiheuttavat."
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

Jokainen Lua-skripti toimii osana sisältöä, jonka mukana se on lähetetty peliin. Peli tarkistaa jokaisesta kutsusta kolme asiaa: missä sisältötyypissä skripti on (avatar, prop tai maailma), omistaako paikallinen pelaaja sisällön ja kuuluuko käsiteltävä objekti skriptin omaan sisältöön. Arvoja voi lukea lähes kaikkialta. Muutokset rajoittuvat pääosin skriptin omaan sisältöön, ja jotkin kutsut edellyttävät omistajuutta. Estetty kutsu aiheuttaa virheen, joka pysäyttää skriptin. Tällä sivulla kerrotaan, miten tällaiset virheet voi välttää skriptejä kirjoitettaessa.

## Skriptiä suorittavat pelaajat [#which-players-run-your-script]

Luassa ei ole verkkoliikennettä, joten jokainen skriptiä suorittava pelaaja suorittaa omaa kopiotaan omalla tietokoneellaan. Se, ketkä pelaajat ylipäätään suorittavat skriptin, riippuu sisältötyypistä ja yhdestä `CVR Lua ClientBehaviour` -komponentin valinnasta.

| Sisältö | Valinta käytössä (oletus) | Valinta pois käytöstä |
| --- | --- | --- |
| Avatar ("Run only for Avatar's Wearer") | Vain avatarin käyttäjän peliasiakas suorittaa skriptin. Muiden pelaajien peliasiakkaissa skripti ei käynnisty lainkaan. | Jokainen avatarin lataava peliasiakas suorittaa oman kopionsa. Muuttujan `IsWornByMe` arvo on `true` vain avatarin käyttäjän peliasiakkaassa. |
| Prop ("Run only for Prop's Spawner") | Vain propin maailmaan tuoneen pelaajan peliasiakas suorittaa skriptin. Muissa peliasiakkaissa komponentti poistetaan propin latauksen yhteydessä. | Jokainen propin lataava peliasiakas suorittaa oman kopionsa. Muuttujan `IsSpawnedByMe` arvo on `true` vain propin maailmaan tuoneen pelaajan peliasiakkaassa. |

Maailmaskripteillä ei ole tätä valintaa. Jokainen maailmassa oleva pelaaja suorittaa oman kopionsa.

Pidä suoritusvalinta käytössä, ellei koodin suorittaminen jokaisen katsojan peliasiakkaassa ole tarpeen esimerkiksi sellaisen paikallisen animaation toteuttamiseksi, jota avatarin Animator ei pysty toteuttamaan. CCK varoittaa, jos valinnan poistaa käytöstä avatarissa.

Pelaajat voivat myös estää skriptit. Pelin asetusten sisältösuodattimissa on erillinen Scripts-suodatin avatareille ja propeille. Oletusarvoisesti molemmat sallivat skriptit vain ystävien käyttämissä avatareissa ja maailmaan tuomissa propeissa. Pelaajan oma avatar ja omat propit rinnastetaan ystävän sisältöön. Jos pelaaja pakottaa avatarin näkyviin omilla moderointivalinnoillaan (Force Show kohdassa Avatar Visibility, Quick Menu -valikon pelaajaluettelossa), avatarin skriptit toimivat, vaikka suodatin muuten estäisi ne. Propin pakottaminen näkyviin ei vaikuta skripteihin samalla tavalla. Nämä suodattimet eivät koske maailmaskriptejä. Sivu [Sisältösuodatus](/cck/content-filtering#filter-settings) luettelee suodattimien arvot.

Kun skripti estetään, pelaaja ei näe siitä mitään ilmoitusta. Skripti ei yksinkertaisesti käynnisty. Skriptit toimivat lisäksi vain erikseen valittavissa Steam-haaroissa public-scripting ja public-nightly. Oletushaara public poistaa Lua-komponentit kaikesta sisällöstä. Tee avatarista tai propista sellainen, että se näyttää asianmukaiselta ja toimii riittävän hyvin myös ilman skriptiä.

Vaikka Lua ei voi lähettää viestejä pelaajien välillä, sama lopputulos voidaan silti näyttää kaikille. Pidä suoritusvalinta käytössä, jotta vain omistajan skriptikopio päättää muutoksista. Anna sen muuttaa tietoja, jotka peli jo synkronoi. Propin juuriobjektin (objekti, jossa on `CVR Spawnable`) tai lapsisynkronointiin määritetyn lapsiobjektin siirtäminen välittyy kaikille pelaajille. Metodi `SetValue(index, value)` propin `CVR Spawnable` -komponentissa muuttaa yhtä synkronointiarvoa (indeksi `0` tarkoittaa Inspectorin ensimmäistä arvoa, ja moduuli `CVR.CCK` on ladattava ennen komponentin hakemista). Arvon ohjaama Animator-parametri muuttuu kaikilla pelaajilla. Avatarin käyttäjän omaan avatariin kohdistuva `SetParameter`-kutsu muuttaa synkronoitavaa parametria kaikkien pelaajien peliasiakkaissa samaan tapaan kuin valikon kautta tehty muutos ([AvatarAPI](./avatar-api#animator-parameters)).

## Objektien lukeminen ja muuttaminen [#reading-and-changing-objects]

Skripti voi lukea lähes kaikkea, minkä se tavoittaa, kuten toisen pelaajan avataria, toisen pelaajan maailmaan tuomaa propia, maailman objekteja ja sädetestien osumia. Taulukon alla lueteltuja poikkeuksia lukuun ottamatta skripti voi muuttaa vain omaan sisältöönsä kuuluvia objekteja.

| Skriptin sisältötyyppi | Muutettavat objektit |
| --- | --- |
| Avatar | Kaikki avatarin juuriobjektin alla olevat objektit. |
| Prop | Kaikki propin juuriobjektin alla olevat objektit (juuriobjektissa on `CVR Spawnable`). |
| Maailma | Maailman skenen objektit. |

Kaikki skriptin oman sisällön ulkopuolisen objektin ominaisuuksien kirjoitusmetodit aiheuttavat virheen. Samoin toimivat useimmat tilaa muuttavat metodit, kuten `SetActive`, tyypin `Transform` metodit ja tyypin `Animator` kirjoitusmetodit. Osa metodeista ohittaa tämän tarkistuksen ja toimii kaikilla skriptin tavoittamilla objekteilla. Esimerkkejä ovat `Rigidbody.AddForce` ja muut voimaa kohdistavat metodit, `AudioSource.Play` ja `Stop`, `SkinnedMeshRenderer.SetBlendShapeWeight`, TextMeshPro-tekstin `SetText`, mihin tahansa avatariin kohdistuva `SetParameter` ([AvatarAPI](./avatar-api#animator-parameters)), `CVRSpawnable.SetValue`, useimmat tyypin `CVRPickupObject` metodit, `CVRAttachment.DeAttach` sekä metodit `CallGlobalFunction`, `Crash` ja `Destroy` toisen skriptin `CVR Lua ClientBehaviour` -komponentissa ([Lua Behaviour](./lua-behaviour)). Muiden sisältöjen skriptit voivat kutsua näitä metodeja myös skriptin omiin objekteihin, joten suunnittele sisältö kestämään tällaiset kutsut. Koodissa kutsulla `UnityEngine.GameObject("name")` luodut objektit poistetaan skriptin sisällön mukana. Ne sijoittuvat kuitenkin skenen hierarkian ylimmälle tasolle, oman sisällön juuriobjektin ulkopuolelle, joten myös ne ovat avatarin tai propin skriptille ulkoista sisältöä.

```lua
UnityEngine = require("UnityEngine")

function Update()
    local other = PlayerAPI.GetClosestPlayer(transform.position)
    -- The closest player can be you, so skip the local player.
    if other == nil or other.IsLocal then return end

    -- Reading another player's avatar is fine.
    local head = other.Avatar.GetBonePosition(UnityEngine.HumanBodyBones.Head)
    if head == nil then return end

    -- Changing your own objects is fine.
    transform.LookAt(head)

    -- Changing an object inside someone else's prop raises
    -- "Access to property position (set) denied in a EXTERNAL_CONTENT scope context."
    -- someoneElsesProp.RootTransform.position = head
end
```

Sama sääntö koskee [Bound Objects](./globals#bound-objects) -kentän objekteja. Skriptin oman sisällön ulkopuolelle osoittavan viitteen arvoksi tulee `nil`, ja skriptin loki kertoo syyn. Prefabeja voi sitoa vain maailmaskripteihin.

## Omistajuutta edellyttävät kutsut [#calls-that-need-the-owner]

Avatarin omistaa sen käyttäjä ja propin sen maailmaan tuonut pelaaja. Maailmaskripteissä omistajuusehto täyttyy aina. Kun suoritusvalinta on käytössä, vain omistaja suorittaa skriptin, joten näillä rajoituksilla on merkitystä vasta, kun valinta poistetaan käytöstä.

| Kutsu | Kuka voi kutsua |
| --- | --- |
| `Player.Respawn()`, `SetFlight(...)`, `SetImmobilized(...)`, `SwitchAvatar(...)` | Omistaja. Katso [PlayerAPI](./player-api#who-can-call-what). |
| `Player.SetBodyControlHeadWeight(...)` ja muut `SetBodyControl*`-painoarvot | Omistaja. |
| `Storage.Private` sekä kummankin tallennustilan `Set*` ja `Clear()` | Omistaja. Kaikki voivat lukea tallennustilaa `Storage.Public`. Katso [Tallennustila](./storage). |

Liikkumiseen liittyvät kutsut, kuten `TeleportPlayerTo`, `AddForce` ja `SetPosition`, eivät edellytä omistajuutta, mutta peli toteuttaa ne vain, jos pelaajan oma liikkumisasetus ja maailma sallivat sen. Osiossa [Kutsujen käyttöoikeudet](./player-api#who-can-call-what) kuvataan säännöt.

## Sisältötyypin mukaan rajatut kutsut [#calls-that-only-work-on-one-content-type]

Suurin osa rajapinnasta toimii sekä avatarien ja propien skripteissä että maailmaskripteissä. Seuraavat jäsenet toimivat vain tietyissä sisältötyypeissä.

| Käytettävissä vain | Jäsenet |
| --- | --- |
| Maailmaskripteissä | Meshien luominen (`UnityEngine.Mesh()` tai `UnityEngine.NewMesh()`) sekä tyyppien `Mesh` ja `MeshFilter` kaikki jäsenet, `CharacterController`, `RenderSettings`, `GameObject.Instantiate` ja `GameObject.CreatePrimitive`, `Physics.IgnoreLayerCollision`, `Physics.RebuildBroadphaseRegions`, `Camera.GetSkyboxMaterial`, CCK:n `CVRVideoPlayer` soittolistoineen, `CVRVariableBuffer` sekä `RCC`-rajapinta. |
| Avatarin skripteissä | `AvatarAPI.CurrentAvatar` ja `UnityEngine.AudioRenderer` (vain avatarin käyttäjälle). |

Kutsu väärästä sisältötyypistä aiheuttaa virheen, jonka ilmoituksessa mainitaan sisältötyyppi, esimerkiksi `Access to property CurrentAvatar (get) denied in a PROP object context.`

## Estetyn kutsun aiheuttama virhe [#when-a-call-is-denied]

Estetty kutsu aiheuttaa Lua-virheen, jonka ilmoituksesta käy ilmi, mikä käyttöoikeustarkistus epäonnistui.

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

Virhe keskeyttää kutsun tehneen tapahtumafunktion ja pysäyttää skriptin. Peli kirjaa lokiin merkinnän `Script Runtime Exception (Deferred): ...`, jota seuraavat virheilmoitus ja rivinumero, ja poistaa komponentin käytöstä. Skripti pysyy pysäytettynä, kunnes sisältö ladataan uudelleen. Skripti ei voi käsitellä virheitä, koska `pcall` ja `xpcall` eivät ole käytettävissä. Tarkista siis käyttöoikeudet ennen kutsua. Juuri ennen virhettä peli kirjoittaa lokiin myös merkkijonolla `<CVRLuaContext` alkavan rivin, josta käyvät ilmi skriptin sisältötyyppi ja omistajuus.

| Virheilmoituksen teksti | Merkitys | Korjaus |
| --- | --- | --- |
| `AVATAR`, `PROP` tai `WORLD object context` | Jäsen ei toimi tässä sisältötyypissä. | Katso yllä oleva taulukko tai siirrä koodi oikean tyyppiseen sisältöön. Jos samaa skriptiä käytetään eri sisältötyypeissä, tarkista ensin `RunningInAvatar`, `RunningInProp` tai `RunningInWorld`. |
| `OTHER owner context` | Paikallinen pelaaja ei ole avatarin käyttäjä tai propin maailmaan tuonut pelaaja. | Poistu funktiosta ennen kutsua, jos `IsWornByMe` tai `IsSpawnedByMe` ei ole tosi, tai pidä suoritusvalinta käytössä. |
| `EXTERNAL_CONTENT scope context` | Objekti kuuluu toiseen avatariin, propiin tai maailmaan. | Lue objektin arvoja ja kohdista muutokset skriptin oman sisällön objekteihin. |
| `INTERNAL scope context` | Objekti kuuluu itse peliin, esimerkiksi pelaajan rigiin tai valikoihin. | Käytä objektien käsittelyn sijaan pelin rajapintoja (`PlayerAPI`, `AvatarAPI`). |
| `NONE scope context` | Objekti on prefab-resurssi skenen ulkopuolella. | Prefab-resurssia ei voi lukea eikä muuttaa Luasta, sillä sen jokainen jäsen aiheuttaa tämän virheen. Maailmaskripti voi sitoa prefabin ja välittää sen metodille `GameObject.Instantiate` ja käsitellä sitten luotua kopiota. |

## Yhteiskäyttöisen koodin käyttöoikeustarkistukset [#guarding-shared-code]

Jos skripti voi toimia myös katsojien peliasiakkaissa tai sitä käytetään useissa sisältötyypeissä, tarkista käyttöoikeus ennen vain omistajalle tai tietylle sisältötyypille sallittujen jäsenten kutsumista.

```lua
UnityEngine = require("UnityEngine")
CVR = require("CVR")

local function IsOwner()
    if RunningInAvatar then return IsWornByMe end
    if RunningInProp then return IsSpawnedByMe end
    return true -- world scripts always count as owner
end

function OnTriggerEnter(other)
    if not IsOwner() then return end
    -- Only react to the local player's own collider.
    if other.gameObject.layer ~= CVR.CVRLayers.PlayerLocal then return end
    PlayerAPI.LocalPlayer.Respawn()
end
```

Moduulin `UnityEngine` lataaminen mahdollistaa törmäyttimen välittämisen pelistä funktiolle `OnTriggerEnter` ([Tapahtumat](./events#how-the-game-finds-your-functions)). Tason tarkistus estää muiden pelaajien törmäyttimiä ja propeja palauttamasta paikallista pelaajaa aloituspisteeseen.

Huomaa, että nämä tarkistukset tehdään jokaisen pelaajan omalla tietokoneella. Ne määrittävät skriptin toiminnan kyseisessä peliasiakkaassa. Ne eivät määritä, mitä kukin pelaaja saa tehdä instanssissa. Sivu [Tietoturva](../security) käsittelee tämän merkitystä pelin kannalta tärkeissä toiminnoissa.

## Aiheesta lisää [#related]

[Globaalit muuttujat ja funktiot](./globals) luettelee kontekstiliput, [Tapahtumat](./events) pelin kutsumat funktiot ja [Sidontaluettelo](./bindings) Luassa käytettävissä olevat tyypit. WASM-skripteissä käytetään samankaltaista mallia, joka kuvataan WASM-osion sivulla [Käyttöoikeudet](/wasm/permissions).
