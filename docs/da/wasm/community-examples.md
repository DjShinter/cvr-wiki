---
title: WASM-eksempler fra fællesskabet
description: WASM-projekter delt af CVR's indholdsskabere, hvad de viser, og hvilke rettelser de kræver for at kunne bygges med den aktuelle CCK.
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

Indholdsskabere i CVR's testfællesskab har delt disse WASM-projekter. Her kan du se, hvad hvert projekt demonstrerer, og hvilke kald der skal opdateres til den aktuelle CCK, 4.0.3-Preview.2-WASM. De fleste ældre scripts giver problemer de samme steder. Egenskaber er blevet til metoder (`Player.Username` hedder nu `GetUsername()`), `BufferReaderWriter` er blevet opdelt i `BufferWriter` og `BufferReader`, og styringen af den lokale spillers bevægelse er flyttet til `LocalPlayer.CharacterController`.

## Ændrede API-kald [#api-moves-to-check]

| Tidligere kald | Aktuelt kald |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` eller `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | De samme metoder på `LocalPlayer.CharacterController` (`SetPosition` tager et `updateGround`-flag) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` og `Respawn()` er stadig tilgængelige på `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Felt | Værdi |
| --- | --- |
| Verdens-id | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Kildekode | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-mappe | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` i det aktuelle klientbuild. Knappen Open Storage Folder på siden med verdenens tilladelser åbner mappen. |
| Brug | Læg `.gb`-filer i ovenstående mappe. Tryk på `Insert` i spillet for at skifte til den næste ROM, emulatoren har fundet. |

En komplet Game Boy-emulator kører som WASM-script med emulering af CPU'en, rendering via PPU'en, MBC3-mapperen og tilknytning af input til joypad-knapperne. Projektet viser, hvor krævende opgaver kørselsmiljøet kan håndtere.

Emulatoren finder ROM-filerne med `FileStorage.GetFiles()` og læser dem som spillerens egne filer. Det virker kun i en verden og kræver tilladelsen Read User Files (`FileStorageReadRawFiles`). Emulatoren emulerer CPU'en for hvert billede i `Update` og holder sig inden for verdenens tidsgrænse på højst 200 ms pr. kald og ca. 200 ms pr. sekund (se [Grænser](limits.md#compute-budget)). Den tegner LCD-skærmens billede i en `Texture2D`.

Emulatoren måler tiden med `System.Diagnostics.Stopwatch`, som kan kompileres og køres i et script. Validatoren markerer dog stadig `using System.Diagnostics;` med fejlkoden `CVR0002`, så valideringen mislykkes. Skriv hele navnet `System.Diagnostics.Stopwatch` i koden, og udelad `using`. Så melder validatoren ingen fejl for det.

Kontrollér projektets kald mod API-ændringerne ovenfor, inden du bygger. Verdenen skal anmode om og have tildelt `FileStorageApiAllowed` og `FileStorageReadRawFiles`. Mappenavnet `Assets/test_UdonProgramSources/` i projektet stammer fra en tidligere portering til Udon (VRChat), som scriptene er tilpasset fra.

## Optime GBA [#optime-gba]

Kildekode: https://github.com/Exterrata/CVROptimeGBA

Dette er en portering af Optime GBA-emulatoren. Projektet indeholder sin egen mappe `Proxies/` med en håndskrevet `WasmBehaviour`, en `ExternallyVisibleAttribute` og typeadaptere (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`), som alle er skrevet, før CCK havde sine egne stubbe.

Den medfølgende `Proxies/WasmBehaviour.cs` videresender `TriggerScriptEvent` ved hjælp af refleksion under kørsel. Det kræver `CCKWasmProjectDescriptor.enableReflection = true`, som gør den kompilerede `.wasm`-fil betydeligt større.

Hvis du tilpasser projektet til den aktuelle CCK, så slet `Proxies/`, og lad CCK's kildegenerator og stubbe håndtere videresendelsen af kald. Modulet fylder dermed mindre, og refleksion kan forblive slået fra. Erstat adapteren `BufferReadWriter` med `BufferWriter` og `BufferReader`, og skift egenskabsopslag i emulatorkoden (f.eks. `player.Username`) til `Get*()`-metoderne.

Den delte version af projektet er ældre og skal have disse ændringer, før den kan bygges uden fejl med den aktuelle CCK.

## Example Gimmicks World [#example-gimmicks-world]

| Felt | Værdi |
| --- | --- |
| Verdens-id | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Projektpakke | `WasmExamplesWorld.unitypackage` (kræver ProBuilder, TextMeshPro og den seneste CCK med WASM) |

Verdenen skriver spillerhændelserne `join`, `leave` og `respawn` til loggen og har tekstchat over netværket. Den har også en zone, hvor en prop løftes, roteres og formindskes, inden scriptet kalder `Prop.Destroy()`. En spillerklon viser den lokale spiller som i et spejl, og en miniatureverden inde i selve verdenen har et kamera, der korrigerer for skaleringen. Verdenen viser også nogle enkle teknikker til at skrive til loggen.

Fire af pakkens syv scripts kræver mindre rettelser til den aktuelle CCK.

### Pakkens scripts [#scripts-in-the-package]

