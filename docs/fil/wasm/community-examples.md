---
title: Mga Halimbawa mula sa Komunidad
description: Mga WASM project na ibinahagi ng mga creator ng CVR, ang ipinapakita ng bawat isa, at ang mga kailangang baguhin para ma-build gamit ang kasalukuyang CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Ito ang mga WASM project na ibinahagi ng mga creator sa testing community ng CVR. Makikita mo kung ano ang ipinapakita ng bawat isa at kung aling mga tawag ang kailangan mong i-update para sa kasalukuyang CCK, 4.0.3-Preview.2-WASM. Sa parehong mga bahagi pumapalya ang karamihan sa mga lumang script. Naging method ang mga miyembrong dating property (`Player.Username` ay `GetUsername()` na), hinati ang `BufferReaderWriter` sa `BufferWriter` at `BufferReader`, at inilipat sa `LocalPlayer.CharacterController` ang pagkontrol sa galaw ng lokal na manlalaro.

## Mga pagbabago sa API na dapat mong suriin

| Dati | Ngayon |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` o `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | parehong mga method sa `LocalPlayer.CharacterController` (tumatanggap ang `SetPosition` ng flag na `updateGround`) |

Ang `LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` at `Respawn()` ay nasa `LocalPlayer` pa rin.

## GB Emulator

| Field | Value |
| --- | --- |
| World ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Source | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Folder ng ROM | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Paggamit | Ilagay ang mga `.gb` file sa folder sa itaas. Pindutin ang `Insert` habang nasa laro para lumipat sa susunod na nakitang ROM. |

Isa itong kumpletong Game Boy emulator na tumatakbo bilang WASM script. Kasama rito ang CPU emulation, pag-render ng PPU, MBC3 mapper at pag-map ng joypad. Makikita mo rito kung ano ang kayang patakbuhin ng runtime.

Hinahanap ang mga ROM gamit ang `FileStorage.GetFiles()` at binabasa ang raw na laman ng mga file. Para lang sa world ang pagbasa nito at kailangan ang pahintulot na `FileStorageReadRawFiles`. Ine-emulate ang CPU sa bawat frame sa loob ng `Update`, pasok sa epoch budget bawat tawag (50 ms para sa mga VM ng world sa kasalukuyang build ng laro). Dinodrowing ang LCD sa isang `Texture2D`.

Gumagamit ito ng `System.Diagnostics.Stopwatch` para sukatin ang oras. Nakalista sa validator ang `System.Diagnostics` bilang bawal na namespace dahil sa `Process`. Timer lang ang `Stopwatch`, kaya puwede mong ituring na false positive ang warning kung Stopwatch lang ang gamit mo.

Suriin ang mga pagbabago sa API sa itaas bago ka mag-build. Kailangang hilingin at maaprubahan para sa world ang `FileStorageApiAllowed` at `FileStorageReadRawFiles`. Galing pa sa lumang project ang pangalan ng folder na `Assets/test_UdonProgramSources/` sa repository. Inangkop ang mga script mula sa naunang Udon (VRChat) port.

## Optime GBA

Source sa https://github.com/Exterrata/CVROptimeGBA

