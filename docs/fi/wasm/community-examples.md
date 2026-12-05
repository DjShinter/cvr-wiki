---
title: Yhteisön esimerkit
description: CVR:n sisällöntuottajien jakamia WASM-projekteja, joissa näet, mitä skripteillä voi tehdä ja mitä projekteissa pitää muuttaa, jotta saat ne koottua nykyisellä CCK:lla.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Nämä WASM-projektit ovat CVR:n testiyhteisön sisällöntuottajien jakamia. Kunkin projektin kohdalla näet, mitä se havainnollistaa ja mitkä kutsut pitää päivittää nykyistä CCK:ta (4.0.3-Preview.2-WASM) varten. Useimmat vanhat skriptit lakkaavat toimimasta samoista syistä. Ominaisuuksista tuli metodeja (`Player.Username` on nyt `GetUsername()`), `BufferReaderWriter` jaettiin tyyppeihin `BufferWriter` ja `BufferReader`, ja paikallisen pelaajan liikkuminen siirtyi rajapintaan `LocalPlayer.CharacterController`.

## Tarkista nämä rajapintamuutokset

| Vanha | Nykyinen |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` tai `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Samat metodit rajapinnassa `LocalPlayer.CharacterController` (`SetPosition` ottaa vastaan lipun `updateGround`) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` ja `Respawn()` kuuluvat edelleen luokkaan `LocalPlayer`.

## GB Emulator

| Kenttä | Arvo |
| --- | --- |
| Maailman tunniste | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Lähdekoodi | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-kansio | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Käyttö | Kopioi `.gb`-tiedostot taulukossa näkyvään kansioon. Vaihda seuraavaan löydettyyn ROM-tiedostoon painamalla pelissä `Insert`. |

Tämä on kokonaan WASM-skriptinä toimiva Game Boy -emulaattori. Siinä on prosessorin emulointi, PPU-renderöinti, MBC3-muistiohjain ja peliohjaimen painikemääritykset. Siitä näet, miten pitkälle ajoympäristön suorituskyky riittää.

Emulaattori etsii ROM-tiedostot metodilla `FileStorage.GetFiles()` ja lukee niiden sisällön raakatavuina. Raakaluku on mahdollista vain maailmoissa, ja se vaatii käyttöoikeuden `FileStorageReadRawFiles`. Prosessoria emuloidaan joka ruudulla metodissa `Update` kutsukohtaisen epookkibudjetin rajoissa (nykyisessä peliversiossa maailman virtuaalikoneella 50 ms kutsua kohti). LCD-näytön kuva piirretään `Texture2D`-tekstuuriin.

Emulaattori mittaa aikaa luokalla `System.Diagnostics.Stopwatch`. Tarkistin ilmoittaa nimiavaruuden `System.Diagnostics` kielletyksi luokan `Process` takia. Jos käytät nimiavaruudesta vain ajanottoon tarkoitettua luokkaa `Stopwatch`, kyseessä on aiheeton varoitus.

Tarkista sivun alun rajapintamuutokset ennen koontia. Maailman pitää pyytää käyttöoikeudet `FileStorageApiAllowed` ja `FileStorageReadRawFiles`, ja ne pitää myöntää. Repositorion kansionimi `Assets/test_UdonProgramSources/` on peräisin aiemmasta Udon-versiosta (VRChat), jonka pohjalta skriptit sovitettiin.

## Optime GBA

Lähdekoodi on osoitteessa https://github.com/Exterrata/CVROptimeGBA

Tämä on sovitus Optime GBA -emulaattorista. Mukana on oma `Proxies/`-kansio, jossa on käsin kirjoitettu `WasmBehaviour`, `ExternallyVisibleAttribute` sekä tyyppisovitteet (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Ne kirjoitettiin ennen kuin CCK sai omat tynkänsä.

Mukana toimitettu `Proxies/WasmBehaviour.cs` välittää `TriggerScriptEvent`-tapahtuman ajonaikaisen reflektion avulla. Se vaatii asetuksen `CCKWasmProjectDescriptor.enableReflection = true`, mikä kasvattaa käännetyn `.wasm`-tiedoston kokoa huomattavasti.

Kun siirrät projektin nykyiselle CCK:lle, poista `Proxies/` ja anna CCK:n lähdekoodigeneraattorin ja tynkien huolehtia tapahtumien välityksestä. Moduuli pienenee, ja voit jättää reflektion pois käytöstä. Korvaa `BufferReadWriter`-sovite tyypeillä `BufferWriter` ja `BufferReader`. Vaihda emulaattorin ominaisuusviittaukset (esimerkiksi `player.Username`) vastaaviin `Get*()`-metodikutsuihin.

Tämä on projektin vanha versio. Tee yllä kuvatut muutokset, jotta saat sen koottua nykyisellä CCK:lla.

## Example Gimmicks World

| Kenttä | Arvo |
| --- | --- |
| Maailman tunniste | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Lähdepaketti | `WasmExamplesWorld.unitypackage` (vaatii ProBuilderin, TextMeshPron ja uusimman WASM CCK:n) |

Maailma kirjaa lokiin pelaajien `join`-, `leave`- ja `respawn`-tapahtumat, ja siinä on verkon yli toimiva tekstikeskustelu. Esineiden tuhoamisalue nostaa esineen ilmaan, pyörittää sitä ja kutistaa sen ennen kutsua `Prop.Destroy()`. Maailmassa on myös paikallisen pelaajan peilikuvan tavoin näyttävä klooni, pienoismaailma (maailman sisällä oleva kutistettu maailma, jonka kamera huomioi mittakaavan) ja muutama yksinkertainen lokiesimerkki.

Paketin seitsemästä skriptistä neljä tarvitsee pieniä muutoksia nykyistä CCK:ta varten.

### Paketin skriptit

| Skripti | Tila | Huomautukset |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Toimii | Tyhjä merkintäkomponentti, joka ei tarvitse muutoksia. |
| `NetworkManager.cs` | Korjattava | Vaihda `sender.Username` muotoon `sender.GetUsername()`. Se toimii ilman käyttöoikeutta. Vain `GetUserId()` vaatii käyttöoikeuden `AccessUserIdentity`. |
| `PlayerClone.cs` | Korjattava | `LocalPlayer.GetPosition()` ja `GetRotation()` siirtyivät rajapintaan `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` toimii kuten ennenkin. |
| `PropDestroyer.cs` | Korjattava | Vaihda `prop.RootTransform` muotoon `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Toimii pääosin | `System.IO.Path.GetFileNameWithoutExtension(filePath)` käsittelee vain merkkijonoa. Tarkistin merkitsee silti luokan `System.IO.Path` kielletyksi. Saat varoituksen pois pienellä apumetodilla, joka käyttää metodia `LastIndexOf`. |
| `SmallWorld.cs` | Toimii | Käyttää jo metodia `GetPlaySpaceScale()`. |
| `TextWall.cs` | Korjattava | `player.Username` esiintyy neljässä kohdassa (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Vaihda jokainen niistä muotoon `player.GetUsername()`. |

### Nykyisen CCK:n vaatimat muutokset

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

Skriptin `PlayerClone.cs` rivit näyttävät, miltä kutsut näyttävät. Paketissa muuttujien nimet voivat olla toiset. Jos skripti pakkaa verkkoviestejä luokalla `BufferReaderWriter`, tee myös sivun alun taulukossa kuvatut puskurimuutokset.

### Tarkistus hiekkalaatikon skriptitarkistimella

Kun liität alkuperäisen `TextWall.cs`-skriptin [skriptitarkistimeen](validator.mdx), saat neljä ilmoitusta muodossa `` `Player.Username` not found ``. Lähimmäksi vastineeksi tarkistin ehdottaa nimeä `GetUsername`. Lisäksi se näyttää tiedoterivin `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Korjatusta versiosta näkyy vain tapahtumien tiedoterivi.

## Yksinkertainen sallittujen luettelo

Tällä mallilla voit rajata GameObjectin tai takaisinkutsun käytön luettelossa oleviin käyttäjätunnisteisiin. Voit käyttää sitä esimerkiksi palkintovarusteisiin, ylläpidon peittokuviin tai vain kehittäjille näkyviin virheenkorjauspaneeleihin.

### Alkuperäinen koodikatkelma (vanhentunut)

Alkuperäinen katkelma käyttää vanhaa ominaisuutta `Player.UserId`, joten se ei käänny nykyisellä CCK:lla.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Ominaisuuden tilalla on nyt metodi `GetUserId()`, joka vaatii yhä maailman käyttöoikeuden `AccessUserIdentity`. Ilman sitä peli palauttaa pelkistä nollista koostuvan GUID-tunnisteen (`00000000-0000-0000-0000-000000000000`). Pyydä siis oikeus maailmassa ennen tunnisteen lukemista.

### Korjattu versio (nykyinen CCK)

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
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) WhitelistCheck();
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

Alkuperäisestä ominaisuudesta `UserId` tuli metodi `GetUserId()`. Yksi kutsu `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` riittää pyytämään oikeuden, jolla `GetUserId()` voi palauttaa oikean tunnisteen nollista koostuvan GUID-tunnisteen sijaan. `OnWorldPermissionsChanged()` suorittaa tarkistuksen uudelleen, kun käyttäjä hyväksyy pyynnön. Jos käyttäjä hylkää pyynnön, häntä käsitellään ilman erillistä ilmoitusta kuten käyttäjää, jota ei ole luettelossa. Tarkistus päättyy varhain, jos arvo on null, tyhjä tai pelkkiä nollia. Näin loki ei täyty turhista viesteistä.

### Käyttö toisesta skriptistä

```csharp
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;

    private void Start()
    {
        if (whitelist != null && whitelist.IsWhitelisted)
            ShowAdminUi();
    }
}
```

`Whitelist.IsWhitelisted` säilyttää ensimmäisen tarkistuksen tuloksen, joten muut skriptit voivat lukea sen kutsumatta sidontoja joka ruudulla.

## Muista käyttöoikeudet

Näistä malleista vain sallittujen luettelo tarvitsee käyttöoikeuden. Example Gimmicks Worldin skriptit `NetworkManager` ja `TextWall` kutsuvat metodia `GetUsername()`, joka toimii ilman käyttöoikeutta. Sallittujen luettelo käyttää metodia `GetUserId()`, joka tarvitsee oikeuden `AccessUserIdentity`. Ilman oikeutta saat pelkistä nollista koostuvan GUID-tunnisteen, joten maailman pitää pyytää oikeutta vastaavalla lipulla. [Maailman käyttöoikeudet](world-permissions.md) kuvaa, miten käyttöoikeutta pyydetään ja miten se myönnetään.

## Katso myös

Liitä jokin yllä olevista skripteistä [skriptitarkistimeen](validator.mdx), niin näet, mitä virheitä se antaa nykyisellä CCK:lla. [Rajapinnan käytännöt](api-conventions.md) selittää, miksi ominaisuuksista tuli `Get*()`-metodeja. [CCK:n muutosloki](changelog/index.md) kertoo, milloin kukin rajapinta muuttui. [Tapahtumat](events.md) esittelee esimerkeissä käytetyt pelaaja-, esine- ja verkkotapahtumat.
