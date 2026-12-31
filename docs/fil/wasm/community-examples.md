---
title: Mga halimbawa mula sa komunidad
description: "Mga WASM project na ibinahagi ng CVR creator, mga ipinapakita ng bawat isa at mga pagbabagong kailangan para ma-build sa kasalukuyang CCK."
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

Ibinahagi ng mga creator sa testing community ng CVR ang mga WASM project na ito. Nakasaad sa bawat halimbawa kung ano ang ipinapakita nito at kung aling mga tawag ang kailangang i-update para sa kasalukuyang CCK, 4.0.3-Preview.2-WASM. Kadalasan ay iisang hanay ng mga tawag ang nagdudulot ng problema sa mga lumang script. Naging mga method ang mga member na dating property (ang `Player.Username` ay `GetUsername()` na), hinati ang `BufferReaderWriter` sa `BufferWriter` at `BufferReader`, at inilipat sa `LocalPlayer.CharacterController` ang pagkontrol sa paggalaw ng lokal na manlalaro.

## Mga pagbabago sa API na dapat suriin [#api-moves-to-check]

| Dating API | Kasalukuyang API |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` o `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Nasa `LocalPlayer.CharacterController` na ang parehong mga method (tumatanggap ang `SetPosition` ng flag na `updateGround`) |

Nananatili ang `LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` at `Respawn()` sa `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Field | Value |
| --- | --- |
| ID ng world | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Pinagmulan | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Folder para sa mga ROM | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` sa kasalukuyang build ng laro. Binubuksan ito ng button na Open Storage Folder sa pahina ng mga pahintulot ng world. |
| Paggamit | Ilagay ang mga file na `.gb` sa folder sa itaas. Pindutin ang `Insert` habang nasa laro para lumipat sa susunod na natukoy na ROM. |

Isa itong kumpletong Game Boy emulator na tumatakbo sa WASM, na may CPU emulation, pag-render ng PPU, MBC3 mapper at pag-map ng joypad. Ipinapakita ng project kung gaano kalawak ang kayang gawin sa runtime.

