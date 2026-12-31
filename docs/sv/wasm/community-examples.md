---
title: Exempel från communityn
description: WASM-projekt som skapare i CVR har delat, med exempel på vad som går att göra och vilka ändringar som behövs för att bygga projekten med aktuellt CCK.
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

Skapare i CVR:s community för testning har delat de här WASM-projekten. För varje projekt anges vad det demonstrerar och vilka anrop som behöver anpassas till aktuellt CCK, 4.0.3-Preview.2-WASM. De flesta äldre skript behöver ändras på samma punkter. Medlemmar som tidigare var egenskaper har blivit metoder (`Player.Username` är nu `GetUsername()`), `BufferReaderWriter` har delats upp i `BufferWriter` och `BufferReader`, och styrningen av den lokala spelarens rörelser har flyttats till `LocalPlayer.CharacterController`.

## API-ändringar att kontrollera [#api-moves-to-check]

| Tidigare | Nuvarande |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` eller `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | samma metoder på `LocalPlayer.CharacterController` (`SetPosition` tar flaggan `updateGround`) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` och `Respawn()` ligger kvar på `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Fält | Värde |
| --- | --- |
| Världs-ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Källkod | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-mapp | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` i den aktuella spelbuilden. Knappen Open Storage Folder på världens behörighetssida öppnar mappen. |
| Användning | Lägg `.gb`-filer i mappen ovan. Tryck på `Insert` i spelet för att växla till nästa ROM-fil som emulatorn hittat. |

En komplett Game Boy-emulator som körs med WASM-skriptning och har CPU-emulering, PPU-rendering, minnesmappning med MBC3 och mappning av styrknapparna. Projektet visar hur krävande uppgifter som går att utföra i körmiljön.

Emulatorn hittar ROM-filerna med `FileStorage.GetFiles()` och läser dem som spelarens egna filer. Det fungerar bara i världar och kräver behörigheten Read User Files (`FileStorageReadRawFiles`). CPU:n emuleras i `Update` varje bildruta inom världens tidsgräns på högst 200 ms per anrop och ungefär 200 ms per sekund (se [Gränser](limits.md#compute-budget)). LCD-bilden ritas i en `Texture2D`.

För tidmätningen används `System.Diagnostics.Stopwatch`, som går att kompilera och köra i ett skript. Skriptvalideraren rapporterar dock `using System.Diagnostics;` som felet `CVR0002`, så valideringen misslyckas. Skriv ut hela namnet `System.Diagnostics.Stopwatch` och utelämna `using`. Då rapporterar valideraren inget fel för detta.

Kontrollera API-ändringarna ovan innan projektet byggs. Världen måste begära och beviljas `FileStorageApiAllowed` och `FileStorageReadRawFiles`. Mappen `Assets/test_UdonProgramSources/` i källkodsarkivet har kvar sitt äldre namn eftersom skripten anpassades från en tidigare portering till Udon (VRChat).

## Optime GBA [#optime-gba]

Källkod: https://github.com/Exterrata/CVROptimeGBA

En portering av emulatorn Optime GBA. Projektets egen mapp `Proxies/` innehåller en handskriven `WasmBehaviour`, ett `ExternallyVisibleAttribute` och typadaptrar (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Allt detta skrevs innan CCK fick egna stubbar.

Filen `Proxies/WasmBehaviour.cs` i projektet förmedlar `TriggerScriptEvent` med hjälp av reflektion vid körning. Det kräver inställningen `CCKWasmProjectDescriptor.enableReflection = true`, som gör den kompilerade `.wasm`-filen betydligt större.

Vid övergång till aktuellt CCK kan `Proxies/` tas bort så att CCK:s kodgenerator och stubbar sköter förmedlingen. Modulen blir då mindre och reflektion kan förbli avstängd. Ersätt adaptern `BufferReadWriter` med `BufferWriter` och `BufferReader`. Byt även ut egenskapsåtkomsten i emulatorkoden (exempelvis `player.Username`) mot `Get*()`-metoderna.

Det rör sig om en äldre version av projektet, som behöver arbetas om på det här sättet innan den går att bygga utan fel med aktuellt CCK.

## Example Gimmicks World [#example-gimmicks-world]

| Fält | Värde |
| --- | --- |
| Världs-ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Källpaket | `WasmExamplesWorld.unitypackage` (kräver ProBuilder, TextMeshPro och senaste WASM CCK) |

Världen loggar händelserna `join`, `leave` och `respawn` för spelare och har en textchatt över nätverket. Där finns även en zon som lyfter upp, roterar och krymper en prop innan den anropar `Prop.Destroy()`. Andra exempel är en spelarkopia som renderar den lokala spelaren som i en spegel, en miniatyrvärld (en skalad värld inuti världen, med en kamera som kompenserar för skalan) och några enkla sätt att logga information.

Fyra av de sju skripten i paketet behöver mindre ändringar för att fungera med aktuellt CCK.

### Skript i paketet [#scripts-in-the-package]

| Skript | Status | Kommentar |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Fungerar | Tom skriptkomponent som fungerar som markör och därmed inte påverkas av ändringarna. |
| `NetworkManager.cs` | Kräver ändring | Byt `sender.Username` mot `sender.GetUsername()`, som inte kräver någon behörighet. Bara `GetUserId()` kräver `AccessUserIdentity`. |
| `PlayerClone.cs` | Kräver ändring | `LocalPlayer.GetPosition()` och `GetRotation()` har flyttats till `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` har inte ändrats. |
| `PropDestroyer.cs` | Kräver ändring | Byt `prop.RootTransform` mot `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Fungerar i huvudsak | `System.IO.Path.GetFileNameWithoutExtension(filePath)` arbetar bara med strängen och går bra att kompilera, men skriptvalideraren rapporterar `System.IO.Path` som felet `CVR0003`. Felet försvinner om anropet ersätts med en kort hjälpmetod som använder `LastIndexOf`. |
| `SmallWorld.cs` | Fungerar | Använder redan `GetPlaySpaceScale()`. |
| `TextWall.cs` | Kräver ändring | `player.Username` förekommer på fyra ställen (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Alla fyra ska ersättas med `player.GetUsername()`. |

### Ändringar som krävs för aktuellt CCK [#required-edits-for-current-cck]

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

Raderna för `PlayerClone.cs` visar hur metodanropen ser ut. Paketets variabelnamn kan skilja sig. Om skriptet även packar nätverksmeddelanden med `BufferReaderWriter` behöver det anpassas enligt buffertändringarna i tabellen längst upp på sidan.

### Kontroll mot skriptvalideraren [#cross-reference-against-the-sandbox-validator]

När en oförändrad `TextWall.cs` klistras in i [Skriptvalideraren](validator.mdx) misslyckas kompileringen med `CS1061` ('Player' does not contain a definition for 'Username') på alla fyra ställena där egenskapen används. Informationsraden `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned` visas också. Med den rättade versionen visas enbart informationsraden om händelserna.

## Enkel lista över tillåtna användare [#simple-whitelist]

Ett enkelt sätt att begränsa åtkomsten till ett GameObject eller ett återanrop med en lista över användar-ID:n, till exempel för belöningsutrustning, administrativa överlägg eller felsökningspaneler som bara utvecklare ska kunna se.

### Ursprungligt kodexempel (inaktuellt) [#original-snippet-outdated]

I det ursprungligen delade kodexemplet används den gamla egenskapen `Player.UserId`, som inte går att kompilera med aktuellt CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Egenskapen har ersatts av `GetUserId()` och kräver fortfarande världsbehörigheten `AccessUserIdentity`. Utan behörigheten returnerar spelet ett GUID med enbart nollor (`00000000-0000-0000-0000-000000000000`) i stället för det faktiska ID:t. Världen måste därför först begära behörigheten.

### Rättad version (aktuellt CCK) [#fixed-version-current-cck]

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

I den här versionen har `UserId` ersatts av metoden `GetUserId()`. När spelaren har beviljat behörigheten som begärs med ett enda anrop till `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` returnerar `GetUserId()` det riktiga ID:t i stället för ett GUID med enbart nollor. När spelaren godkänner begäran schemalägger `OnWorldPermissionsChanged()` kontrollen till nästa bildruta, eftersom `GetUserId()` fortfarande ger svar enligt det tidigare valet under själva händelseanropet. Om spelaren nekar betraktas spelaren som ej tillåten utan något meddelande. Vid nullvärden, tomma värden eller GUID med enbart nollor avbryts kontrollen direkt utan upprepade loggmeddelanden.

### Användning från ett annat skript [#consuming-from-another-script]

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

`Whitelist.IsWhitelisted` cachar resultatet så att andra skript kan kontrollera det varje bildruta med låg kostnad tills svaret kommer.

## Behörigheter [#permissions-reminder]

Bland de här kodmönstren kräver bara listan över tillåtna användare en behörighet. `NetworkManager` och `TextWall` i Gimmicks-världen anropar `GetUsername()`, som fungerar utan behörighet. Listan använder `GetUserId()`, som kräver `AccessUserIdentity`. Utan den returneras ett GUID med enbart nollor, så världen måste begära behörighetsflaggan. [Världsbehörigheter](world-permissions.md) beskriver vad spelaren ser, hur partiella svar fungerar och hur behörighetsfrågan kan testas på nytt.

## Vidare läsning [#related]

Klistra in något av skripten ovan i [Skriptvalideraren](validator.mdx) för att se vilka fel som uppstår med aktuellt CCK. [API-konventioner](api-conventions.md) förklarar varför egenskaper har blivit `Get*()`-metoder, och [ändringsloggen för CCK](changelog/index.md) visar när respektive API flyttades. [Händelser](events.md) beskriver de spelar-, prop- och nätverkshändelser som används ovan.