| Script | Status | Bemærkninger |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Virker | Scriptkomponenten er tom og fungerer kun som markør, så ændringerne påvirker den ikke. |
| `NetworkManager.cs` | Kræver rettelse | Erstat `sender.Username` med `sender.GetUsername()`, som ikke kræver tilladelse. Kun `GetUserId()` kræver `AccessUserIdentity`. |
| `PlayerClone.cs` | Kræver rettelse | `LocalPlayer.GetPosition()` og `GetRotation()` er flyttet til `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` er uændret. |
| `PropDestroyer.cs` | Kræver rettelse | Erstat `prop.RootTransform` med `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Virker for det meste | `System.IO.Path.GetFileNameWithoutExtension(filePath)` arbejder kun med strengen og kan kompileres uden problemer, men validatoren markerer `System.IO.Path` med fejlkoden `CVR0003`. En lille hjælpefunktion med `LastIndexOf` fjerner fejlen. |
| `SmallWorld.cs` | Virker | Bruger allerede `GetPlaySpaceScale()`. |
| `TextWall.cs` | Kræver rettelse | `player.Username` optræder fire steder (i `AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage` og `AddPlayerRespawnedMessage`). Erstat alle fire med `player.GetUsername()`. |

### Nødvendige rettelser til den aktuelle CCK [#required-edits-for-current-cck]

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

Linjerne til `PlayerClone.cs` viser, hvordan kaldene skal se ud. Variabelnavnene i pakken kan variere. Hvis et script også pakker netværksbeskeder med `BufferReaderWriter`, så følg rækkerne om buffere i tabellen øverst på siden.

### Kontrol i scriptvalidatoren [#cross-reference-against-the-sandbox-validator]

Hvis du indsætter den uændrede `TextWall.cs` i [scriptvalidatoren](validator.mdx), mislykkes kompileringen med fejlen `CS1061` ('Player' does not contain a definition for 'Username') ved alle fire forekomster. Validatoren viser også informationslinjen `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Den rettede version viser kun informationslinjen om hændelserne.

## Enkel tilladelsesliste [#simple-whitelist]

En liste over bruger-id'er kan styre adgangen til et GameObject eller afgøre, om en callback må køre. Det kan f.eks. bruges til udstyr som belønning, administratorpaneler oven på spilbilledet eller fejlfindingspaneler, som kun udviklere må se.

### Oprindeligt kodeeksempel (forældet) [#original-snippet-outdated]

Det oprindeligt delte eksempel bruger den gamle egenskab `Player.UserId`, som ikke kan kompileres med den aktuelle CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Egenskaben er nu erstattet af metoden `GetUserId()`, der stadig kræver verdenstilladelsen `AccessUserIdentity`. Uden denne tilladelse returnerer spillet et GUID, der kun består af nuller (`00000000-0000-0000-0000-000000000000`), frem for brugerens faktiske id. Verdenen skal derfor anmode om tilladelsen først.

### Rettet version (aktuel CCK) [#fixed-version-current-cck]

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

I forhold til det oprindelige eksempel er `UserId` blevet til metoden `GetUserId()`. Med ét kald til `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` anmoder scriptet om tilladelsen, så `GetUserId()` kan returnere det faktiske id i stedet for GUID'et med lutter nuller. Når spilleren godkender anmodningen, planlægger `OnWorldPermissionsChanged()` kontrollen til næste billede, fordi `GetUserId()` under dette kald stadig svarer ud fra spillerens tidligere valg. Afviser spilleren tilladelsen, registrerer scriptet uden en meddelelse, at spilleren ikke står på tilladelseslisten. Kontrollerne af null, en tom værdi og GUID'et med lutter nuller afslutter metoden tidligt uden at fylde loggen med gentagne meddelelser.

### Adgang fra et andet script [#consuming-from-another-script]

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

`Whitelist.IsWhitelisted` gemmer resultatet i cachen, så andre scripts kan kontrollere det med minimal belastning for hvert billede, indtil svaret kommer.

## Tilladelser til eksemplerne [#permissions-reminder]

Kun eksemplet med tilladelseslisten kræver en tilladelse. I Example Gimmicks World kalder `NetworkManager` og `TextWall` metoden `GetUsername()`, som virker uden tilladelse. Tilladelseslisten bruger `GetUserId()`, som kræver `AccessUserIdentity`. Uden den tilladelse returnerer kaldet et GUID med lutter nuller, så verdenen skal anmode om den. Siden om [verdenstilladelser](world-permissions.md) beskriver, hvad spilleren ser, hvordan delvise svar håndteres, og hvordan du tester anmodningen igen.

## Relaterede sider [#related]

Indsæt et af ovenstående scripts i [scriptvalidatoren](validator.mdx) for at se, hvilke fejl de giver med den aktuelle CCK. Siden om [API-konventioner](api-conventions.md) forklarer, hvorfor egenskaber blev til `Get*()`-metoder. [Ændringsloggen for CCK](changelog/index.md) viser, hvornår de enkelte API'er blev flyttet, og siden om [hændelser](events.md) gennemgår de spiller-, prop- og netværkshændelser, som eksemplerne bruger.
