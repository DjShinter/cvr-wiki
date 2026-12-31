---
title: "Propien skriptaus"
description: "WASM-skriptit propeissa: mahdollisuudet, omistajuus, propin tuoneen pelaajan poistuminen sekä tähtäys-, napsautus-, sädetesti- ja synkronointiohjeet."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a3f527bf71e1"
---

Propin skriptiä suoritetaan jokaisessa peliasiakkaassa, jossa propi on ladattuna ja sen skriptit sallittu (oletuksena propin maailmaan tuoneen pelaajan ja hänen ystäviensä peliasiakkaissa). Skriptillä on käytettävissään fysiikkakyselyt, `Camera.main`, pelaajan katselupiste, `CVRInput` ja `Networking`, ja se saa muuttaa oman propinsa objekteja. Syötteen lukemisessa tulee usein vastaan ongelmia, sillä `UnityEngine.Input` palauttaa lukukutsuista `0` tai `false` ilman virhettä eikä peli välitä skripteille `OnMouse*`-tapahtumia. Suuntaa säde kameran `Camera.main` mukaan ja käytä tarvittaessa varalla metodia `GetViewPoint()`. Lue painallukset kentistä `CVRInput.InteractRight` (työpöytätilassa hiiren vasen painike) ja `CVRInput.GripRight` (oikea painike). Käsittele syöte vain propin maailmaan tuoneen pelaajan skriptikopiossa.

Sivun tiedot on tarkistettu nykyisellä pelibuildilla (public-scripting 2026-12-31, koontitunnus 27800895) ja CCK-versiolla 4.0.3-Preview.2-WASM (WASM-moduuli 0.0.86). Avatarin skripteillä on käytettävissään samat kutsut kuin propeilla, mutta nykyisessä pelibuildissa niillä ei ole omistajaa. Siksi avatarissa lähes jokainen Unity-kutsu aiheuttaa poikkeuksen (vain `Debug.Log*`, `Object.ToString` ja `Object.GetHashCode` toimivat), ja muista kutsuista toimivat vain CVR:n lukumetodit, `Networking` ja `WasmUtils.GetOwnerContext` (katso [Käyttöoikeudet](/wasm/permissions/)).

## Propin omistaja [#who-owns-a-prop]

`WasmUtils.GetOwnerContext()` kertoo kullekin skriptikopiolle, missä peliasiakkaassa se toimii.

| Skriptikopio | `GetOwnerContext()` | Sallitut toiminnot |
| --- | --- | --- |
| Propin maailmaan tuoneen pelaajan peliasiakas | `CVRScriptOwnerContext.Self` | Kaikki jäljempänä kuvatut toiminnot sekä omistajalle rajatut kutsut, kuten `Prop.Destroy()`. |
| Kaikki muut peliasiakkaat | `CVRScriptOwnerContext.Other` | Samat luku- ja kirjoituskutsut oman propikopion objekteihin. Omistajalle rajatut kutsut aiheuttavat poikkeuksen `requires Self owner context, this script runs as Other`. |

Jokainen kopio suorittaa metodit `Start`, `Update` ja muut tapahtumametodit. Jokainen kopio voi siirtää oman propikopionsa objekteja tai vaihtaa niiden tilaa. Muutokset jäävät kyseiseen peliasiakkaaseen, ellei pelin oma propien synkronointi välitä niitä tai skripti lähetä niitä rajapinnalla `Networking`. Lue siksi syötettä, muuta jaettua tilaa ja lähetä tilasta vastaavan pelaajan viestejä vain propin maailmaan tuoneen pelaajan kopiossa. Anna muiden kopioiden noudattaa sen lähettämiä tietoja. `Prop.GetCurrentProp().GetSpawner()` palauttaa propin maailmaan tuoneen pelaajan `Player`-oliona, johon muut kopiot vertaavat viestin lähettäjää.

Omistaja määräytyy kopion latautuessa ja säilyy samana koko sen suorituksen ajan. Tällä on merkitystä propin maailmaan tuoneen pelaajan poistuessa.

