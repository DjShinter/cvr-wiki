---
title: WASM-eksempler fra fællesskabet
description: Eksempler på WASM-projekter fra CVR-fællesskabet og de ændringer, der skal til for at bygge dem med den aktuelle CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Indholdsskabere i CVR's testfællesskab har delt disse WASM-projekter. For hvert projekt beskriver siden, hvad det viser, og hvilke kald der skal opdateres til CCK 4.0.3-Preview.2-WASM. De fleste ældre scripts kræver de samme tilpasninger, fordi flere egenskaber er blevet til metoder (`Player.Username` er f.eks. erstattet af `GetUsername()`), `BufferReaderWriter` er delt i `BufferWriter` og `BufferReader`, og funktionerne til den lokale spillers bevægelse er flyttet til `LocalPlayer.CharacterController`.

## Ændrede API-kald [#api-moves-to-check]

| Tidligere kald | Aktuelt kald |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` eller `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Metoderne kaldes nu på `LocalPlayer.CharacterController`, hvor `SetPosition` tager flaget `updateGround`. |

Der er fortsat adgang til `LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` og `Respawn()` via `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Felt | Værdi |
| --- | --- |
| Verdens-id | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Kildekode | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-mappe | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Valg af ROM | Læg `.gb`-filerne i den angivne mappe, og tryk på `Insert` i spillet for at skifte til den næste ROM, emulatoren har fundet. |

Den komplette Game Boy-emulator viser, hvor meget et WASM-script kan håndtere. Den emulerer processoren, bruger PPU'en til rendering, understøtter MBC3-mapperen og omsætter spillerens input til tryk på Game Boy-knapperne.

Emulatoren finder ROM-filer med `FileStorage.GetFiles()` og læser dem som rå fildata. Det kan kun scripts i verdener gøre, og det kræver tilladelsen `FileStorageReadRawFiles`. Scriptet emulerer processoren for hvert billede i `Update` og holder sig inden for epoketimerens beregningsbudget, som i det aktuelle klientbuild er 50 ms pr. kald for virtuelle maskiner i verdener. Emulatoren tegner LCD-skærmens billede i en `Texture2D`.

Til tidsmålingen bruger emulatoren `System.Diagnostics.Stopwatch`. Scriptvalidatoren anser `System.Diagnostics` for et forbudt navnerum på grund af `Process`, men hvis scriptet kun bruger `Stopwatch` til at måle tid, kan du se bort fra advarslen.

Kontrollér kaldene mod tabellen over API-ændringer, inden du bygger projektet. Verdenen skal både anmode om og have tildelt `FileStorageApiAllowed` og `FileStorageReadRawFiles`. Projektets scripts er tilpasset fra en tidligere portering til Udon (VRChat), og mappenavnet `Assets/test_UdonProgramSources/` stammer fra den version.

## Optime GBA [#optime-gba]

Kildekoden ligger på https://github.com/Exterrata/CVROptimeGBA

Denne portering af Optime GBA-emulatoren har sin egen mappe `Proxies/` med en håndskrevet `WasmBehaviour`, en `ExternallyVisibleAttribute` og adaptere til typerne `Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop` og `World`. Koden stammer fra før CCK leverede sine egne stubbe.

Den medfølgende `Proxies/WasmBehaviour.cs` videresender `TriggerScriptEvent` ved hjælp af refleksion under kørsel. Det kræver indstillingen `CCKWasmProjectDescriptor.enableReflection = true`, som gør den kompilerede `.wasm`-fil væsentligt større.

Når du opdaterer projektet til den aktuelle CCK, skal du fjerne `Proxies/` og lade CCK's kildegenerator og stubbe håndtere kaldene, så modulet fylder mindre, og refleksion kan forblive slået fra. Erstat adapteren `BufferReadWriter` med `BufferWriter` og `BufferReader`, og udskift opslag i egenskaber som `player.Username` med kald til de tilsvarende `Get*()`-metoder.

Den delte version er fra et tidligere udviklingstrin og skal have disse tilpasninger, før den kan bygges uden fejl med den aktuelle CCK.

## Example Gimmicks World [#example-gimmicks-world]

| Felt | Værdi |
| --- | --- |
| Verdens-id | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Projektpakke | `WasmExamplesWorld.unitypackage` (kræver ProBuilder, TextMeshPro og den nyeste version af CCK med WASM) |

Verdenen skriver spillerhændelserne `join`, `leave` og `respawn` til loggen og har en tekstchat, der kører over netværket. Verdenen har også en zone, hvor scriptet løfter, roterer og formindsker en prop, inden det fjerner proppen med `Prop.Destroy()`. En spillerklon viser den lokale spiller som i et spejl, og inde i verdenen findes en nedskaleret miniatureverden med et kamera, der kompenserer for skaleringen. Verdenen viser også et par enkle måder at skrive til loggen på.

Fire af pakkens syv scripts kræver mindre rettelser for at fungere med den aktuelle CCK.

### Pakkens scripts [#scripts-in-the-package]

| Script | Status | Bemærkninger |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Virker | Den tomme scriptkomponent fungerer kun som markør og påvirkes derfor ikke af ændringerne. |
| `NetworkManager.cs` | Kræver rettelse | Erstat `sender.Username` med `sender.GetUsername()`, som kan kaldes uden tilladelse. Det er kun `GetUserId()`, der kræver `AccessUserIdentity`. |
| `PlayerClone.cs` | Kræver rettelse | Kald til `LocalPlayer.GetPosition()` og `GetRotation()` går nu via `LocalPlayer.CharacterController`, mens `GetPlaySpaceScale()` er uændret. |
| `PropDestroyer.cs` | Kræver rettelse | Erstat opslaget `prop.RootTransform` med kaldet `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Virker med advarsel | Selv om `System.IO.Path.GetFileNameWithoutExtension(filePath)` kun behandler en streng og ikke tilgår filsystemet, markerer scriptvalidatoren `System.IO.Path` som forbudt. Brug en lille hjælpefunktion med `LastIndexOf` for at fjerne advarslen. |
| `SmallWorld.cs` | Virker | Scriptet bruger allerede `GetPlaySpaceScale()`. |
| `TextWall.cs` | Kræver rettelse | Ret alle fire forekomster af `player.Username` (i `AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage` og `AddPlayerRespawnedMessage`) til `player.GetUsername()`. |

