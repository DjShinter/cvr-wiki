---
title: Yhteisön WASM-esimerkit
description: CVR:n sisällöntuottajien jakamia WASM-projekteja sekä kuvaukset siitä, mitä ne havainnollistavat ja mitä niiden koonti nykyisellä CCK:lla edellyttää.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Tälle sivulle on koottu CVR:n testiyhteisössä jaettuja sisällöntuottajien WASM-projekteja. Kunkin esimerkin kohdalla kerrotaan, mitä projekti havainnollistaa ja mitkä kutsut on päivitettävä nykyistä CCK-versiota (4.0.3-Preview.2-WASM) varten. Useimmat vanhat skriptit lakkaavat toimimasta samoissa kohdissa. Rajapinnan ominaisuuksista tuli metodeja, esimerkiksi `Player.Username` korvattiin metodilla `GetUsername()`. Lisäksi `BufferReaderWriter` jaettiin tyyppeihin `BufferWriter` ja `BufferReader`, ja paikallisen pelaajan liikkumista ohjaavat jäsenet siirrettiin rajapintaan `LocalPlayer.CharacterController`.

## Huomioitavat rajapintamuutokset [#api-moves-to-check]

| Vanha | Nykyinen |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` tai `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Samat metodit rajapinnassa `LocalPlayer.CharacterController` (`SetPosition` ottaa vastaan lipun `updateGround`) |

