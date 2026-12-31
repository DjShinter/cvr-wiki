---
title: UdonSharp-esimerkkien WASM-sovitukset
description: "Kuusi lyhyttä UdonSharp-esimerkkiä VRChatin ohjeista ja niiden CVR WASM -sovitukset pyörivästä kuutiosta käyttäytymiskomponenttien väliseen viestintään."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

VRChat-maailmojen skriptauksen opiskelu alkaa yleensä näistä kuudesta UdonSharp-esimerkistä. Jokaisen rinnalla on vastaava CVR WASM -sovitus ja kuvaus toteutuksen muutoksista.

## 1. Pyörivä kuutio [#1-spinning-cube]

Kuutio pyörii Y-akselin ympäri 90 astetta sekunnissa. Tämä on esimerkeistä helpoin sovittaa, sillä vain kantaluokka vaihtuu. Alkuperäinen UdonSharp-toteutus:

```csharp
using UnityEngine;
using UdonSharp;

public class RotatingCubeBehaviour : UdonSharpBehaviour
{
    private void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

CVR WASM -toteutus:

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinningCube : WasmBehaviour
{
    void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

Kantaluokan `UdonSharpBehaviour` tilalle tulee `WasmBehaviour`, ja luokan määritteeksi tarvitaan `partial`, koska CCK tuottaa luokan toisen osan koonnin yhteydessä.

Lähdekoodi on tiedostossa [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Pelaajan asetukset [#2-player-settings]

Tämä esimerkki on nykyään sovitettavissa lähes sellaisenaan. VRChatin maailmaskriptit säätävät pelaajan hyppyimpulssia, kävely- ja juoksunopeutta sekä painovoimaa metodeilla `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` ja `SetGravityStrength`, jotka kuuluvat tyyppiin `VRCPlayerApi`. CVR:ssä paikallisen pelaajan liikeohjain on käytettävissä ominaisuuden `LocalPlayer.CharacterController` kautta. Sen metodeihin kuuluvat `SetJumpImpulse`, `SetMaxWalkSpeed` ja `SetOverrideGravity`, mutta juoksunopeudelle ei ole omaa kirjoitusmetodia. Sovitus myös palauttaa liikeohjaimen asetukset metodissa `OnDestroy`. Alkuperäiset UdonSharp-kutsut:

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Lähin CVR WASM -vastine:

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode: 0 Auto, 1 Disabled, 2 Instantly, 3 Custom.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

`SetOverrideGravity` saa suuntaustilan `int`-arvona. Arvo `0` tarkoittaa tilaa Auto, `1` tilaa Disabled, `2` tilaa Instantly ja `3` tilaa Custom. Viimeinen argumentti määrää suuntausnopeuden Custom-tilassa. Pelaajan asetukset ovat käytettävissä maailma- ja prop-skripteissä. Kutsu pelin päättyessä metodia `LocalPlayer.CharacterController.Reset()`, jotta pelaajan liikkuminen palautuu normaaliksi.

Lähdekoodi on tiedostossa [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Vuorovaikutus [#3-interact]

GameObject poistuu käytöstä, kun sitä napsautetaan. UdonSharp-toteutus:

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

CVR WASM -toteutus:

```csharp
public partial class ClickMe : WasmBehaviour
{
    [ExternallyVisible]
    public void OnInteracted()
    {
        gameObject.SetActive(false);
    }
}
```

CVR:ssä ei ole ylikirjoitettavaa `Interact()`-metodia. Lisää objektiin CCK:n `CVRInteractable`-komponentti ja määritä `OnInteractDown`-toiminto, jossa on `MethodCall`-operaatio. Aseta sen UnityEventin kohteeksi `OnInteracted`, jonka on oltava `public` ja jolla on oltava attribuutti `[ExternallyVisible]`. Sivulla [Unity-tapahtumien uudelleenkytkentä](../../unity-events-rewiring.md) kuvataan, miten Inspectorissa määritetyt tapahtumat kutsuvat skriptin metodeja.

Lähdekoodi on tiedostossa [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Pelaajan teleporttaus [#4-teleport-player]

Napsautus teleporttaa paikallisen pelaajan kohteen Transform-komponentin mukaiseen paikkaan. UdonSharp-toteutus:

```csharp
public override void Interact()
{
    Networking.LocalPlayer.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        VRC_SceneDescriptor.SpawnOrientation.Default,
        false);
}
```

CVR WASM -toteutus:

```csharp
[ExternallyVisible]
public void OnInteracted()
{
    if (targetPosition == null) return;
    LocalPlayer.CharacterController.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        interpolate: false,
        updateGround: true,
        preserveVelocity: false);
}
```

Kutsu `Networking.LocalPlayer.TeleportTo(...)` vaihtuu kutsuun `LocalPlayer.CharacterController.TeleportTo(...)`. CVR:ssä ei ole argumenttia aloitussuunnan määrittämiseen. Valitse sen sijaan, interpoloidaanko siirtymä, kiinnitetäänkö pelaaja uudelleen maanpintaan ja säilytetäänkö nykyinen nopeus. Kytke kutsu `CVRInteractable`-komponentin kautta kuten vuorovaikutusesimerkissä.

Lähdekoodi on tiedostossa [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Pelaajien haku [#5-get-players]

Esimerkki luettelee kaikki instanssin pelaajat. UdonSharp-toteutus:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

CVR WASM -toteutus:

```csharp
Player[] players = Player.GetAllPlayers();
if (players == null) return;
for (int i = 0; i < players.Length; i++)
{
    Player p = players[i];
    if (p == null) continue;
    Debug.Log(p.GetUsername());
}
```

Toteutusten erot:

| UdonSharp | CVR WASM |
| --- | --- |
| Kutsuja varaa taulukon pelaajamäärän ylärajan mukaan. | `Player.GetAllPlayers()` palauttaa uuden, pelaajien todellista määrää vastaavan `Player[]`-taulukon. |
| Ominaisuus `.displayName` | Metodi `.GetUsername()` |
| Null-arvot on ohitettava itse. | Tyhjiä paikkoja ei ole, mutta yksinkertaisen tarkistuksen voi tehdä. |

Hae kaikki muut paitsi paikallinen pelaaja metodilla `Player.GetRemotePlayers()`.

Lähdekoodi on tiedostossa [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Käyttäytymiskomponenttien välinen viestintä [#6-cross-behaviour-communication]

Udon-esimerkki havainnollistaa neljää toimintatapaa. Se lukee toisen käyttäytymiskomponentin kentän, kutsuu sen metodia, lähettää viestin kaikille ja osoittaa viestin omistajalle (CVR:ssä skriptin valitsemalle ohjaavalle pelaajalle). WASMissa kaksi ensimmäistä onnistuvat tavallisella C#-koodilla. Verkkoviestejä varten tarvitaan erilliset kutsut.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (suora kentän käsittely, sillä molemmat käyttäytymiskomponentit kuuluvat samaan WASM-moduuliin) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` ja tunnistetavu |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Sovituksessa molemmat käyttäytymiskomponentit (`CommsExample`, `AnotherExample`) ovat samassa tiedostossa. Kumpikin tilaa tapahtuman `Networking.OnReceiveMessage` ja valitsee käsittelijän viestin alussa olevan tunnistetavun perusteella. `CommsExample.DoStuff()` lähettää viestin `MSG_NETWORK_EVENT_STUFF` kaikille. Vastaanottajan `NetworkEventStuff()` muuttaa kentän `other.publicBoolean` arvoa, kutsuu metodia `other.RunMethod()` ja lähettää viestin `MSG_DO_OWNER_STUFF` ohjaavalle pelaajalle. CVR:ssä objekteilla ei ole omia omistajia eikä `Networking.GetInstanceOwner()` palauta nykyisessä pelin buildissa todellista pelaajaa. Siksi `GetAuthority()` valitsee metodin `Player.GetAllPlayers()` palauttamista pelaajista sen, jolla on pienin verkkotunniste. Kaikki peliasiakkaat valitsevat näin saman pelaajan (katso [Verkkoliikenne](/wasm/networking#authority-patterns)).

Tämä edellyttää enemmän koodia kuin Udon-toteutus. Moduulissa ei oletusarvoisesti ole reflektiota, joten määritä koodissa kullekin tunnistetavulle vastaava metodi verkkoviestien käsittelyä varten. Kokoa viestit luokalla `BufferWriter` ja lue ne luokalla `BufferReader`.

Lähdekoodi on tiedostossa [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## Esimerkkien testaus [#testing-the-snippets]

Jokainen esimerkki on maailmaskripti. Lisää skripti testimaailman GameObjectiin, kytke sen tarvitsema `CVR Interactable` tai kentät ja käytä CCK:n koontityökalun Build & Test -toimintoa. Pyörivän kuution, pelaajan asetusten, vuorovaikutuksen ja teleporttauksen vaikutukset näkyvät heti. Pelaajien hakuesimerkki kirjoittaa pelin lokiin ([Pelin lokit](/logs/)). Käyttäytymiskomponenttien välisen viestinnän verkkotoiminnot näkyvät vasta, kun samassa instanssissa on toinen peliasiakas, joten lähetä maailma sitä testiä varten.
