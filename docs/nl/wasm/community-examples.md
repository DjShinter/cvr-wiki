---
title: Voorbeelden uit de community
description: WASM-projecten van CVR-makers, wat ze laten zien en welke wijzigingen nodig zijn om ze te bouwen met de huidige CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

CVR-makers deelden deze WASM-projecten in de testcommunity. Per project zie je hoe het werkt en welke aanroepen je moet aanpassen voor de huidige CCK, 4.0.3-Preview.2-WASM. Bij oudere scripts gaat het meestal op dezelfde plekken mis. Eigenschappen zijn methoden geworden (`Player.Username` heet nu `GetUsername()`), `BufferReaderWriter` is gesplitst in `BufferWriter` en `BufferReader` en de besturing van de lokale speler is verplaatst naar `LocalPlayer.CharacterController`.

## Te controleren API-wijzigingen

| Oud | Huidig |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` of `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Dezelfde methoden op `LocalPlayer.CharacterController` (`SetPosition` krijgt een vlag `updateGround` mee) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` en `Respawn()` blijven op `LocalPlayer` staan.

## GB Emulator

| Veld | Waarde |
| --- | --- |
| Wereld-ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Bron | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-map | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Gebruik | Zet `.gb`-bestanden in de bovenstaande map. Druk in het spel op `Insert` om naar de volgende gevonden ROM te gaan. |

Deze volledige Game Boy-emulator draait als WASM-script, met CPU-emulatie, PPU-rendering, de MBC3-mapper en koppelingen voor de joypadknoppen. Je ziet hiermee hoe ver je met de runtime kunt gaan.

Het script zoekt ROM's met `FileStorage.GetFiles()` en leest de ruwe inhoud van de bestanden. Dat kan alleen in werelden en vereist het recht `FileStorageReadRawFiles`. De CPU wordt elk frame geëmuleerd in `Update`, binnen het epochbudget per aanroep (50 ms voor wereld-VM's in de huidige build van het spel). Het lcd-scherm wordt getekend in een `Texture2D`.

Voor de timing gebruikt de emulator `System.Diagnostics.Stopwatch`. De validator markeert de naamruimte `System.Diagnostics` als verboden vanwege `Process`. `Stopwatch` meet alleen de verstreken tijd. Als je uit die naamruimte alleen Stopwatch gebruikt, kun je die waarschuwing negeren.

Controleer vóór het bouwen de API-wijzigingen hierboven. De wereld moet de rechten `FileStorageApiAllowed` en `FileStorageReadRawFiles` aanvragen en krijgen. De mapnaam `Assets/test_UdonProgramSources/` stamt uit een eerdere port voor Udon (VRChat), waarop deze scripts zijn gebaseerd.

## Optime GBA

Broncode op https://github.com/Exterrata/CVROptimeGBA

Een port van de Optime GBA-emulator. Het project heeft een eigen map `Proxies/` met een handgeschreven `WasmBehaviour`, een `ExternallyVisibleAttribute` en shims voor typen (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop` en `World`). Die dateren allemaal van vóór de stubs van de CCK.

Het meegeleverde `Proxies/WasmBehaviour.cs` stuurt `TriggerScriptEvent` door via reflectie tijdens het uitvoeren. Daarvoor moet `CCKWasmProjectDescriptor.enableReflection = true` staan, waardoor de gecompileerde `.wasm` veel groter wordt.

Als je de port naar de huidige CCK overzet, verwijder dan `Proxies/`. Laat de brongenerator en de stubs van de CCK de gebeurtenissen doorsturen. Zo blijft de module kleiner en kan reflectie uit blijven. Vervang de shim `BufferReadWriter` door `BufferWriter` en `BufferReader` en vervang het lezen van eigenschappen in de emulatorcode (bijvoorbeeld `player.Username`) door aanroepen van de `Get*()`-methoden.

Dit is een oudere momentopname. Pas de code aan zoals hierboven beschreven voordat je de port met de huidige CCK bouwt.

## Example Gimmicks World

| Veld | Waarde |
| --- | --- |
| Wereld-ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Bronpakket | `WasmExamplesWorld.unitypackage` (vereist ProBuilder, TextMeshPro en de nieuwste WASM CCK) |

De wereld logt de gebeurtenissen voor spelers `join`, `leave` en `respawn` en heeft tekstchat over het netwerk. Er is ook een zone die een prop optilt, draait en verkleint voordat die `Prop.Destroy()` aanroept, een kloon die de lokale speler weergeeft zoals een spiegel, een miniwereld (een geschaalde wereld binnen de wereld, met een camera die voor die schaal corrigeert) en een paar eenvoudige voorbeelden van logging.

Vier van de zeven scripts in het pakket hebben kleine aanpassingen nodig voor de huidige CCK.

