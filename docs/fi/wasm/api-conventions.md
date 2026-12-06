---
title: WASM-rajapinnan käytännöt
description: CVR-tyyppien Get- ja Set-metodien perusteet, Unity-tyyppien ominaisuudet sekä WASM-rajapinnassa siirtyneet jäsenet.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

CVR:n rajapinnoissa erilliset `Get*()`- ja `Set*()`-metodit muistuttavat siitä, että tietojen muuntamisesta aiheutuu kustannuksia jokaisella kutsulla. UnityEnginen ja kirjastojen rajapinnoissa ominaisuudet toimivat edelleen tavalliseen tapaan. WASM-rajapinta muuttuu vielä suljetun testauksen aikana, ja osa muutoksista rikkoo yhteensopivuuden aiempien versioiden kanssa. Jos aiempi ominaisuus on muuttunut metodiksi, tarkista sen nimi tältä sivulta.

## Skriptien käytettävissä olevat rajapinnat versiossa CCK 4.0.3-Preview.2-WASM [#author-facing-surface-as-of-cck-403-preview2-wasm]

### CVR-tyyppien metodit [#methods-not-properties-on-cvr-types]

CVR-tyypin jäsen on metodi aina, kun se palauttaa isännän objektin kääreenä tai kun sen käyttö vaatii kutsun virtuaalikoneen rajan yli.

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

Jokaisessa kutsussa tietoja muunnetaan, kun ne siirtyvät vierasmoduulin ja isännän välillä, ja metodikutsu tekee tästä työstä näkyvämpää. Jos `player.Username` olisi ominaisuus, sen arvoa olisi helppo lukea silmukassa tiheään huomaamatta, että jokainen lukukerta edellyttää isäntäkutsua ja vastausta.

### CVR-tyypeissä säilyneet ominaisuudet [#legacy-properties-that-remain]

Siirtyminen metodeihin on vielä kesken, joten esimerkiksi `CVR.Portal`-tyypillä on edelleen muutamia ominaisuuksia.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

Myös `CVR.World`-tyypin `Name` ja `ContentId` ovat edelleen ominaisuuksia, mutta ne voivat muuttua `Get*()`-metodeiksi jossakin tulevassa esiversiossa. Pelin public-scripting-haaran 28.11.2026 päivätyssä buildissa (koontitunnus 27001621) kaikki kolme `World`-isäntäfunktiota aiheuttavat `NotImplementedException`-poikkeuksen.

### UnityEnginen ja TMPro:n ominaisuudet [#unityengine--tmpro-unchanged]

