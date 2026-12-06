---
title: Voorbeelden uit de community
description: WASM-projecten van CVR-makers, met per project een uitleg en de nodige aanpassingen voor de huidige CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Dit zijn WASM-projecten die makers in de CVR-testcommunity hebben gedeeld. Bij elk project staat wat het demonstreert en welke aanroepen moeten worden aangepast voor de huidige CCK, 4.0.3-Preview.2-WASM. Voor de meeste oudere scripts gaat het om dezelfde wijzigingen. Eigenschappen maken plaats voor methoden (bijvoorbeeld `Player.Username` voor `GetUsername()`), `BufferReaderWriter` is opgesplitst in `BufferWriter` en `BufferReader`, en de functies voor het bewegen van de lokale speler staan nu op `LocalPlayer.CharacterController`.

## API-wijzigingen voor bestaande scripts [#api-moves-to-check]

| Oude API | Huidige API |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` of `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Dezelfde methoden op `LocalPlayer.CharacterController` (bij `SetPosition` komt de vlag `updateGround` erbij) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` en `Respawn()` blijven beschikbaar via `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Veld | Waarde |
| --- | --- |
| Wereld-ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Bron | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-map | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Gebruik | Plaats de `.gb`-bestanden in de ROM-map en druk in het spel op `Insert` om naar de volgende gevonden ROM te wisselen. |

Deze Game Boy-emulator laat zien hoe ver de mogelijkheden van de runtime reiken. De volledige emulator draait binnen WASM, van CPU-emulatie en PPU-rendering tot de MBC3-mapper en de toewijzing van joypadknoppen.

De emulator zoekt de ROM's op met `FileStorage.GetFiles()` en leest de ruwe bestandsinhoud. Dat kan alleen in werelden met het recht `FileStorageReadRawFiles`. De CPU-emulatie draait elk frame in `Update` en blijft binnen het epochbudget per aanroep (50 ms voor wereld-VM's in de huidige spelbuild). De emulator tekent het lcd-beeld in een `Texture2D`.

De emulator meet de verstreken tijd met `System.Diagnostics.Stopwatch`. De Scriptvalidator markeert de naamruimte `System.Diagnostics` als verboden vanwege `Process`. Gebruikt een script uit die naamruimte alleen `Stopwatch` om de tijd te meten, dan is die waarschuwing onterecht.

Loop vóór het bouwen de API-wijzigingen in de tabel hierboven na. De wereld moet de rechten `FileStorageApiAllowed` en `FileStorageReadRawFiles` aanvragen en toegewezen krijgen. De mapnaam `Assets/test_UdonProgramSources/` verwijst naar de eerdere Udon-port voor VRChat waaruit de scripts zijn overgenomen en aangepast.

## Optime GBA [#optime-gba]

Broncode op GitHub (https://github.com/Exterrata/CVROptimeGBA)

Deze port van de Optime GBA-emulator levert een eigen map `Proxies/` mee met een handgeschreven `WasmBehaviour`, een `ExternallyVisibleAttribute` en shims voor de typen `Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop` en `World`. Deze code is geschreven voordat de CCK eigen stubs had.

Het meegeleverde bestand `Proxies/WasmBehaviour.cs` gebruikt tijdens het uitvoeren reflectie om `TriggerScriptEvent` door te sturen. Daarvoor is `CCKWasmProjectDescriptor.enableReflection = true` vereist, waardoor het gecompileerde `.wasm`-bestand aanzienlijk groter wordt.

Verwijder bij het overzetten naar de huidige CCK de map `Proxies/` en laat de brongenerator en de stubs van de CCK de gebeurtenissen doorsturen. De module wordt zo kleiner en reflectie kan uitgeschakeld blijven. Vervang de shim `BufferReadWriter` door `BufferWriter` en `BufferReader` en gebruik in de emulatorcode voor het uitlezen van eigenschappen zoals `player.Username` voortaan de `Get*()`-methoden.

Deze oudere momentopname laat zich pas na die aanpassingen zonder problemen met de huidige CCK bouwen.

## Example Gimmicks World [#example-gimmicks-world]

| Veld | Waarde |
| --- | --- |
| Wereld-ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Bronpakket | `WasmExamplesWorld.unitypackage` (afhankelijk van ProBuilder, TextMeshPro en de nieuwste WASM CCK) |

De wereld houdt de spelergebeurtenissen `join`, `leave` en `respawn` bij in het log en heeft een tekstchat via het netwerk. In een speciale zone wordt een prop opgetild, gedraaid en verkleind voordat `Prop.Destroy()` wordt aangeroepen. Een kloon geeft de lokale speler weer als in een spiegel. Verder bevat de wereld een miniwereld op aangepaste schaal, met een camera die het schaalverschil corrigeert, en enkele eenvoudige manieren om meldingen te loggen.

Voor de huidige CCK zijn in vier van de zeven scripts kleine aanpassingen nodig.

### Scripts in het pakket [#scripts-in-the-package]

| Script | Status | Opmerkingen |
| --- | --- | --- |
| `CameraDepthHelper.cs` | In orde | Het lege script dient alleen als markering en blijft werken. |
| `NetworkManager.cs` | Aanpassing nodig | Vervang `sender.Username` door `sender.GetUsername()`, waarvoor geen recht nodig is. Alleen `GetUserId()` vereist `AccessUserIdentity`. |
| `PlayerClone.cs` | Aanpassing nodig | De methoden `LocalPlayer.GetPosition()` en `GetRotation()` staan voortaan op `LocalPlayer.CharacterController`. De aanroep van `GetPlaySpaceScale()` blijft gelijk. |
| `PropDestroyer.cs` | Aanpassing nodig | Gebruik voor de Transform van het hoofdobject voortaan de methode die de eigenschap `prop.RootTransform` vervangt, `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Grotendeels in orde | Hoewel `System.IO.Path.GetFileNameWithoutExtension(filePath)` alleen een tekenreeks bewerkt en het bestandssysteem ongemoeid laat, markeert de Scriptvalidator `System.IO.Path` als verboden. Een korte hulpfunctie met `LastIndexOf` voorkomt die waarschuwing. |
| `SmallWorld.cs` | In orde | Het script roept al `GetPlaySpaceScale()` aan. |
| `TextWall.cs` | Aanpassing nodig | Vervang `player.Username` op alle vier de plekken (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage` en `AddPlayerRespawnedMessage`) door `player.GetUsername()`. |