### Scripts in het pakket

| Script | Status | Opmerkingen |
| --- | --- | --- |
| `CameraDepthHelper.cs` | In orde | Een lege behaviour die alleen als markering dient. |
| `NetworkManager.cs` | Aanpassen | Vervang `sender.Username` door `sender.GetUsername()`. Daar heb je geen recht voor nodig. Alleen `GetUserId()` vereist `AccessUserIdentity`. |
| `PlayerClone.cs` | Aanpassen | `LocalPlayer.GetPosition()` en `GetRotation()` zijn verplaatst naar `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` is ongewijzigd. |
| `PropDestroyer.cs` | Aanpassen | Vervang `prop.RootTransform` door `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Grotendeels in orde | `System.IO.Path.GetFileNameWithoutExtension(filePath)` bewerkt alleen een tekenreeks. De aanroep benadert het bestandssysteem niet, maar de validator markeert `System.IO.Path` als verboden. Met een korte hulpfunctie op basis van `LastIndexOf` verdwijnt de waarschuwing. |
| `SmallWorld.cs` | In orde | Gebruikt al `GetPlaySpaceScale()`. |
| `TextWall.cs` | Aanpassen | `player.Username` komt op vier plekken voor (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage` en `AddPlayerRespawnedMessage`). Vervang elke vermelding door `player.GetUsername()`. |

### Aanpassingen voor de huidige CCK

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

In het voorbeeld voor `PlayerClone.cs` zie je hoe de aanroepen eruitzien. De variabelen in het pakket kunnen anders heten. Als een script ook netwerkberichten samenstelt met `BufferReaderWriter`, volg dan de aanwijzingen voor buffers in de tabel bovenaan deze pagina.

### Controleren met de sandboxvalidator

Als je de oorspronkelijke `TextWall.cs` in de [Scriptvalidator](validator.mdx) plakt, krijg je de melding `` `Player.Username` not found `` (4 hits) with the closest-match hint `GetUsername`, plus the informational line `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Bij de aangepaste versie krijg je alleen die melding over de gebeurtenissen.

## Eenvoudige toelatingslijst

Met dit voorbeeld gebruik je een lijst met gebruikers-ID's om de toegang tot een GameObject of callback te regelen. Dat is handig voor uitrusting als beloning, overlays voor beheerders of debugpanelen die alleen ontwikkelaars mogen zien.

### Oorspronkelijk codefragment (verouderd)

De gedeelde versie gebruikt de oude eigenschap `Player.UserId` en compileert daarom niet met de huidige CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

De eigenschap is vervangen door `GetUserId()`. Die methode vereist nog steeds het wereldrecht `AccessUserIdentity`. Zonder dat recht geeft het spel een GUID met alleen nullen terug (`00000000-0000-0000-0000-000000000000`). Laat de wereld het recht eerst aanvragen om het echte ID op te halen.

### Aangepaste versie (huidige CCK)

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

`UserId` is vervangen door de methode `GetUserId()`. Met één aanroep van `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` vraag je het recht aan waarmee `GetUserId()` het echte ID teruggeeft. `OnWorldPermissionsChanged()` voert de controle opnieuw uit zodra de gebruiker het verzoek goedkeurt. Weigert de gebruiker, dan behandelt het script die speler alsof die niet op de lijst staat, zonder een melding te geven. Bij null, een lege waarde of een GUID met alleen nullen stopt de controle vroegtijdig, zodat het logbestand niet volloopt.

### Gebruiken vanuit een ander script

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

`Whitelist.IsWhitelisted` bewaart het resultaat van de eerste controle. Andere scripts kunnen het uitlezen zonder elk frame bindings aan te roepen.

## Benodigde rechten

Alleen de toelatingslijst heeft een recht nodig. `NetworkManager` en `TextWall` in Example Gimmicks World roepen `GetUsername()` aan, waarvoor geen recht nodig is. De toelatingslijst gebruikt `GetUserId()`, dat `AccessUserIdentity` vereist. Zonder dat recht krijg je een GUID met alleen nullen terug, dus laat de wereld het recht aanvragen. [Wereldrechten](world-permissions.md) beschrijft hoe je rechten aanvraagt en hoe spelers die goedkeuren.

## Zie ook

Plak een van de bovenstaande scripts in de [Scriptvalidator](validator.mdx) om te zien welke fouten de huidige CCK geeft. [API-conventies](api-conventions.md) legt uit waarom eigenschappen `Get*()`-methoden zijn geworden. Het [CCK-wijzigingsoverzicht](changelog/index.md) laat zien wanneer elke API is verplaatst. [Gebeurtenissen](events.md) behandelt de gebruikte speler-, prop- en netwerkgebeurtenissen.
