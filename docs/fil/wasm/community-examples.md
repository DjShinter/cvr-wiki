---
title: Mga halimbawa mula sa komunidad
description: Mga WASM project na ibinahagi ng mga creator ng CVR, kasama ang paliwanag sa bawat halimbawa at ang mga pagbabagong kailangan para ma-build ito gamit ang kasalukuyang CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Mula sa testing community ng CVR ang mga WASM project na ito. Nakasaad sa bawat halimbawa kung ano ang ipinapakita nito at kung aling mga tawag ang kailangang i-update para sa kasalukuyang CCK, 4.0.3-Preview.2-WASM. Madalas na sa parehong mga tawag pumapalya ang mga lumang script. Pinalitan ng mga method ang mga member na dating property (`Player.Username` ay `GetUsername()` na), hinati ang `BufferReaderWriter` sa `BufferWriter` at `BufferReader`, at inilipat sa `LocalPlayer.CharacterController` ang pagkontrol sa galaw ng lokal na manlalaro.

## Mga pagbabago sa API na dapat suriin [#api-moves-to-check]

| Dating API | Kasalukuyang API |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` o `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Ang parehong mga method ay nasa `LocalPlayer.CharacterController` na (tumatanggap ang `SetPosition` ng flag na `updateGround`) |

Nananatili ang `LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` at `Respawn()` sa `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Field | Value |
| --- | --- |
| ID ng world | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Pinagmulan | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Folder para sa mga ROM | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Paggamit | Ilagay sa folder sa itaas ang mga file na `.gb`. Sa laro, pindutin ang `Insert` para lumipat sa susunod na ROM na natukoy ng emulator. |

Kumpletong Game Boy emulator ito na tumatakbo sa WASM, na may CPU emulation, pag-render ng PPU, MBC3 mapper at pag-map ng joypad. Ipinapakita ng halimbawa kung hanggang saan kayang gamitin ang runtime.

Hinahanap ng emulator ang mga ROM gamit ang `FileStorage.GetFiles()` at binabasa ang raw na laman ng mga file, na pinapayagan lamang sa world at nangangailangan ng pahintulot na `FileStorageReadRawFiles`. Ine-emulate nito ang CPU sa bawat frame sa loob ng `Update` nang hindi lumalampas sa epoch budget ng bawat tawag (50 ms para sa mga VM ng world sa kasalukuyang build ng laro), at iginuguhit nito ang LCD sa isang `Texture2D`.

Sinusukat ng emulator ang oras gamit ang `System.Diagnostics.Stopwatch`. Minamarkahan ng validator na bawal ang namespace na `System.Diagnostics` dahil sa `Process`. Timer lamang ang `Stopwatch`, kaya maituturing na false positive ang warning kapag Stopwatch lamang ang ginagamit.

Bago mag-build, ihambing ang script sa mga pagbabago sa API na nakalista sa itaas. Kailangang hilingin ng world ang mga pahintulot na `FileStorageApiAllowed` at `FileStorageReadRawFiles` at hintaying maaprubahan ang mga ito. Namana ang pangalan ng folder na `Assets/test_UdonProgramSources/` sa repository dahil inangkop ang mga script mula sa isang naunang port para sa Udon (VRChat).

## Optime GBA [#optime-gba]

Nasa https://github.com/Exterrata/CVROptimeGBA ang source code ng port.

Ang port na ito ng Optime GBA emulator ay may sariling folder na `Proxies/`. Naroon ang direktang isinulat na `WasmBehaviour`, ang `ExternallyVisibleAttribute` at ang mga shim para sa mga type na `Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop` at `World`, na pawang isinulat bago nagkaroon ng sariling mga stub ang CCK.

Gumagamit ng reflection sa runtime ang kasamang `Proxies/WasmBehaviour.cs` para i-dispatch ang `TriggerScriptEvent`. Dahil dito, kailangang itakda ang `CCKWasmProjectDescriptor.enableReflection = true`, kaya lumalaki nang husto ang na-compile na `.wasm`.

Kung iaangkop ang port sa kasalukuyang CCK, alisin ang `Proxies/` at hayaang ang source generator at mga stub ng CCK ang mag-dispatch ng mga tawag. Sa ganitong paraan, liliit ang module at puwedeng manatiling naka-disable ang reflection. Palitan ang shim na `BufferReadWriter` ng `BufferWriter` at `BufferReader`, at palitan ang mga tawag sa property sa code ng emulator (gaya ng `player.Username`) ng katumbas na mga method na `Get*()`.

Naunang bersiyon ito ng project, kaya kailangan ang refactor na iyon bago ma-build nang maayos gamit ang kasalukuyang CCK.

## Example Gimmicks World [#example-gimmicks-world]

| Field | Value |
| --- | --- |
| ID ng world | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Package ng source | `WasmExamplesWorld.unitypackage` (kailangan ang ProBuilder, TextMeshPro at ang pinakabagong WASM CCK) |

Itinatala ng world ang mga event na `join`, `leave` at `respawn` ng mga manlalaro at may text chat itong gumagamit ng networking. Mayroon din itong zone na nag-aangat, nagpapaikot at nagpapaliit sa prop bago ito sirain sa pamamagitan ng `Prop.Destroy()`, pati clone na nagre-render sa lokal na manlalaro na parang repleksiyon sa salamin. Kasama rin ang isang mini world (isang world na ini-scale sa loob ng world, na may camera na nag-a-adjust ayon sa scale) at ilang simpleng paraan ng pag-log.

Sa pitong script na kasama sa package, apat ang nangangailangan ng kaunting pagbabago para sa kasalukuyang CCK.

### Mga script sa package [#scripts-in-the-package]

| Script | Status | Mga tala |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Maayos | Marker na behaviour na walang laman, kaya walang kailangang baguhin. |
| `NetworkManager.cs` | Kailangang ayusin | Palitan ang `sender.Username` ng `sender.GetUsername()`, na gumagana kahit walang pahintulot. `GetUserId()` lamang ang nangangailangan ng `AccessUserIdentity`. |
| `PlayerClone.cs` | Kailangang ayusin | Ilipat ang mga tawag sa `LocalPlayer.GetPosition()` at `GetRotation()` sa `LocalPlayer.CharacterController`. Gaya pa rin ng dati ang tawag sa `GetPlaySpaceScale()`. |
| `PropDestroyer.cs` | Kailangang ayusin | Sa script, palitan ang `prop.RootTransform` ng tawag na `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Halos maayos | Sa string lamang gumagana ang `System.IO.Path.GetFileNameWithoutExtension(filePath)` at hindi ito tumatawag sa filesystem, pero minamarkahan ng validator na bawal ang `System.IO.Path`. Mawawala ang warning kung gagamit ng maikling helper na gumagamit ng `LastIndexOf` bilang kapalit. |
| `SmallWorld.cs` | Maayos | `GetPlaySpaceScale()` na ang ginagamit ng script. |
| `TextWall.cs` | Kailangang ayusin | Palitan ang lahat ng apat na gamit ng `player.Username` (sa `AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage` at `AddPlayerRespawnedMessage`) ng `player.GetUsername()`. |

