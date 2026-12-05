---
title: Eksempler fra fellesskapet
description: WASM-prosjekter fra CVR-skapere, hva de viser, og hva du må endre for å bygge dem med gjeldende CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Her finner du WASM-prosjekter som skapere har delt i testfellesskapet til CVR. Hvert eksempel viser hva prosjektet gjør, og hvilke kall du må oppdatere for gjeldende CCK, 4.0.3-Preview.2-WASM. De fleste eldre skript får problemer på de samme stedene. Egenskaper ble til metoder (`Player.Username` er nå `GetUsername()`), `BufferReaderWriter` ble delt i `BufferWriter` og `BufferReader`, og styringen av den lokale spillerens bevegelse ble flyttet til `LocalPlayer.CharacterController`.

## API-endringer du bør sjekke

| Før | Nå |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` eller `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | de samme metodene på `LocalPlayer.CharacterController` (`SetPosition` tar et `updateGround`-flagg) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` og `Respawn()` ligger fortsatt på `LocalPlayer`.

## GB Emulator

| Felt | Verdi |
| --- | --- |
| Verdens-ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Kilde | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-mappe | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Bruk | Legg `.gb`-filer i mappen ovenfor. Trykk `Insert` i spillet for å gå videre til neste ROM emulatoren har funnet. |

Dette er en komplett Game Boy-emulator som kjører som WASM-skript, med CPU-emulering, PPU-gjengivelse, MBC3-minnebankbytte og tilordning av knappene på spillkontrolleren. Emulatoren viser hvor mye du kan få ut av kjøremiljøet.

Emulatoren finner ROM-filene med `FileStorage.GetFiles()` og leser rått filinnhold. Bare verdener kan gjøre det, og de trenger tillatelsen `FileStorageReadRawFiles`. CPU-en emuleres for hvert bilde i `Update` innenfor epokebudsjettet per kall (50 ms for virtuelle maskiner i verdener i gjeldende spillbygg). LCD-bildet tegnes i en `Texture2D`.

Emulatoren måler tid med `System.Diagnostics.Stopwatch`. Validatoren merker `System.Diagnostics` som et forbudt navnerom på grunn av `Process`. `Stopwatch` måler bare tid. Hvis Stopwatch er alt du bruker, er advarselen et falskt treff.

Sjekk prosjektet mot API-endringene ovenfor før du bygger. Verdenen må be om og få innvilget `FileStorageApiAllowed` og `FileStorageReadRawFiles`. Mappenavnet `Assets/test_UdonProgramSources/` henger igjen fra en tidligere Udon-versjon (VRChat) som skriptene ble tilpasset fra.

## Optime GBA

Du finner kildekoden på https://github.com/Exterrata/CVROptimeGBA

En portering av Optime GBA-emulatoren. Den har en egen mappe, `Proxies/`, med en håndskrevet `WasmBehaviour`, en `ExternallyVisibleAttribute` og mellomlag for typene `Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop` og `World`. Alt ble skrevet før CCK fikk egne stubber.

Den medfølgende `Proxies/WasmBehaviour.cs` videresender `TriggerScriptEvent` med refleksjon under kjøring. Det krever `CCKWasmProjectDescriptor.enableReflection = true`, som gjør den kompilerte `.wasm`-filen mye større.

Når du oppdaterer prosjektet til gjeldende CCK, kan du fjerne `Proxies/` og la kildekodegeneratoren og stubbene i CCK håndtere videresendingen. Da blir modulen mindre, og refleksjon kan være avslått. Erstatt mellomlaget `BufferReadWriter` med `BufferWriter` og `BufferReader`, og bytt ut egenskaper i emulatorkoden (for eksempel `player.Username`) med `Get*()`-metodene.

Prosjektet er fra en eldre versjon og trenger disse endringene for å kunne bygges med gjeldende CCK.

## Example Gimmicks World

| Felt | Verdi |
| --- | --- |
| Verdens-ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Kildepakke | `WasmExamplesWorld.unitypackage` (krever ProBuilder, TextMeshPro og nyeste WASM CCK) |

Verdenen logger spillerhendelsene `join`, `leave` og `respawn` og har tekstchat over nettverket. Den har også en sone som løfter, roterer og krymper en rekvisitt før den kaller `Prop.Destroy()`, en spillerklone som viser den lokale spilleren som i et speil, en miniverden (en nedskalert verden inni verdenen, med et kamera som kompenserer for skalaen) og noen enkle grep for logging.

Fire av de sju skriptene i pakken trenger små endringer for gjeldende CCK.

### Skript i pakken

| Skript | Status | Merknader |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Fungerer | En tom komponent som bare brukes som markør. |
| `NetworkManager.cs` | Må endres | Bytt fra `sender.Username` til `sender.GetUsername()`, som virker uten tillatelse. Bare `GetUserId()` trenger `AccessUserIdentity`. |
| `PlayerClone.cs` | Må endres | `LocalPlayer.GetPosition()` og `GetRotation()` er flyttet til `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` er uendret. |
| `PropDestroyer.cs` | Må endres | Bytt fra `prop.RootTransform` til `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Fungerer stort sett | `System.IO.Path.GetFileNameWithoutExtension(filePath)` behandler bare en streng, men validatoren merker `System.IO.Path` som forbudt. En liten hjelpefunksjon med `LastIndexOf` fjerner advarselen. |
| `SmallWorld.cs` | Fungerer | Bruker allerede `GetPlaySpaceScale()`. |
| `TextWall.cs` | Må endres | `player.Username` brukes fire steder (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Bytt til `player.GetUsername()` alle fire steder. |

### Nødvendige endringer for gjeldende CCK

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

Linjene for `PlayerClone.cs` viser hvordan du kaller metodene. Variabelnavnene i pakken kan være andre. Hvis et skript også pakker nettverksmeldinger med `BufferReaderWriter`, følger du radene om buffere i tabellen øverst på siden.

### Sjekk med sandkassevalidatoren

Hvis du limer inn en uendret `TextWall.cs` i [skriptvalidatoren](validator.mdx), får du meldingen `` `Player.Username` not found `` (4 hits) with the closest-match hint `GetUsername`, plus the informational line `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Den rettede versjonen gir bare informasjonslinjen om hendelsene.

## Simple Whitelist

Med dette mønsteret kan du bruke en liste med bruker-ID-er til å styre hvem som får tilgang til et GameObject eller et tilbakekall. Du kan for eksempel bruke det til belønningsutstyr, administratoroverlegg eller feilsøkingspaneler som bare utviklere skal se.

### Opprinnelig kodebit (utdatert)

Kodebiten som ble delt, bruker den gamle egenskapen `Player.UserId`. Den kompilerer ikke med gjeldende CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Egenskapen er erstattet av metoden `GetUserId()`, som fortsatt krever verdenstillatelsen `AccessUserIdentity`. Uten den får du en GUID med bare nuller (`00000000-0000-0000-0000-000000000000`). Verdenen må derfor be om tillatelsen før metoden kan gi den faktiske ID-en.

### Rettet versjon (gjeldende CCK)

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

`UserId` er byttet ut med metoden `GetUserId()`. Du ber om tillatelsen én gang med `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })`. Når tillatelsen er gitt, returnerer `GetUserId()` den faktiske ID-en. `OnWorldPermissionsChanged()` kjører sjekken på nytt når brukeren godkjenner forespørselen. Hvis brukeren avslår, får brukeren ingen tilgang via tillatelseslisten. Sjekkene for nullreferanser, tomme verdier og GUID-er med bare nuller avslutter tidlig uten å fylle opp loggen.

### Bruk fra et annet skript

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

`Whitelist.IsWhitelisted` lagrer resultatet av den første sjekken, så andre skript kan lese det uten å gjøre bindingskall for hvert bilde.

## Husk tillatelsene

Tillatelseslisteeksemplet er det eneste eksemplet her som ber om tillatelse. `NetworkManager` og `TextWall` i Gimmicks-verdenen kaller `GetUsername()`, som virker uten tillatelse. Whitelist bruker `GetUserId()`, som trenger `AccessUserIdentity`. Uten tillatelsen får du en GUID med bare nuller, så verdenen må be om den. [Verdenstillatelser](world-permissions.md) beskriver hvordan du ber om tillatelse og hvordan brukeren godkjenner den.

## Se også

Lim inn et av skriptene ovenfor i [skriptvalidatoren](validator.mdx) for å se hvilke feil det gir med gjeldende CCK. [API-konvensjoner](api-conventions.md) forklarer hvorfor egenskaper ble til `Get*()`-metoder. [Endringsloggen for CCK](changelog/index.md) viser når hvert API ble flyttet, og [Hendelser](events.md) dekker spiller-, rekvisitt- og nettverkshendelsene i eksemplene.
