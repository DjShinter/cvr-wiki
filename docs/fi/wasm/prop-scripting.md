---
title: "Propin skriptausopas"
description: "CVR:n WASM-sidonnat propeissa sekä ohjeet tähtäämiseen pelaajan näkymästä, painallusten lukemiseen, sädetesteihin, toiminnan rajaamiseen omistajalle ja tilan synkronointiin."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

Propin skripti saa propin linkittäjän kautta käyttöönsä fysiikkakyselyt sekä sidonnat `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` ja `Networking`. Syötteen lukeminen aiheuttaa usein ongelmia, koska `UnityEngine.Input` palauttaa lukukutsuista `0` tai `false` ilman virhettä eikä peli välitä skripteille `OnMouse*`-tapahtumia. Suuntaa säde ensisijaisesti `Camera.main`-kameran mukaan ja käytä tarvittaessa varalla metodia `GetViewPoint()`. Lue painallukset kentistä `CVRInput.InteractRight` (työpöytätilassa hiiren vasen painike) ja `CVRInput.GripRight` (oikea painike) ja käsittele syöte vain, kun ehto `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` täyttyy.

Sivun tiedot on tarkistettu pelin public-scripting-haaran 8.12.2026 päivätyllä buildilla (koontitunnus 27217775, skriptausta tukeva vakaa 2026.4.0-julkaisu) ja CCK-versiolla 4.0.3-Preview.2-WASM (WASM-moduuli 0.0.86). Avatarin skripti käyttää samaa propin linkittäjää, joten taulukon vain maailmassa toimivien jäsenten sarake koskee myös avatareja. Propissa toimivista jäsenistä vain harvat ovat käytettävissä avatarissa, sillä nykyinen build ei anna avatarin skriptille omistajakontekstia ja jokainen käyttöoikeuden tarkistava jäsen aiheuttaa poikkeuksen. Unityn rajapinnassa vain `Debug.Log*`, `Object.ToString` ja `Object.GetHashCode` toimivat ilman käyttöoikeustarkistusta. Muista sidonnoista avatarissa toimivat vain käyttöoikeutta tarkistamattomat CVR:n lukumetodit sekä `Networking` ja `WasmUtils.GetOwnerContext`. Avatarin omistajakontekstia käsitellään tarkemmin sivulla [Käyttöoikeudet](/wasm/permissions/).

## Tyngiksi korvatut kutsut [#what-does-nothing-means]

`WasmScripting.BindingManager.BindProp` rekisteröi propin käytettävissä olevat sidonnat. Ennen moduulin käynnistystä `WasmScripting.WasmVM` korvaa propin linkittäjästä puuttuvat tuonnit tyngillä. Tynkä palauttaa nollatun tuloksen, joka on tyypistä riippuen `0`, `false`, nollavektori, tyhjä merkkijono tai objektin tapauksessa kahvan raaka-arvo `0`. Koska vierasmoduuli tulkitsee vain kahvan `-1` arvoksi `null`, tyngän palauttama objekti läpäisee `null`-tarkistuksen, mutta sen käyttö epäonnistuu heti ensimmäisellä kerralla. Pelkkä tyngän kutsu ei aiheuta poikkeusta eikä jätä lokimerkintää, joten vain maailmoissa käytettävä kutsu näyttää propissa jäävän vaille vaikutusta.

Jos kutsutulla jäsenellä on sidonta ja käyttöoikeustarkistus hylkää kutsun, skriptissä syntyy `WasmAccessDeniedException`-poikkeus ja isäntä kirjaa virheen `Player.log`-lokiin. Virhetilanteita käsitellään sivulla [Virheet ja virheenkorjaus](/wasm/errors-and-debugging/).

## Propeissa käytettävissä olevat sidonnat [#capability-matrix-for-props]

