---
title: Rajapinnan käytännöt
description: Miksi CVR-tyypit käyttävät Get- ja Set-metodeja, miksi Unity-tyypeillä on yhä ominaisuuksia ja mitkä WASM-rajapinnan osat ovat siirtyneet.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

CVR:n rajapinnat käyttävät erillisiä `Get*()`- ja `Set*()`-metodeja, jotta huomaat, että jokainen kutsu vaatii tietojen muuntamista rajapinnan yli. UnityEnginen ja kirjastojen rajapinnoissa ominaisuuksia käytetään tavalliseen tapaan. Rajapinta elää vielä suljetun testauksen aikana, ja yhteensopivuutta rikkovia muutoksia tulee silloin tällöin. Jos aiemmin ominaisuutena käyttämäsi jäsen on muuttunut metodiksi, tarkista sen nimi tältä sivulta.

## Käytettävissä olevat rajapinnat versiossa CCK 4.0.3-Preview.2-WASM

### CVR-tyyppien jäsenet ovat yleensä metodeja

CVR-tyypeissä jäsen on metodi, jos se palauttaa kääreeseen pakatun isännän objektin tai ylittää virtuaalikoneen rajan.

```csharp
// Player
string   userId    = player.GetUserId();
string   name      = player.GetUsername();
short    netId     = player.GetNetworkId();
GameObject rootGO  = player.GetGameObject();
AvatarPoint view   = player.GetViewPoint();
AvatarPoint voice  = player.GetVoicePoint();
Avatar   avatar    = player.GetWornAvatar();
Prop[]   spawned   = player.GetSpawnedProps();

// Avatar
Player   wearer    = avatar.GetWearer();
string   aName     = avatar.GetName();
string   aId       = avatar.GetContentId();
GameObject aRoot   = avatar.GetRootObject();
Transform  aT      = avatar.GetRootTransform();
avatar.SetCollisionExcludeLayers(someLayerMask);
LayerMask exclude  = avatar.GetCollisionExcludeLayers();
avatar.ResetCollisionExcludeLayers();

// Prop
Player   spawner   = prop.GetSpawner();
string   pName     = prop.GetName();
string   pId       = prop.GetContentId();
GameObject pRoot   = prop.GetRootObject();
Transform  pT      = prop.GetRootTransform();
prop.Destroy();

// World
World world = World.GetCurrentWorld();
string wName = world.Name;          // one of the few remaining property accessors
string wId   = world.ContentId;
```

Jokaisessa kutsussa tiedot muunnetaan isännän ja vierasmoduulin välillä. Metodikutsu tekee tämän kustannuksen näkyvämmäksi. Ominaisuutta käyttäessä voisit esimerkiksi lukea `player.Username`-ominaisuutta tiheässä silmukassa huomaamatta, että jokainen luku vaatii edestakaisen kutsun isännälle.

### Jäljellä olevat vanhat ominaisuudet

Osa CVR-tyypeistä odottaa vielä muutosta. Esimerkiksi `CVR.Portal` tarjoaa yhä muutaman ominaisuuden.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

Myös `CVR.World`-tyypin `Name` ja `ContentId` ovat yhä ominaisuuksia. Ne saattavat muuttua `Get*()`-metodeiksi tulevassa esiversiossa. Pelin public-scripting-koontiversiossa 2026-11-28 (koontitunnus 27001621) kaikki kolme `World`-isäntäfunktiota aiheuttavat joka tapauksessa `NotImplementedException`-poikkeuksen.

### UnityEnginen ja TMPro:n ominaisuudet säilyvät