### Rettelser til den aktuelle CCK [#required-edits-for-current-cck]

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

Eksemplet til `PlayerClone.cs` viser, hvordan metoderne kaldes, selv om variabelnavnene kan være anderledes i pakken. Hvis scriptet også pakker netværksbeskeder med `BufferReaderWriter`, skal du bruge bufferkaldene fra tabellen øverst på siden.

### Kontrol i scriptvalidatoren [#cross-reference-against-the-sandbox-validator]

Hvis du indsætter den oprindelige `TextWall.cs` i [scriptvalidatoren](validator.mdx), melder den `` `Player.Username` not found `` fire steder og foreslår `GetUsername` som det nærmeste match. Den viser også informationslinjen `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`, som er den eneste meddelelse for den rettede version.

## Enkel tilladelsesliste [#simple-whitelist]

Med en liste over bruger-id'er kan et script styre, hvem der får adgang til et GameObject, eller hvornår en callback må køre. Det kan f.eks. bruges til udstyr, der gives som belønning, administratorpaneler oven på spilbilledet eller fejlfindingspaneler, som kun udviklere må se.

### Forældet kodeeksempel [#original-snippet-outdated]

Det offentliggjorte eksempel bruger den tidligere egenskab `Player.UserId` og kan derfor ikke kompileres med den aktuelle CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Metoden `GetUserId()` afløser egenskaben og kræver fortsat verdenstilladelsen `AccessUserIdentity`. Verdenen skal anmode om tilladelsen, fordi spillet ellers returnerer et GUID, der kun består af nuller (`00000000-0000-0000-0000-000000000000`), frem for brugerens faktiske id.

### Rettet kodeeksempel til den aktuelle CCK [#fixed-version-current-cck]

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

Her er `UserId` afløst af metoden `GetUserId()`, og ét kald til `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` er nok til at anmode om tilladelsen, så `GetUserId()` kan returnere det faktiske id, når tilladelsen er givet. `OnWorldPermissionsChanged()` foretager kontrollen igen, når brugeren godkender anmodningen. Afviser brugeren tilladelsen, behandler scriptet brugeren som en, der ikke står på listen, uden at vise en meddelelse. Koden afbryder kontrollen tidligt ved null, en tom værdi eller et GUID med lutter nuller uden at fylde loggen med gentagne meddelelser.

### Adgang fra et andet script [#consuming-from-another-script]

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

`Whitelist.IsWhitelisted` gemmer resultatet af den første kontrol i cachen, så andre scripts kan læse det uden at kalde bindingerne for hvert billede.

## Tilladelser til eksemplerne [#permissions-reminder]

Kun eksemplet med tilladelseslisten kræver en tilladelse. I Example Gimmicks World kan `NetworkManager` og `TextWall` kalde `GetUsername()` uden tilladelse, mens tilladelseslisten bruger `GetUserId()`, som kræver `AccessUserIdentity`. Verdenen skal anmode om den tilladelse, da kaldet ellers returnerer et GUID med lutter nuller. Siden om [verdenstilladelser](world-permissions.md) gennemgår forløbet fra anmodning til godkendelse.

## Relaterede sider [#related]

Indsæt et af sidens scripts i [scriptvalidatoren](validator.mdx) for at se, hvilke fejl scriptet giver med den aktuelle CCK. Siden om [API-konventioner](api-conventions.md) forklarer, hvorfor egenskaber blev afløst af `Get*()`-metoder, mens [ændringsloggen for CCK](changelog/index.md) viser, hvornår de enkelte API'er blev flyttet. Siden om [hændelser](events.md) beskriver de spiller-, prop- og netværkshændelser, scriptsene bruger.
