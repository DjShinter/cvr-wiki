---
title: Eksempler fra fællesskabet
description: WASM-projekter delt af indholdsskabere i CVR, hvad hvert projekt viser, og hvad du skal ændre for at bygge det med den aktuelle CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Her finder du WASM-projekter fra CVR's testfællesskab. Du kan se, hvad hvert projekt viser, og hvilke kald du skal opdatere til den aktuelle CCK, 4.0.3-Preview.2-WASM. De fleste ældre scripts skal rettes de samme steder. Egenskaber er blevet til metoder (`Player.Username` er nu `GetUsername()`), `BufferReaderWriter` er delt op i `BufferWriter` og `BufferReader`, og den lokale spillers bevægelse er flyttet til `LocalPlayer.CharacterController`.

## API-ændringer, du skal tjekke

| Tidligere | Nu |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` eller `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | De samme metoder på `LocalPlayer.CharacterController` (`SetPosition` tager flaget `updateGround`) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` og `Respawn()` ligger stadig på `LocalPlayer`.

## GB Emulator

| Felt | Værdi |
| --- | --- |
| Verdens-id | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Kildekode | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-mappe | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Brug | Læg `.gb`-filer i mappen ovenfor. Tryk på `Insert` i spillet for at skifte til den næste ROM, emulatoren har fundet. |

En komplet Game Boy-emulator, der kører som WASM-script. Den emulerer processoren, renderer via PPU'en, understøtter MBC3-mapperen og knytter input til Game Boy-knapperne. Eksemplet viser, hvor meget du kan køre i WASM.

Emulatoren finder ROM-filerne med `FileStorage.GetFiles()` og læser de rå fildata. Det kan kun verdener gøre, og det kræver tilladelsen `FileStorageReadRawFiles`. Den emulerer processoren for hvert billede i `Update` og holder sig inden for epokebudgettet pr. kald, som i det aktuelle spilbuild er 50 ms for virtuelle maskiner i verdener. LCD-billedet tegnes i en `Texture2D`.

Emulatoren måler tiden med `System.Diagnostics.Stopwatch`. Validatoren markerer `System.Diagnostics` som et forbudt navnerum på grund af `Process`. Hvis du kun bruger `Stopwatch` til tidsmåling, kan du se bort fra advarslen.

Gennemgå API-ændringerne ovenfor, før du bygger. Verdenen skal anmode om og have tildelt `FileStorageApiAllowed` og `FileStorageReadRawFiles`. Mappenavnet `Assets/test_UdonProgramSources/` stammer fra en tidligere port til Udon (VRChat), som projektets scripts blev tilpasset fra.

## Optime GBA

Kildekode på https://github.com/Exterrata/CVROptimeGBA

En port af Optime GBA-emulatoren. Projektet har sin egen mappe `Proxies/` med en håndskrevet `WasmBehaviour`, en `ExternallyVisibleAttribute` og typeadaptere (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). De blev skrevet, før CCK fik sine egne stubbe.

Den medfølgende `Proxies/WasmBehaviour.cs` videresender `TriggerScriptEvent` via refleksion under kørsel. Det kræver `CCKWasmProjectDescriptor.enableReflection = true`, hvilket gør den kompilerede `.wasm`-fil betydeligt større.

Hvis du tilpasser projektet til den aktuelle CCK, så slet `Proxies/`, og lad CCK's kildegenerator og stubbe håndtere kaldene. Så bliver modulet mindre, og refleksion kan forblive slået fra. Erstat adapteren `BufferReadWriter` med `BufferWriter` og `BufferReader`, og skift adgang til egenskaber i emulatorkoden (f.eks. `player.Username`) til kald af `Get*()`-metoderne.

Den delte version er ældre og skal tilpasses som beskrevet, før du kan bygge den med den aktuelle CCK.

## Example Gimmicks World

| Felt | Værdi |
| --- | --- |
| Verdens-id | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Kildepakke | `WasmExamplesWorld.unitypackage` (kræver ProBuilder, TextMeshPro og den nyeste CCK med WASM) |

Verdenen logger spillerhændelserne `join`, `leave` og `respawn` og har tekstchat over netværket. Den har også en zone, der løfter, roterer og formindsker en prop, før den kalder `Prop.Destroy()`. En spillerklon viser den lokale spiller som i et spejl, og en miniatureverden viser en nedskaleret verden med et kamera, der kompenserer for skalaen. Der er også et par enkle eksempler på logning.

Af pakkens syv scripts kræver fire små ændringer for at virke med den aktuelle CCK.

### Scripts i pakken

| Script | Status | Bemærkninger |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Virker | En tom markørkomponent, der ikke bruger de ændrede API'er. |
| `NetworkManager.cs` | Skal rettes | Skift `sender.Username` til `sender.GetUsername()`, som virker uden en tilladelse. Kun `GetUserId()` kræver `AccessUserIdentity`. |
| `PlayerClone.cs` | Skal rettes | `LocalPlayer.GetPosition()` og `GetRotation()` er flyttet til `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` er uændret. |
| `PropDestroyer.cs` | Skal rettes | Skift `prop.RootTransform` til `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Virker stort set | `System.IO.Path.GetFileNameWithoutExtension(filePath)` behandler kun en streng, men validatoren markerer `System.IO.Path` som forbudt. Du kan fjerne advarslen med en lille hjælpefunktion, der bruger `LastIndexOf`. |
| `SmallWorld.cs` | Virker | Bruger allerede `GetPlaySpaceScale()`. |
| `TextWall.cs` | Skal rettes | `player.Username` optræder fire steder (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Skift alle fire til `player.GetUsername()`. |

### Nødvendige rettelser til den aktuelle CCK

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

Linjerne til `PlayerClone.cs` viser, hvordan du kalder metoderne. Variablerne kan hedde noget andet i pakken. Hvis et script også pakker netværksbeskeder med `BufferReaderWriter`, så følg rækkerne om buffere i tabellen øverst på siden.

### Kontrol med scriptvalidatoren

Hvis du indsætter den oprindelige `TextWall.cs` i [scriptvalidatoren](validator.mdx), får du meldingen `` `Player.Username` not found `` (4 hits) with the closest-match hint `GetUsername`, plus the informational line `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Den rettede version viser kun infolinjen om hændelserne.

## Enkel tilladelsesliste

Du kan bruge en liste over bruger-id'er til at begrænse adgangen til et GameObject eller et tilbagekald. Det kan f.eks. være udstyr, der gives som belønning, administratorpaneler oven på spilbilledet eller fejlfindingspaneler, som kun udviklere skal se.

### Oprindeligt kodeeksempel (forældet)

Det oprindelige eksempel bruger den gamle egenskab `Player.UserId`, som ikke kan kompileres med den aktuelle CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Egenskaben er erstattet af `GetUserId()`, som stadig kræver verdenstilladelsen `AccessUserIdentity`. Uden den tilladelse returnerer spillet en GUID med lutter nuller (`00000000-0000-0000-0000-000000000000`). Verdenen skal derfor først anmode om tilladelsen for at få det faktiske id.

### Rettet version (aktuel CCK)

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

I forhold til originalen er `UserId` blevet til metoden `GetUserId()`. Ét kald til `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` anmoder om tilladelsen, så `GetUserId()` kan returnere det faktiske id, når den er givet. `OnWorldPermissionsChanged()` kører kontrollen igen, når brugeren godkender anmodningen. Hvis brugeren afviser den, regnes brugeren ikke for at stå på listen. Kontrollerne for null, tomme værdier og GUID'er med lutter nuller afbryder opslaget tidligt uden at fylde loggen.

### Brug fra et andet script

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

`Whitelist.IsWhitelisted` gemmer resultatet af det første opslag, så andre scripts kan læse det uden at kalde bindinger for hvert billede.

## Tilladelser

Kun eksemplet med tilladelseslisten kræver en tilladelse. I Example Gimmicks World kalder `NetworkManager` og `TextWall` metoden `GetUsername()`, som virker uden en. Tilladelseslisten bruger `GetUserId()`, som kræver `AccessUserIdentity`. Uden tilladelsen får du en GUID med lutter nuller, så verdenen skal anmode om den. [Verdenstilladelser](world-permissions.md) beskriver hele forløbet fra anmodning til godkendelse.

## Relateret

Indsæt et af ovenstående scripts i [scriptvalidatoren](validator.mdx) for at se, hvilke fejl det giver med den aktuelle CCK. [API-konventioner](api-conventions.md) forklarer, hvorfor egenskaber blev til `Get*()`-metoder. [Ændringsloggen for CCK](changelog/index.md) viser, hvornår de enkelte API'er blev flyttet, og [hændelser](events.md) gennemgår de spiller-, prop- og netværkshændelser, eksemplerne bruger.