Unityn koodi käyttää ominaisuuksia, ja sidonnat säilyttävät ne sellaisinaan.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Sidontaluokka tarkistaa käyttöalueen, kun kirjoitat Unityn ominaisuuteen, johon sovelletaan käyttöaluerajoituksia. Kirjoittaminen vaatii yleensä käyttöalueen `CVRScriptScopeContext.Self`. Katso [Käyttöoikeuksien nyrkkisäännöt](permissions.md#rules-of-thumb).

## `WasmScripting`-nimiavaruuden staattiset tyypit

Aputoiminnot ovat staattisia luokkia nimiavaruudessa `WasmScripting`. Ne ovat CCK:n tynkiä, jotka kääntyvät DLL:ään `Assembly-CSharp.dll`.

| Tyyppi | Jäsenet |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (paikkamerkki, joka ei palauta oikeaa pelaajaa nykyisessä pelin koontiversiossa, katso [Verkkotoiminnot](networking.md#authority-patterns)), `Ping` (ominaisuus), `GetServerStartTime()`, `GetServerUptime()` ja delegaatti `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize` ja `GetTotalCapacity`. Apumetodit `CanUseFileStorage` ja `RequestUseFileStorage` puuttuvat, joten kutsu suoraan metodia `WorldPermissions.Request`. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` ja staattinen ominaisuus `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (vierasmoduuli vastaa itse ilman isäntätuontia), `GetScopeContext(UnityEngine.Object)` ja `GetOwnerContext()` (molemmat kutsuvat isäntää). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Verkkoviestien pakkaaminen binäärimuotoon. Katso [BufferReader ja BufferWriter](api/buffer-reader-writer.md). |

Myös `CVR`-nimiavaruudella on omat staattiset tyyppinsä.

| Tyyppi | Jäsenet |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)` ja `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Paikallisen pelaajan liikkuminen, painovoima, hyppääminen, teleporttaus ja nopeus. Liikekutsut, kuten `TeleportTo`, `SetPosition` ja `SetVelocity`, ovat nyt tässä tyypissä. Katso [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)` ja `SetPlayerVisibility(bool)`. Vain maailmoissa käytettävä. |
| `CVR.CVRInput` | Syötearvot ja niiden korvaaminen. Katso [CVRInput](api/cvr-input.md). |

## Listat ja taulukot palautetaan kopioina

Sidottu ominaisuus tai metodi, joka palauttaa listan tai taulukon, antaa skriptillesi joka kerta uuden kopion. Näin toimivat esimerkiksi `Dropdown.options`, `Mesh.vertices` ja `Renderer.materials`. Kopion muuttaminen (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) ei muuta mitään pelissä. Tämä yllättää helposti, jos olet tottunut tavalliseen Unity-koodiin. Lue arvo muuttujaan, muuta sitä ja aseta se takaisin (`renderer.materials = mats;`) tai tee muutos tyypin omalla metodilla (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Listan sisältämiin objekteihin pätee eri sääntö. Yksittäinen `Dropdown.OptionData` on kahva alkuperäiseen objektiin, joten voit muokata sitä suoraan.

## Poistuneet ja siirtyneet rajapinnan osat

`BufferReaderWriter` on poistettu. Käytä kirjoittamiseen `BufferWriter`-tyyppiä ja lukemiseen `BufferReader`-tyyppiä. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` ja vastaavat liikekutsut ovat siirtyneet tyyppiin `LocalPlayer.CharacterController`.

Käyttäjänimen lukemiseen ei tarvita `AccessUserIdentity`-käyttöoikeutta. Vain `GetUserId()` tarvitsee sen.

## Näin selvität, onko rajapinnan osa siirtynyt

Jos aiemmin kääntynyt kutsu antaa nyt virheen `error CS1061: 'Player' does not contain a definition for 'Username'`, käy nämä vaiheet läpi järjestyksessä.

1. Tarkista tältä sivulta jäsenen uusi nimi (`GetUsername()`).
2. Tarkista CCK:n tyngät (`CVR.Player`, `WasmScripting.Networking` ja muut tynkäluokat DLL:ssä `Assembly-CSharp.dll`). Ne määrittävät, mitkä jäsenet vierasmoduulilla on käytössään.
3. Jos asia jää epäselväksi, etsi isäntätuonti pelin CVR-sidontaluokista (`PlayerBindings`, `PropBindings`, ...). Tuontinimet noudattavat vierasmoduulin rajapintaa, joten `player.GetUsername()` vastaa nimeä `Player_fn_GetUsername_1`.

## Aiheeseen liittyvää

[CVR:n isäntäfunktiot](api/cvr-bindings.md) luettelee nimet, joilla WASM-moduuli tuo sidonnat. [WASM-skriptin kirjoittaminen](authoring.md) käy läpi skriptin tekemisen, ja [Käyttöoikeudet](permissions.md) selittää, miksi ominaisuuden lukeminen voi aiheuttaa poikkeuksen.
