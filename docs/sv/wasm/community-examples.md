---
title: Exempel från communityn
description: WASM-projekt som CVR-skapare har delat, med beskrivningar och de ändringar som krävs för att bygga projekten med aktuellt CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Skapare i CVR:s testcommunity har delat de här WASM-projekten. För varje projekt beskrivs vad det visar och vilka anrop som behöver uppdateras för aktuellt CCK, 4.0.3-Preview.2-WASM. I de flesta äldre skript uppstår problem på samma ställen. Egenskaper har blivit metoder (`Player.Username` har exempelvis ersatts av `GetUsername()`), `BufferReaderWriter` har delats upp i `BufferWriter` och `BufferReader` och den lokala spelarens rörelser hanteras nu via `LocalPlayer.CharacterController`.

## Ändrade API-anrop [#api-moves-to-check]

| Tidigare API | Aktuellt API |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` eller `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Motsvarande metoder på `LocalPlayer.CharacterController`, där `SetPosition` tar flaggan `updateGround` |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` och `Respawn()` finns kvar på `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Fält | Värde |
| --- | --- |
| Världs-ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Källkod | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-mapp | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Användning | `.gb`-filerna läggs i mappen ovan. I spelet växlar `Insert` till nästa ROM-fil som skriptet har hittat. |

Den här kompletta Game Boy-emulatorn körs som ett WASM-skript och omfattar CPU-emulering, PPU-rendering, minnesmappning med MBC3 och mappning av handkontrollens insignaler. Emulatorn visar hur mycket som ryms inom körmiljöns gränser.

Skriptet hittar ROM-filerna med `FileStorage.GetFiles()` och läser in dem som råfiler, vilket bara fungerar i världar och kräver behörigheten `FileStorageReadRawFiles`. CPU-emuleringen körs i `Update` varje bildruta och ryms inom epokens tidsbudget per anrop (50 ms för virtuella maskiner i världar i den aktuella spelbuilden). LCD-bilden ritas till en textur av typen `Texture2D`.

För tidmätningen använder skriptet `System.Diagnostics.Stopwatch`. Skriptvalideraren flaggar namnrymden `System.Diagnostics` som förbjuden på grund av `Process`. När bara `Stopwatch` används kan varningen betraktas som ett falsklarm, eftersom klassen enbart mäter tid.

Anropen behöver stämmas av mot API-ändringarna ovan innan projektet byggs. Världen måste dessutom begära och beviljas `FileStorageApiAllowed` och `FileStorageReadRawFiles`. Mappnamnet `Assets/test_UdonProgramSources/` är ett spår av den tidigare porteringen till Udon (VRChat) som skripten anpassades från.

## Optime GBA [#optime-gba]

Projektets källkod finns på https://github.com/Exterrata/CVROptimeGBA

Projektet är en portering av emulatorn Optime GBA. I den medföljande mappen `Proxies/` finns en handskriven `WasmBehaviour`, ett `ExternallyVisibleAttribute` och adaptrar för typerna `Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop` och `World`. De skrevs innan CCK fick egna stubbar.

Den medföljande filen `Proxies/WasmBehaviour.cs` använder reflektion vid körning för att vidarebefordra `TriggerScriptEvent`. Det kräver inställningen `CCKWasmProjectDescriptor.enableReflection = true`, vilket gör den kompilerade `.wasm`-filen betydligt större.

Vid en uppdatering till aktuellt CCK kan mappen `Proxies/` tas bort och vidarebefordringen skötas av CCK:s kodgenerator och stubbar. Då blir modulen mindre och reflektion kan fortsätta vara avstängd. Adaptern `BufferReadWriter` behöver ersättas med `BufferWriter` och `BufferReader`, och egenskapsåtkomst i emulatorkoden (till exempel `player.Username`) behöver ersättas med motsvarande `Get*()`-metoder.

Projektet återger en äldre version och behöver de här ändringarna för att gå att bygga utan fel med aktuellt CCK.

## Example Gimmicks World [#example-gimmicks-world]

| Fält | Värde |
| --- | --- |
| Världs-ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Källpaket | `WasmExamplesWorld.unitypackage` (kräver ProBuilder, TextMeshPro och den senaste versionen av WASM CCK) |

Världen loggar spelarhändelserna `join`, `leave` och `respawn` och har en textchatt som fungerar över nätverket. Världen har också en zon som lyfter, roterar och krymper en prop innan den förstörs med `Prop.Destroy()`. Dessutom finns en spelarkopia som återger den lokala spelaren som i en spegel, en nedskalad värld inuti huvudvärlden med en kamera som kompenserar för skalan samt några enkla exempel på loggning.

Av paketets sju skript behöver fyra justeras något för aktuellt CCK.

### Paketets skript [#scripts-in-the-package]