Port ito ng Optime GBA emulator. May sarili itong folder na `Proxies/` na may mano-manong isinulat na `WasmBehaviour`, `ExternallyVisibleAttribute` at mga shim para sa mga type (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Ginawa ang lahat ng iyon bago nagkaroon ng sariling stub ang CCK.

Dini-dispatch ng kasamang `Proxies/WasmBehaviour.cs` ang `TriggerScriptEvent` gamit ang reflection sa runtime, kaya kailangan ang `CCKWasmProjectDescriptor.enableReflection = true`. Dahil dito, mas malaki ang na-compile na `.wasm`.

Kung iaangkop mo ito sa kasalukuyang CCK, burahin ang `Proxies/` at ipaubaya ang pag-dispatch sa source generator at mga stub ng CCK. Liliit ang module at puwede mong panatilihing naka-off ang reflection. Palitan ang shim na `BufferReadWriter` ng `BufferWriter` at `BufferReader`. Palitan din ang mga tawag sa property sa code ng emulator (gaya ng `player.Username`) ng mga katumbas na method na `Get*()`.

Lumang kopya ito ng project. Kailangan mong gawin ang mga pagbabagong iyon para ma-build ito nang maayos gamit ang kasalukuyang CCK.

## Example Gimmicks World

| Field | Value |
| --- | --- |
| World ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Source package | `WasmExamplesWorld.unitypackage` (kailangan ang ProBuilder, TextMeshPro at ang pinakabagong WASM CCK) |

Nila-log ng world ang mga event na `join`, `leave` at `respawn` ng mga manlalaro at may text chat ito sa network. May zone din ito na nag-aangat, nagpapaikot at nagpapaliit ng prop bago tumawag ng `Prop.Destroy()`, clone na nagre-render sa lokal na manlalaro na parang salamin, at mini world (isang world na ini-scale sa loob ng world, na may camera na bumabawi sa pagbabago ng scale). May ilan din itong simpleng paraan ng pag-log.

Sa pitong script sa package, apat ang kailangan mong baguhin nang kaunti para sa kasalukuyang CCK.

### Mga script sa package

| Script | Status | Mga tala |
| --- | --- | --- |
| `CameraDepthHelper.cs` | OK | Marker behaviour lang ito na walang laman, kaya walang masisira. |
| `NetworkManager.cs` | Kailangang ayusin | Palitan ang `sender.Username` ng `sender.GetUsername()`, na walang kailangang pahintulot. `GetUserId()` lang ang nangangailangan ng `AccessUserIdentity`. |
| `PlayerClone.cs` | Kailangang ayusin | Lumipat ang `LocalPlayer.GetPosition()` at `GetRotation()` sa `LocalPlayer.CharacterController`. Pareho pa rin ang `GetPlaySpaceScale()`. |
| `PropDestroyer.cs` | Kailangang ayusin | Palitan ang `prop.RootTransform` ng `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Halos OK | String lang ang pinoproseso ng `System.IO.Path.GetFileNameWithoutExtension(filePath)` at wala itong tawag sa filesystem, pero minamarkahan pa rin ng validator na bawal ang `System.IO.Path`. Gumamit ng maliit na helper na may `LastIndexOf` para mawala ang warning. |
| `SmallWorld.cs` | OK | Gumagamit na ng `GetPlaySpaceScale()`. |
| `TextWall.cs` | Kailangang ayusin | Nasa apat na lugar ang `player.Username` (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Palitan ang bawat isa ng `player.GetUsername()`. |

### Mga kailangang baguhin para sa kasalukuyang CCK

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

Ipinapakita ng mga linya para sa `PlayerClone.cs` kung paano gawin ang tawag. Maaaring iba ang mga pangalan ng variable sa package. Kung may script ka ring gumagamit ng `BufferReaderWriter` para buuin ang mga mensahe sa network, sundin ang mga row tungkol sa buffer sa table sa itaas ng page na ito.

### Pagsusuri gamit ang sandbox validator

Kapag nag-paste ka ng ang `TextWall.cs` na wala pang pagbabago sa [Script Validator](validator.mdx), lalabas ang `` `Player.Username` not found `` (4 hits) with the closest-match hint `GetUsername`, plus the informational line `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Sa inayos na bersiyon, ang linyang iyon tungkol sa mga event na lang ang lalabas.

## Simpleng Allowlist

Gamitin ang pattern na ito para ibatay sa listahan ng mga user ID kung sino ang may access sa isang GameObject o callback. Halimbawa, puwede mo itong gamitin sa reward gear, admin overlay o debug panel na mga developer lang ang dapat makakita.

### Orihinal na snippet (luma na)

Gamit ng snippet sa orihinal na post ang lumang property na `Player.UserId`, kaya hindi ito mako-compile gamit ang kasalukuyang CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

`GetUserId()` na ang tawag at kailangan pa rin nito ang pahintulot ng world na `AccessUserIdentity`. Kung wala ang pahintulot, GUID na puro zero (`00000000-0000-0000-0000-000000000000`) ang ibinabalik ng laro sa halip na ang totoong ID. Kailangan muna itong hilingin ng world.

### Inayos na bersiyon (kasalukuyang CCK)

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

Mula sa orihinal na `UserId`, method na `GetUserId()` na ang gamit. Isang beses lang kailangang tumawag ng `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` para maibalik ng `GetUserId()` ang totoong ID kapag inaprubahan ang pahintulot. Kung wala pa ito, GUID na puro zero ang makukuha mo. Inuulit ng `OnWorldPermissionsChanged()` ang pagsusuri kapag inaprubahan ng user ang prompt. Kung tumanggi siya, mananatiling wala siya sa allowlist at walang lalabas na mensahe. Maagang nagre-return ang pagsusuri kapag null, walang laman o puro zero ang ID, kaya hindi napupuno ng paulit-ulit na mensahe ang log.

### Paggamit mula sa ibang script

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

Kino-cache ng `Whitelist.IsWhitelisted` ang resulta ng unang pagsusuri para mabasa ito ng ibang mga script nang hindi tumatawag sa mga binding sa bawat frame.

## Paalala sa mga pahintulot

Ang pattern lang ng allowlist ang nangangailangan ng pahintulot. Sa Gimmicks world, tumatawag ang `NetworkManager` at `TextWall` sa `GetUsername()` kahit walang pahintulot. Gumagamit ang allowlist ng `GetUserId()`, na nangangailangan ng `AccessUserIdentity`. Kapag wala ito, GUID na puro zero ang makukuha mo, kaya kailangang hilingin ng world ang flag na iyon. Inilalarawan sa [Mga Pahintulot ng World](world-permissions.md) ang buong proseso ng paghiling at pag-apruba.

## Kaugnay na mga page

I-paste ang alinman sa mga script sa itaas sa [Script Validator](validator.mdx) para makita kung anong mga error ang lalabas sa kasalukuyang CCK. Ipinapaliwanag ng [Mga Convention ng API](api-conventions.md) kung bakit naging mga method na `Get*()` ang mga property. Makikita sa [Changelog ng CCK](changelog/index.md) kung kailan lumipat ang bawat API. Nasa [Mga Event](events.md) ang mga event ng manlalaro, prop at network na ginamit sa mga halimbawa.
