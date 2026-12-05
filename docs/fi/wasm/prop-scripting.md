---
title: "Esineiden skriptausopas"
description: "Mitä CVR:n WASM-skripti voi kutsua esineessä ja miten tähtäät pelaajan näkymästä, luet napsautukset, teet sädetestejä, rajaat toiminnan omistajalle ja synkronoit tilan."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

Esineen skripti käyttää esineen linkittäjää, joka tarjoaa fysiikkakyselyt sekä sidonnat `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` ja `Networking`. Syötteen lukemisessa on yksi tavallinen kompastuskivi. `UnityEngine.Input` palauttaa `0` tai `false` ilman virheilmoitusta, eikä peli välitä skripteille `OnMouse*`-tapahtumia. Tähtää `Camera.main`-kameralla ja käytä tarvittaessa varalla metodia `GetViewPoint()`. Lue napsautukset kentistä `CVRInput.InteractRight` (työpöytätilassa hiiren vasen painike) ja `CVRInput.GripRight` (oikea painike). Käsittele syötettä vain, kun `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Sivulla kuvattu toiminta on tarkistettu pelin koontiversiolla public-scripting 2026-11-28 (koontitunnus 27001621) ja CCK-versiolla 4.0.3-Preview.2-WASM (WASM-moduuli 0.0.86). Avatar-skriptit käyttävät samaa esineen linkittäjää, joten vain maailmassa toimivien jäsenten sarake koskee myös niitä. Toimiviksi merkityistä jäsenistä vain harvat toimivat avatarissa. Pelin nykyinen koontiversio ei anna avatar-skriptille omistajakontekstia, joten jokainen käyttöoikeustarkistuksen sisältävä jäsen aiheuttaa siellä poikkeuksen. Tämä koskee kaikkia Unity-jäseniä paitsi jäseniä `Debug.Log*`, `Object.ToString` ja `Object.GetHashCode`. Avatarissa toimivat vain CVR:n lukumetodit, joissa ei ole käyttöoikeustarkistusta, sekä `Networking` ja `WasmUtils.GetOwnerContext`. Katso avatarin omistajuutta koskeva huomautus sivulta [Käyttöoikeudet](/wasm/permissions/).

## Mitä tarkoittaa, ettei kutsu tee mitään

`WasmScripting.BindingManager.BindProp` rekisteröi esineen rajapinnan sidonnat. Ennen moduulin käynnistymistä `WasmScripting.WasmVM` korvaa jokaisen esineen linkittäjästä puuttuvan tuonnin tyngällä, joka palauttaa nollatun tuloksen (`0`, `false`, nollavektorin, tyhjän merkkijonon tai objektin palauttavassa kutsussa raa'an kahvan `0`). Vierasmoduuli tulkitsee vain kahvan `-1` arvoksi `null`. Tyngän palauttama objekti läpäisee siis `null`-tarkistuksen, mutta ensimmäinen yritys käyttää sitä epäonnistuu. Tynkä ei aiheuta poikkeusta eikä kirjoita lokiin. Siksi näyttää siltä, ettei vain maailmoille tarkoitettu kutsu tee esineessä mitään.

Jos jäsenelle on sidonta mutta käyttöoikeustarkistus hylkää kutsun, skripti saa `WasmAccessDeniedException`-poikkeuksen ja isäntä kirjoittaa virheen lokiin `Player.log`. Katso [Kääntäjän virheet ja virheenkorjaus](/wasm/errors-and-debugging/).

## Esineissä käytettävissä olevat sidonnat

Taulukossa lukeminen tarkoittaa lukumetodeja ja vain lukevia metodeja. Ne hyväksyvät minkä tahansa skenen objektin prefab-resursseja lukuun ottamatta (käyttöalue `Self` tai `ExternalContent`). Kirjoittaminen tarkoittaa kirjoitusmetodeja ja muita tilaa muuttavia metodeja. Ne hyväksyvät vain oman esineesi sisällä olevia objekteja (käyttöalue `Self`). Jos jäsenellä on oma tunnusmerkintä, tarkista sen merkitys kyseisen tyypin sivulta [Tyyppiviitteestä](/wasm/api/types/).

| Tyyppi | Toimii esineessä | Vain maailmassa (esineessä tynkä) | Ei sidontaa |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Kaikki kyselyt (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). `IgnoreCollision` vaatii, että molemmat törmäyttimet ovat esineessäsi. Voit lukea `gravity`-asetuksen ja muut asetukset. | Arvon `Physics.gravity` asettaminen | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (puuttuvat CCK-moduulista, joten käännös epäonnistuu) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Jokainen näistä on isäntäkutsu. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, kaikki lukumetodit, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` ja muut muunnokset. Kirjoitusmetodit toimivat vain esineesi sisällä olevalla kameralla. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom` ja komentopuskurit | `CVR.CVRCamera` (katso [CVR:n kamerat](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Voit lukea mitä tahansa skenen objektia (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Vain esineesi sisäisiä objekteja voi muuttaa (`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktorit | Arvo- ja apuobjektit (`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()` ja `new NavMeshPath()`) | `new Material(...)`, `new Mesh()`, kaikki `new Texture2D(...)`-muodot, `new PhysicMaterial(...)` (sidonta on poistettu kokonaan), `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Tyngäksi korvattu konstruktori palauttaa objektin, jonka kahva on `0`. Tulos läpäisee null-tarkistuksen, vaikka kahva ei viittaa todelliseen objektiin. | |
| `UnityEngine.Animator` | `GetFloat`, `GetBool` ja `GetInteger` toimivat kaikissa skenen Animator-komponenteissa. `SetFloat`, `SetBool` ja `SetTrigger` toimivat esineesi sisällä olevissa Animator-komponenteissa. | | |
| `UnityEngine.Input` | | Kaikki jäsenet. Palauttaa `0`, `false` tai tyhjän merkkijonon. | |
| `CVR.CVRInput` | Kaikki lukukutsut (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown` ja `WasButtonDown`). Katso huomautukset sivulta [CVR:n syötteet](/wasm/api/cvr-input/). | `Set*`-metodit muuttavat vain skriptisi omaa kopiota. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` ja `SetOriginRotation` on sidottu, mutta ne aiheuttavat `NotImplementedException`-poikkeuksen. |
| `CVR.AvatarPoint` | Kaikki kymmenen lukumetodia (katso [CVR:n isäntäfunktiot](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform` ja `SetCollisionExcludeLayers`. `Destroy` toimii vain esineen maailmaan tuoneen pelaajan peliasiakkaassa. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unityn tapahtumat | `Start`, `Update`, `FixedUpdate`, laukaisu- ja törmäystapahtumat, `OnInputReady` sekä pelaaja- ja esinetapahtumat | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` ja muut `OnMouse*`-tapahtumat jäävät aina välittämättä. Katso [Tapahtumat](/wasm/events/#mouse-events). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Kaikki jäsenet | |

Myös säteen ottavat ylikuormitukset toimivat. Käytössä ovat sekä `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` että lähtöpisteen ja suunnan ottavat muodot. `Ray` ja `RaycastHit` ovat tavallisia tietuerakenteita, jotka kopioidaan lineaarisen muistin kautta. Kaikki kyselyt, jotka hyväksyvät Unityssa `QueryTriggerInteraction`-argumentin, hyväksyvät sen myös täällä ja välittävät sen sellaisenaan.

## Tähtää pelaajan näkymästä

`Camera.main` on sidottu esineille, ja se palauttaa pelin pääkameran eli paikallisen pelaajan näkymän. Peli tähtää omalla työpöytätilan osoittimellaan kameran `Camera.main` avulla (`ABI_RC.Core.InteractionSystem.ControllerRay`), ja tässä tilassa kameran etusuunta kulkee tähtäinristikon läpi. Koska kamera on esineesi ulkopuolella, sen käyttöalue on `ExternalContent`. Voit lukea arvot `transform.position` ja `transform.forward`, mutta mikä tahansa kirjoitus aiheuttaa poikkeuksen.

Varalla on `LocalPlayer.PlayerObject.GetViewPoint()`. Se palauttaa avatarin katselupisteessä olevan Transform-komponentin, jonka vanhempi on pääluu. Sen etusuunta kääntyy pääluun mukana. Se, vastaako pääluun pystykallistus tarkalleen työpöytätilan kameran pystykallistusta, riippuu avatarista ja IK:sta. Tarkkaa vastaavuutta ei ole varmistettu. Jos pelaajalla ei ole humanoidiavataria, katselupiste on 1,6 m pelaajan juuriobjektin yläpuolella ja osoittaa sen etusuuntaan ilman pystykallistusta. Kun tähtäyksen pitää osua tähtäinristikkoon, käytä `Camera.main`-kameraa.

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

## Lue napsautukset työpöytätilassa ja VR:ssä

Työpöytätilassa pelin oletusnäppäinsidonnat liittävät hiiren vasemman painikkeen toimintoon Interact ja oikean painikkeen toimintoon Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` käyttää toimintoja kohteesta `DesktopControls`). Näistä saadaan kentät `CVRInput.InteractRight` ja `CVRInput.GripRight` sekä bitit `CVRButton.InteractRight` ja `CVRButton.GripRight`. VR:ssä samojen kenttien arvot tulevat oikean ohjaimen liipaisimesta ja tarttumispainikkeesta. `CVRInput` kirjoitetaan jokaisessa syötepäivityksessä kaikkiin virtuaalikoneisiin, myös esineiden virtuaalikoneisiin.

