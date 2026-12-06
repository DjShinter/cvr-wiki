---
title: WASM-eksempler fra ChilloutVR-fellesskapet
description: WASM-prosjekter fra ChilloutVR-fellesskapet, med beskrivelser av hva de gjør og hvordan du bygger dem med gjeldende CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Eksemplene er WASM-prosjekter som innholdsskapere har delt i ChilloutVRs testfellesskap. For hvert prosjekt beskriver siden hva det gjør og hvilke kall som må oppdateres for at prosjektet skal kunne bygges med gjeldende CCK, 4.0.3-Preview.2-WASM. Det er stort sett de samme endringene som får eldre skript til å slutte å virke. Der skriptene før leste egenskaper som `Player.Username`, kaller de nå metoder som `GetUsername()`. `BufferReaderWriter` er dessuten delt i `BufferWriter` og `BufferReader`, og styringen av den lokale spillerens bevegelser ligger nå i `LocalPlayer.CharacterController`.

## API-endringer i eldre skript [#api-moves-to-check]

| Tidligere API | Gjeldende API |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` eller `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Samme metoder i `LocalPlayer.CharacterController`. `SetPosition` tar også flagget `updateGround`. |

Skript bruker fortsatt `LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` og `Respawn()` via `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Felt | Verdi |
| --- | --- |
| Verdens-ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Kildekode | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Mappe for ROM-filer | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Bruk | Legg `.gb`-filene i mappen ovenfor, og trykk på `Insert` i spillet for å bytte til neste ROM-fil emulatoren har funnet. |

Dette er en komplett Game Boy-emulator som kjører som WASM-skript, med CPU-emulering, PPU-gjengivelse, minnebankbytte via MBC3 og tilordning av knappene på spillkontrolleren. Prosjektet viser hvor mye som kan kjøres i WASM-kjøremiljøet.

Emulatoren finner ROM-filene med `FileStorage.GetFiles()` og leser det rå filinnholdet, noe bare verdener med tillatelsen `FileStorageReadRawFiles` kan gjøre. For hvert bilde emulerer skriptet CPU-en i `Update` innenfor epokebudsjettet per kall, som er 50 ms for virtuelle maskiner i verdener i gjeldende spillbuild. Emulatoren tegner LCD-bildet i en `Texture2D`.

Emulatoren bruker `System.Diagnostics.Stopwatch` til å måle tid. Validatoren markerer hele navnerommet `System.Diagnostics` som forbudt på grunn av `Process`. Siden `Stopwatch` bare måler tid, er det en feilaktig advarsel når Stopwatch er det eneste du bruker fra navnerommet.

Gå gjennom API-endringene ovenfor før du bygger prosjektet. Verdenen må både be om og få tillatelsene `FileStorageApiAllowed` og `FileStorageReadRawFiles`. Mappenavnet `Assets/test_UdonProgramSources/` stammer fra den tidligere Udon-porteringen for VRChat som skriptene er basert på.

## Optime GBA [#optime-gba]

Kildekoden ligger på https://github.com/Exterrata/CVROptimeGBA

Porteringen av Optime GBA-emulatoren har sin egen mappe, `Proxies/`, med en håndskrevet `WasmBehaviour`, en `ExternallyVisibleAttribute` og mellomlag for typene `Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop` og `World`. Koden i mappen ble skrevet før CCK hadde egne stubber.

Filen `Proxies/WasmBehaviour.cs` bruker refleksjon til å videresende `TriggerScriptEvent` under kjøring. Derfor må `CCKWasmProjectDescriptor.enableReflection = true` være satt, noe som gjør den kompilerte `.wasm`-filen betydelig større.

Når du oppdaterer prosjektet til gjeldende CCK, kan du slette `Proxies/` og overlate videresendingen til kildekodegeneratoren og stubbene i CCK. Da blir modulen mindre, og refleksjon kan være slått av. Erstatt mellomlaget `BufferReadWriter` med `BufferWriter` og `BufferReader`, og bruk de tilsvarende metodene der emulatorkoden leser egenskaper som `player.Username`. Metodene følger mønsteret `Get*()`.

Den delte versjonen av prosjektet er eldre og trenger denne omleggingen for å kunne bygges uten feil med gjeldende CCK.

## Example Gimmicks World [#example-gimmicks-world]

| Felt | Verdi |
| --- | --- |
| Verdens-ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Pakke med kildekode | `WasmExamplesWorld.unitypackage` (krever ProBuilder, TextMeshPro og nyeste utgave av WASM CCK) |

Verdenen logger spillerhendelsene `join`, `leave` og `respawn` og lar spillerne utveksle tekstmeldinger over nettverket. I en egen sone blir propper løftet, rotert og krympet før de fjernes med `Prop.Destroy()`. En spillerklone gjengir den lokale spilleren som et speilbilde, og inne i verdenen finnes en miniverden med et kamera som kompenserer for nedskaleringen. Verdenen viser også noen enkle grep for logging.

Fire av de sju skriptene i pakken må justeres for å fungere med gjeldende CCK.

### Skript i pakken [#scripts-in-the-package]

| Skript | Status | Merknader |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Fungerer | Tom komponent som bare brukes som markør. |
| `NetworkManager.cs` | Må endres | Erstatt `sender.Username` med `sender.GetUsername()`, som fungerer uten tillatelse. Bare `GetUserId()` krever `AccessUserIdentity`. |
| `PlayerClone.cs` | Må endres | Kallene `LocalPlayer.GetPosition()` og `GetRotation()` hører nå hjemme i `LocalPlayer.CharacterController`, mens `GetPlaySpaceScale()` kan brukes som før. |
| `PropDestroyer.cs` | Må endres | Erstatt egenskapen `prop.RootTransform` med metodekallet `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Fungerer stort sett | `System.IO.Path.GetFileNameWithoutExtension(filePath)` behandler bare en streng og gjør ingen oppslag i filsystemet, men validatoren markerer likevel `System.IO.Path` som forbudt. Hvis du bruker en liten hjelpefunksjon med `LastIndexOf` i stedet, forsvinner advarselen. |
| `SmallWorld.cs` | Fungerer | Skriptet henter allerede skalaen med `GetPlaySpaceScale()`. |
| `TextWall.cs` | Må endres | Skriptet bruker `player.Username` i fire metoder (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage` og `AddPlayerRespawnedMessage`). Bruk `player.GetUsername()` alle fire steder. |

### Endringer for gjeldende CCK [#required-edits-for-current-cck]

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

Linjene for `PlayerClone.cs` viser hvordan metodene kalles. Variablene i pakken kan ha andre navn. Hvis et skript også bruker `BufferReaderWriter` til å pakke nettverksmeldinger, går du frem som vist i radene for buffere i den første tabellen.

### Kontroll med skriptvalidatoren [#cross-reference-against-the-sandbox-validator]

Hvis du limer inn den uendrede filen `TextWall.cs` i [skriptvalidatoren](validator.mdx), får du fire treff med meldingen `` `Player.Username` not found `` og `GetUsername` som nærmeste forslag. Validatoren viser også informasjonslinjen `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`, som er den eneste meldingen den viser for den rettede versjonen.

## Simple Whitelist [#simple-whitelist]

Med en tillatelsesliste over bruker-ID-er kan et skript avgjøre om et GameObject skal vises eller en callback skal kjøres. Det kan for eksempel styre tilgangen til utstyr som gis som belønning, overlegg for administratorer eller feilsøkingspaneler som bare utviklere skal se.

### Opprinnelig kodeeksempel (utdatert) [#original-snippet-outdated]

Den delte kodebiten bruker den gamle egenskapen `Player.UserId` og kan derfor ikke kompileres med gjeldende CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Metoden `GetUserId()` har overtatt for egenskapen og krever fortsatt verdenstillatelsen `AccessUserIdentity`. Verdenen må først be om den, for uten tillatelsen returnerer spillet en GUID med bare nuller (`00000000-0000-0000-0000-000000000000`) i stedet for brukerens faktiske ID.

### Rettet kodeeksempel (gjeldende CCK) [#fixed-version-current-cck]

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

I den rettede versjonen er `UserId` erstattet med metoden `GetUserId()`. Skriptet ber om tillatelse én gang med `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })`. Når brukeren godkjenner forespørselen, returnerer `GetUserId()` den faktiske ID-en i stedet for en GUID med bare nuller, og `OnWorldPermissionsChanged()` kjører kontrollen på nytt. Hvis brukeren avslår, gir skriptet ingen tilgang via listen og viser ingen melding. Kontrollene for nullverdier, tomme verdier og GUID-er med bare nuller avslutter metoden tidlig, slik at de ikke fyller opp loggen.

### Bruk i andre skript [#consuming-from-another-script]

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

`Whitelist.IsWhitelisted` mellomlagrer resultatet av den første kontrollen, slik at andre skript kan lese det uten å gå gjennom bindingene for hvert bilde.

## Tillatelser i eksemplene [#permissions-reminder]

Blant disse skriptene er det bare tillatelseslisteeksemplet som trenger en tillatelse. `NetworkManager` og `TextWall` i Example Gimmicks World henter brukernavn med `GetUsername()`, som fungerer uten tillatelse. Tillatelseslisteeksemplet henter bruker-ID-en med `GetUserId()`. Uten `AccessUserIdentity` returnerer det kallet en GUID med bare nuller, så verdenen må be om tillatelsen. [Verdenstillatelser](world-permissions.md) beskriver hele forløpet fra forespørsel til godkjenning.

## Relaterte sider [#related]

Lim inn et av skriptene ovenfor i [skriptvalidatoren](validator.mdx) for å se hvilke feil det gir med gjeldende CCK. [API-konvensjoner](api-conventions.md) forklarer hvorfor egenskaper er erstattet med `Get*()`-metoder, og [Endringsloggen for WASM CCK](changelog/index.md) viser når hvert API ble flyttet. [Hendelser](events.md) beskriver spiller-, prop- og nettverkshendelsene som skriptene bruker.
