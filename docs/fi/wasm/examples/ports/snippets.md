---
title: UdonSharp-esimerkkien WASM-sovitukset
description: "Kuusi lyhyttä UdonSharp-esimerkkiä VRChatin ohjeista CVR WASM -sovituksineen, pyörivästä kuutiosta käyttäytymiskomponenttien väliseen viestintään."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Nämä kuusi koodikatkelmaa kuuluvat esimerkkeihin, joilla VRChat-maailmojen skriptausta yleensä aletaan opetella. Kunkin UdonSharp-katkelman rinnalla on CVR WASM -sovitus, jonka yhteydessä kerrotaan, mitä koodissa on muutettu.

## 1. Pyörivä kuutio [#1-spinning-cube]

Kuutio pyörii Y-akselin ympäri 90 astetta sekunnissa. Esimerkki on joukon yksinkertaisin sovittaa, koska muutos koskee vain kantaluokkaa. Alkuperäinen UdonSharp-toteutus on alla.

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

Alla on kuution CVR WASM -toteutus.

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

Vaihda kantaluokka `UdonSharpBehaviour` luokaksi `WasmBehaviour` ja käytä määrettä `partial`, sillä sidontaluokka tuottaa luokkamäärittelyn toisen osan.

Sovituksen lähdekoodi on tiedostossa [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Pelaajan asetukset [#2-player-settings]

Tämän esimerkin voi nyt sovittaa lähes sellaisenaan. VRChatin maailmaskriptit säätävät pelaajan hyppyä, kävely- ja juoksunopeutta sekä painovoimaa metodeilla `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` ja `SetGravityStrength`, jotka kuuluvat rajapintaan `VRCPlayerApi`. CVR:ssä paikallisen pelaajan liikeohjain `LocalPlayer.CharacterController` tarjoaa metodit `SetJumpImpulse`, `SetMaxWalkSpeed` ja `SetOverrideGravity`, mutta juoksunopeutta ei voi asettaa erikseen. Sovituksen `OnDestroy` palauttaa liikeohjaimen asetukset. Alla ovat alkuperäiset UdonSharp-kutsut.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Alla on lähin CVR WASM -vastine näille kutsuille.

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode 0 = Auto, matching the game's PlayerAlignmentMode.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

Metodille `SetOverrideGravity` annetaan pelaajan suuntaustila `int`-arvona. Pelissä tyypin `GravitySystem.PlayerAlignmentMode` arvot ovat `Auto` (0), `Disabled` (1), `Instantly` (2) ja `Custom` (3).

Sovituksen lähdekoodi on tiedostossa [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Vuorovaikutus [#3-interact]

Tässä esimerkissä GameObject poistuu käytöstä, kun sitä napsautetaan. Alla on UdonSharp-toteutus.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

Alla on vastaava CVR WASM -toteutus.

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

Koska CVR:ssä ei ole ylikirjoitettavaa `Interact()`-metodia, lisää objektiin CCK:n `CVRInteractable`-komponentti ja määritä siihen `OnInteractDown`-toiminto, johon kuuluu `MethodCall`-operaatio. Aseta operaation UnityEventin kohteeksi `OnInteracted`. Kohdemetodin on oltava `public`, ja sillä on oltava attribuutti `[ExternallyVisible]`. Pysyvien kutsujen välittymistä WASM-vierasmoduuliin käsitellään sivulla [Unity-tapahtumien uudelleenkytkentä](../../unity-events-rewiring.md).

Sovituksen lähdekoodi on tiedostossa [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Pelaajan teleporttaus [#4-teleport-player]

Kun objektia napsautetaan, paikallinen pelaaja teleportataan kohteen Transform-komponentin mukaiseen sijaintiin ja asentoon. Alla on UdonSharp-toteutus.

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

Alla on vastaava CVR WASM -toteutus.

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

Korvaa kutsu `Networking.LocalPlayer.TeleportTo(...)` kutsulla `LocalPlayer.CharacterController.TeleportTo(...)`. CVR:n kutsussa ei ole erillistä aloitussuunnan argumenttia, mutta siinä voi määrittää, interpoloidaanko siirtymä, kiinnitetäänkö pelaaja uudelleen maanpintaan ja säilytetäänkö senhetkinen nopeus. Kytke kutsu `CVRInteractable`-komponenttiin samalla tavalla kuin vuorovaikutusesimerkissä.

Sovituksen lähdekoodi on tiedostossa [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Pelaajien haku [#5-get-players]

Skripti luettelee kaikki instanssin pelaajat. Alla on UdonSharp-toteutus.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Alla on vastaava CVR WASM -toteutus.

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

Taulukossa verrataan pelaajalistan hakua ja käsittelyä kummassakin toteutuksessa.

| UdonSharp | CVR WASM |
| --- | --- |
| Kutsuja varaa taulukon pelaajien enimmäismäärän mukaan. | `Player.GetAllPlayers()` palauttaa uuden, pelaajamäärän kokoisen `Player[]`-taulukon. |
| Ominaisuus `.displayName` | Metodi `.GetUsername()` |
| Kutsuja ohittaa tyhjät paikat itse. | Tyhjiä paikkoja ei ole, mutta kevyt tarkistus ei haittaa. |

Hae pelkät muut pelaajat metodilla `Player.GetRemotePlayers()`.

Sovituksen lähdekoodi on tiedostossa [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Käyttäytymiskomponenttien välinen viestintä [#6-cross-behaviour-communication]

Udon-esimerkissä välitetään tietoa neljällä tavalla. Skripti lukee toisen käyttäytymiskomponentin kentän, kutsuu sen metodia, lähettää viestin kaikille tai osoittaa viestin omistajalle. CVR:ssä omistajan roolissa toimii skriptin valitsema ohjaava pelaaja. WASMissa kentän voi lukea ja metodia kutsua suoraan tavallisella C#-koodilla. Verkkoviesteihin tarvitaan edelleen erilliset lähetyskutsut.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (suora pääsy kenttään, koska molemmat käyttäytymiskomponentit ovat samassa WASM-moduulissa) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` ja viestitunniste yhtenä tavuna |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Sovituksen kaksi käyttäytymiskomponenttia (`CommsExample`, `AnotherExample`) ovat samassa tiedostossa. Molemmat tilaavat tapahtuman `Networking.OnReceiveMessage` ja käyttävät viestin ensimmäistä tavua viestitunnisteena, jonka perusteella ne valitsevat käsittelijän. Kun `CommsExample.DoStuff()` on lähettänyt viestin `MSG_NETWORK_EVENT_STUFF` kaikille, vastaanottajan `NetworkEventStuff()` muuttaa kentän `other.publicBoolean` arvoa, kutsuu metodia `other.RunMethod()` ja lähettää viestin `MSG_DO_OWNER_STUFF` ohjaavalle pelaajalle.

CVR:ssä objekteilla ei ole omia omistajia, eikä `Networking.GetInstanceOwner()` palauta pelin nykyisessä buildissa pelaajaa. Siksi `GetAuthority()` valitsee metodin `Player.GetAllPlayers()` palauttamista pelaajista sen, jolla on pienin verkkotunniste. Näin kaikki peliasiakkaat valitsevat saman pelaajan. Malli kuvataan tarkemmin sivulla [Verkkoliikenne](/wasm/networking#authority-patterns).

Sovitus tarvitsee väistämättä enemmän koodia kuin Udon-toteutus, sillä moduulissa reflektio on oletusarvoisesti pois käytöstä. Määritä käsittelevä metodi koodissa viestitunnisteen perusteella, jotta metodia ei tarvitse hakea nimellä. Kokoa viestit luokalla `BufferWriter` ja lue ne luokalla `BufferReader`.

Sovituksen lähdekoodi on tiedostossa [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