Tunnista painallukset vertaamalla nykyistä syötepäivitystä edelliseen. CCK:n nykyisessä moduulissa `WasPressedThisFrame` ja `WasReleasedThisFrame` palauttavat molemmat toden aina, kun tila muuttuu. Siksi niillä ei voi erottaa painallusta vapautuksesta. Katso [CVR:n syötteet](/wasm/api/cvr-input/#caveats-in-module-0086).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` ei kerro, onko valikko auki tai kirjoittaako käyttäjä parhaillaan. Jos skriptin pitää sivuuttaa valikkoon tarkoitetut napsautukset, lisää esineeseen `CVRParameterStream`, joka kirjoittaa arvot `IsAnyMenuOpen`, `ChatBoxIsTyping` ja `GrippedObjectRight` Animator-komponenttiin. Lue ne skriptissä kutsulla `Animator.GetFloat`. Sama parametrivirta voi kirjoittaa myös arvot `TriggerRightValue` ja `GripRightValue`. Peli lukee ne samoista syötteenhallinnan kentistä kuin arvot `CVRInput.InteractRight` ja `CVRInput.GripRight`. On vielä varmistamatta, nollaako peli nämä syötteet valmiiksi, kun kohdistus on valikossa.

`UnityEngine.Input.GetMouseButton` ei tee esineessä mitään. Esineen linkittäjä ei sido yhtäkään `Input`-jäsentä, joten kutsu palauttaa aina `false`.

## Tee sädetesti esineestä

Tässä esimerkissä vain esineen maailmaan tuoneen pelaajan kopio käsittelee syötettä. Säde lähtee pelaajan näkymästä ja jokainen osuma tarkistetaan ennen kuin skripti etenee objektihierarkiassa.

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

Käyttöaluetarkistus kattaa poikkeustapaukset. Pelin nykyisessä koontiversiossa kaikki skenen olemassa olevat objektit, myös pelaajat ja pelin omat tunnisteella `ABI_INTERNAL_OBJECT` merkityt objektit, saavat käyttöalueen `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Niiden Transform-komponenttia saa siis lukea. Kaikki lukukutsut hylkäävät kahvan, jonka käyttöalue on `None` (prefab-resurssi). Jos törmäytin tuhoutuu osuman saamisen jälkeen, seuraava siihen kohdistuva kutsu aiheuttaa `WasmInvalidHandleException`-poikkeuksen. `GetScopeContext` palauttaa tällaiselle törmäyttimelle arvon `None`. Tarkistus maksaa yhden isäntäkutsun ja estää odottamatonta osumaa aiheuttamasta poikkeusta kesken syötteen käsittelyn. Kirjoittaminen vaatii edelleen käyttöalueen `Self`, joten tarkista bitti ennen kuin siirrät osumakohdetta tai vaihdat sen tilaa.

Pelin käyttöalueen luettelotyyppi määrittelee myös arvon `GameInternal` (4). Nykyisessä pelin koontiversiossa mikään suorituspolku ei aseta sitä, eikä nimeä ole CCK-moduulin luettelotyypin kopiossa. Jotkut esineiden tekijät ovat ilmoittaneet käyttöoikeusvirheistä käsitellessään pelaajan tai sädetestin osumakohteen Transform-komponenttia. Nykyisessä koontiversiossa lukukutsu ei aiheuta tätä virhettä. Jos saat sen, tarkista, oliko kyseessä kirjoitus tai oliko objekti jo tuhoutunut.

## Vain omistajalle tarkoitettu toiminta

Esineen skripti ajetaan kaikissa peliasiakkaissa, joihin esine on ladattu. `WasmUtils.GetOwnerContext()` palauttaa arvon `CVRScriptOwnerContext.Self` esineen maailmaan tuoneen pelaajan peliasiakkaassa, ja arvon `Other` kaikissa muissa. Lue syötettä, siirrä esinettä ja lähetä ohjaavan pelaajan viestejä vain, kun arvo on `Self`. `Prop.Destroy()` hylätään joka tapauksessa peliasiakkaissa, joissa arvo on `Other`. Kaikki tarkistukset löydät sivulta [Käyttöoikeudet](/wasm/permissions/).

## Tilan synkronointi myöhemmin liittyville

Pelin oma esineiden synkronointi toimii erillään skriptin verkkoliikenteestä eikä kuluta skriptin budjettia. Koodista ei ole varmistettu, synkronoiko peli juuriobjektin liikkeen, jos vain skripti siirtää sitä. Sisällöntuottajien mukaan synkronointi toimii, jos esineessä ajetaan myös `CVRParameterStream`-komponenttia esineen maailmaan tuoneen pelaajan peliasiakkaassa. Testaa toiminta instanssissa ennen kuin luotat siihen.

Muut skriptin määrittämät tiedot, kuten valinta, pistemäärä tai järjestys, pysyvät paikallisina, kunnes lähetät ne kutsulla `Networking.SendMessage`. Jokaisella esineen virtuaalikoneella on oma budjetti, joka sallii 8 KB/s:n jatkuvan lähetyksen, 32 KB:n lähetyspiikit ja 256 KB:n jonon. Isäntä ei pidä viestihistoriaa, joten myöhemmin esineen lataava peliasiakas ei saa aiemmin lähetettyjä viestejä. Pyydä nykyinen tila `Start`-metodissa esineen maailmaan tuoneelta pelaajalta samaan tapaan kuin [Nopanheitin](/wasm/examples/prop/dice-roller/)-esimerkissä. Tarkemmat rajat ja ehdot, joilla viesti voidaan hylätä ilman ilmoitusta ovat sivulla [Verkkoliikenne](/wasm/networking/#props).

## Miksi kutsu ei tee mitään eikä anna virhettä

Käy todennäköiset syyt läpi tässä järjestyksessä.

1. Kutsu on tarkoitettu vain maailmaan, joten esineen linkittäjä korvaa sen tyngällä (`Input`, `Physics.gravity`-arvon asettaminen, `Instantiate`, `new Material(...)` ja `FileStorage`).
2. Peli ei välitä tapahtumaa (`OnMouse*`).
3. Kirjoitusmetodi kohdistuu esineesi ulkopuoliseen objektiin. Kutsu aiheuttaa poikkeuksen, jonka näet lokista `Player.log`.
4. Viesti hylättiin verkkoliikenteen budjetin vuoksi. `Networking.WillMessageBeDropped` kertoo sen etukäteen.
5. Koodi ajetaan toisen pelaajan kopiossa, jossa omistajuustarkistus lopettaa käsittelyn heti.

Koontivaiheen ongelmat löydät sivulta [Vianmääritys](/wasm/troubleshooting/).

## Kustannus ruutua kohti

Esineen virtuaalikone saa kutsua kohti vähintään 2 ms ja enintään 50 ms laskenta-aikaa 500 ms:n aikavarannosta, johon palautuu 50 ms laskenta-aikaa sekunnissa. Katso [Rajoitukset](/wasm/limits/). Jokainen Unity-jäsen on isäntäkutsu, myös jokainen `RaycastHit`-lukumetodi. Lue siksi `hit.point` kerran paikalliseen muuttujaan. `Physics.OverlapSphere`, `OverlapBox` ja `OverlapCapsule` varaavat joka kutsulla uuden taulukon. Päällekkäisyystesteille ei ole NonAlloc-muotoa, joten aja niitä mahdollisuuksien mukaan ajastimella. Jos tarvitset useita osumia joka ruudussa, käytettävissä ovat sidonnat `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` ja `CapsuleCastNonAlloc`.

Pidä `Camera.main`, `LocalPlayer.PlayerObject` ja katselupiste välimuistissa, mutta päivitä ne sekunnin tai parin välein. Pääkamera voi vaihtua, kun pelaaja siirtyy työpöytätilasta VR:ään tai takaisin. [Suorituskyky](/wasm/performance/) käsittelee kustannukset tarkemmin.

## Katso myös

[Esineen kontekstiesimerkit](/wasm/examples/prop/) näyttää, mitkä ratkaisut toimivat esineissä ja mitä kannattaa välttää. [Rajapinnan sidonnat](/wasm/api/bindings-surface/) antaa hakea kaikkia jäseniä. [Skriptien kirjoittaminen tekoälyn avulla](/wasm/ai-assisted-authoring/) sisältää ohjeistuksen koodiassistenteille.