## Propin maailmaan tuoneen pelaajan poistuminen [#when-the-spawner-leaves]

Peli poistaa pelaajan propit saatuaan palvelimelta siihen käskyn. Jos propi jää maailmaan sen tuoneen pelaajan poistuttua, jäljellä olevat skriptikopiot jatkavat toimintaansa kontekstissa `Other`. Omistajuus ei siirry yhdellekään kopiolle, omistajalle rajattu koodi lakkaa toimimasta kaikissa peliasiakkaissa ja `GetSpawner()` palauttaa pelaajan, joka vertailussa vastaa arvoa `null`. Kopiot saavat silti tapahtuman `OnPlayerLeft`, jonka argumenttina on propin maailmaan tuonut pelaaja. Pysäytä propi tässä tapahtumassa tai piilota toimimattomiksi jääneet ohjaimet.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SpawnerLeft : WasmBehaviour
{
    Player spawner;

    void Start()
    {
        spawner = Prop.GetCurrentProp().GetSpawner();
    }

    public void OnPlayerLeft(Player player)
    {
        if (spawner != null && player == spawner)
            Debug.Log("[MyProp] the spawner left, so no copy can change this prop any more");
    }
}
```

## Propeissa käytettävissä olevat toiminnot [#what-works-in-a-prop]

Lukukutsuihin kuuluvat lukumetodit ja muut tietoja vain lukevat metodit. Ne toimivat kaikilla skenen objekteilla prefab-resursseja lukuun ottamatta. Kirjoituskutsuihin kuuluvat kirjoitusmetodit ja muut tilaa muuttavat metodit. Ne toimivat vain skriptin oman propin objekteilla ja aiheuttavat poikkeuksen muilla kohteilla. Vain maailmoille tarkoitettu kutsu kääntyy ja latautuu propissa, mutta sillä ei ole vaikutusta. Se palauttaa arvon `0`, `false`, tyhjän arvon tai objektin, joka eroaa arvosta `null` mutta jonka ensimmäinen käyttökerta epäonnistuu. Kutsu itsessään ei aiheuta poikkeusta eikä jätä lokiriviä. Jäsenkohtaiset saatavuusmerkinnät löytyvät kunkin tyypin sivulta [tyyppiviitteestä](/wasm/api/types/).

| Tyyppi | Toimii propissa | Vain maailmassa (ei vaikutusta propissa) | Ei käytettävissä |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Kaikki kyselyt: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. `IgnoreCollision` edellyttää, että molemmat törmäyttimet ovat skriptin omassa propissa. Asetuksen `gravity` ja muiden asetusten lukeminen | Arvon `Physics.gravity` asettaminen | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (puuttuvat CCK-moduulista, joten käännös epäonnistuu) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Jokainen näistä on erillinen pelikutsu | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, kaikki lukumetodit, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` ja muut muunnokset. Kirjoitusmetodit toimivat vain skriptin oman propin kameroilla | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, komentopuskurit | `CVR.CVRCamera` (katso [CVR:n kamerat](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Lukukutsut kaikkiin skenen objekteihin (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Kirjoituskutsut skriptin omassa propissa (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktorit | Arvo- ja apuobjektit: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, lisäksi `new PhysicMaterial(...)` ja yksi tekstuurikonstruktori, `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (anna `false` parametrille `createUninitialized`, koska peli hylkää alustamattomat tekstuurit) | `new Material(...)`, `new Mesh()`, kaikki muut `new Texture2D(...)`-ylikuormitukset, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Nämä palauttavat objektin, joka eroaa arvosta `null`, mutta ei vastaa todellista objektia | |
| `UnityEngine.Rigidbody` | Lukukutsut kaikkiin skenen jäykkäkappaleisiin, mukaan lukien `velocity`, `drag` ja `angularDrag`, jotka peli ohjaa Unity 6:n ominaisuuksiin `linearVelocity`, `linearDamping` ja `angularDamping`. Kirjoituskutsut ja `AddForce` skriptin oman propin jäykkäkappaleisiin | | `linearVelocity`, `linearDamping` ja muut Unity 6:n nimet (puuttuvat CCK-moduulista, joten käännös epäonnistuu) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` kaikissa skenen Animator-komponenteissa. `SetFloat`, `SetBool`, `SetTrigger` skriptin oman propin Animator-komponenteissa | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, kaikki lukumetodit sekä kirjoitusmetodit, kuten `volume`, `pitch`, `spatialBlend` ja `spread`, skriptin oman propin äänilähteille | Arvojen `priority` ja `spatialize` asettaminen. Molempia voi lukea | `SetSpatializerFloat` (palauttaa aina `false`) |
| `UnityEngine.Input` | | Kaikki jäsenet. Palauttavat arvon `0`, `false` tai tyhjän merkkijonon | |
| `CVR.CVRInput` | Kaikki lukukutsut: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Katso huomautukset sivulta [CVR:n syötteet](/wasm/api/cvr-input/) | `Set*`-metodit muuttavat vain skriptin omaa kopiota | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` ja `SetOriginRotation` aiheuttavat `NotImplementedException`-poikkeuksen |
| `CVR.AvatarPoint` | Kaikki kymmenen lukumetodia (katso [CVR:n rajapinta](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` vain propin maailmaan tuoneen pelaajan peliasiakkaassa | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unityn tapahtumat | `Start`, `Update`, `FixedUpdate`, laukaisu- ja törmäystapahtumat, `OnInputReady` sekä pelaaja- ja propitapahtumat | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` ja muut `OnMouse*`-tapahtumat jäävät aina välittämättä (katso [Tapahtumat](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Kaikki jäsenet (katso [Maailman käyttöoikeudet](world-permissions.md#props-and-avatars)) | |

Myös säteen vastaanottavat ylikuormitukset toimivat. Käytettävissä ovat sekä `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` että erillisen lähtöpisteen ja suunnan vastaanottavat muodot. Jokainen Unityssa argumentin `QueryTriggerInteraction` hyväksyvä kysely hyväksyy sen myös skriptissä ja välittää sen muuttumattomana.

`Player.GetUserId()` puuttuu taulukosta, koska sen tulos riippuu maailmasta. Se palauttaa todelliset käyttäjätunnisteet vasta, kun nykyiselle maailmalle on annettu siihen lupa. Muuten tuloksena on pelkistä nollista koostuva tunniste.

## Tähtääminen pelaajan näkymästä [#aim-from-the-players-view]

`Camera.main` toimii propeissa ja palauttaa pelin pääkameran, josta paikallisen pelaajan näkymä muodostuu. Peli suuntaa oman työpöytätilan osoittimensa tällä kameralla, ja työpöytätilassa sen etuvektori kulkee tähtäinristikon kautta. Kamera on propin ulkopuolella, joten arvot `transform.position` ja `transform.forward` ovat luettavissa, mutta arvojen asettaminen aiheuttaa poikkeuksen.

Varavaihtoehto `LocalPlayer.PlayerObject.GetViewPoint()` palauttaa avatarin pääluussa avatarin katselupisteessä sijaitsevan pisteen, jonka etuvektori kääntyy pääluun mukana. Ilman humanoidiavataria katselupiste sijaitsee 1,6 metriä pelaajan juuriobjektin yläpuolella ja osoittaa vaakasuoraan juuriobjektin etusuuntaan ilman pystysuuntaista kallistusta. Käytä `Camera.main`-kameraa, kun tähtäyksen pitää vastata tähtäinristikkoa.

```csharp
bool GetAim(out Vector3 origin, out Vector3 forward)
{
    Camera cam = Camera.main;
    if (cam != null)
    {
        Transform t = cam.transform;
        origin = t.position;
        forward = t.forward;
        return true;
    }
    Player me = LocalPlayer.PlayerObject;
    AvatarPoint view = me != null ? me.GetViewPoint() : null;
    if (view != null)
    {
        origin = view.GetPointPosition();
        forward = view.GetPointForward();
        return true;
    }
    origin = forward = Vector3.zero;
    return false;
}
```

## Painallusten lukeminen työpöytätilassa ja VR:ssä [#read-clicks-on-desktop-and-in-vr]

Pelin oletusasetuksilla hiiren vasen painike käynnistää työpöytätilassa Interact-toiminnon ja oikea painike Grab-toiminnon. Ne päivittävät kentät `CVRInput.InteractRight` ja `CVRInput.GripRight` sekä bitit `CVRButton.InteractRight` ja `CVRButton.GripRight`. VR:ssä kentät saavat arvonsa oikean ohjaimen liipaisimesta ja tarttumispainikkeesta. Jokainen skripti saa uudet `CVRInput`-arvot kerran syötepäivitystä kohti, myös propeissa.

Tunnista painallukset vertaamalla nykyisen syötepäivityksen tilaa edelliseen. Nykyisessä CCK-moduulissa sekä `WasPressedThisFrame` että `WasReleasedThisFrame` palauttavat toden aina tilan muuttuessa, joten niillä ei voi erottaa painallusta vapautuksesta (katso [CVR:n syötteet](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` ei sisällä tietoa siitä, onko valikko auki tai kirjoittaako käyttäjä parhaillaan. Jos skriptin pitää ohittaa valikkoon tarkoitetut napsautukset, lisää propiin `CVRParameterStream`-komponentti, joka kirjoittaa arvot `IsAnyMenuOpen`, `ChatBoxIsTyping` ja `GrippedObjectRight` Animator-komponenttiin. Lue arvot skriptissä kutsulla `Animator.GetFloat`. Sama parametrivirta voi kirjoittaa myös arvot `TriggerRightValue` ja `GripRightValue`, jotka tulevat samasta syötteestä kuin `CVRInput.InteractRight` ja `CVRInput.GripRight`. Peli ei nollaa näitä syötteitä valikon ollessa auki, joten myös valikon napsautus välittyy kenttään `CVRInput.InteractRight`.

`UnityEngine.Input.GetMouseButton` ei tee propissa mitään ja palauttaa aina `false`.

## Sädetesti propin skriptissä [#raycasting-from-a-prop]

Esimerkissä yhdistyvät edellä kuvatut toiminnot. Vain propin maailmaan tuoneen pelaajan skriptikopio käsittelee syötettä. Säde suunnataan pelaajan näkymästä, ja jokainen osuma tarkistetaan ennen kuin skripti etenee objektihierarkiassa.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickPicker : WasmBehaviour
{
    public float range = 300f;
    private bool _isOwner;
    private bool _wasDown;

    void Start()
    {
        _isOwner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    void Update()
    {
        if (!_isOwner) return;
        bool down = CVRInput.GetButtonDown(CVRButton.InteractRight);
        if (down && !_wasDown) Pick();
        _wasDown = down;
    }

    void Pick()
    {
        if (!GetAim(out Vector3 origin, out Vector3 forward)) return;
        if (!Physics.Raycast(origin, forward, out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
            return;
        Collider c = hit.collider;
        if (!Readable(c)) return;
        bool mine = (WasmUtils.GetScopeContext(c) & CVRScriptScopeContext.Self) != 0;
        Debug.Log("[ClickPicker] hit " + c.gameObject.name + " at " + hit.point + (mine ? " (this prop)" : ""));
    }

    static bool Readable(UnityEngine.Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Kirjoita `UnityEngine.Object` kokonaisuudessaan kuten esimerkissä. CCK lisää koonnissa jokaiseen skriptiin lauseen `using System;` ja muutaman muun nimiavaruuden, joten pelkkä `Object` on monitulkintainen ja käännös epäonnistuu.

Käyttöalueen tarkistus suojaa poikkeustapauksilta. Nykyisessä pelibuildissa kaikki skenen olemassa olevat objektit, myös pelaajat ja pelin omat objektit, ilmoittavat käyttöalueekseen `ExternalContent`, joten niiden Transform-komponentin tietojen lukeminen on sallittu. Prefab-resurssin käyttöalue on `None`, ja jokainen lukukutsu aiheuttaa poikkeuksen. Osuman jälkeen tuhoutuneelle törmäyttimelle `GetScopeContext` palauttaa yhä vanhan käyttöalueen, ja seuraava siihen kohdistuva kutsu aiheuttaa poikkeuksen (lokissa näkyy `NullReferenceException`). Tuhoutuneelle objektille `o == null` on tosi, joten `Readable` tarkistaa sen ensin. Tarkistus maksaa yhden kutsun ja estää odottamattomaan kohteeseen osuneen säteen aiheuttaman poikkeuksen kesken syötteen käsittelyn. Kirjoittaminen edellyttää edelleen käyttöaluetta `Self`, joten tarkista sitä vastaava bitti ennen osumakohteen siirtämistä tai tilan vaihtamista.

Jotkut propien tekijät ovat raportoineet käyttöoikeusvirheistä, kun skripti käsittelee pelaajan tai sädetestin osumakohteen Transform-komponenttia. Nykyisessä pelibuildissa lukukutsu ei aiheuta tätä virhettä, joten tarkista virheen ilmetessä, oliko kyse kirjoituskutsusta. Osuman jälkeen tuhoutunut objekti aiheuttaa puolestaan `NullReferenceException`-poikkeuksen.

## Tilan synkronointi myöhemmin liittyville pelaajille [#syncing-state-and-late-joiners]

Pelin oma propien synkronointi toimii erillään skriptin verkkoliikenteestä eikä kuluta skriptin budjettia. Varmista kahdella peliasiakkaalla, välittyykö skriptin aiheuttama liike, ennen kuin rakennat toiminnan pelin synkronoinnin varaan. Jos muiden pelaajien on nähtävä propin sijainti, skripti voi myös lähettää sijainnin itse rajapinnalla `Networking`.

Muut skriptin määräämät tiedot (valinta, pistemäärä, järjestys) jäävät yhteen peliasiakkaaseen, kunnes skripti lähettää ne kutsulla `Networking.SendMessage`. Jokaisella maailmaan tuodulla propilla on oma verkkoliikenteen budjetti, joka sallii jatkuvassa lähetyksessä 8 KB/s, lähetyspiikeissä 32 KB ja lähetysjonossa 256 KB. Viestit saavuttavat vain kyseisen propin kopiot. Aikaisempia viestejä ei lähetetä uudelleen. Propin myöhemmin lataava peliasiakas ei saa aiemmin lähetettyjä viestejä, joten pyydä myöhemmin käynnistyvän kopion metodissa `Start` senhetkinen tila propin maailmaan tuoneelta pelaajalta. Käsittele hänen kopiossaan pyynnöt ja vastaa lähettäjälle. Sivulla [Verkkoliikenne](networking.md#late-joiners) on kokonainen propiesimerkki, ja [Nopanheitin](/wasm/examples/prop/dice-roller/) toteuttaa saman laajemmassa skriptissä.

## Miksi kutsulla ei ole vaikutusta eikä siitä tule virheilmoitusta? [#why-a-call-silently-does-nothing]

Tarkista todennäköiset syyt seuraavassa järjestyksessä.

1. Kutsu on käytettävissä vain maailmoissa, joten se ei tee propissa mitään (`Input`, ominaisuuden `Physics.gravity` kirjoitusmetodi, ominaisuuksien `AudioSource.priority` ja `spatialize` kirjoitusmetodit, `Instantiate`, `new Material(...)`, `FileStorage`), tai peli ei tarjoa kutsua lainkaan (`AudioSource.SetSpatializerFloat`).
2. Peli ei koskaan välitä kyseistä tapahtumaa skriptille (`OnMouse*`).
3. Kirjoitusmetodi kohdistuu skriptin oman propin ulkopuoliseen objektiin. Kutsu aiheuttaa poikkeuksen, joten etsi se lokista `Player.log`.
4. Viesti hylättiin verkkoliikenteen rajoitusten takia (`Networking.WillMessageBeDropped` kertoo sen etukäteen).
5. Koodi toimii kopiossa, jossa omistajuustarkistus lopettaa käsittelyn heti, tai propin maailmaan tuonut pelaaja on poistunut eikä yksikään kopio ole enää omistaja.

Koontivaiheen ongelmia käsitellään sivulla [Vianmääritys](/wasm/troubleshooting/).

## Ruutukohtainen laskentakustannus [#cost-per-frame]

Propin skripti saa yhtä kutsua kohti 2 ms:sta 50 ms:iin laskenta-aikaa 500 ms:n aikavarannosta, joka täydentyy 50 ms sekunnissa (katso [Rajoitukset](/wasm/limits/)). Jokaisen Unity-jäsenen käyttö aiheuttaa kutsun peliin, myös jokainen tyypin `RaycastHit` lukumetodi. Lue siis `hit.point` kerran paikalliseen muuttujaan. Metodit `Physics.OverlapSphere`, `OverlapBox` ja `OverlapCapsule` varaavat joka kutsulla uuden taulukon, eikä niistä ole käytettävissä NonAlloc-muotoa. Suorita ne mahdollisuuksien mukaan ajastimella joka ruudulla suorittamisen sijaan. Jos skripti tarvitsee useita osumia joka ruudulla, käytettävissä ovat `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` ja `CapsuleCastNonAlloc`.

Säilytä `Camera.main`, `LocalPlayer.PlayerObject` ja katselupiste välimuistissa, mutta päivitä ne sekunnin tai parin välein, sillä pääkamera voi vaihtua pelaajan siirtyessä työpöytätilasta VR:ään tai takaisin. Lisätietoja on sivulla [Suorituskyky](/wasm/performance/).

## Propin skriptin testaaminen [#testing-a-prop-script]

CCK:n testitila editorissa suorittaa jokaisen skriptin omistajan ominaisuudessa. `GetOwnerContext()` palauttaa siellä aina arvon `Self`, joten muille kopioille tarkoitettua koodia ei suoriteta. Testaa kyseiset osat pelissä peliin lähetetyllä propilla ja toisella peliasiakkaalla, jossa toinen käyttäjätili on samassa instanssissa. Toisen tilin on oltava oman tilin ystävä tai sen propien Scripts-suodattimen arvona on oltava Show, koska oletussuodattimella vieraan pelaajan peliasiakkaassa ei ole propin skriptikopiota.

1. Tuo propi maailmaan ensimmäisessä peliasiakkaassa ja tarkista, että toisen peliasiakkaan kopio noudattaa propin maailmaan tuoneen pelaajan kopion tilaa.
2. Tuo propi maailmaan ennen toisen peliasiakkaan liittymistä ja tarkista, että myöhemmin käynnistyvä kopio pyytää tilan ja saa sen.
3. Jos propi käsittelee sen maailmaan tuoneen pelaajan poistumisen, poistu kyseisellä pelaajalla toisen peliasiakkaan pitäessä propia vielä ladattuna.

Kirjaa `WasmUtils.GetOwnerContext()` metodissa `Start` tunnisteen kanssa, jotta jokaisen peliasiakkaan `Player.log` kertoo, mistä kopiosta oli kyse.

## Aiheesta lisää [#related]

[Propin skriptiesimerkit](/wasm/examples/prop/) havainnollistavat toimivia ja vältettäviä ratkaisuja. Sivulta [Rajapinnan sidonnat](/wasm/api/bindings-surface/) voi hakea kaikkia jäseniä, [Verkkoliikenne](networking.md) käsittelee kopioiden välistä viestintää ja [Skriptien kirjoittaminen tekoälyn avulla](/wasm/ai-assisted-authoring/) sisältää ohjeistuksen koodiavustajille.
