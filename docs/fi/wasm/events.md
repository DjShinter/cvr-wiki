---
title: Tapahtumat
description: Kaikki ChilloutVR:n WASM-skriptien vastaanottamat tapahtumat, niiden allekirjoitukset, laukaisuajankohdat, peliasiakkaat ja sisältötyypit sekä toimimattomat Unity-tapahtumat ja suoritusjärjestys.
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "e9b3b6bbe564"
---

Skripti vastaanottaa tapahtuman, kun siinä on tapahtuman nimeä ja allekirjoitusta vastaava metodi, samaan tapaan kuin Unity kutsuu luokan `MonoBehaviour` metodia `Update`. Tällä sivulla luetellaan kaikki pelin lähettämät tapahtumat, niiden laukaisuajankohdat ja käyttökohteet sekä Unity-tapahtumat, jotka kääntyvät mutta eivät koskaan suoritu ChilloutVR:ssä.

## Tapahtumien vastaanottaminen [#how-your-script-receives-events]

Kirjoita instanssimetodi, jonka nimi ja parametrit vastaavat täsmälleen alla olevia taulukoita. Metodi voi olla `private`. Jätä määre `override` pois, sillä se aiheuttaa käännösvirheen. Oikeanniminen metodi kääntyy myös väärillä parametrityypeillä, mutta kutsu epäonnistuu ajon aikana ja lokiin tulee virhe. Kopioi siis allekirjoitukset täsmälleen.

Tapahtumametodit voivat olla usean skriptin yhteisessä kantaluokassa. Merkitse ne silloin määreellä `protected`, sillä koonnissa kantaluokan `private`-metodia ei voi kutsua ja koonti epäonnistuu virheeseen `CS0122`.