### Mga kailangang pagbabago para sa kasalukuyang CCK [#required-edits-for-current-cck]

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

Makikita sa mga linya para sa `PlayerClone.cs` ang anyo ng tawag, bagaman maaaring iba ang mga pangalan ng variable sa package. Kung gumagamit din ang script ng `BufferReaderWriter` para buuin ang mga mensahe sa network, sundin ang mga pagbabago para sa buffer sa talahanayan sa itaas.

### Pagsusuri sa validator ng sandbox [#cross-reference-against-the-sandbox-validator]

Kapag ni-paste sa [Validator ng Script](validator.mdx) ang `TextWall.cs` na wala pang pagbabago, apat na beses lalabas ang `` `Player.Username` not found ``, kasama ang `GetUsername` bilang pinakamalapit na tugma at ang linyang pang-impormasyon na `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Sa naayos na bersiyon, ang linya na lamang tungkol sa mga event ang lumalabas.

## Simpleng allowlist [#simple-whitelist]

Sa pattern na ito, listahan ng mga user ID ang batayan kung sino ang may access sa isang GameObject o callback. Magagamit ito, halimbawa, sa gear na gantimpala, overlay para sa admin, o debug panel na mga developer lamang ang dapat makakita.

### Orihinal na snippet (lumang bersiyon) [#original-snippet-outdated]

Gumagamit pa ang snippet mula sa orihinal na post ng lumang property na `Player.UserId`, kaya hindi ito nako-compile gamit ang kasalukuyang CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Ang katumbas na method ngayon ay `GetUserId()`, na nangangailangan pa rin ng pahintulot sa world na `AccessUserIdentity`. Kung wala ang pahintulot, GUID na puro zero (`00000000-0000-0000-0000-000000000000`) ang ibinabalik ng laro sa halip na ang aktuwal na ID, kaya kailangang humingi muna ng pahintulot ang world.

### Naayos na bersiyon para sa kasalukuyang CCK [#fixed-version-current-cck]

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

Pinalitan sa bagong bersiyon ang orihinal na `UserId` ng method na `GetUserId()`. Isang tawag sa `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` ang kailangan para maibalik ng `GetUserId()` ang aktuwal na ID sa halip na GUID na puro zero. Inuulit ng `OnWorldPermissionsChanged()` ang pagsusuri kapag inaprubahan ng user ang prompt. Kung tanggihan ang kahilingan, hindi pinapayagan ang user at walang abisong lalabas. Kung null, walang laman o puro zero ang ID, maagang natatapos ang pagsusuri nang hindi inuulit-ulit ang mga mensahe sa log.

### Resulta ng pagsusuri sa ibang script [#consuming-from-another-script]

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

Iniimbak ng `Whitelist.IsWhitelisted` sa cache ang resulta ng unang pagsusuri para mabasa ito ng ibang script nang hindi tumatawag sa mga binding sa bawat frame.

## Pahintulot na kailangan ng allowlist [#permissions-reminder]

Sa mga pattern na ipinakita rito, ang allowlist lamang ang nangangailangan ng pahintulot. Sa Example Gimmicks World, tumatawag ang `NetworkManager` at `TextWall` sa `GetUsername()`, na gumagana kahit walang pahintulot. Gumagamit naman ang allowlist ng `GetUserId()`, na nangangailangan ng `AccessUserIdentity`. Kung wala nito, GUID na puro zero ang ibinabalik, kaya kailangang hilingin ng world ang flag na iyon. Inilalarawan sa [Mga pahintulot sa world](world-permissions.md) ang buong proseso mula sa paghiling hanggang sa pag-apruba.

## Mga kaugnay na pahina [#related]

I-paste ang alinman sa mga script sa itaas sa [Validator ng Script](validator.mdx) para makita ang mga error na lumalabas gamit ang kasalukuyang CCK. Ipinaliliwanag sa [Mga Convention ng API](api-conventions.md) kung bakit naging mga method na `Get*()` ang mga property. Nasa [Changelog ng WASM CCK](changelog/index.md) kung kailan lumipat ang bawat API, at nasa [Mga Event](events.md) ang paliwanag sa mga event ng manlalaro, prop at networking na ginamit sa mga halimbawa.
