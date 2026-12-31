---
title: Voorbeelden uit de community
description: WASM-projecten van CVR-makers, wat ze demonstreren en welke aanpassingen nodig zijn om ze met de huidige CCK te bouwen.
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

Makers uit de CVR-testcommunity hebben de onderstaande WASM-projecten gedeeld. Per project staat beschreven wat het demonstreert en welke aanroepen aan de huidige CCK (4.0.3-Preview.2-WASM) moeten worden aangepast. De meeste oudere scripts lopen tegen dezelfde problemen aan. Eigenschappen zijn methoden geworden (`Player.Username` heet nu `GetUsername()`), `BufferReaderWriter` is opgesplitst in `BufferWriter` en `BufferReader`, en de bewegingsfuncties voor de lokale speler zijn verplaatst naar `LocalPlayer.CharacterController`.

## Te controleren API-wijzigingen [#api-moves-to-check]

| Oud | Huidig |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` of `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Dezelfde methoden op `LocalPlayer.CharacterController` (bij `SetPosition` is er een extra vlag `updateGround`) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` en `Respawn()` blijven onderdeel van `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Veld | Waarde |
| --- | --- |
| Wereld-ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Broncode | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-map | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` in de huidige spelbuild. Open deze map met de knop Open Storage Folder op de rechtenpagina van de wereld. |
| Gebruik | Plaats `.gb`-bestanden in bovenstaande map. Druk tijdens het spelen op `Insert` om naar de volgende gevonden ROM te wisselen. |

Deze volledige Game Boy-emulator draait als WASM-script en verzorgt de CPU-emulatie, PPU-rendering, MBC3-mapper en koppeling van joypadknoppen. Het project illustreert de mogelijkheden van de runtime.

De emulator zoekt ROM's met `FileStorage.GetFiles()` en leest ze als eigen bestanden van de speler. Dit werkt uitsluitend in werelden en vereist het recht Read User Files (`FileStorageReadRawFiles`). De CPU-emulatie loopt elk frame in `Update` en blijft binnen de tijdslimiet voor werelden van maximaal 200 ms per aanroep en ongeveer 200 ms per seconde (zie [Limieten](limits.md#compute-budget)). De emulator tekent het lcd-beeld in een `Texture2D`.

Voor tijdmetingen gebruikt de emulator `System.Diagnostics.Stopwatch`, dat in een script compileert en werkt. De Scriptvalidator meldt bij `using System.Diagnostics;` echter nog steeds fout `CVR0002`, waardoor de validatie mislukt. Schrijf de volledige naam `System.Diagnostics.Stopwatch` en laat de `using` weg. De Scriptvalidator geeft dan geen melding meer voor dit onderdeel.

Controleer vóór het bouwen de API-wijzigingen uit bovenstaande tabel. De wereld moet de rechten `FileStorageApiAllowed` en `FileStorageReadRawFiles` aanvragen en krijgen. De mapnaam `Assets/test_UdonProgramSources/` in de repository stamt uit de voorgeschiedenis van het project. De scripts zijn ontleend aan een eerdere Udon-port (VRChat).

## Optime GBA [#optime-gba]

Broncode: https://github.com/Exterrata/CVROptimeGBA

Deze port van de Optime GBA-emulator bevat een eigen map `Proxies/` met een handmatig geschreven `WasmBehaviour`, een `ExternallyVisibleAttribute` en shims voor typen (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Die code ontstond toen de CCK nog geen eigen stubs bood.

Het bestand `Proxies/WasmBehaviour.cs` leidt `TriggerScriptEvent` tijdens de uitvoering via reflectie door naar het script. Hiervoor is `CCKWasmProjectDescriptor.enableReflection = true` nodig, wat het gecompileerde `.wasm`-bestand aanzienlijk vergroot.

Verwijder bij de overstap op de huidige CCK de map `Proxies/` en laat de brongenerator en stubs van de CCK de aanroepen doorsturen. Dat levert een kleinere module op en reflectie kan uitgeschakeld blijven. Vervang de shim `BufferReadWriter` door `BufferWriter` en `BufferReader`. Zet in de emulatorcode ook de aanroepen van eigenschappen (zoals `player.Username`) om naar de `Get*()`-methoden.

Deze oudere versie van het project vereist de genoemde aanpassingen om zonder problemen met de huidige CCK te bouwen.

## Example Gimmicks World [#example-gimmicks-world]

| Veld | Waarde |
| --- | --- |
| Wereld-ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Bronpakket | `WasmExamplesWorld.unitypackage` (vereist ProBuilder, TextMeshPro en de recentste WASM CCK) |

Deze wereld logt de spelergebeurtenissen `join`, `leave` en `respawn` en biedt tekstchat via het netwerk. Een zone voor het vernietigen van props tilt de prop op, draait en verkleint die en roept vervolgens `Prop.Destroy()` aan. Een kloon toont de lokale speler als in een spiegel. Er is ook een miniatuurwereld (een verkleinde wereld binnen de wereld, met een camera die voor het schaalverschil corrigeert) en enkele eenvoudige voorbeelden van logmeldingen.

Vier van de zeven scripts in het pakket vereisen kleine wijzigingen voor de huidige CCK.

### Scripts in het pakket [#scripts-in-the-package]

| Script | Status | Toelichting |
| --- | --- | --- |
| `CameraDepthHelper.cs` | In orde | Een leeg script dat alleen als markering dient en gewoon blijft werken. |
| `NetworkManager.cs` | Aanpassing nodig | Vervang `sender.Username` door `sender.GetUsername()`. Hiervoor is geen recht nodig. Alleen `GetUserId()` vereist `AccessUserIdentity`. |
| `PlayerClone.cs` | Aanpassing nodig | `LocalPlayer.GetPosition()` en `GetRotation()` zijn verplaatst naar `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` is ongewijzigd. |
| `PropDestroyer.cs` | Aanpassing nodig | Vervang `prop.RootTransform` door `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Grotendeels in orde | `System.IO.Path.GetFileNameWithoutExtension(filePath)` bewerkt alleen een tekenreeks en compileert zonder problemen. De Scriptvalidator geeft bij `System.IO.Path` echter fout `CVR0003`. Met een kleine hulpfunctie op basis van `LastIndexOf` verdwijnt die fout. |
| `SmallWorld.cs` | In orde | Gebruikt al `GetPlaySpaceScale()`. |
| `TextWall.cs` | Aanpassing nodig | `player.Username` komt vier keer voor (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Vervang alle aanroepen door `player.GetUsername()`. |

### Vereiste aanpassingen voor de huidige CCK [#required-edits-for-current-cck]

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

De regels voor `PlayerClone.cs` tonen de aanroepwijze. De namen van variabelen in het pakket kunnen anders zijn. Pas bij scripts die ook netwerkberichten samenstellen met `BufferReaderWriter` de wijzigingen voor buffers uit de tabel bovenaan deze pagina toe.

### Controle met de sandboxvalidator [#cross-reference-against-the-sandbox-validator]

Bij het invoeren van de ongewijzigde `TextWall.cs` in de [Scriptvalidator](validator.mdx) mislukt de compilatie met fout `CS1061` ('Player' does not contain a definition for 'Username') op alle vier de plaatsen waar de eigenschap wordt gebruikt. Ook verschijnt de informatieve logregel `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Bij de aangepaste versie verschijnt alleen die informatieve melding over gebeurtenissen.

## Eenvoudige toelatingslijst [#simple-whitelist]

Met dit patroon kan de toegang tot een GameObject of de uitvoering van een callback afhangen van een lijst met gebruikers-ID's. Denk aan uitrusting als beloning, overlays voor beheerders of debugpanelen die alleen ontwikkelaars mogen zien.

### Oorspronkelijk codefragment (verouderd) [#original-snippet-outdated]

Het gedeelde codefragment gebruikt nog de oude eigenschap `Player.UserId`, die met de huidige CCK niet compileert.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

De eigenschap is vervangen door `GetUserId()`, waarvoor het wereldrecht `AccessUserIdentity` nog steeds vereist is. Zonder dat recht retourneert het spel een GUID die volledig uit nullen bestaat (`00000000-0000-0000-0000-000000000000`) in plaats van het werkelijke ID. De wereld moet het recht daarom eerst aanvragen.

### Aangepaste versie (huidige CCK) [#fixed-version-current-cck]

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

Ten opzichte van het origineel is `UserId` vervangen door de methode `GetUserId()`. Met een eenmalige aanroep van `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` vraagt het script het recht aan om via `GetUserId()` het werkelijke ID te ontvangen in plaats van een GUID met alleen nullen. Als de speler toestemming geeft, plant `OnWorldPermissionsChanged()` de controle in voor het volgende frame. Tijdens die aanroep retourneert `GetUserId()` namelijk nog de vorige keuze. Bij weigering geldt de speler stilzwijgend als niet toegelaten. Bij null, een lege waarde of een GUID met alleen nullen stopt de controle direct, zonder het logbestand met meldingen te vullen.

### Gebruik vanuit een ander script [#consuming-from-another-script]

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

`Whitelist.IsWhitelisted` bewaart de uitkomst, zodat andere scripts die met weinig overhead elk frame kunnen controleren totdat het antwoord binnenkomt.

## Vereiste rechten [#permissions-reminder]

Van deze voorbeelden voor het opvragen van gebruikersgegevens heeft alleen de toelatingslijst een recht nodig. De scripts `NetworkManager` en `TextWall` uit Example Gimmicks World gebruiken `GetUsername()`, waarvoor geen recht vereist is. De toelatingslijst gebruikt `GetUserId()`, dat `AccessUserIdentity` vereist. Zonder dit recht volgt een GUID met alleen nullen, dus moet de wereld die vlag aanvragen. [Wereldrechten](world-permissions.md) beschrijft wat de speler te zien krijgt, hoe gedeeltelijke toestemming werkt en hoe het toestemmingsvenster opnieuw te testen is.

## Verwante onderwerpen [#related]

Plak een van de bovenstaande scripts in de [Scriptvalidator](validator.mdx) om te zien welke fouten optreden met de huidige CCK. [API-conventies](api-conventions.md) legt uit waarom eigenschappen zijn vervangen door `Get*()`-methoden, het [wijzigingsoverzicht van de WASM CCK](changelog/index.md) vermeldt wanneer de API's zijn verplaatst en [Gebeurtenissen](events.md) behandelt de gebruikte speler-, prop- en netwerkgebeurtenissen.
