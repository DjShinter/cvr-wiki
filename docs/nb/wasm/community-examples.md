---
title: WASM-eksempler fra ChilloutVR-fellesskapet
description: "WASM-prosjekter delt av innholdsskapere i CVR, hva hvert prosjekt viser, og hvilke endringer som trengs for å bygge med gjeldende CCK."
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

Disse WASM-prosjektene er delt av innholdsskapere i CVRs testfellesskap. For hvert prosjekt beskriver siden hva det demonstrerer, og hvilke kall du må oppdatere for å bruke gjeldende CCK, 4.0.3-Preview.2-WASM. De fleste eldre skript slutter å fungere på de samme punktene. Medlemmer som tidligere var egenskaper, er blitt metoder (`Player.Username` er nå `GetUsername()`), `BufferReaderWriter` er delt i `BufferWriter` og `BufferReader`, og styringen av den lokale spillerens bevegelser er flyttet til `LocalPlayer.CharacterController`.

## API-endringer i eldre skript [#api-moves-to-check]

| Tidligere API | Gjeldende API |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` eller `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | De samme metodene i `LocalPlayer.CharacterController` (metoden `SetPosition` tar flagget `updateGround`) |

Medlemmene `LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` og `Respawn()` ligger fortsatt i `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Felt | Verdi |
| --- | --- |
| Verdens-ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Kildekode | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Mappe for ROM-filer | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` i den gjeldende spillbuilden. Knappen Open Storage Folder på verdenens tillatelsesside åpner mappen. |
| Bruk | Legg `.gb`-filer i mappen ovenfor. Trykk på `Insert` i spillet for å gå videre til neste ROM-fil emulatoren har funnet. |

Dette er en komplett Game Boy-emulator som kjører som WASM-skript, med CPU-emulering, PPU-gjengivelse, minnebankstyring via MBC3 og tilordning av knappene på spillkontrolleren. Prosjektet viser hvor mye arbeid kjøremiljøet kan håndtere.