| Skript | Status | Kommentar |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Fungerar | Skriptkomponenten är en tom markör och innehåller därför ingen kod som kan påverkas av ändringarna. |
| `NetworkManager.cs` | Behöver ändras | `sender.Username` ersätts med `sender.GetUsername()`, som fungerar utan särskild behörighet. Endast `GetUserId()` kräver `AccessUserIdentity`. |
| `PlayerClone.cs` | Behöver ändras | Metoderna `LocalPlayer.GetPosition()` och `GetRotation()` finns nu på `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` är oförändrad. |
| `PropDestroyer.cs` | Behöver ändras | `prop.RootTransform` ersätts med `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Fungerar i stort | `System.IO.Path.GetFileNameWithoutExtension(filePath)` bearbetar bara en sträng, utan åtkomst till filsystemet, men skriptvalideraren flaggar `System.IO.Path` som förbjudet. Om anropet ersätts med en kort hjälpmetod som använder `LastIndexOf` försvinner varningen. |
| `SmallWorld.cs` | Fungerar | Skriptet använder redan `GetPlaySpaceScale()`. |
| `TextWall.cs` | Behöver ändras | `player.Username` behöver ersättas på fyra ställen, i `AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage` och `AddPlayerRespawnedMessage`. Ersätt egenskapen med `player.GetUsername()` på samtliga ställen. |

### Nödvändiga ändringar för aktuellt CCK [#required-edits-for-current-cck]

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

Raderna för `PlayerClone.cs` visar hur anropen skrivs, även om variabelnamnen i paketet kan se annorlunda ut. Om ett skript dessutom packar nätverksmeddelanden med `BufferReaderWriter` gäller även raderna om buffertar i tabellen längst upp på sidan.

### Kontroll i skriptvalideraren [#cross-reference-against-the-sandbox-validator]

När den oförändrade versionen av `TextWall.cs` klistras in i [skriptvalideraren](validator.mdx) visar valideraren meddelandet `` `Player.Username` not found `` fyra gånger och föreslår `GetUsername` som närmaste matchning. Dessutom visas informationsraden `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Efter ändringen återstår bara informationsraden om händelserna.

## Enkel lista över tillåtna användare [#simple-whitelist]

En lista med användar-ID:n kan styra åtkomsten till ett GameObject eller ett återanrop, till exempel för belöningsföremål, administrativa överlägg och felsökningspaneler som bara utvecklare ska se.

### Ursprungligt kodexempel (inaktuellt) [#original-snippet-outdated]

I det publicerade kodexemplet används den äldre egenskapen `Player.UserId`, vilket gör att exemplet inte går att kompilera med aktuellt CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Egenskapen har ersatts av metoden `GetUserId()`, som fortfarande kräver världsbehörigheten `AccessUserIdentity`. Eftersom spelet utan behörigheten returnerar ett GUID med bara nollor (`00000000-0000-0000-0000-000000000000`) behöver världen begära den innan det faktiska ID:t kan läsas.

### Korrigerat kodexempel (aktuellt CCK) [#fixed-version-current-cck]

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

I det korrigerade exemplet har `UserId` ersatts med metoden `GetUserId()`. Ett enda anrop till `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` räcker för att begära behörigheten. När den har beviljats returnerar `GetUserId()` spelarens faktiska ID. När spelaren godkänner begäran kör `OnWorldPermissionsChanged()` kontrollen igen. Vid avslag får spelaren ingen åtkomst och skriptet visar inget meddelande. Kontrollen avbryts direkt för nullvärden, tomma värden och GUID:n med bara nollor, så att loggen inte fylls med onödiga meddelanden.

### Användning från ett annat skript [#consuming-from-another-script]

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

`Whitelist.IsWhitelisted` sparar resultatet från den första kontrollen, så att andra skript kan läsa det utan bindningsanrop varje bildruta.

## Behörigheter i exemplen [#permissions-reminder]

Bara exemplet med listan över tillåtna användare behöver en behörighet för att läsa spelarens identitet. `NetworkManager` och `TextWall` i Example Gimmicks World anropar `GetUsername()`, som fungerar utan behörighet. Listan använder `GetUserId()`, som bara returnerar ett GUID med nollor utan `AccessUserIdentity`. Därför måste världen begära den flaggan. Sidan om [världsbehörigheter](world-permissions.md) beskriver hela processen för begäran och godkännande.

## Vidare läsning [#related]

Om något av skripten ovan klistras in i [skriptvalideraren](validator.mdx) visas de fel som uppstår med aktuellt CCK. Sidan om [API-konventioner](api-conventions.md) förklarar varför egenskaper ersattes med `Get*()`-metoder, och [ändringsloggen för CCK](changelog/index.md) visar när varje API flyttades. Referensen för [händelser](events.md) beskriver de spelar-, prop- och nätverkshändelser som används i exemplen.
