---
title: Portering fra UdonSharp til CVR WASM
description: "Oppslagsverk for portering av VRChat-skript til ChilloutVR, med en sammenligning av basisklasser, hendelser, nettverk, eierskap og inndata."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Mye av det du kjenner fra UdonSharp i VRChat, kan du bruke når du skriver WASM-skript i ChilloutVR. UdonSharp kompilerer et begrenset delsett av C# til VRChats Udon-bytekode, mens CVR WASM bruker NativeAOT til å kompilere en større del av språket til WebAssembly og kjører modulen i Wasmtime. I begge miljøene skriver du skriptkomponenten som en underklasse av en basisklasse. Begge tilbyr dessuten et API av samme type som `Player`, hendelser for spillere, propper og verdener og mulighet til å sende meldinger over nettverket.

To forskjeller er særlig viktige ved portering. Udon synkroniserer felt automatisk, mens all tilstand som skal deles i WASM, må sendes i egne meldinger. WASM støtter dessuten generiske typer og metoder, LINQ, arv, try/catch og binær serialisering, som Udon mangler støtte for. Bruk tabellene til å finne en løsning for hver del av skriptet du porterer.

Sammenligningen tar utgangspunkt i UdonSharp (https://github.com/vrchat-community/UdonSharp). For CVR bygger den på stubklassene i navnerommene `CVR` og `WasmScripting` (`Assembly-CSharp.dll`), som følger med CCKs WASM-pakke.

## Oversikt over arkitekturen [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basisklasse | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (underklassen må deklareres som `partial`) |
| Kjøremiljø | Udons egen stakkbaserte VM | Wasmtime 34 med epokeavbrudd |
| C#-støtte | Et delsett av C# uten generiske typer og metoder, LINQ eller try/catch og med svært begrenset støtte for delegater. | Full støtte for C# via NativeAOT, inkludert generiske typer og metoder, LINQ, try/catch og asynkron kjøring på én tråd. |
| Kompileringsresultat | En Udon-assembly som lagres i en `UdonSharpProgramAsset` (`.asset`). | `Assets/WasmModule.wasm` |
| Skript per objekt | Én `UdonSharpBehaviour` per komponent. | Flere skriptkomponenter deler én VM per rotobjekt for en avatar, en prop eller en verden. |
| Refleksjon | Kompilatoren genererer stubber som etterligner refleksjon. | Av som standard (`<IlcDisableReflection>true</IlcDisableReflection>`), men kan aktiveres per prosjekt. |
| Tråder | Kjøring på én tråd. | Kjøring på én tråd, med WASM-tråder deaktivert. |

[Arkitektur](architecture.md), [Livssyklusen til skript](runtime-lifecycle.md) og [Skriv et WASM-skript](authoring.md) går nærmere inn på hvert av disse punktene for CVR.

## Basisklasser for skriptkomponenter [#base-class-mapping]

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

Husk `partial` når du deklarerer en underklasse av `WasmBehaviour`, slik at kildekodegeneratoren kan legge serialiseringskoden i en egen del av samme klasse (se [Skriv et WASM-skript](authoring.md#create-a-behaviour)).

## Begreper [#concepts]

| Begrep | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokal spiller | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Spillere på andre klienter | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Spillerens visningsnavn | `player.displayName` | `player.GetUsername()` |
| Varig bruker-ID | `player.userId` (utfaset i det offentlige API-et og kan variere mellom økter). | `player.GetUserId()` forutsetter at spilleren har gitt verdenstillatelsen `AccessUserIdentity`. |
| Nettverks-ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Verden eller scene | `VRC.SDKBase.Utilities.IsValid(...)` | Sett fra et verdensskript har scenen alltid tilgangsområdet «Self». Metodene for å lese verdier om verdenen finnes i `CVR.World`. |
| Kontroll av eierskap | `Networking.IsOwner(gameObject)` eller `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | CVR har ingen ordning for eierskap per GameObject. I en verden gir hver klient styringsrett til spilleren med lavest nettverks-ID, slik at alle velger samme spiller (se [Mønstre for styringsrett](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i gjeldende spillbuild. For en prop viser `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` om den lokale spilleren satte den ut. |
| Overføring av eierskap | `Networking.SetOwner(player, gameObject)` | CVR har ingen innebygd funksjon for å overføre eierskap. Når skriptet bruker laveste nettverks-ID til å tildele styringsrett, overføres den automatisk i `OnPlayerLeft` når spilleren med styringsrett forlater instansen. |
| Logging | `Debug.Log(...)` | `Debug.Log(...)` (med manuell binding i `WasmScripting.Bindings.Manual.DebugLinks`). |

Den fullstendige beskrivelsen av spiller-API-et står under [Player i CVRs vertsfunksjoner](api/cvr-bindings.md#player). Reglene for eierskap og tilgangsområde står på siden [Tillatelser og tilgangskontroll](permissions.md).

## Callbacker for hendelser [#event-callbacks]

| UdonSharp-hendelse | Tilsvarende i CVR WASM | Merknader |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Samme navn som i UdonSharp | Med `PostUpdate`, `PostLateUpdate` og `PostFixedUpdate` kan WASM også kjøre kode etter at systemene i Unity og CVR har kjørt (se [Kjørerekkefølge](events.md#execution-order)). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Samme navn som i UdonSharp | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | CVR bruker en annen parametertype. |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Navnet i CVR har endelsen `-ed`. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR sender bare ett argument, som ikke identifiserer triggercollideren. Bruk Unitys `OnTriggerEnter(Collider)` for å håndtere hendelsen på hver triggercollider (se [Spillerhendelser](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Samme hendelse | Fysikkhendelsen fra Unity har samme virkemåte i begge miljøene. |
| `OnCollisionEnter(Collision)` | Samme hendelse | |
| `OnPickup`, `OnDrop` (VRCPickup) | Ingen direkte tilsvarende hendelse | Bruk `CVRPointer` eller `CVRInteractable` med vedvarende kall i UnityEvents for å koble opp samhandlingen i CVR. |
| `OnPreSerialization`, `OnDeserialization` | Ingen tilsvarende hendelse | Udon synkroniserer automatisk, mens CVR bruker eksplisitte meldinger via `Networking.SendMessage` og `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | CVR har `OnInstanceOwnerChange(CVR.Player)`, men i gjeldende spillbuild returnerer `Networking.GetInstanceOwner()` ingen faktisk spiller. La spilleren med lavest nettverks-ID få styringsrett, og overfør den i `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | Bruk `CVRInput` til å lese `CVRInput.GetButtonDown(CVRButton.Jump)` i `Update`, eller abonner på `OnInputReady`. |
| `OnAvatarEyeHeightChanged` | Ingen direkte tilsvarende hendelse | Les høyden med `LocalPlayer.PlayerObject.GetCurrentHeight()`, og beregn endringen selv. |
| `OnStationEntered(VRCPlayerApi)` | Ingen direkte tilsvarende hendelse | CVR bruker egne stol- og setekomponenter og mangler et innebygd API for stasjoner. |
| `VRCPlayerApi.IsUserInVR()` | CVR har ingen direkte binding, men `LocalPlayer.GetPlaySpaceOffset()` kan gi en indikasjon på om spilleren bruker VR. `PlayerSetup.GetPlayerPlaySpaceOffset` returnerer `Vector3.zero` når `isUsingVr == false`. Verdien er derfor alltid nullvektoren i skrivebordsmodus, men er ulik nullvektoren når en spiller i VR beveger seg bort fra sporingssenteret. Står VR-spilleren stille nøyaktig i sporingssenteret, får skriptet også nullvektoren. |

[Hendelser](events.md) har en fullstendig oversikt over hendelsene i CVR.

## Nettverk [#networking]

Nettverkskoden er den delen av et skript som endrer seg mest ved portering.

### Nettverkssynkronisert tilstand i Udon [#networked-state-udons-approach]

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

Udon håndterer formatet for dataene som sendes over nettverket, når de serialiseres, og hvordan spillere som blir med senere, får oppdatert tilstand. I CVR må du skrive denne delen selv.

### Nettverkssynkronisert tilstand i CVR [#networked-state-cvrs-approach]

```csharp
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

I CVR utformer du meldingsprotokollen, velger SendType og kontrollerer at avsenderen har styringsrett. CVR-teamet har valgt denne løsningen fordi den gir forutsigbar bruk av båndbredde og full kontroll over hva skriptet sender, men den krever også mer kode.

[Eksemplet Nettverkssynkronisert teller](examples/06-networked-counter.md) viser en fullstendig implementering. [BufferReader og BufferWriter](api/buffer-reader-writer.md) forklarer hvordan du pakker dataene, og [Nettverk](networking.md) beskriver nettverksbudsjettene og reglene for når meldinger forkastes.

### Eierskapsmodell [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Omfang | Eierskap per `GameObject`. | Ingen innebygd ordning. Skriptet velger én spiller med styringsrett for hele instansen. |
| Overtakelse av eierskap | `Networking.SetOwner(player, gameObject)` | Ingen direkte overtakelse. Spilleren med lavest nettverks-ID har styringsrett. |
| Opphør av eierskap | Automatisk ved frakobling. | Automatisk ved frakobling. Spilleren med nest lavest nettverks-ID overtar styringsretten i `OnPlayerLeft`. |
| Oppslag av eier | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Skriv egne hjelpefunksjoner, `GetAuthority()` og `IsAuthority()`, som bruker `Player.GetAllPlayers()`. |
| Hendelse ved overføring | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | Bruk `OnPlayerLeft(Player player)` og send spilleren som forlater instansen, til hjelpefunksjonen slik at den utelater spilleren fra valget. |

CVR har en instanseier, men skript-API-et kan ikke slå opp hvem som eier instansen i gjeldende spillbuild. `Networking.GetInstanceOwner()` er en plassholder som ikke returnerer noen faktisk spiller, mens `OnInstanceOwnerChange` bare utløses ved eierskifte. Ingen av dem kan derfor brukes til å avgjøre hvem som har styringsrett. [Mønstre for styringsrett](networking.md#authority-patterns) viser hjelpefunksjonen som velger spilleren med lavest nettverks-ID. Nettverks-ID-ene er like på alle klienter, men rekkefølgen fra `Player.GetAllPlayers()` kan variere. Unngå derfor å tildele roller etter plassering i spillerlisten.

For en prop viser `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` om proppen tilhører den lokale spilleren, altså om den spilleren satte den ut. I gjeldende klient får avatarskript eierkonteksten `None` (se [Tillatelser og tilgangskontroll](permissions.md)).

### Egendefinerte nettverkshendelser [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM — wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Hvis meldingen bare skal gå til spilleren med styringsrett, henter du denne spilleren med hjelpefunksjonen `GetAuthority()` og angir `new short[] { owner.GetNetworkId() }` som `playerIds`.

## Inndata [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (virker i U#, men VRChat begrenser bruken). | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| Inndatahendelser i VRChat (`OnInputJump`, `OnInputMoveHorizontal`, …). | Les verdier som `CVRInput.Movement`, `CVRInput.Look` og `CVRInput.InteractRight` i `Update`. |
| Skriving av inndata med `UdonInputEventArgs.floatValue`. | Bruk `CVRInput.SetMovement(...)` for å skrive inndata. Kallet har bare virkning fra et verdensskript. |

[Inndata i CVR](api/cvr-input.md) beskriver minnemodellen med dobbel bufring og hvilke skript som kan skrive inndata.

## Lagring [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Varig lagring per verden | Ingen innebygd støtte, men URL og VRCString kan brukes som en omvei via eksterne tjenester. | Bare verdener kan bruke `WasmScripting.FileStorage`. Hver verden har sin egen lagringskvote, og dataene krypteres på disk. |
| Varig lagring per spiller | Ingen innebygd lagring. | Bruk samme lagring som for verdenen, og del opp dataene i lagringsfilen etter `Player.GetUserId()`. |
| Tilstand i løpet av en økt | Felt merket med `[UdonSynced]`. | Merk private felt med `[WasmSerialized]`, og bruk `Networking.SendMessage` for å synkronisere mellom klienter. |

Den innebygde fillagringen gjør det enklere å bevare data mellom økter i én og samme verden. Se [Fillagring](file-storage.md) og eksemplene [Spill med passiv framdrift](examples/world/idle.md) og [Rollespill (én spiller)](examples/world/rpg.md).

## HTTP og eksterne inndata og utdata [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Nettforespørsler | `VRCImageDownloader` / `VRCStringDownloader`, med begrensninger og tilgang bare til godkjente domener. | Spillbuilden mangler en vertsfunksjon for HTTP, men lagrer allerede verdenstillatelsene `HttpApiAllowed` og `HttpAllowedDomains`. Se [Verdenstillatelser](world-permissions.md). |
| Innlasting av teksturer fra URL | `VRCImageDownloader.DownloadImage` | Foreløpig uten støtte. Pakk teksturene sammen med verdenen. |
| Rå sokler | Uten støtte | Uten støtte |

## Språkfunksjoner [#language-features]

| Funksjon | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generiske typer og metoder (`List<T>`, `Dictionary<K,V>`) | Støtte bare for innebygde varianter. | Full støtte via NativeAOT. |
| LINQ | Uten støtte | Full støtte |
| `try` / `catch` / `finally` | Begrenset støtte eller deaktivert. | Full støtte, med unntak som sendes fra WASM tilbake til verten. |
| `async` / `await` | Uten støtte | C# støtter dem, men koden kjører på én tråd og fortsetter i samme kall. |
| Egne klasser utenom skriptkomponenter | `[System.Serializable]` med egne regler for serialisering. | Merk klassen med `[WasmSerialized]`, så serialiseres feltene etter de vanlige reglene. |
| Grensesnitt | Uten støtte | Støtte |
| Arv | Støtte bare for direkte underklasser av `UdonSharpBehaviour`, uten abstrakte mellomledd. | Fri arvekjede, også med abstrakte mellomledd. |
| `struct` | Begrenset støtte | Full støtte, inkludert skrivebeskyttede strukturer og record-strukturer. |
| Delegater / `Action` / `Func` | Uten støtte | Støtte |
| Unsafe-kode og pekere | Uten støtte | WASM blokkerer unsafe-kode og pekere og har heller ikke rå pekere. |
| Refleksjon | Bare `GetProgramVariable` og `SendCustomEvent` etterligner refleksjon. | Av som standard (`IlcDisableReflection=true`), men kan aktiveres per prosjekt. |
| `Span<T>` / `ReadOnlySpan<T>` | Uten støtte | Full støtte, med bruk i hele sandkassen. |

Når en språkbegrensning setter en stopper for en løsning i UdonSharp, fungerer den vanlige C#-løsningen som regel i WASM. En løsning som virker i UdonSharp og svikter i WASM, er sjeldnere.

## Attributter [#attributes]

| UdonSharp-attributt | Tilsvarende i CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | CVR har ingen tilsvarende attributter, så skriptet må sende nettverksmeldinger selv. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Ikke relevant i CVR. |
| `[FieldChangeCallback("PropertyName")]` | Skriv en egenskap som kapsler inn feltet, og la egenskapens setter gjøre det som skal skje når feltet endres. |
| `[RecursiveMethod]` | Vanlig rekursjon fungerer i WASM uten dette attributtet. |
| `[SerializeField]` | Samme virkemåte som i Unity. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | CVR støtter attributtene, men kompileringen fjerner dem fra WASM-modulen hvis prosjektet mangler `UNITY_EDITOR_ATTRIBUTES` som betinget kompileringssymbol. Se [Tilgjengelige attributter](api/available-attributes.md). |
| `[ExternallyVisible]` | Alle metoder verten kaller ved navn, trenger dette attributtet. Det gjelder metoder som brukes av lagrede UnityEvent-lyttere (Button.onClick og lignende), `CVRInteractable` og animasjonshendelser. Uten attributtet har kallet ingen virkning og gir ingen feilmelding. Kjøremiljøet finner metodene for livssyklushendelser (`Start`, `Update`, …) og spillhendelser (`OnPlayerJoined`, `OnPlayerLeft`, …) ved å slå opp navnene i enumene, så de trenger ikke attributtet. Se [Omkobling av Unity-hendelser](unity-events-rewiring.md#externallyvisible-is-required). |

## Vanlige porteringsmønstre [#common-porting-patterns]

### Teller med manuell synkronisering [#manual-sync-counter]

Manuell synkronisering av telleren i Udon.

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

I CVR har én spiller styringsrett, nemlig spilleren med lavest nettverks-ID.

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

[Eksemplet Nettverkssynkronisert teller](examples/06-networked-counter.md) viser den fullstendige CVR-versjonen til sammenligning med Udon-versjonen.

### Poengtavle med spillerliste [#player-list-scoreboard]

Spillerlisten i Udon.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

Spillerlisten i CVR.

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

Verdensskript, propskript og avatarskript kan alle bruke `Player.GetAllPlayers()`. Hvis skriptet beholder spillerlisten, kan spillhendelsene `OnPlayerJoined` og `OnPlayerLeft` holde den oppdatert. Da slipper skriptet å hente hele listen på nytt med jevne mellomrom.

### Stasjoner og setekomponenter [#station--chair]

Udon har innebygde stasjoner (`VRCStation`). CVR har ingen slik funksjon, så bruk CCKs egne stol- og setekomponenter (`CVRSeat`) og koble dem til en `WasmBehaviour` med UnityEvents. Setekomponenten håndterer at spilleren setter seg, mens WASM-skriptet bare lytter etter UnityEvent-hendelsen.

## Funksjoner som krever tilpasning ved portering [#things-that-dont-port-cleanly]

| Funksjon i Udon | Løsning i CVR |
| --- | --- |
| Utjevning av synkroniserte verdier | Udon bruker `[UdonSynced(UdonSyncMode.Linear)]` og `Smooth` til å interpolere synkroniserte flyttall. CVR har ingen tilsvarende funksjon, så du må interpolere i skriptet ut fra tiden på klienten og den mottatte tilstanden. |
| VRChats samhandlingssystem (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | Bruk CCK-komponentene `CVRPointer` og `CVRInteractable` med vedvarende kall i UnityEvents. |
| Stasjoner | Bruk setekomponentene i CCK, siden CVR ikke har innebygde stasjoner. |
| Quest-kompatibilitet i VRChat | CVR leverer samme WASM-skript på alle plattformer, uten egne plattformvarianter. |
| Innlasting fra URL | CVR har foreløpig bare verdenstillatelsene for HTTP og mangler en HTTP-binding. Pakk derfor innholdet sammen med verdenen i stedet for å laste det ned. |
| `OnPlayerHeldItemPickupDrop` | CVR har ingen tilsvarende hendelse. |

## CVR-funksjoner uten motstykke i Udon [#things-cvr-has-that-udon-doesnt]

| Funksjon | Bruksområde |
| --- | --- |
| `FileStorage` | Varig lagring av data per verden. |
| Bred støtte for C# | Generiske typer og metoder, LINQ, asynkron kjøring og full støtte for try/catch. |
| Hendelser med mer presis kjørerekkefølge | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` lar skriptet kjøre kode etter alle systemene i Unity og CVR. |
| `BufferWriter` / `BufferReader` | Pakking av nettverksmeldinger i et kompakt binærformat. |
| API-et `WorldPermissions` | Forespørsler om spillerens godkjenning av tilgang til identitet, HTTP eller en bestemt lagringskvote. |
| `CVRInput` med skrivetilgang (bare verdensskript) | Styring av den lokale spillerens inndata fra kode. |
| Én VM per rotobjekt | Hundrevis av skriptkomponenter kan samarbeide og dele tilstand i en verden uten ressursbruken som følger med en egen VM per komponent. |
| Serialisering med kildekodegenerator | Mer kompakt enn den refleksjonsbaserte synkroniseringen i Udon. |

## Muligheten for et oversettelseslag [#is-a-translation-layer-feasible]

Kjøremiljøene er så forskjellige at en direkte kodeoversetter fra UdonSharp til WASM er lite praktisk. WASM har ingen direkte erstatning for Udons eierskap per GameObject. Hvilken løsning som passer, avhenger av hvordan du vil fordele styringsretten. Den kan ligge hos spilleren med lavest nettverks-ID eller hos spilleren som satte ut proppen, eller fordeles mellom klientene.

For hvert felt med `[UdonSynced]` må du avgjøre hvor ofte skriptet skal kringkaste, om det skal sende differanser eller øyeblikksbilder, og hvordan spillere som blir med senere, skal få riktig tilstand. En kodeoversetter kan ikke utlede disse valgene. Udon-kode bruker heller ikke generiske typer og metoder, LINQ eller try/catch, fordi Udon mangler støtte for dem. Derfor kan WASM-kode som bruker disse funksjonene, slutte å virke hvis du porterer den til Udon.

Bruk denne siden og eksemplene som oppslagsverk når du porterer for hånd. [Eksemplene](/wasm/examples/) viser kjente mønstre fra Udon, blant annet klikketellere, turbaserte spill, nettverkssynkronisert tilstand og fillagring. [Skriptvalidatoren](validator.mdx) finner vanlige porteringsfeil, som feil tilgang til egenskaper (`player.displayName` i stedet for `player.GetUsername()`), kall som gjelder eierskap, og bruk av typer uten binding.

## Relatert dokumentasjon [#related]

[Arkitektur](architecture.md) beskriver oppbygningen av WASM-kjøremiljøet, mens [Tillatelser og tilgangskontroll](permissions.md) forklarer hvordan lenkerne er delt opp, og hvordan de kontrollerer eierskap og tilgangsområde. [Hendelser](events.md) har den fullstendige hendelsesoversikten med signaturer, og [Nettverk](networking.md) viser hvordan skript sender og mottar meldinger. [Eksempler](/wasm/examples/) har løsninger for vanlige spillmekanikker som er klare til å prøve, og [API-er som ikke er tilgjengelige](api/not-exposed.md) viser hva sandkassen i CVR blokkerer.
