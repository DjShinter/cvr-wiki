---
title: Yhteisön WASM-esimerkit
description: CVR:n sisällöntuottajien jakamia WASM-projekteja, niiden käyttötapoja ja nykyisen CCK:n edellyttämiä muutoksia.
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

CVR:n testiyhteisössä on jaettu erilaisia WASM-projekteja. Esimerkeistä käy ilmi, mitä skripteillä voi tehdä ja mitkä kutsut on päivitettävä CCK:n nykyistä versiota 4.0.3-Preview.2-WASM varten. Useimmissa vanhoissa skripteissä toimimattomat kutsut ovat samoja. Ominaisuuksien tilalle tuli metodeja (esimerkiksi `Player.Username` korvattiin metodilla `GetUsername()`), `BufferReaderWriter` jaettiin tyyppeihin `BufferWriter` ja `BufferReader` ja paikallisen pelaajan liikkumiseen liittyvät toiminnot siirtyivät rajapintaan `LocalPlayer.CharacterController`.

## Tarkistettavat rajapintamuutokset [#api-moves-to-check]

| Vanha | Nykyinen |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` tai `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Samat metodit rajapinnassa `LocalPlayer.CharacterController` (`SetPosition` ottaa vastaan lipun `updateGround`) |

Jäsenet `LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` ja `Respawn()` ovat edelleen suoraan luokan `LocalPlayer` jäseniä.

## GB Emulator [#gb-emulator]