Jäsenet `LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` ja `Respawn()` ovat edelleen käytettävissä suoraan luokasta `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Kenttä | Arvo |
| --- | --- |
| Maailman tunniste | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Lähdekoodi | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-kansio | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Käyttö | Kopioi `.gb`-tiedostot taulukossa näkyvään kansioon. Vaihda seuraavaan löydettyyn ROM-tiedostoon painamalla pelissä `Insert`. |

Kokonaan WASM-skriptinä toimiva Game Boy -emulaattori emuloi prosessoria, jäljittelee PPU:n renderöintiä, tukee MBC3-muistiohjainta ja määrittää peliohjaimen painikkeille vastineet. Esimerkki havainnollistaa, kuinka vaativaa emulointia ajoympäristössä voi tehdä.

Emulaattori etsii ROM-tiedostot metodilla `FileStorage.GetFiles()` ja lukee ne raakatiedostoina. Tällainen luku toimii vain maailmoissa ja edellyttää käyttöoikeutta `FileStorageReadRawFiles`. Emulaattori jäljittelee prosessorin toimintaa jokaisella ruudulla metodissa `Update` ja pysyy kutsukohtaisen epookkibudjetin rajoissa. Nykyisessä peliversiossa maailman virtuaalikoneen budjetti on 50 millisekuntia kutsua kohti. Emulaattori piirtää LCD-näytön kuvan `Texture2D`-tekstuuriin.

Emulaattori käyttää ajanottoon luokkaa `System.Diagnostics.Stopwatch`. Skriptien tarkistin merkitsee nimiavaruuden `System.Diagnostics` kielletyksi luokan `Process` vuoksi, joten varoitus on aiheeton, jos skripti käyttää nimiavaruudesta vain ajanottoon tarkoitettua `Stopwatch`-luokkaa.

Vertaa skriptiä sivun alussa kuvattuihin rajapintamuutoksiin ennen koontia. Maailman skriptin on pyydettävä käyttöoikeudet `FileStorageApiAllowed` ja `FileStorageReadRawFiles`, ja ne on myönnettävä, jotta tiedostojen lukeminen onnistuu. Projektin kansionimi `Assets/test_UdonProgramSources/` on peräisin aiemmasta VRChatin Udon-sovituksesta, jonka pohjalta nykyiset skriptit tehtiin.

## Optime GBA [#optime-gba]

Projektin lähdekoodi on saatavilla GitHubissa (https://github.com/Exterrata/CVROptimeGBA).

Optime GBA -emulaattorin sovitus sisältää oman `Proxies/`-kansion, jossa ovat käsin kirjoitetut `WasmBehaviour` ja `ExternallyVisibleAttribute` sekä tyyppisovitteet `Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop` ja `World`. Ne tehtiin ennen kuin CCK:ssa oli omat tyngät.

Mukana toimitettu `Proxies/WasmBehaviour.cs` käyttää ajonaikaista reflektiota `TriggerScriptEvent`-kutsun välittämiseen. Siihen tarvitaan asetus `CCKWasmProjectDescriptor.enableReflection = true`, joka kasvattaa käännetyn `.wasm`-tiedoston kokoa huomattavasti.

Poista `Proxies/`, kun päivität projektin nykyiselle CCK:lle, ja käytä kutsujen välittämiseen CCK:n lähdekoodigeneraattoria ja tynkiä. Näin moduuli pienenee ja reflektio voidaan pitää poissa käytöstä. Korvaa `BufferReadWriter`-sovite tyypeillä `BufferWriter` ja `BufferReader` ja vaihda emulaattorin ominaisuusviittaukset, kuten `player.Username`, vastaaviksi `Get*()`-metodikutsuiksi.

Jaettu versio on vanha, ja sen koonti nykyisellä CCK:lla edellyttää näitä muutoksia.

## Example Gimmicks World [#example-gimmicks-world]

| Kenttä | Arvo |
| --- | --- |
| Maailman tunniste | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Lähdepaketti | `WasmExamplesWorld.unitypackage` (vaatii ProBuilderin, TextMeshPron ja uusimman WASM CCK:n) |

Maailma kirjaa pelaajien `join`-, `leave`- ja `respawn`-tapahtumat lokiin ja välittää tekstikeskustelun pelaajien välillä verkon kautta. Propien tuhoamisalue nostaa propin ilmaan, pyörittää sitä ja pienentää sen, ennen kuin skripti kutsuu metodia `Prop.Destroy()`. Lisäksi maailmassa on paikallisen pelaajan klooni, joka näyttää pelaajan kuin peilissä, sekä maailman sisään rakennettu pienoismaailma, jonka kamera kompensoi mittakaavaeron. Mukana on myös muutama yksinkertainen esimerkki lokin käytöstä.

Seitsemästä mukana toimitetusta skriptistä neljässä tarvitaan pieniä muutoksia, jotta ne toimivat nykyisellä CCK:lla.

### Paketin skriptit [#scripts-in-the-package]

| Skripti | Tila | Huomautukset |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Toimii | Tyhjä merkintäkomponentti, joka ei tarvitse muutoksia. |
| `NetworkManager.cs` | Korjattava | Vaihda `sender.Username` muotoon `sender.GetUsername()`. Se toimii ilman käyttöoikeutta. Vain `GetUserId()` vaatii käyttöoikeuden `AccessUserIdentity`. |
| `PlayerClone.cs` | Korjattava | `LocalPlayer.GetPosition()` ja `GetRotation()` siirtyivät rajapintaan `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` toimii kuten ennenkin. |
| `PropDestroyer.cs` | Korjattava | Vaihda `prop.RootTransform` muotoon `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Toimii pääosin | `System.IO.Path.GetFileNameWithoutExtension(filePath)` käsittelee vain merkkijonoa. Tarkistin merkitsee silti luokan `System.IO.Path` kielletyksi. Saat varoituksen pois pienellä apumetodilla, joka käyttää metodia `LastIndexOf`. |
| `SmallWorld.cs` | Toimii | Käyttää jo metodia `GetPlaySpaceScale()`. |
| `TextWall.cs` | Korjattava | `player.Username` esiintyy neljässä kohdassa (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Vaihda jokainen niistä muotoon `player.GetUsername()`. |

### Nykyisen CCK:n vaatimat muutokset [#required-edits-for-current-cck]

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

`PlayerClone.cs`-esimerkissä olennaista on kutsujen muoto. Paketissa muuttujien nimet voivat olla erilaiset. Jos skripti lisäksi pakkaa verkkoviestejä tyypillä `BufferReaderWriter`, tee sivun alun taulukossa kuvatut puskurimuutokset.

### Hiekkalaatikon tarkistimen tulokset [#cross-reference-against-the-sandbox-validator]

Jos alkuperäinen `TextWall.cs` tarkistetaan [skriptien tarkistimella](validator.mdx), tarkistin ilmoittaa neljä kertaa `` `Player.Username` not found `` ja ehdottaa lähimmäksi vastineeksi nimeä `GetUsername`. Tarkistin näyttää myös tiedoterivin `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`, joka on korjatun version ainoa ilmoitus.

## Yksinkertainen sallittujen käyttäjien luettelo [#simple-whitelist]

Tässä mallissa käyttäjätunnisteiden luettelo määrää, kenelle GameObject otetaan käyttöön tai takaisinkutsu suoritetaan. Malli sopii esimerkiksi palkintovarusteisiin, käyttöliittymän päällä näkyviin ylläpitonäkymiin ja vain kehittäjille näkyviin virheenkorjauspaneeleihin.

### Alkuperäinen koodikatkelma (vanhentunut) [#original-snippet-outdated]

Julkaistu katkelma ei käänny nykyisellä CCK:lla, koska se käyttää vanhaa ominaisuutta `Player.UserId`.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Ominaisuus korvattiin metodilla `GetUserId()`, jonka käyttö edellyttää edelleen maailman `AccessUserIdentity`-käyttöoikeutta. Maailman on pyydettävä tämä oikeus ennen tunnisteen lukemista, sillä ilman sitä peli palauttaa todellisen tunnisteen sijaan GUID-tunnisteen, jonka kaikki numerot ovat nollia (`00000000-0000-0000-0000-000000000000`).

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

Korjatussa versiossa ominaisuus `UserId` on korvattu metodilla `GetUserId()`. Skripti pyytää käyttöoikeuden yhdellä kutsulla `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })`, jotta `GetUserId()` voi pyynnön hyväksymisen jälkeen palauttaa oikean tunnisteen pelkkiä nollia sisältävän GUID-tunnisteen sijaan. Kun käyttäjä hyväksyy pyynnön, `OnWorldPermissionsChanged()` tekee tarkistuksen uudelleen. Jos käyttäjä hylkää pyynnön, häntä käsitellään kuten luettelon ulkopuolista käyttäjää ilman erillistä ilmoitusta. Tarkistus päättyy heti, jos vastaan tulee null-arvo, tyhjä arvo tai pelkistä nollista koostuva tunniste. Näin lokiin ei kerry toistuvia ilmoituksia.

### Käyttö muissa skripteissä [#consuming-from-another-script]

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

Ominaisuuteen `Whitelist.IsWhitelisted` tallennetaan ensimmäisen tarkistuksen tulos, jotta muut skriptit voivat lukea sen tekemättä sidontakutsuja jokaisella ruudulla.

## Käyttöoikeudet [#permissions-reminder]

Näistä esimerkeistä vain sallittujen käyttäjien luettelo tarvitsee käyttöoikeuden käyttäjätunnisteeseen. Example Gimmicks Worldin `NetworkManager`- ja `TextWall`-skriptit kutsuvat metodia `GetUsername()`, joka toimii ilman käyttöoikeutta. Sallittujen käyttäjien luettelo puolestaan käyttää metodia `GetUserId()`, joka edellyttää oikeutta `AccessUserIdentity`. Ilman oikeutta peli palauttaa GUID-tunnisteen, jonka kaikki numerot ovat nollia, joten maailman on asetettava käyttöoikeuspyynnössä vastaava lippu. Sivulla [Maailman käyttöoikeudet](world-permissions.md) kuvataan koko prosessi pyynnöstä oikeuden myöntämiseen.

## Aiheesta lisää [#related]

Liitä jokin esimerkkiskripteistä [skriptien tarkistimeen](validator.mdx) ja katso, mitä virheitä tarkistin ilmoittaa nykyistä CCK-versiota käytettäessä. Sivulla [WASM-rajapinnan käytännöt](api-conventions.md) kerrotaan, miksi ominaisuuksia korvattiin `Get*()`-metodeilla, ja [CCK:n muutoslokista](changelog/index.md) käy ilmi, milloin kukin rajapinta muuttui. Sivulla [Tapahtumat](events.md) kuvataan esimerkkien pelaaja-, propi- ja verkkotapahtumat.