Emulatoren finner ROM-filene med `FileStorage.GetFiles()` og leser dem som spillerens egne filer. Det fungerer bare i verdener og krever tillatelsen Read User Files (`FileStorageReadRawFiles`). Skriptet emulerer CPU-en for hvert bilde i `Update` innenfor verdenens tidsgrense på høyst 200 ms per kall og omtrent 200 ms per sekund (se [Grenser](limits.md#compute-budget)), og tegner LCD-bildet i en `Texture2D`.

Til tidsmåling bruker emulatoren `System.Diagnostics.Stopwatch`, som kan kompileres og kjøres i et skript. Validatoren rapporterer fortsatt `using System.Diagnostics;` som feil `CVR0002`, slik at valideringen mislykkes. Skriv hele navnet `System.Diagnostics.Stopwatch` og utelat `using`. Da gir validatoren ingen feilmelding for dette.

Kontroller prosjektet mot API-endringene ovenfor før du bygger. Verdenen må be om og få innvilget både `FileStorageApiAllowed` og `FileStorageReadRawFiles`. Mappenavnet `Assets/test_UdonProgramSources/` i kildekoden stammer fra den tidligere porteringen til Udon (VRChat), som skriptene er tilpasset fra.

## Optime GBA [#optime-gba]

Kildekoden ligger på https://github.com/Exterrata/CVROptimeGBA

En portering av Optime GBA-emulatoren. Prosjektet har en egen mappe, `Proxies/`, med en håndskrevet `WasmBehaviour`, en `ExternallyVisibleAttribute` og mellomlag for typene (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Alt ble skrevet før CCK hadde egne stubber.

Filen `Proxies/WasmBehaviour.cs` videresender `TriggerScriptEvent` ved hjelp av refleksjon under kjøring. Den trenger derfor innstillingen `CCKWasmProjectDescriptor.enableReflection = true`, noe som gjør den kompilerte `.wasm`-filen betydelig større.

Når du tilpasser porteringen til gjeldende CCK, kan du slette `Proxies/` og la kildekodegeneratoren og stubbene i CCK håndtere videresendingen. Da blir modulen mindre, og refleksjon kan være slått av. Erstatt mellomlaget `BufferReadWriter` med `BufferWriter` og `BufferReader`, og erstatt egenskaper i emulatorkoden (for eksempel `player.Username`) med `Get*()`-metoder.

Den delte versjonen er fra et tidligere stadium i utviklingen og trenger denne omleggingen for å kunne bygges uten feil med gjeldende CCK.

## Example Gimmicks World [#example-gimmicks-world]

| Felt | Verdi |
| --- | --- |
| Verdens-ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Pakke med kildekode | `WasmExamplesWorld.unitypackage` (krever ProBuilder, TextMeshPro og nyeste WASM CCK) |

Verdenen logger spillerhendelsene `join`, `leave` og `respawn` og har tekstchat over nettverket. Den har også en sone som løfter, roterer og krymper en prop før den fjernes med `Prop.Destroy()`, en spillerklone som gjengir den lokale spilleren som et speilbilde, en miniverden (en nedskalert verden inne i verdenen med et kamera som kompenserer for skaleringen) og noen enkle teknikker for logging.

Fire av de sju skriptene i pakken trenger små endringer for å fungere med gjeldende CCK.

### Skript i pakken [#scripts-in-the-package]

| Skript | Status | Merknader |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Fungerer | Tom skriptkomponent som bare fungerer som markør og derfor ikke påvirkes av endringene. |
| `NetworkManager.cs` | Må endres | Bytt fra `sender.Username` til `sender.GetUsername()`, som ikke krever noen tillatelse. Bare `GetUserId()` krever `AccessUserIdentity`. |
| `PlayerClone.cs` | Må endres | Kallene `LocalPlayer.GetPosition()` og `GetRotation()` er flyttet til `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` er uendret. |
| `PropDestroyer.cs` | Må endres | Bytt fra `prop.RootTransform` til `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Fungerer stort sett | `System.IO.Path.GetFileNameWithoutExtension(filePath)` behandler bare strengen og kan kompileres uten problemer, men validatoren rapporterer `System.IO.Path` som feil `CVR0003`. En liten hjelpefunksjon med `LastIndexOf` fjerner feilen. |
| `SmallWorld.cs` | Fungerer | Bruker allerede `GetPlaySpaceScale()`. |
| `TextWall.cs` | Må endres | `player.Username` brukes fire steder (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Erstatt alle fire med `player.GetUsername()`. |

### Nødvendige endringer for gjeldende CCK [#required-edits-for-current-cck]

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

Linjene for `PlayerClone.cs` viser hvordan kallene skal se ut, men variabelnavnene i pakken kan være annerledes. Hvis et skript i tillegg pakker nettverksmeldinger med `BufferReaderWriter`, følger du radene for buffere i tabellen øverst på siden.

### Kontroll med skriptvalidatoren [#cross-reference-against-the-sandbox-validator]

Hvis du limer inn en uendret `TextWall.cs` i [skriptvalidatoren](validator.mdx), mislykkes kompileringen med `CS1061` ('Player' does not contain a definition for 'Username') ved hver av de fire forekomstene. Validatoren viser også informasjonslinjen `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. I den rettede versjonen vises bare informasjonslinjen om hendelser.

## Enkel tillatelsesliste [#simple-whitelist]

Med en tillatelsesliste over bruker-ID-er kan et skript styre tilgangen til et GameObject eller en callback. Dette kan brukes til utstyr som gis som belønning, overlegg for administratorer eller feilsøkingspaneler som bare utviklere skal se.

### Opprinnelig kodebit (utdatert) [#original-snippet-outdated]

Kodebiten slik den opprinnelig ble delt, bruker den gamle egenskapen `Player.UserId`, som ikke lar seg kompilere med gjeldende CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Egenskapen er erstattet av metoden `GetUserId()`, som fortsatt krever verdenstillatelsen `AccessUserIdentity`. Uten denne tillatelsen returnerer spillet en GUID med bare nuller (`00000000-0000-0000-0000-000000000000`) i stedet for den faktiske ID-en. Verdenen må derfor be om tillatelsen først.

### Rettet versjon (gjeldende CCK) [#fixed-version-current-cck]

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

I den nye versjonen er `UserId` erstattet av metoden `GetUserId()`. Én forespørsel med `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` er nok til at `GetUserId()` kan returnere den faktiske ID-en i stedet for en GUID med bare nuller. Når spilleren godkjenner forespørselen, legger `OnWorldPermissionsChanged()` kontrollen til neste bilde, fordi `GetUserId()` fortsatt returnerer svaret fra det forrige valget mens callbacken kjører. Hvis spilleren avslår, regnes spilleren som utenfor tillatelseslisten uten at det vises noen melding. Ved nullverdier, tomme verdier og GUID-er med bare nuller avsluttes kontrollen tidlig uten å fylle opp loggen.

### Bruk fra et annet skript [#consuming-from-another-script]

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

`Whitelist.IsWhitelisted` mellomlagrer resultatet, slik at andre skript kan kontrollere det for hvert bilde med liten kostnad frem til svaret kommer.

## Tillatelser i eksemplene [#permissions-reminder]

Bare eksemplet med tillatelseslisten trenger en tillatelse. I Example Gimmicks World bruker `NetworkManager` og `TextWall` metoden `GetUsername()`, som fungerer uten tillatelse. Tillatelseslisteeksemplet bruker `GetUserId()`, som krever `AccessUserIdentity`. Uten tillatelsen returnerer metoden en GUID med bare nuller, så verdenen må be om dette flagget. [Verdenstillatelser](world-permissions.md) beskriver hva spilleren ser, delvise svar og hvordan du kan teste forespørselen på nytt.

## Relaterte sider [#related]

Lim inn ett av skriptene ovenfor i [skriptvalidatoren](validator.mdx) for å se hvilke feil det gir med gjeldende CCK. [API-konvensjoner](api-conventions.md) forklarer hvorfor egenskaper ble erstattet av `Get*()`-metoder, [Endringsloggen for CCK](changelog/index.md) viser når hvert API ble flyttet, og [Hendelser](events.md) beskriver spiller-, prop- og nettverkshendelsene som eksemplene bruker.
