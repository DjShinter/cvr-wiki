---
title: Exempel från communityn
description: WASM-projekt som CVR-skapare har delat, vad de visar och vad du behöver ändra för att bygga dem med aktuellt CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Här hittar du WASM-projekt som skapare har delat i CVR:s testcommunity. Du kan se vad varje projekt visar och vilka anrop du behöver uppdatera för nuvarande CCK, 4.0.3-Preview.2-WASM. De flesta äldre skript behöver samma ändringar. Medlemmar som användes som egenskaper har blivit metoder (`Player.Username` heter nu `GetUsername()`), `BufferReaderWriter` har delats upp i `BufferWriter` och `BufferReader`, och den lokala spelarens rörelser styrs nu via `LocalPlayer.CharacterController`.

## Ändrade API-anrop att kontrollera

| Tidigare | Nu |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` eller `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Samma metoder på `LocalPlayer.CharacterController` (`SetPosition` tar flaggan `updateGround`) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` och `Respawn()` ligger kvar på `LocalPlayer`.

## GB Emulator

| Fält | Värde |
| --- | --- |
| Världs-ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Källkod | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-mapp | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Användning | Lägg `.gb`-filer i mappen ovan. Tryck på `Insert` i spelet för att växla mellan de ROM-filer som skriptet hittar. |

Det här är en komplett Game Boy-emulator som körs som ett WASM-skript, med CPU-emulering, PPU-rendering, minnesmappning med MBC3 och mappning av handkontrollen. Den visar hur mycket du kan göra inom körmiljöns gränser.

Skriptet hittar ROM-filerna med `FileStorage.GetFiles()` och läser dem som råfiler. Det fungerar bara i världar och kräver behörigheten `FileStorageReadRawFiles`. CPU:n emuleras i `Update` för varje bildruta inom epokens tidsbudget per anrop (50 ms för virtuella maskiner i världar i det aktuella spelbygget). LCD-bilden ritas till en `Texture2D`.

Skriptet mäter tiden med `System.Diagnostics.Stopwatch`. Skriptvalideraren listar `System.Diagnostics` som en förbjuden namnrymd på grund av `Process`. Om du bara använder `Stopwatch`, som mäter tid, kan du betrakta varningen som falsklarm.

Gå igenom API-ändringarna ovan innan du bygger. Världen måste begära och beviljas `FileStorageApiAllowed` och `FileStorageReadRawFiles`. Mappnamnet `Assets/test_UdonProgramSources/` finns kvar från en tidigare Udon-port till VRChat som skripten anpassades från.

## Optime GBA

Källkod finns på https://github.com/Exterrata/CVROptimeGBA

En portning av emulatorn Optime GBA. Projektet har en egen mapp `Proxies/` med en handskriven `WasmBehaviour`, ett `ExternallyVisibleAttribute` och typadaptrar (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Allt skrevs innan CCK fick egna stubbar.

Den medföljande `Proxies/WasmBehaviour.cs` skickar vidare `TriggerScriptEvent` med reflektion vid körtid. Därför krävs `CCKWasmProjectDescriptor.enableReflection = true`, vilket gör den kompilerade `.wasm`-filen betydligt större.

Om du anpassar projektet till aktuellt CCK kan du ta bort `Proxies/` och låta CCK:s kodgenerator och stubbar sköta vidarebefordringen. Då blir modulen mindre och du kan låta reflektion vara avstängd. Ersätt adaptern `BufferReadWriter` med `BufferWriter` och `BufferReader`. Byt också uppslag av egenskaper i emulatorkoden, till exempel `player.Username`, till motsvarande `Get*()`-metoder.

Projektet är en äldre version som du behöver anpassa på det här sättet innan det går att bygga utan fel med aktuellt CCK.

## Example Gimmicks World

| Fält | Värde |
| --- | --- |
| Världs-ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Källpaket | `WasmExamplesWorld.unitypackage` (kräver ProBuilder, TextMeshPro och senaste WASM CCK) |

Världen loggar spelarhändelserna `join`, `leave` och `respawn` och har en textchatt över nätverket. Den har också en zon som lyfter, roterar och krymper en prop innan den anropar `Prop.Destroy()`, en spelarkopia som återger den lokala spelaren som i en spegel, en miniatyrvärld (en nedskalad värld inuti världen, med en kamera som kompenserar för skalan) och några enkla exempel på loggning.

Fyra av de sju skripten i paketet behöver mindre ändringar för att fungera med aktuellt CCK.

### Skript i paketet

| Skript | Status | Kommentar |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Fungerar | En tom skriptkomponent som bara används som markör och fungerar som tidigare. |
| `NetworkManager.cs` | Behöver ändras | Byt `sender.Username` mot `sender.GetUsername()`, som fungerar utan behörighet. Bara `GetUserId()` behöver `AccessUserIdentity`. |
| `PlayerClone.cs` | Behöver ändras | `LocalPlayer.GetPosition()` och `GetRotation()` har flyttats till `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` fungerar som tidigare. |
| `PropDestroyer.cs` | Behöver ändras | Byt `prop.RootTransform` mot `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Fungerar i stort | `System.IO.Path.GetFileNameWithoutExtension(filePath)` arbetar bara med strängen, men Skriptvalideraren markerar `System.IO.Path` som förbjudet. En kort hjälpmetod med `LastIndexOf` tar bort varningen. |
| `SmallWorld.cs` | Fungerar | Använder redan `GetPlaySpaceScale()`. |
| `TextWall.cs` | Behöver ändras | `player.Username` förekommer på fyra ställen (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage` och `AddPlayerRespawnedMessage`). Byt alla till `player.GetUsername()`. |

### Ändringar för aktuellt CCK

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

Raderna för `PlayerClone.cs` visar hur anropen ser ut. Variablerna i paketet kan ha andra namn. Om ett skript också packar nätverksmeddelanden med `BufferReaderWriter` följer du anvisningarna för buffertar i tabellen högst upp på sidan.

### Kontrollera med Skriptvalideraren

Om du klistrar in en originalversion av `TextWall.cs` i [Skriptvalideraren](validator.mdx) får du meddelandet `` `Player.Username` not found `` (4 hits) with the closest-match hint `GetUsername`, plus the informational line `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Den uppdaterade versionen ger bara informationsraden om händelserna.

## Enkel lista över tillåtna användare

Med en lista över användar-ID:n kan du styra vem som får tillgång till ett GameObject eller ett återanrop. Använd det till exempel för belöningsföremål, adminpaneler eller felsökningspaneler som bara utvecklare ska se.

### Ursprungligt kodexempel (inaktuellt)

Det publicerade exemplet använder den gamla egenskapen `Player.UserId`, som ger kompileringsfel med aktuellt CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Egenskapen har ersatts med metoden `GetUserId()`, som fortfarande kräver världsbehörigheten `AccessUserIdentity`. Utan den behörigheten returnerar spelet ett GUID med bara nollor (`00000000-0000-0000-0000-000000000000`), så världen måste begära behörigheten för att få det riktiga ID:t.

### Rättad version (aktuellt CCK)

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

Här har `UserId` ersatts med metoden `GetUserId()`. Ett enda anrop till `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` räcker för att `GetUserId()` ska returnera det riktiga ID:t när behörigheten beviljats. `OnWorldPermissionsChanged()` kör kontrollen igen när användaren godkänner begäran. Om användaren nekar ger listan ingen åtkomst och skriptet visar inget meddelande. Kontrollerna för nullvärden, tomma värden och GUID:n med bara nollor avbryter tidigt utan att fylla loggen.

### Använd resultatet i ett annat skript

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

`Whitelist.IsWhitelisted` sparar resultatet från den första kontrollen så att andra skript kan läsa det utan att anropa bindningar varje bildruta.

## Behörigheter i exemplen

Av exemplen här behöver bara listan över tillåtna användare en behörighet. `NetworkManager` och `TextWall` i Example Gimmicks World anropar `GetUsername()`, som fungerar utan behörighet. Listan använder `GetUserId()`, som kräver `AccessUserIdentity`. Utan den får du ett GUID med bara nollor, så världen måste begära behörigheten. [Världsbehörigheter](world-permissions.md) beskriver hur världen skickar begäran och hur spelaren godkänner den.

## Läs också

Klistra in något av skripten ovan i [Skriptvalideraren](validator.mdx) för att se vilka fel du får med aktuellt CCK. [API-konventioner](api-conventions.md) förklarar varför egenskaper blev `Get*()`-metoder. I [Ändringsloggen för CCK](changelog/index.md) kan du se när varje API flyttades. [Händelser](events.md) beskriver spelar-, prop- och nätverkshändelserna som används ovan.
