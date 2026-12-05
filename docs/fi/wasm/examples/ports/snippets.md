---
title: UdonSharp-koodikatkelmien sovitukset
description: "Kuusi lyhyttä UdonSharp-esimerkkiä VRChatin ohjeista ja niiden CVR WASM -sovitukset pyörivästä kuutiosta käyttäytymiskomponenttien väliseen viestintään."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Nämä kuusi UdonSharp-koodikatkelmaa tulevat yleensä vastaan ensimmäisinä, kun opettelet skriptaamaan VRChat-maailmoja. Jokaisen rinnalla on CVR WASM -sovitus ja selitys siihen tehdyistä muutoksista.

## 1. Pyörivä kuutio

Kuutio pyörii Y-akselin ympäri 90 astetta sekunnissa. Tämä on esimerkeistä helpoin sovittaa, sillä vain kantaluokka vaihtuu. Tässä on alkuperäinen UdonSharp-koodi.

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

Sama CVR WASMilla.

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

`UdonSharpBehaviour` vaihtuu luokkaan `WasmBehaviour`. Merkitse luokka määreellä `partial`, sillä sidontaluokka tuottaa luokan toisen osan.

Lähdekoodi on tiedostossa [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Pelaajan asetukset

Tämä esimerkki toimii nykyään lähes sellaisenaan. VRChatin maailman skriptit säätävät pelaajaa metodeilla `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` ja `SetGravityStrength`, jotka kuuluvat rajapintaan `VRCPlayerApi`. CVR:ssä paikallisen pelaajan liikeohjain on `LocalPlayer.CharacterController`. Sillä on metodit `SetJumpImpulse`, `SetMaxWalkSpeed` ja `SetOverrideGravity`, mutta juoksunopeudelle ei ole omaa kirjoitusmetodia. Sovitus palauttaa liikeohjaimen asetukset metodissa `OnDestroy`. Tässä ovat UdonSharpin kutsut.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Tässä on lähin vastine CVR WASMilla.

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

`SetOverrideGravity` ottaa suuntaustilan `int`-arvona. Pelin `GravitySystem.PlayerAlignmentMode`-arvot ovat `Auto` (0), `Disabled` (1), `Instantly` (2) ja `Custom` (3).

Lähdekoodi on tiedostossa [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Vuorovaikutus

Kun napsautat GameObject-objektia, se poistuu käytöstä. Tässä on UdonSharp-versio.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

Sama CVR WASMilla.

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

CVR:ssä ei ole ylikirjoitettavaa `Interact()`-metodia. Lisää objektiin CCK:n `CVRInteractable` ja sille `OnInteractDown`-toiminto sekä `MethodCall`-operaatio. Aseta operaation UnityEventin kohteeksi `OnInteracted`, jonka on oltava `public` ja `[ExternallyVisible]`. [Unity-tapahtumien uudelleenkytkentä](../../unity-events-rewiring.md) kertoo, miten pysyvät kutsut välittyvät WASM-vierasmoduuliin.

Lähdekoodi on tiedostossa [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Pelaajan teleporttaus

Napsautus teleporttaa paikallisen pelaajan Transform-komponentin kohdalle. Tässä on UdonSharp-versio.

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

Sama CVR WASMilla.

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

`Networking.LocalPlayer.TeleportTo(...)` vaihtuu kutsuun `LocalPlayer.CharacterController.TeleportTo(...)`. CVR:ssä ei ole argumenttia aloitussuunnalle. Voit valita, interpoloidaanko siirtymä, palautetaanko pelaaja maanpintaan ja säilytetäänkö nykyinen nopeus. Tee kytkentä `CVRInteractable`-komponentilla samalla tavalla kuin vuorovaikutusesimerkissä.

Lähdekoodi on tiedostossa [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Pelaajien haku

Esimerkki listaa instanssin kaikki pelaajat. Tässä on UdonSharp-versio.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Sama CVR WASMilla.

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

Toteutukset eroavat näin.

| UdonSharp | CVR WASM |
| --- | --- |
| Kutsuja varaa taulukon pelaajien enimmäismäärän mukaan. | `Player.GetAllPlayers()` palauttaa uuden, pelaajamäärän kokoisen `Player[]`-taulukon. |
| Ominaisuus `.displayName` | Metodi `.GetUsername()` |
| Kutsuja ohittaa tyhjät paikat itse. | Tyhjiä paikkoja ei ole, mutta kevyt tarkistus ei haittaa. |

Jos haluat hakea vain muut pelaajat, käytä metodia `Player.GetRemotePlayers()`.

Lähdekoodi on tiedostossa [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Käyttäytymiskomponenttien välinen viestintä

Udon-esimerkki näyttää neljä tapaa välittää tietoa. Voit lukea toisen käyttäytymiskomponentin kentän, kutsua sen metodia, lähettää kaikille tai lähettää omistajalle. CVR:ssä omistajan tehtävän hoitaa skriptisi valitsema ohjaava pelaaja. WASMissa kentän luku ja metodikutsu ovat tavallista C#-koodia, ja verkkoviestit lähetetään erillisillä kutsuilla.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (suora pääsy kenttään, koska molemmat käyttäytymiskomponentit ovat samassa WASM-moduulissa) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` ja viestitunniste yhtenä tavuna |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Sovitus sijoittaa kaksi käyttäytymiskomponenttia (`CommsExample`, `AnotherExample`) samaan tiedostoon. Molemmat tilaavat tapahtuman `Networking.OnReceiveMessage` ja valitsevat käsittelijän viestin ensimmäisen tavun perusteella. `CommsExample.DoStuff()` lähettää viestin `MSG_NETWORK_EVENT_STUFF` kaikille. Kun viesti saapuu, `NetworkEventStuff()` muuttaa kenttää `other.publicBoolean`, kutsuu metodia `other.RunMethod()` ja lähettää viestin `MSG_DO_OWNER_STUFF` ohjaavalle pelaajalle. CVR:ssä objekteilla ei ole omistajaa, eikä `Networking.GetInstanceOwner()` palauta oikeaa pelaajaa pelin nykyisessä koontiversiossa. Siksi `GetAuthority()` hakee pelaajat metodilla `Player.GetAllPlayers()` ja valitsee pienimmän verkkotunnisteen. Näin jokainen peliasiakas valitsee saman pelaajan. [Verkkoliikenne](/wasm/networking#authority-patterns) kuvaa mallin tarkemmin.

Sovitus tarvitsee enemmän koodia kuin Udon-versio, koska moduulin reflektio on oletusarvoisesti pois käytöstä. Kirjoita koodiin, mikä metodi vastaa mitäkin viestitunnistetta. Kokoa viestit luokalla `BufferWriter` ja lue ne luokalla `BufferReader`.

Lähdekoodi on tiedostossa [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