| Kenttä | Arvo |
| --- | --- |
| Maailman tunniste | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Lähdekoodi | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-kansio | Nykyisessä peliversiossa `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\`. Kansion saa auki maailman käyttöoikeussivun Open Storage Folder -painikkeella. |
| Käyttö | Kopioi `.gb`-tiedostot edellä mainittuun kansioon. Siirry pelissä seuraavaan löydettyyn ROM-tiedostoon painamalla `Insert`. |

Game Boy -emulaattori toimii kokonaan WASM-skriptausympäristössä. Se emuloi prosessoria, renderöi PPU:n tuottaman kuvan, tukee MBC3-muistiohjainta ja kytkee peliohjaimen painikkeet emuloidun laitteen painikkeisiin. Esimerkki havainnollistaa, kuinka vaativaan käyttöön ajoympäristö soveltuu.

Emulaattori etsii ROM-tiedostot metodilla `FileStorage.GetFiles()` ja lukee ne pelaajan omina tiedostoina. Tämä onnistuu vain maailmoissa ja edellyttää Read User Files -käyttöoikeutta (`FileStorageReadRawFiles`). Prosessorin emulointi tapahtuu joka ruudulla metodissa `Update` maailman aikarajojen puitteissa. Aika on rajattu enintään 200 millisekuntiin kutsua kohti ja noin 200 millisekuntiin sekunnissa (katso [Rajoitukset](limits.md#compute-budget)). LCD-näytön kuva piirretään `Texture2D`-tekstuuriin.

Ajanottoon käytetään luokkaa `System.Diagnostics.Stopwatch`, joka kääntyy ja toimii skriptissä. Tarkistin ilmoittaa silti kohdasta `using System.Diagnostics;` virheen `CVR0002`, joten tarkistus ei mene läpi. Kirjoita `System.Diagnostics.Stopwatch` kokonaisuudessaan ja jätä `using` pois, jolloin tarkistin ei anna siitä ilmoitusta.

Tarkista ennen koontia, että skripti vastaa edellä kuvattuja rajapintamuutoksia. Maailman on pyydettävä käyttöoikeudet `FileStorageApiAllowed` ja `FileStorageReadRawFiles`, ja ne on myönnettävä. Projektin kansionimi `Assets/test_UdonProgramSources/` on jäänne aiemmasta Udon-sovituksesta (VRChat), jonka pohjalta skriptit muokattiin.

## Optime GBA [#optime-gba]

Lähdekoodi: https://github.com/Exterrata/CVROptimeGBA

Optime GBA -emulaattorin sovituksessa on oma `Proxies/`-kansio, joka sisältää käsin kirjoitetut `WasmBehaviour`- ja `ExternallyVisibleAttribute`-tyypit sekä tyyppisovitteet (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Ne ovat ajalta, jolloin CCK ei vielä sisältänyt omia tynkiä.

Projektin mukana tuleva `Proxies/WasmBehaviour.cs` välittää `TriggerScriptEvent`-kutsut ajonaikaisen reflektion avulla. Siksi tarvitaan asetus `CCKWasmProjectDescriptor.enableReflection = true`, joka kasvattaa käännetyn `.wasm`-tiedoston kokoa huomattavasti.

Kun päivität projektin nykyiselle CCK:lle, poista `Proxies/` ja anna CCK:n lähdekoodigeneraattorin ja tynkien huolehtia kutsujen välittämisestä. Moduuli pienenee ja reflektio voidaan pitää poissa käytöstä. Korvaa `BufferReadWriter`-sovite tyypeillä `BufferWriter` ja `BufferReader` ja vaihda emulaattorin ominaisuusviittaukset (esimerkiksi `player.Username`) vastaaviin `Get*()`-metodeihin.

Julkaistu versio on vanha ja edellyttää näitä muutoksia, jotta koonti nykyisellä CCK:lla onnistuu.

## Example Gimmicks World [#example-gimmicks-world]

| Kenttä | Arvo |
| --- | --- |
| Maailman tunniste | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Lähdepaketti | `WasmExamplesWorld.unitypackage` (edellyttää ProBuilderia, TextMeshProta ja uusinta WASM CCK:ta) |

Maailma kirjaa pelaajien `join`-, `leave`- ja `respawn`-tapahtumat lokiin ja välittää tekstikeskustelun verkon kautta. Propien tuhoamisalue nostaa propin ilmaan, pyörittää ja pienentää sitä ja kutsuu lopuksi metodia `Prop.Destroy()`. Maailmassa on myös paikallisen pelaajan peilikuvan tavoin näyttävä klooni, maailman sisään rakennettu pienoismaailma, jonka kamera huomioi mittakaavaeron, sekä muutamia yksinkertaisia lokin käyttöesimerkkejä.

Paketissa on seitsemän skriptiä, joista neljä vaatii pieniä muutoksia nykyistä CCK:ta varten.

### Paketin skriptit [#scripts-in-the-package]

| Skripti | Tila | Huomautukset |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Toimii | Tyhjä merkintäkomponentti, joka toimii sellaisenaan. |
| `NetworkManager.cs` | Korjattava | Vaihda `sender.Username` muotoon `sender.GetUsername()`, joka ei vaadi käyttöoikeutta. Vain `GetUserId()` tarvitsee käyttöoikeuden `AccessUserIdentity`. |
| `PlayerClone.cs` | Korjattava | `LocalPlayer.GetPosition()` ja `GetRotation()` siirtyivät rajapintaan `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` toimii entiseen tapaan. |
| `PropDestroyer.cs` | Korjattava | Korvaa `prop.RootTransform` kutsulla `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Toimii pääosin | `System.IO.Path.GetFileNameWithoutExtension(filePath)` käsittelee vain merkkijonoa ja kääntyy ongelmitta, mutta tarkistin ilmoittaa luokasta `System.IO.Path` virheen `CVR0003`. Korvaa kutsu pienellä metodia `LastIndexOf` käyttävällä apumetodilla, niin virhe poistuu. |
| `SmallWorld.cs` | Toimii | Käyttää jo metodia `GetPlaySpaceScale()`. |
| `TextWall.cs` | Korjattava | `player.Username` esiintyy neljässä kohdassa (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Vaihda jokainen esiintymä muotoon `player.GetUsername()`. |

### Nykyisen CCK:n edellyttämät muutokset [#required-edits-for-current-cck]

```csharp
// NetworkManager.cs
-  SimpleLogger.Info($"Received message from {sender.Username}: {message.Length} bytes");
+  SimpleLogger.Info($"Received message from {sender.GetUsername()}: {message.Length} bytes");
```

```csharp
// PropDestroyer.cs
-  Transform rootTransform = prop.RootTransform;
+  Transform rootTransform = prop.GetRootTransform();
```

```csharp
// TextWall.cs — apply to every Username reference
-  InternalAddMessage($"\n<color=#4ECDC4><b>{player.Username}</b></color> {text}");
+  InternalAddMessage($"\n<color=#4ECDC4><b>{player.GetUsername()}</b></color> {text}");
```

```csharp
// PlayerClone.cs
-  Vector3 position = LocalPlayer.GetPosition();
-  Quaternion rotation = LocalPlayer.GetRotation();
+  Vector3 position = LocalPlayer.CharacterController.GetPosition();
+  Quaternion rotation = LocalPlayer.CharacterController.GetRotation();
```

Tiedoston `PlayerClone.cs` riveillä havainnollistetaan kutsujen muotoa. Paketissa muuttujien nimet voivat poiketa esimerkistä. Jos skripti lisäksi pakkaa verkkoviestejä tyypillä `BufferReaderWriter`, tee sivun alussa olevan taulukon puskurimuutokset.

### Hiekkalaatikon tarkistimen tulokset [#cross-reference-against-the-sandbox-validator]

Kun muokkaamaton `TextWall.cs` liitetään [skriptien tarkistimeen](validator.mdx), käännös epäonnistuu kaikissa neljässä kohdassa virheeseen `CS1061` ('Player' does not contain a definition for 'Username'). Tarkistin näyttää myös tiedoterivin `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Korjatusta versiosta jää näkyviin vain tapahtumia koskeva tiedote.

## Yksinkertainen sallittujen käyttäjien luettelo [#simple-whitelist]

Käyttäjätunnisteiden luettelon avulla voidaan rajata GameObjectin käyttöönotto tai takaisinkutsun suoritus tiettyihin käyttäjiin. Malli sopii esimerkiksi palkintovarusteisiin, ylläpitäjille tarkoitettuihin käyttöliittymänäkymiin tai vain kehittäjille näkyviin virheenkorjauspaneeleihin.

### Alkuperäinen koodikatkelma (vanhentunut) [#original-snippet-outdated]

Julkaistu koodikatkelma käyttää vanhaa ominaisuutta `Player.UserId`, joka ei käänny nykyisellä CCK:lla.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Ominaisuuden tilalle tuli metodi `GetUserId()`, joka edellyttää edelleen maailman käyttöoikeutta `AccessUserIdentity`. Maailman on ensin pyydettävä käyttöoikeus, sillä ilman sitä peli palauttaa oikean tunnisteen sijaan pelkistä nollista koostuvan GUID-tunnisteen (`00000000-0000-0000-0000-000000000000`).

### Korjattu versio (nykyinen CCK) [#fixed-version-current-cck]

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Whitelist : WasmBehaviour
{
    [SerializeField] private string[] _whitelist;
    [SerializeField] private GameObject _rewardObject;

    public bool IsWhitelisted { get; private set; }

    private Player _localPlayer;
    private bool _permissionRequested;
    private bool _checkNextFrame;

    private void Start()
    {
        _localPlayer = LocalPlayer.PlayerObject;

        // GetUserId() requires AccessUserIdentity. Request it once, then re-check on change.
        if (!WorldPermissions.CurrentPermissions.AccessUserIdentity && !_permissionRequested)
        {
            WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
            _permissionRequested = true;
            return;
        }

        WhitelistCheck();
    }

    public void OnWorldPermissionsChanged()
    {
        // Right after the player presses Apply, GetUserId() still answers with the
        // previous choice, so run the check on the next frame.
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) _checkNextFrame = true;
    }

    private void Update()
    {
        if (!_checkNextFrame) return;
        _checkNextFrame = false;
        WhitelistCheck();
    }

    private void WhitelistCheck()
    {
        if (_localPlayer == null) { Debug.LogError("Whitelist: _localPlayer null"); return; }
        if (_whitelist == null || _whitelist.Length == 0) return;

        // Without AccessUserIdentity the game returns an all-zero GUID.
        string userId = _localPlayer.GetUserId();
        if (string.IsNullOrEmpty(userId) || userId == "00000000-0000-0000-0000-000000000000") return;

        foreach (string entry in _whitelist)
        {
            if (entry == userId)
            {
                IsWhitelisted = true;
                RewardPlayer();
                return;
            }
        }
        IsWhitelisted = false;
    }

    private void RewardPlayer()
    {
        if (_rewardObject != null) _rewardObject.SetActive(true);
    }
}
```

Alkuperäisen version ominaisuus `UserId` on korvattu metodilla `GetUserId()`. Skripti pyytää käyttöoikeutta yhden kerran kutsulla `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })`, jotta `GetUserId()` voi palauttaa oikean tunnisteen pelkkiä nollia sisältävän GUID-tunnisteen sijaan. Kun pelaaja hyväksyy pyynnön, `OnWorldPermissionsChanged()` ajoittaa tarkistuksen seuraavalle ruudulle, sillä kyseisen kutsun aikana `GetUserId()` noudattaa vielä edellistä valintaa. Jos pelaaja hylkää pyynnön, häntä käsitellään ilman erillistä ilmoitusta luettelon ulkopuolisena käyttäjänä. Tarkistus päättyy heti null-arvon, tyhjän arvon tai pelkistä nollista koostuvan tunnisteen kohdalla, eikä lokiin kerry toistuvia ilmoituksia.

### Käyttö toisessa skriptissä [#consuming-from-another-script]

```csharp
using UnityEngine;
using WasmScripting;

// World script. Shows the admin UI once the Whitelist has confirmed the local player.
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;
    public GameObject adminUi;

    private bool _shown;

    private void Update()
    {
        // The answer can arrive well after Start (the player may still be looking at
        // the permission prompt), so keep checking the cached flag until it is true.
        if (_shown || whitelist == null || !whitelist.IsWhitelisted) return;
        _shown = true;
        if (adminUi != null) adminUi.SetActive(true);
    }
}
```

`Whitelist.IsWhitelisted` säilyttää tarkistuksen tuloksen, joten muut skriptit voivat tarkistaa sen kevyesti joka ruudulla vastauksen saapumiseen asti.

## Käyttöoikeudet [#permissions-reminder]

Esimerkeistä vain sallittujen käyttäjien luettelo edellyttää käyttöoikeutta. Example Gimmicks Worldin `NetworkManager`- ja `TextWall`-skriptit käyttävät metodia `GetUsername()`, joka toimii ilman käyttöoikeutta. Sallittujen käyttäjien luettelo käyttää metodia `GetUserId()`, joka vaatii käyttöoikeuden `AccessUserIdentity`. Ilman oikeutta peli palauttaa pelkistä nollista koostuvan GUID-tunnisteen, joten maailman on asetettava vastaava lippu käyttöoikeuspyynnössä. Sivulla [Maailman käyttöoikeudet](world-permissions.md) kuvataan pelaajalle näkyvä pyyntö, osittaiset myönnöt ja pyynnön testaaminen uudelleen.

## Aiheesta lisää [#related]

Liitä jokin edellä olevista skripteistä [skriptien tarkistimeen](validator.mdx) ja tarkista, mitä virheitä nykyisellä CCK:lla ilmenee. Sivulla [WASM-rajapinnan käytännöt](api-conventions.md) kerrotaan, miksi ominaisuudet vaihtuivat `Get*()`-metodeiksi. [CCK:n muutoslokista](changelog/index.md) käy ilmi, milloin kukin rajapinta muuttui. Sivulla [Tapahtumat](events.md) kuvataan esimerkeissä käytetyt pelaaja-, propi- ja verkkotapahtumat.