Taulukossa lukukutsuihin kuuluvat ominaisuuksien lukumetodit ja muut metodit, jotka vain lukevat tietoja. Niitä voi käyttää skenen objekteihin prefab-resursseja lukuun ottamatta (käyttöalue `Self` tai `ExternalContent`). Kirjoituskutsuihin kuuluvat ominaisuuksien kirjoitusmetodit ja muut tilaa muuttavat metodit, ja ne hyväksyvät vain skriptin oman propin sisäiset objektit (käyttöalue `Self`). Tarkista jäsenten omat merkinnät kunkin tyypin sivulta [Tyyppiviitteestä](/wasm/api/types/).

| Tyyppi | Toimii esineessä | Vain maailmassa (esineessä tynkä) | Ei sidontaa |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Kaikki kyselyt (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). `IgnoreCollision` vaatii, että molemmat törmäyttimet ovat esineessäsi. Voit lukea `gravity`-asetuksen ja muut asetukset. | Arvon `Physics.gravity` asettaminen | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (puuttuvat CCK-moduulista, joten käännös epäonnistuu) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Jokainen näistä on isäntäkutsu. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, kaikki lukumetodit, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` ja muut muunnokset. Kirjoitusmetodit toimivat vain esineesi sisällä olevalla kameralla. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom` ja komentopuskurit | `CVR.CVRCamera` (katso [CVR:n kamerat](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Voit lukea mitä tahansa skenen objektia (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Vain esineesi sisäisiä objekteja voi muuttaa (`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktorit | Arvo- ja apuobjektit (`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()` ja `new NavMeshPath()`). Pelin Unity 2022 -yhteensopivuustuontien kautta toimivat myös `new PhysicMaterial(...)` ja kahdeksan argumentin `new Texture2D(...)`-ylikuormitus | `new Material(...)`, `new Mesh()`, kaikki muut `new Texture2D(...)`-ylikuormitukset, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Tyngäksi korvattu konstruktori palauttaa objektin, jonka kahva on `0`. Tulos läpäisee null-tarkistuksen, vaikka kahva ei viittaa todelliseen objektiin. | |
| `UnityEngine.Rigidbody` | Arvoja voi lukea skenen kaikista jäykkäkappaleista. Peli ohjaa ominaisuuksien `velocity`, `drag` ja `angularDrag` lukukutsut Unity 6:n ominaisuuksiin `linearVelocity`, `linearDamping` ja `angularDamping`. Kirjoituskutsut ja `AddForce` voi kohdistaa vain propin omiin jäykkäkappaleisiin | | `linearVelocity`, `linearDamping` ja muut Unity 6:n nimet (puuttuvat CCK-moduulista, joten niitä käyttävä koodi ei käänny) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool` ja `GetInteger` toimivat kaikissa skenen Animator-komponenteissa. `SetFloat`, `SetBool` ja `SetTrigger` toimivat esineesi sisällä olevissa Animator-komponenteissa. | | |
| `UnityEngine.Input` | | Kaikki jäsenet. Palauttaa `0`, `false` tai tyhjän merkkijonon. | |
| `CVR.CVRInput` | Kaikki lukukutsut (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown` ja `WasButtonDown`). Katso huomautukset sivulta [CVR:n syötteet](/wasm/api/cvr-input/). | `Set*`-metodit muuttavat vain skriptisi omaa kopiota. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` ja `SetOriginRotation` on sidottu, mutta ne aiheuttavat `NotImplementedException`-poikkeuksen. |
| `CVR.AvatarPoint` | Kaikki kymmenen lukumetodia (katso [CVR:n isäntäfunktiot](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform` ja `SetCollisionExcludeLayers`. `Destroy` toimii vain esineen maailmaan tuoneen pelaajan peliasiakkaassa. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unityn tapahtumat | `Start`, `Update`, `FixedUpdate`, laukaisu- ja törmäystapahtumat, `OnInputReady` sekä pelaaja- ja esinetapahtumat | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` ja muut `OnMouse*`-tapahtumat jäävät aina välittämättä. Katso [Tapahtumat](/wasm/events/#mouse-events). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Kaikki jäsenet | |

Käytössä on sekä säteen vastaanottava ylikuormitus `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` että ylikuormituksia, joille annetaan erikseen lähtöpiste ja suunta. Rakenteet `Ray` ja `RaycastHit` ovat tavallisia tietuerakenteita, jotka kopioidaan lineaarisen muistin kautta. Jos fysiikkakysely hyväksyy Unityssa argumentin `QueryTriggerInteraction`, myös sen WASM-sidonta hyväksyy argumentin ja välittää sen muuttumattomana.

## Tähtääminen pelaajan näkymästä [#aim-from-the-players-view]

`Camera.main` on sidottu propeille ja palauttaa pelin pääkameran, josta paikallisen pelaajan näkymä muodostuu. Työpöytätilassa peli käyttää osoittimen suuntaamiseen `Camera.main`-kameraa (`ABI_RC.Core.InteractionSystem.ControllerRay`), jonka etuvektori osoittaa tähtäinristikon läpi. Kamera on propin ulkopuolella, joten sen käyttöalue on `ExternalContent`. Arvot `transform.position` ja `transform.forward` ovat luettavissa, mutta kirjoitusyritys aiheuttaa poikkeuksen.

Varavaihtoehto `LocalPlayer.PlayerObject.GetViewPoint()` palauttaa avatarin katselupisteessä olevan Transform-komponentin. Se on hierarkiassa suoraan pääluun alla, joten sen etusuunta kääntyy pääluun mukana. Pääluun ja työpöytätilan kameran pystysuuntaisen kallistuksen tarkka vastaavuus riippuu avatarista ja IK:sta, eikä sitä ole varmistettu. Ilman humanoidiavataria katselupiste sijaitsee 1,6 metriä pelaajan juuriobjektin yläpuolella ja osoittaa vaakasuoraan juuriobjektin etusuuntaan. Käytä `Camera.main`-kameraa, kun säteen pitää kulkea tähtäinristikon kautta.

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

Pelin oletusasetuksilla hiiren vasen painike käynnistää työpöytätilassa Interact-toiminnon ja oikea painike Grab-toiminnon. Syötemoduuli `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` käyttää tähän `DesktopControls`-toimintoja. Toiminnot päivittävät kentät `CVRInput.InteractRight` ja `CVRInput.GripRight` sekä bitit `CVRButton.InteractRight` ja `CVRButton.GripRight`. VR:ssä samat kentät saavat arvonsa oikean ohjaimen liipaisimesta ja tarttumispainikkeesta. Peli kirjoittaa `CVRInput`-tiedot kerran syötepäivitystä kohti kaikkiin virtuaalikoneisiin, myös propeissa.

Tunnista painallus vertaamalla skriptissä painikkeen nykyistä tilaa edellisen syötepäivityksen tilaan. CCK:n nykyisessä moduulissa sekä `WasPressedThisFrame` että `WasReleasedThisFrame` palauttavat toden aina tilan muuttuessa, joten niillä ei voi erottaa painallusta vapautuksesta. Moduuliversion rajoitukset on kuvattu sivulla [CVR:n syötteet](/wasm/api/cvr-input/#caveats-in-module-0086).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` ei sisällä tietoa siitä, onko valikko auki tai kirjoittaako käyttäjä parhaillaan. Jos skriptin pitää ohittaa valikkoon tarkoitetut painallukset, lisää propiin `CVRParameterStream`-komponentti kirjoittamaan arvot `IsAnyMenuOpen`, `ChatBoxIsTyping` ja `GrippedObjectRight` Animator-komponenttiin. Lue arvot skriptissä kutsulla `Animator.GetFloat`. Sama parametrivirta voi välittää myös arvot `TriggerRightValue` ja `GripRightValue`, jotka peli lukee syötteenhallinnan samoista kentistä kuin arvot `CVRInput.InteractRight` ja `CVRInput.GripRight`. Vielä ei ole varmistettu, nollaako peli nämä syötteet silloin, kun kohdistus on valikossa.

`UnityEngine.Input.GetMouseButton` ei reagoi hiiren painalluksiin propissa, sillä propin linkittäjä ei sido yhtään `Input`-jäsentä ja kutsu palauttaa aina `false`.

## Sädetesti propin skriptissä [#raycasting-from-a-prop]

Esimerkissä syötettä käsittelee vain skriptikopio, joka toimii propin maailmaan tuoneen pelaajan peliasiakkaassa. Skripti suuntaa säteen pelaajan näkymästä ja tarkistaa jokaisen osuman ennen kuin se etenee objektihierarkiassa.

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

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Käyttöalueen tarkistus suojaa poikkeustapauksilta. Pelin nykyisessä buildissa kaikki skenen olemassa olevat objektit, myös pelaajat ja pelin omat `ABI_INTERNAL_OBJECT`-tunnisteella merkityt objektit, saavat käyttöalueen `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`), joten niiden Transform-komponentin tietoja voi lukea. Lukukutsut hylkäävät aina prefab-resurssin kahvan, jonka käyttöalue on `None`. Jos törmäytin tuhoutuu osuman jälkeen, seuraavasta siihen kohdistuvasta kutsusta syntyy `WasmInvalidHandleException`-poikkeus. Tällaisen törmäyttimen kohdalla `GetScopeContext` palauttaa arvon `None`. Tarkistus vaatii yhden isäntäkutsun ja estää odottamattoman osuman aiheuttaman poikkeuksen kesken syötteen käsittelyn. Kirjoittaminen edellyttää edelleen käyttöaluetta `Self`, joten tarkista sitä vastaava bitti ennen osumakohteen siirtämistä tai tilan vaihtamista.

Pelin käyttöalueiden luettelotyyppiin kuuluu myös `GameInternal` (arvo 4), jota nykyinen build ei aseta missään tilanteessa ja jonka nimi puuttuu CCK-moduulin luettelotyypin kopiosta. Osa propien tekijöistä on raportoinut käyttöoikeusvirheistä, kun skripti käsittelee pelaajan tai sädetestin osumakohteen Transform-komponenttia. Koska nykyinen build ei anna tätä virhettä lukukutsuista, tarkista virheen ilmetessä, yrittikö kutsu muuttaa objektia tai oliko objekti ehtinyt tuhoutua.

## Omistajalle rajattu toiminta [#owner-only-logic]

Jokainen propin ladannut peliasiakas suorittaa sen skriptin. `WasmUtils.GetOwnerContext()` palauttaa arvon `CVRScriptOwnerContext.Self` propin maailmaan tuoneen pelaajan peliasiakkaassa ja arvon `Other` kaikissa muissa. Lue syötettä, siirrä propia ja lähetä tilasta vastaavan pelaajan viestejä vain, kun tulos on `Self`. Peli hylkää kutsun `Prop.Destroy()` joka tapauksessa asiakkaissa, joissa omistajakonteksti on `Other`. Tarkistukset on kuvattu kokonaisuudessaan sivulla [Käyttöoikeudet](/wasm/permissions/).

## Tilan synkronointi myöhemmin liittyville pelaajille [#syncing-state-and-late-joiners]

Peli synkronoi propit erillään skriptin verkkoliikenteestä, joten pelin oma synkronointi ei kuluta skriptin verkkoliikenteen budjettia. Pelin koodista ei ole varmistettu, välittyykö juuriobjektin liike muille silloin, kun sitä siirtää ainoastaan skripti. Sisällöntuottajien mukaan liike välittyy, jos propin maailmaan tuoneen pelaajan peliasiakkaassa toimii myös propin `CVRParameterStream`-komponentti. Varmista toiminta instanssissa ennen kuin rakennat synkronoinnin sen varaan.

Muut skriptin määräämät tiedot, kuten valinta, pistemäärä tai järjestys, säilyvät vain paikallisesti, kunnes skripti lähettää ne kutsulla `Networking.SendMessage`. Kullakin propin virtuaalikoneella on oma verkkoliikenteen budjetti, joka sallii jatkuvassa lähetyksessä 8 KB/s, lähetyspiikeissä 32 KB ja jonossa 256 KB. Koska isäntä ei säilytä viestihistoriaa, myöhemmin propin lataava peliasiakas ei saa aiemmin lähetettyjä viestejä. Pyydä myöhemmin käynnistyvän skriptikopion `Start`-metodissa senhetkinen tila propin maailmaan tuoneelta pelaajalta, kuten esimerkissä [Nopanheitin](/wasm/examples/prop/dice-roller/). Tarkat rajat ja ehdot, joiden perusteella viesti voidaan hylätä ilman ilmoitusta, on kuvattu sivulla [Verkkoliikenne](/wasm/networking/#props).

## Miksi kutsulla ei ole vaikutusta eikä siitä tule virheilmoitusta? [#why-a-call-silently-does-nothing]

Tarkista todennäköiset syyt alla olevassa järjestyksessä.

1. Propin linkittäjä korvaa kutsun tyngällä, koska se on käytettävissä vain maailmoissa (`Input`, arvon `Physics.gravity` asettaminen, `Instantiate`, `new Material(...)` ja `FileStorage`).
2. Peli ei koskaan välitä kyseistä tapahtumaa skriptille (`OnMouse*`).
3. Kirjoitusmetodi yrittää muuttaa propin ulkopuolista objektia. Etsi silloin kutsun aiheuttama poikkeus lokista `Player.log`.
4. Viesti hylättiin verkkoliikenteen budjetin takia. Metodi `Networking.WillMessageBeDropped` kertoo etukäteen, hylätäänkö viesti.
5. Skriptikopio toimii toisen pelaajan peliasiakkaassa, jossa omistajuustarkistus lopettaa käsittelyn heti.

Koontivaiheen ongelmia käsitellään sivulla [Vianmääritys](/wasm/troubleshooting/).

## Ruutukohtainen laskentakustannus [#cost-per-frame]

Propin virtuaalikone saa yhtä kutsua varten vähintään 2 ja enintään 50 ms laskenta-aikaa 500 ms:n aikavarannosta, joka täydentyy 50 ms sekunnissa. Budjetti kuvataan sivulla [Rajoitukset](/wasm/limits/). Jokaisen Unity-jäsenen käyttö on isäntäkutsu, myös arvon lukeminen `RaycastHit`-lukumetodilla. Lue siksi `hit.point` kerran ja tallenna arvo paikalliseen muuttujaan. Metodit `Physics.OverlapSphere`, `OverlapBox` ja `OverlapCapsule` varaavat joka kutsulla uuden taulukon, eikä päällekkäisyystesteistä ole taulukon varausta välttävää NonAlloc-muotoa. Käytä mahdollisuuksien mukaan ajastinta, jotta päällekkäisyystestejä ei tehdä joka ruudulla. Kun skripti tarvitsee useita osumia joka ruudulla, käytettävissä ovat sidonnat `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` ja `CapsuleCastNonAlloc`.

Säilytä `Camera.main`, `LocalPlayer.PlayerObject` ja katselupiste välimuistissa ja päivitä ne sekunnin tai parin välein, sillä pääkamera voi vaihtua pelaajan siirtyessä työpöytätilasta VR:ään tai takaisin. Kustannusten muodostuminen kuvataan tarkemmin sivulla [Suorituskyky](/wasm/performance/).

## Aiheesta lisää [#related]

[Propin skriptiesimerkeissä](/wasm/examples/prop/) käydään läpi propeissa toimivia ja vältettäviä ratkaisuja. Kaikkia jäseniä voi hakea sivulta [Rajapinnan sidonnat](/wasm/api/bindings-surface/). Koodiavustajille tarkoitettu ohjeistus on sivulla [Skriptien kirjoittaminen tekoälyn avulla](/wasm/ai-assisted-authoring/).