Hinahanap ng emulator ang mga ROM gamit ang `FileStorage.GetFiles()` at binabasa ang mga ito bilang sariling file ng manlalaro. Sa world lamang ito gumagana at kailangan ang pahintulot na Read User Files (`FileStorageReadRawFiles`). Ine-emulate ang CPU sa bawat frame sa loob ng `Update` nang hindi lumalampas sa limitasyon sa oras para sa isang world, na hanggang 200 ms bawat tawag at humigit-kumulang 200 ms bawat segundo (tingnan ang [Mga limitasyon](limits.md#compute-budget)). Iginuguhit ang LCD sa isang `Texture2D`.

Gumagamit ang emulator ng `System.Diagnostics.Stopwatch` para sukatin ang oras, na puwedeng i-build at patakbuhin sa isang script. Iniuulat pa rin ng validator ang `using System.Diagnostics;` bilang error na `CVR0002`, kaya bumabagsak ang pagsusuri. Isulat nang buo ang `System.Diagnostics.Stopwatch` at alisin ang `using` upang wala nang iulat ang validator tungkol dito.

Bago mag-build, suriin ang script ayon sa mga pagbabago sa API sa itaas. Kailangang hilingin at ipagkaloob sa world ang `FileStorageApiAllowed` at `FileStorageReadRawFiles`. Napanatili ang pangalan ng folder na `Assets/test_UdonProgramSources/` sa repository dahil inangkop ang mga script mula sa isang naunang port para sa Udon (VRChat).

## Optime GBA [#optime-gba]

Pinagmulan: https://github.com/Exterrata/CVROptimeGBA

Port ito ng Optime GBA emulator. May sarili itong folder na `Proxies/` na naglalaman ng manu-manong isinulat na `WasmBehaviour`, isang `ExternallyVisibleAttribute` at mga shim para sa mga type na `Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`. Isinulat ang lahat bago nagkaroon ng sariling mga stub ang CCK.

Gumagamit ng reflection sa runtime ang kasamang `Proxies/WasmBehaviour.cs` para i-dispatch ang `TriggerScriptEvent`. Dahil dito, kailangan ang `CCKWasmProjectDescriptor.enableReflection = true`, na nagpapalaki nang husto sa na-compile na `.wasm`.

Para iangkop ang port sa kasalukuyang CCK, alisin ang `Proxies/` at ipaubaya ang pag-dispatch ng mga tawag sa source generator at mga stub ng CCK. Liliit ang module at puwedeng manatiling naka-disable ang reflection. Palitan ang shim na `BufferReadWriter` ng `BufferWriter` at `BufferReader`, at gamitin ang mga method na `Get*()` bilang kapalit ng mga tawag sa property sa code ng emulator (halimbawa, `player.Username`).

Lumang bersiyon ito ng project, kaya kailangan ang pagbabagong iyon upang ma-build nang maayos gamit ang kasalukuyang CCK.

## Example Gimmicks World [#example-gimmicks-world]

| Field | Value |
| --- | --- |
| ID ng world | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Package ng source | `WasmExamplesWorld.unitypackage` (kailangan ang ProBuilder, TextMeshPro at ang pinakabagong WASM CCK) |

Itinatala ng world ang mga event na `join`, `leave` at `respawn` ng mga manlalaro at mayroon itong text chat na gumagamit ng networking. Mayroon din itong zone na nag-aangat, nagpapaikot at nagpapaliit ng prop bago ito i-destroy gamit ang `Prop.Destroy()`, clone ng manlalaro na nagre-render sa lokal na manlalaro na parang salamin, at mini world (isang world sa loob ng world na may ibang scale at camera na umaayon sa scale nito). Kasama rin ang ilang simpleng paraan ng pag-log.

Sa pitong script na nasa package, apat ang nangangailangan ng kaunting pagbabago para sa kasalukuyang CCK.

### Mga script sa package [#scripts-in-the-package]

| Script | Status | Mga tala |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Maayos | Behaviour na nagsisilbing marker lamang at walang laman, kaya walang kailangang ayusin. |
| `NetworkManager.cs` | Kailangang ayusin | Palitan ang `sender.Username` ng `sender.GetUsername()`, na hindi nangangailangan ng pahintulot. Para sa `GetUserId()` lamang kailangan ang `AccessUserIdentity`. |
| `PlayerClone.cs` | Kailangang ayusin | Nasa `LocalPlayer.CharacterController` na ang `LocalPlayer.GetPosition()` at `GetRotation()`. Walang pagbabago sa `GetPlaySpaceScale()`. |
| `PropDestroyer.cs` | Kailangang ayusin | Palitan ang `prop.RootTransform` ng `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Halos maayos | Sa string lamang gumagana ang `System.IO.Path.GetFileNameWithoutExtension(filePath)` at maayos itong nabi-build, pero iniuulat ng validator ang `System.IO.Path` bilang error na `CVR0003`. Mawawala ang error kung gagamit ng maikling helper na gumagamit ng `LastIndexOf` bilang kapalit. |
| `SmallWorld.cs` | Maayos | `GetPlaySpaceScale()` na ang ginagamit. |
| `TextWall.cs` | Kailangang ayusin | Lumilitaw ang `player.Username` sa apat na lugar (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Palitan ang bawat isa ng `player.GetUsername()`. |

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

Ipinapakita ng mga linya para sa `PlayerClone.cs` ang anyo ng tawag. Maaaring iba ang mga pangalan ng variable sa package. Kung gumagamit din ang isang script ng `BufferReaderWriter` para buuin ang mga mensahe sa network, ilapat ang mga pagbabago para sa buffer na nasa talahanayan sa itaas ng pahina.

### Pagsusuri gamit ang validator ng sandbox [#cross-reference-against-the-sandbox-validator]

Kapag ni-paste sa [Validator ng Script](validator.mdx) ang `TextWall.cs` na wala pang pagbabago, mabibigo ang compilation dahil sa error na `CS1061` ('Player' does not contain a definition for 'Username') sa bawat isa sa apat na gamit. Lalabas din ang linyang pang-impormasyon na `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Sa naayos na bersiyon, ang linyang pang-impormasyon tungkol sa mga event na lamang ang lumalabas.

## Simpleng allowlist [#simple-whitelist]

Isang simpleng pattern ito para malimitahan ang access sa GameObject o callback batay sa listahan ng mga user ID. Magagamit ito para sa gear na gantimpala, overlay para sa admin o debug panel na mga developer lamang ang dapat makakita.

### Orihinal na snippet (lumang bersiyon) [#original-snippet-outdated]

Ginagamit pa ng snippet mula sa orihinal na post ang lumang property na `Player.UserId`, kaya hindi ito nako-compile gamit ang kasalukuyang CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Ang katumbas na method ngayon ay `GetUserId()`, na nangangailangan pa rin ng pahintulot sa world na `AccessUserIdentity`. Kung wala ang pahintulot na iyon, GUID na puro zero (`00000000-0000-0000-0000-000000000000`) ang ibinabalik ng laro sa halip na ang aktuwal na ID, kaya kailangang humingi muna ng pahintulot ang world.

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

Pinalitan ang orihinal na `UserId` ng method na `GetUserId()`. Sa isang tawag sa `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })`, ibinabalik na ng `GetUserId()` ang aktuwal na ID sa halip na GUID na puro zero. Kapag inaprubahan ng manlalaro ang prompt, itinatakda ng `OnWorldPermissionsChanged()` ang pagsusuri sa susunod na frame dahil sa loob ng tawag na iyon ay ang dating pinili pa rin ng manlalaro ang sinusunod ng `GetUserId()`. Kung tanggihan ang kahilingan, hindi mapapahintulutan ang manlalaro at walang abisong lalabas. Maagang natatapos ang pagsusuri kung null, walang laman o puro zero ang ID upang hindi paulit-ulit na maglabas ng mga mensahe sa log.

### Paggamit ng resulta sa ibang script [#consuming-from-another-script]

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

Iniimbak ng `Whitelist.IsWhitelisted` ang resulta sa cache, kaya puwedeng suriin ng ibang mga script ang value sa bawat frame nang maliit lang ang gastos sa computation hanggang makuha ang sagot.

## Pahintulot na kailangan ng allowlist [#permissions-reminder]

Sa mga pattern na ito, ang allowlist lamang ang nangangailangan ng pahintulot. Sa Example Gimmicks World, tumatawag ang `NetworkManager` at `TextWall` sa `GetUsername()`, na gumagana kahit walang pahintulot. Gumagamit naman ang allowlist ng `GetUserId()`, na nangangailangan ng `AccessUserIdentity`. Kung wala nito, GUID na puro zero ang ibinabalik, kaya kailangang hilingin ng world ang flag na iyon. Inilalarawan sa [Mga pahintulot sa world](world-permissions.md) kung ano ang nakikita ng manlalaro, ang mga sagot na bahagi lamang ng kahilingan ang inaprubahan, at kung paano muling subukan ang prompt.

## Mga kaugnay na pahina [#related]

I-paste ang alinman sa mga script sa itaas sa [Validator ng Script](validator.mdx) para makita ang mga error na lumalabas gamit ang kasalukuyang CCK. Ipinaliliwanag sa [Mga Convention ng API](api-conventions.md) kung bakit naging mga method na `Get*()` ang mga property. Makikita sa [Changelog ng WASM CCK](changelog/index.md) kung kailan inilipat ang bawat API. Nasa [Mga Event](events.md) ang paliwanag sa mga event ng manlalaro, prop at network na ginamit sa mga halimbawa.