### Aanpassingen voor de huidige CCK [#required-edits-for-current-cck]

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

De regels voor `PlayerClone.cs` laten zien hoe de aanroepen zijn opgebouwd. De namen van de variabelen in het pakket kunnen afwijken. Pas bij scripts die ook netwerkberichten samenstellen met `BufferReaderWriter` de bufferwijzigingen uit de tabel bovenaan de pagina toe.

### Controle met de sandboxvalidator [#cross-reference-against-the-sandbox-validator]

Bij controle van de ongewijzigde `TextWall.cs` geeft de [Scriptvalidator](validator.mdx) vier keer de melding `` `Player.Username` not found `` en noemt die `GetUsername` als beste overeenkomst. Daarnaast verschijnt de informatieve melding `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Met de aangepaste versie blijft alleen die laatste melding over.

## Eenvoudige toelatingslijst [#simple-whitelist]

Dit voorbeeld gebruikt een lijst met gebruikers-ID's om te bepalen voor wie een GameObject beschikbaar is of een callback wordt uitgevoerd. Mogelijke toepassingen zijn uitrusting als beloning, overlays voor beheerders of debugpanelen die alleen voor ontwikkelaars zichtbaar mogen zijn.

### Oorspronkelijk codefragment (verouderd) [#original-snippet-outdated]

Het oorspronkelijk gedeelde codefragment compileert niet met de huidige CCK, doordat het nog de eigenschap `Player.UserId` gebruikt.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

De vervangende methode `GetUserId()` vereist nog steeds het wereldrecht `AccessUserIdentity`. Zolang dat recht ontbreekt, geeft het spel een GUID met alleen nullen terug (`00000000-0000-0000-0000-000000000000`). De wereld moet het recht dus eerst aanvragen om het werkelijke ID te kunnen ophalen.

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

In deze versie maakt `UserId` plaats voor de methode `GetUserId()`. Met één aanroep van `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` vraagt het script het recht aan waarmee `GetUserId()` het werkelijke ID kan teruggeven. Zonder dat recht volgt een GUID met alleen nullen. Zodra de speler het verzoek goedkeurt, voert `OnWorldPermissionsChanged()` de controle opnieuw uit. Bij een weigering behandelt het script de speler zonder melding als niet toegelaten. Bij null, een lege waarde of een GUID met alleen nullen stopt de controle direct, zodat het script geen herhaalde meldingen naar het logbestand schrijft.

### Gebruik vanuit een ander script [#consuming-from-another-script]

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

Doordat `Whitelist.IsWhitelisted` de uitkomst van de eerste controle bewaart, kunnen andere scripts die uitlezen zonder elk frame bindings aan te roepen.

## Benodigde rechten [#permissions-reminder]

Bij het opvragen van gebruikersgegevens is alleen voor de toelatingslijst een recht nodig. `NetworkManager` en `TextWall` in Example Gimmicks World gebruiken `GetUsername()`, waarvoor geen recht nodig is. De toelatingslijst gebruikt `GetUserId()` en heeft daarvoor `AccessUserIdentity` nodig. Zolang de wereld dat recht niet heeft, geeft het spel een GUID met alleen nullen terug. Laat de wereld het recht daarom aanvragen. De pagina [Wereldrechten](world-permissions.md) beschrijft hoe de aanvraag en goedkeuring verlopen.

## Verwante onderwerpen [#related]

Plak een van de bovenstaande scripts in de [Scriptvalidator](validator.mdx) om te zien welke fouten het script met de huidige CCK oplevert. Bij [API-conventies](api-conventions.md) staat waarom de eigenschappen plaatsmaakten voor `Get*()`-methoden. Het [wijzigingsoverzicht van de WASM CCK](changelog/index.md) vermeldt wanneer elke API is verplaatst. De pagina [Gebeurtenissen](events.md) behandelt de speler-, prop- en netwerkgebeurtenissen uit de voorbeelden.