Tapahtumia ei välitetä verkon kautta. Kukin peliasiakas laukaisee tapahtumat omalle sisältökopiolleen. Taulukoissa kerrotaan, millä peliasiakkailla kukin tapahtuma laukeaa. Ellei toisin mainita, kaikki tapahtumat laukeavat maailman, propin ja avatarin skripteissä. Avatarin skripti ei kuitenkaan voi käyttää niiden sisältä suurinta osaa rajapinnasta (katso [Avatarien skriptit](permissions.md#avatar-scripts)). Peli ohittaa tapahtumat, joita yksikään sisällön skripti ei määritä, yhtä poikkeusta lukuun ottamatta. Kun yksikin sisällön skripti on käytössä, peli kutsuu moduulia tapahtumille `Update`, `LateUpdate`, `FixedUpdate` ja kolmelle `Post`-tapahtumalle riippumatta siitä, määrittääkö mikään skripti niitä.

## Elinkaaritapahtumat [#lifecycle-events]

| Tapahtuma | Allekirjoitus | Laukaisuajankohta |
| --- | --- | --- |
| `Awake` | `void Awake()` | Kerran, kun objekti aktivoituu ensimmäisen kerran. Kaikilla sisällön skripteillä on jo Inspectorissa asetetut arvot. |
| `OnEnable` | `void OnEnable()` | Joka kerta, kun komponentti otetaan käyttöön aktiivisessa objektissa. |
| `Start` | `void Start()` | Kerran, ennen käytössä olevan skriptin ensimmäistä `Update`-kutsua. |
| `OnDisable` | `void OnDisable()` | Joka kerta, kun komponentti tai sen objekti poistetaan käytöstä, sekä ennen `OnDestroy`-kutsua. |
| `OnDestroy` | `void OnDestroy()` | Kun objekti tuhotaan tai sisältö poistetaan. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Pelissä kerran latauksen yhteydessä, heti Inspectorissa asetettujen arvojen käyttöönoton jälkeen ja ennen `Awake`-kutsua. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Unity-editorissa koonnin aikana juuri ennen Inspector-arvojen tallennusta. Ei koskaan pelissä. |

[Ajonaikainen elinkaari](runtime-lifecycle.md) esittää koko suoritusjärjestyksen ja kertoo, mitä tapahtuu sisällön poistuessa. Sivulla [Serialisointi](serialization.md#running-code-around-serialization) on esimerkki kahdesta serialisointitapahtumasta.

## Ruututapahtumat [#frame-events]

| Tapahtuma | Allekirjoitus | Laukaisuajankohta |
| --- | --- | --- |
| `Update` | `void Update()` | Kerran ruudussa. |
| `LateUpdate` | `void LateUpdate()` | Kerran ruudussa, animaation jälkeen. |
| `FixedUpdate` | `void FixedUpdate()` | Jokaisella fysiikka-askeleella, nolla tai useita kertoja ruudussa. Askeleen pituus riippuu pelaajan ruudunpäivitysnopeuden asetuksesta tai VR-lasien virkistystaajuudesta. Lue siis `Time.fixedDeltaTime`. |
| `PostUpdate` | `void PostUpdate()` | Kun peli ja kaikki muut skriptit ovat suorittaneet `Update`-vaiheen loppuun. |
| `PostLateUpdate` | `void PostLateUpdate()` | `LateUpdate`-vaiheen jälkeen, kun peli on asettanut kaikkien pelaajien asennot kyseiselle ruudulle. Lue luiden ja katselupisteiden lopulliset sijainnit tässä vaiheessa. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Jokaisen fysiikka-askeleen jälkeen, kun kaikki `FixedUpdate`-kutsut on suoritettu. |
| `OnInputReady` | `void OnInputReady()` | Kerran ruudussa, kun peli on kerännyt syötteet. Lue `CVRInput` tässä vaiheessa. Tässä tapahtumassa asetetut korvaavat syötearvot otetaan käyttöön vain maailman skripteistä (katso [CVR Input](api/cvr-input.md)). |

Ruututapahtumat välittyvät kaikille aktiivisissa objekteissa käytössä oleville skripteille jokaisella peliasiakkaalla.

## Fysiikkatapahtumat [#physics-events]

Unity lähettää nämä tapahtumat skripteille, jotka ovat törmäyttimen GameObjectissa tai sen `Rigidbody`-komponentin GameObjectissa, johon törmäytin kuuluu. Kuten Unityssa, tapahtumat välittyvät myös käytöstä poistetuille skripteille.

| Tapahtuma | Allekirjoitus | Laukeaminen pelin nykyisessä buildissa |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Kyllä, törmäyttimille, jotka eivät kuulu pelaajalle eivätkä propille. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Kyllä, samoille törmäyttimille jokaisella fysiikka-askeleella, kun ne ovat alueella. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | Kyllä, samoille törmäyttimille. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | Kyllä, törmäyttimille, jotka eivät kuulu pelaajalle eivätkä propille. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | Kyllä, samoille törmäyttimille. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | Kyllä, samoille törmäyttimille. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)` ja vastaavasti muille | Ei koskaan. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)` ja vastaavasti muille | Ei koskaan. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Ei koskaan. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | Ei koskaan. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | Ei koskaan. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | Ei koskaan. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | Ei koskaan. |

Kun pelaajan törmäytin tai jokin propin törmäyttimistä koskettaa skriptin objektin törmäytintä, peli lähettää alla kuvatun [pelaajatapahtuman](#player-events) tai [propin tapahtuman](#prop-events). Kyseisestä kosketuksesta ei laukea `OnTriggerEnter`- eikä `OnCollisionEnter`-tapahtumaa.

## Renderöintitapahtumat [#rendering-events]

| Tapahtuma | Allekirjoitus | Laukeaminen pelin nykyisessä buildissa |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | Kyllä, objektissa, jossa on renderöijä, kun jokin kamera alkaa nähdä objektin. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | Kyllä, kun yksikään kamera ei enää näe objektia. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | Kyllä, jokaiselle kameralle, joka on aikeissa renderöidä objektin. |
| `OnRenderObject` | `void OnRenderObject()` | Kyllä, kun kamera on renderöinyt skenen. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()` ja vastaavasti muille | Ei koskaan. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | Ei koskaan. |

Renderöintitapahtumat suoritetaan kerran kameraa kohti. Yhden ruudun aikana voidaan renderöidä usealla kameralla (esimerkiksi peilit ja kannettava kamera), joten pidä niiden työmäärä mahdollisimman pienenä.

## Animaatio-, ääni- ja Transform-tapahtumat [#animation-audio-and-transform-events]

| Tapahtuma | Allekirjoitus | Laukeaminen pelin nykyisessä buildissa |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | Kyllä, objektissa, jossa on `Animator`. Kuten Unityssa, Animator lakkaa tällöin käyttämästä juuriliikettä automaattisesti. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | Ei koskaan. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | Ei koskaan. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | Ei koskaan. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | Ei koskaan. |

## Hiiritapahtumat [#mouse-events]

`OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton` ja `OnMouseDrag` kääntyvät, mutta eivät koskaan laukea missään sisältötyypissä, työpöytätilassa tai VR:ssä. Reagoi napsautuksiin käyttämällä käyttöliittymän `Button`-komponenttia tai CVR Interactable -komponenttia, joka kutsuu skriptin metodia (katso [Skriptien kutsuminen Unity-tapahtumista](unity-events-rewiring.md)), tai lue `CVRInput` ja tee sädetesti itse (katso [Propien skriptausopas](prop-scripting.md#raycasting-from-a-prop)).

## Pelaajatapahtumat [#player-events]

| Tapahtuma | Allekirjoitus | Laukaisuajankohta |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | Jokaisella peliasiakkaalla, kun pelaaja liittyy instanssiin. Maailman skripti saa tapahtuman myös paikallisesta pelaajasta ja kaikista instanssissa ennestään olevista pelaajista, koska peliasiakas lataa maailman ennen instanssiin yhdistämistä. Propin tai avatarin skripti saa tapahtuman vain sisällön latautumisen jälkeen liittyvistä pelaajista. Lue muut pelaajat kutsulla `Player.GetAllPlayers()` metodissa `Start` ja ohita jo tiedossa olevat pelaajat. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | Jokaisella peliasiakkaalla, kun pelaaja poistuu, sekä paikallisen pelaajan osalta, kun paikallinen peliasiakas katkaisee yhteyden instanssiin. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | Jokaisella peliasiakkaalla, kun kuka tahansa pelaaja palaa aloituspisteeseen. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | Kun pelaajan törmäytin saapuu samalla GameObjectilla kuin skripti olevalle laukaisualueelle, jokaisella peliasiakkaalla, jolla Unity havaitsee sen. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | Jokaisella fysiikka-askeleella, kun pelaaja pysyy alueella. Skriptissä on oltava lisäksi `OnTriggerStay(Collider)`, vaikka tyhjänä metodina, tai tapahtuma ei koskaan laukea. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | Kun pelaaja poistuu laukaisualueelta. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | Kun pelaajan törmäytin osuu skriptin GameObjectin törmäyttimeen. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | Kosketuksen ajan. Skriptin on määritettävä myös `OnCollisionStay(Collision)`. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | Kun kosketus päättyy. |

Kolme ensimmäistä tapahtumaa välittyvät kaikille käytössä oleville skripteille, jotka määrittävät ne. Laukaisu- ja törmäystapahtumat välittyvät vain kosketetun GameObjectin skriptille, eikä niistä käy ilmi, mitä objektin törmäytintä kosketettiin. Sijoita alueet omiin GameObjecteihinsa, jos ne pitää erottaa toisistaan. Tapahtumassa saatu `Player` voi viitata pelaajaan, joka on jo poistunut instanssista, kun viitettä käytetään. Aloita siis tapahtumankäsittelijä lausekkeella `if (player == null) return;`.

## Propien tapahtumat [#prop-events]

| Tapahtuma | Allekirjoitus | Laukaisuajankohta |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | Jokaisella peliasiakkaalla, kun minkä tahansa propin tuonti instanssiin valmistuu. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | Jokaisella peliasiakkaalla, kun mikä tahansa prop poistetaan. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | Kun propin törmäytin saapuu skriptin GameObjectin laukaisualueelle. `other` on propin törmäytin. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | Sen pysyessä alueella. Skriptin on määritettävä myös `OnTriggerStay(Collider)`. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | Kun se poistuu alueelta. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | Kun propin törmäytin osuu skriptin GameObjectin törmäyttimeen. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | Kosketuksen ajan. Skriptin on määritettävä myös `OnCollisionStay(Collision)`. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | Kun kosketus päättyy. |

Esimerkki maailman tai propin laukaisualueen skriptistä, joka käsittelee pelaajat, propit ja kaikki muut kohteet.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

// Put this on the GameObject that has the trigger collider.
public partial class TriggerZone : WasmBehaviour
{
    void OnPlayerTriggerEnter(Player player)
    {
        if (player == null) return;   // the player may already be gone
        Debug.Log("[Zone] player entered: " + player.GetNetworkId());
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player == null) return;
        Debug.Log("[Zone] player left: " + player.GetNetworkId());
    }

    void OnPropTriggerEnter(Prop prop, Collider other)
    {
        Debug.Log("[Zone] prop " + prop.GetName() + " entered with " + other.name);
    }

    // Only colliders that belong to neither a player nor a prop arrive here.
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Zone] collider entered: " + other.name);
    }

    // Needed as well when you use OnPlayerTriggerStay or OnPropTriggerStay.
    void OnTriggerStay(Collider other) { }

    void OnPlayerTriggerStay(Player player) { }
}
```

## Portaalitapahtumat [#portal-events]

| Tapahtuma | Allekirjoitus | Laukaisuajankohta |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | Jokaisella peliasiakkaalla, kun portaali ilmestyy instanssiin. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | Jokaisella peliasiakkaalla, kun portaali sulkeutuu. |

## Instanssin omistaja ja verkkoviestit [#instance-owner-and-network-messages]

| Tapahtuma | Allekirjoitus | Laukaisuajankohta |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Jokaisella peliasiakkaalla, kun pelipalvelin ilmoittaa instanssin omistajan vaihtuneen. |

Älä käytä tapahtumaa `OnInstanceOwnerChange` tai metodia `Networking.GetInstanceOwner()` ohjausvastuussa olevan peliasiakkaan valintaan. `GetInstanceOwner()` ei palauta oikeaa pelaajaa pelin nykyisessä buildissa, ja tapahtuma ilmoittaa vain pelipalvelimen ilmoittamista vaihdoksista. Omistaja voi siis jäädä skriptille tuntemattomaksi. Toimiva malli on kuvattu sivulla [Verkkoliikenne](networking.md#authority-patterns).

Verkkoviesteille ei ole tapahtumametodia. Tilaa `Networking.OnReceiveMessage` itse ja peru tilaus, kun skripti poistuu.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class NetListener : WasmBehaviour
{
    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        BufferReader reader = new BufferReader(message);
        reader.Read(out int value);
        Debug.Log("[Net] " + sender.GetNetworkId() + " sent " + value);
    }
}
```

Delegaatti laukeaa jokaisesta sisällön vastaanottamasta viestistä riippumatta siitä, onko tapahtuman tilannut skripti käytössä. Sivulla [Verkkoliikenne](networking.md) käsitellään viestien lähetystä, rajoituksia ja myöhemmin liittyviä pelaajia.

## Maailman käyttöoikeustapahtuma [#world-permissions-event]

| Tapahtuma | Allekirjoitus | Laukaisuajankohta |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` tai `void OnWorldPermissionsChanged(WorldPermissions permissions)` | Maailman skripteissä kerran maailman latautuessa pelaajan tallentamilla valinnoilla ja uudelleen aina, kun pelaaja ottaa käyttöön uudet valinnat. Pelin nykyisessä buildissa myös avatarin käyttäjän oma kopio avatarista vastaanottaa tapahtuman. Propit ja muiden pelaajien kopiot avatarista eivät koskaan vastaanota sitä (katso [Maailman käyttöoikeudet](world-permissions.md#props-and-avatars)). |

`OnWorldPermissionsChanged` välittyy maailman kaikille skripteille riippumatta siitä, ovatko ne käytössä. Moduuli ei sieppaa tässä tapahtumassa aiheutuvia poikkeuksia. Poikkeus päättää kutsun, ja lokiin tulee `TrapException`. Sieppaa siis poikkeukset tapahtuman sisällä. Sivulla [Maailman käyttöoikeudet](world-permissions.md) selitetään pelaajalle näytettävä kysely ja sen kentät.

```csharp
using UnityEngine;
using WasmScripting;

public partial class PermissionsWatcher : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
    }

    // Also allowed without the parameter: void OnWorldPermissionsChanged()
    void OnWorldPermissionsChanged(WorldPermissions permissions)
    {
        Debug.Log("[Perms] file storage allowed: " + permissions.FileStorageApiAllowed);
    }
}
```

## Tapahtumat, jotka eivät koskaan suoritu [#events-that-never-run]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` ja `OnApplicationPause(bool)` ovat tyhjiä luokassa `WasmBehaviour`, joten niiden määrittämisellä ei ole vaikutusta. Editorin takaisinkutsut, kuten `OnValidate`, `Reset` ja `OnDrawGizmos`, suoritetaan komponentille Unity-editorissa, jossa skripti on tavallinen komponentti. Pelissä niitä ei koskaan suoriteta.

## Suoritusjärjestys [#execution-order]

`[DefaultExecutionOrder]` kääntyy, mutta sillä ei ole vaikutusta nykyisessä CCK:ssa. Koonti antaa kaikille skripteille saman järjestysarvon, joten saman tapahtuman sisällä skriptien suoritusjärjestykseen ei voi luottaa. Tämä koskee ruututapahtumia, `Post`-tapahtumia, tapahtumia `OnInputReady` ja `OnInstanceOwnerChange` sekä kaikille skripteille välitettäviä pelaaja-, propi- ja portaalitapahtumia. Sama pätee tapahtumiin `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` sekä laukaisu- ja törmäystapahtumiin, jotka Unity kutsuu objektikohtaisesti. Skriptien suoritusjärjestystä ei ole määritetty myöskään suhteessa pelin omiin järjestelmiin tai muuhun sisältöön. Kun yhden skriptin pitää suorittua ennen toista, anna ensimmäisen kutsua toista tai tee jälkimmäinen työvaihe `Post`-tapahtumassa, joka suoritetaan vasta kaikkien skriptien vastaavan vaiheen päätyttyä. Tässä maailman tai propin esimerkissä ohjaava skripti suorittaa ohjaamiensa skriptien vaiheen itse.

```csharp
using UnityEngine;
using WasmScripting;

// For a world or prop. The manager calls its followers itself, so they always
// run after it, whatever order the game sends Update in.
public partial class OrderedManager : WasmBehaviour
{
    public Follower[] followers;   // drag the objects with a Follower here
    public static int Tick;

    void Update()
    {
        Tick++;
        foreach (Follower follower in followers)
        {
            if (follower != null) follower.Step();
        }
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

// Has no Update of its own: OrderedManager calls Step once per frame.
public partial class Follower : WasmBehaviour
{
    public int lastTick;

    public void Step()
    {
        lastTick = OrderedManager.Tick;
    }
}
```

Jos skripti aiheuttaa jossakin yhteisessä tapahtumassa poikkeuksen eikä sieppaa sitä, skriptit, jotka eivät vielä olleet ehtineet suorittua, jäävät kyseisessä ruudussa ilman tapahtumaa (katso [Skriptien suoritus](architecture.md#when-your-script-throws)).

## Skriptin metodien kutsuminen Unity-tapahtumista [#calling-your-methods-from-unity-events]

Maailmassa tai propissa käyttöliittymän `Button`, `Toggle`, `Slider` tai CVR Interactable -komponentti voi kutsua skriptin metodia, kun kytkentä tehdään Inspectorissa. Metodin on oltava `public`, sillä on oltava attribuutti `[ExternallyVisible]` ja sen on otettava joko nolla argumenttia tai yksi argumentti, jonka tyyppi on `int`, `float`, `string`, `bool` tai `UnityEngine.Object`. Animaatiotapahtumat eivät voi kutsua sitä suoraan. Sivulla [Skriptien kutsuminen Unity-tapahtumista](unity-events-rewiring.md) kerrotaan, miten kytkentä tehdään ja mitä tarkistaa, jos kutsu ei tee mitään.

## Aiheesta lisää [#related]

[Ajonaikainen elinkaari](runtime-lifecycle.md) järjestää tapahtumat latauksesta poistoon, [Skriptin käyttöoikeudet](permissions.md) selittää, miksi tapahtuman sisällä tehty kutsu voi aiheuttaa poikkeuksen, ja [Suorituskyky](performance.md) auttaa pitämään ruututapahtumien työmäärän pienenä.