Sidonnat säilyttävät Unityn ominaisuudet sellaisinaan, joten niitä käytetään samaan tapaan kuin muussakin Unity-koodissa.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Jos Unityn ominaisuuteen liittyy käyttöaluerajoitus, sidontaluokka tarkistaa käyttöalueen ennen kirjoittamista. Tavallisesti kirjoittaminen edellyttää käyttöaluetta `CVRScriptScopeContext.Self`. Tarkemmat ehdot on kuvattu [käyttöoikeuksien nyrkkisäännöissä](permissions.md#rules-of-thumb).

## `WasmScripting`-nimiavaruuden staattiset tyypit [#static-types-in-wasmscripting]

Nimiavaruuden `WasmScripting` aputoiminnot on ryhmitelty staattisiin luokkiin. CCK:ssa ne ovat tynkiä, jotka käännetään osaksi `Assembly-CSharp.dll`-kokoonpanoa.

| Tyyppi | Jäsenet |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (paikkamerkki, joka ei palauta oikeaa pelaajaa nykyisessä pelin koontiversiossa, katso [Verkkotoiminnot](networking.md#authority-patterns)), `Ping` (ominaisuus), `GetServerStartTime()`, `GetServerUptime()` ja delegaatti `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize` ja `GetTotalCapacity`. Apumetodit `CanUseFileStorage` ja `RequestUseFileStorage` puuttuvat, joten kutsu suoraan metodia `WorldPermissions.Request`. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` ja staattinen ominaisuus `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (vierasmoduuli vastaa itse ilman isäntätuontia), `GetScopeContext(UnityEngine.Object)` ja `GetOwnerContext()` (molemmat kutsuvat isäntää). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Verkkoviestien pakkaaminen binäärimuotoon. Katso [BufferReader ja BufferWriter](api/buffer-reader-writer.md). |

Nimiavaruudessa `CVR` on omat staattiset tyyppinsä.

| Tyyppi | Jäsenet |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)` ja `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Paikallisen pelaajan liikkuminen, painovoima, hyppääminen, teleporttaus ja nopeus. Liikekutsut, kuten `TeleportTo`, `SetPosition` ja `SetVelocity`, ovat nyt tässä tyypissä. Katso [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)` ja `SetPlayerVisibility(bool)`. Vain maailmoissa käytettävä. |
| `CVR.CVRInput` | Syötearvot ja niiden korvaaminen. Katso [CVRInput](api/cvr-input.md). |

## Listojen ja taulukoiden kopiot [#lists-and-arrays-are-copies]

Kun sidottu ominaisuus tai metodi palauttaa listan tai taulukon, skripti saa joka kerta uuden kopion. Näin toimivat esimerkiksi `Dropdown.options`, `Mesh.vertices` ja `Renderer.materials`. Tavallisesta Unity-koodista poiketen kopioon tehdyt muutokset (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) eivät näy pelissä. Lue arvo muuttujaan, muokkaa sitä ja aseta se takaisin (`renderer.materials = mats;`) tai käytä tyypin omaa metodia (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Listan sisältämä `Dropdown.OptionData` puolestaan on kahva alkuperäiseen objektiin, joten sitä voi muokata suoraan.

## Poistuneet ja siirtyneet rajapinnan osat [#known-removed-surface]

`BufferReaderWriter` on poistunut rajapinnasta, joten käytä kirjoittamiseen `BufferWriter`-tyyppiä ja lukemiseen `BufferReader`-tyyppiä. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` ja muut vastaavat liikkumista ohjaavat metodit löytyvät nykyään `LocalPlayer.CharacterController`-tyypistä.

Maailman `AccessUserIdentity`-käyttöoikeutta tarvitaan vain `GetUserId()`-kutsuun. Käyttäjänimen voi lukea ilman tätä käyttöoikeutta.

## Siirtyneen rajapintajäsenen tunnistaminen [#how-to-tell-if-a-surface-has-moved]

Jos kääntäjä antaa aiemmin toimineesta kutsusta virheen `error CS1061: 'Player' does not contain a definition for 'Username'`, selvitä jäsenen nykyinen nimi seuraavassa järjestyksessä.

1. Etsi tältä sivulta jäsenen uusi nimi (`GetUsername()`).
2. Tarkista jäsen CCK:n tyngistä (`CVR.Player`, `WasmScripting.Networking` ja muut `Assembly-CSharp.dll`-kokoonpanon tynkäluokat), sillä ne määrittävät vierasmoduulin käytettävissä olevan rajapinnan.
3. Jos nimi jää vielä epäselväksi, etsi isäntätuonti pelin CVR-sidontaluokista, esimerkiksi luokista `PlayerBindings` ja `PropBindings`. Tuonnin nimi määräytyy vierasmoduulin rajapinnan mukaan, joten kutsua `player.GetUsername()` vastaa tuonti `Player_fn_GetUsername_1`.

## Aiheesta lisää [#related]

WASM-moduulin tuontinimet on lueteltu sivulla [CVR:n isäntäfunktiot](api/cvr-bindings.md). Sivulla [WASM-skriptin kirjoittaminen](authoring.md) käydään läpi skriptin tekemisen vaiheet, ja sivulla [Käyttöoikeudet](permissions.md) kerrotaan, miksi ominaisuuden lukeminen voi aiheuttaa poikkeuksen.
