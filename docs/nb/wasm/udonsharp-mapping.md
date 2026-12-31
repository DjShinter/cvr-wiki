---
title: Portering fra UdonSharp til CVR WASM
description: "Oppslagsverk for VRChat-skapere som porterer skript, med en sammenligning av basisklasser, hendelser, nettverk, eierskap og inndata i UdonSharp og CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

Hvis du har erfaring med UdonSharp fra VRChat, kan du ta med deg mye av den kunnskapen til ChilloutVR. UdonSharp kompilerer et begrenset delsett av C# til VRChats Udon-bytekode. Ved skripting med CVR WASM kompileres nesten hele C#-språket til WebAssembly, og spillet kjører koden i en sandkasse med en tidsgrense per kall. I begge tilfeller skriver du en underklasse av en grunnleggende skriptkomponent og får et API som ligner på `Player`, hendelser for spillere, propper og verdener samt nettverksmeldinger.

Det er to vesentlige forskjeller. Udon synkroniserer feltene for deg, mens WASM krever at du sender egne meldinger for all delt tilstand. WASM støtter også generiske typer og metoder, LINQ, arv, try/catch og binær serialisering, som Udon mangler støtte for. I tabellene finner du tilsvarende løsninger slik at du kan portere én del av skriptet om gangen.

Sammenligningen bygger på UdonSharp (https://github.com/vrchat-community/UdonSharp) og, for CVR, klassene i `CVR` og `WasmScripting` som skriptene kompileres mot. Disse følger med WASM-modulen i CCK.

## Arkitekturoversikt [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basisklasse | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (må være `partial`) |
| Kjøremiljø | Udons egen stakkbaserte VM | WebAssembly i en sandkasse med tidsgrense per kall (se [Grenser](limits.md#compute-budget)) |
| Delsett av språket | Et delsett av C# uten generiske typer og metoder, LINQ og try/catch, og stort sett uten delegater | Nesten hele C#-språket kompilert på forhånd (generiske typer og metoder, LINQ, try/catch, asynkron kjøring på én tråd) |
| Kompileringsresultat | En Udon-assembly som lagres i en `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Antall skript per objekt | Én `UdonSharpBehaviour` per komponent | Én skriptmodul per verden, prop eller avatar, som alle skriptkomponentene deler med ett felles tidsbudsjett og én nettverkskanal |
| Refleksjon | Kompilatoren genererer stubber som etterligner refleksjon | Deaktivert som standard. Aktiver `enableReflection` på `CCKWasmProjectDescriptor` hvis du kan akseptere en større modul |
| Tråder | Én tråd | Én tråd, ingen arbeidertråder |

[Arkitektur](architecture.md), [Livssyklusen til skript](runtime-lifecycle.md) og [Skriv et WASM-skript](authoring.md) beskriver hvert av disse punktene nærmere for CVR.

## Tilsvarende basisklasser [#base-class-mapping]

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

Det er lett å glemme `partial`. Alle underklasser av `WasmBehaviour` trenger dette nøkkelordet fordi CCK genererer den andre delen av klassen, som gjenoppretter verdiene fra Inspector og formidler hendelser (se [Skriv et WASM-skript](authoring.md#create-a-behaviour)).

## Begreper [#concepts]

| Begrep | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokal spiller | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Spillere på andre klienter | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Spillerens visningsnavn | `player.displayName` | `player.GetUsername()` |
| Varig bruker-ID | `player.userId` (utfaset i det offentlige API-et, kan variere mellom økter) | `player.GetUserId()` krever verdenstillatelsen `AccessUserIdentity` |
| Nettverks-ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Ødelagte objekter | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` eller `obj.IsDestroyed()`. Verdensskript kan endre alt i verdenens egen scene. |
| Kontroll av eierskap | `Networking.IsOwner(gameObject)` eller `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Ingen ordning for eierskap per GameObject. I en verden velger hver klient på egen hånd samme spiller til å ha styringsrett, nemlig spilleren med lavest nettverks-ID (se [Mønstre for styringsrett](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i gjeldende spillbuild. For propper viser `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` om den lokale spilleren satte ut proppen. |
| Overføring av eierskap | `Networking.SetOwner(player, gameObject)` | Ingen innebygd tilsvarende funksjon. Når spilleren med lavest nettverks-ID har styringsrett, skjer overføringen automatisk i `OnPlayerLeft` idet spilleren med styringsrett forlater instansen. |
| Logging | `Debug.Log(...)` | `Debug.Log(...)` skriver til spillets `Player.log` (se [Kompileringsfeil og feilsøking](errors-and-debugging.md#where-the-log-is)) |

Hele spiller-API-et er beskrevet under [Player på siden om CVR-API-et](api/cvr-bindings.md#player), og reglene for eierskap og tilgangsområde står under [Tillatelser og tilgangskontroll](permissions.md).

## Callbacker for hendelser [#event-callbacks]

| UdonSharp-hendelse | Tilsvarende i CVR WASM | Merknader |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Samme navn | WASM har også `PostUpdate`, `PostLateUpdate` og `PostFixedUpdate` for kjøring etter systemene i Unity og CVR (se [Kjørerekkefølge](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Samme navn | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Parametertypen er forskjellig |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Merk endelsen `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR sender bare ett argument, så hendelsen angir ikke hvilken collider spilleren gikk inn i. Unitys `OnTriggerEnter(Collider)` utløses aldri for spillerens collidere. Legg hver utløsersone på et eget GameObject med et eget skript (se [Spillerhendelser](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Samme hendelse | Fysikkhendelse fra Unity med identisk virkemåte |
| `OnCollisionEnter(Collision)` | Samme hendelse | |
| `OnPickup`, `OnDrop` (VRCPickup) | Ingen direkte tilsvarende hendelse | Samhandling i CVR kobles opp via `CVRPointer` / `CVRInteractable` og vedvarende kall i UnityEvents |
| `OnPreSerialization`, `OnDeserialization` | Ingen tilsvarende hendelse | Udon synkroniserer automatisk, mens CVR krever egne meldinger via `Networking.SendMessage` / `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | CVR har `OnInstanceOwnerChange(CVR.Player)`, men `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i gjeldende spillbuild. Gi derfor spilleren med lavest nettverks-ID styringsrett, og overfør den i `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: les `CVRInput.GetButtonDown(CVRButton.Jump)` i `Update`, eller abonner på `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Ingen direkte tilsvarende hendelse | Les `LocalPlayer.PlayerObject.GetCurrentHeight()`, og beregn endringen selv |
| `OnStationEntered(VRCPlayerApi)` | Ingen direkte tilsvarende hendelse | CVR bruker stol- og setekomponenter og har ikke et innebygd API for stasjoner |
| `VRCPlayerApi.IsUserInVR()` | Ingen direkte tilsvarende funksjon. `LocalPlayer.GetPlaySpaceOffset()` kan gi en indikasjon: i skrivebordsmodus oppgir spillet alltid null som forskyvning, mens verdien blir ulik null når en VR-spiller beveger seg i spilleområdet. For en VR-spiller som står stille nøyaktig i sporingssenteret, er verdien også null. |

[Hendelser](events.md) inneholder hele hendelsesoversikten for CVR.

## Nettverk [#networking]

Nettverkskommunikasjon er området der de to systemene skiller seg mest fra hverandre.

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

Udon håndterer nettverksformatet, tidspunktet for serialisering og synkronisering for spillere som blir med senere. I CVR skriver du selv denne delen av koden.

### Nettverkssynkronisert tilstand i CVR [#networked-state-cvrs-approach]

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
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

Du utformer protokollen, velger SendType og kontrollerer at avsenderen har styringsrett. CVR-teamet ser på dette som en fordel fordi båndbreddebruken blir forutsigbar og ingenting oppdateres automatisk i bakgrunnen, men det krever mer standardkode. [Eksemplet med en nettverkssynkronisert teller](examples/06-networked-counter.md) viser en fullstendig løsning, [BufferReader og BufferWriter](api/buffer-reader-writer.md) forklarer pakkingen av data, og [Nettverk](networking.md) beskriver budsjettene og reglene for forkasting av meldinger.

### Eierskapsmodell [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Omfang | Per `GameObject` | Ingen innebygd ordning. Skriptet velger én spiller med styringsrett for hele instansen |
| Overta eierskap | `Networking.SetOwner(player, gameObject)` | Ikke mulig. Spilleren med lavest nettverks-ID har styringsrett |
| Gi fra seg eierskap | Automatisk ved frakobling | Automatisk ved frakobling. Spilleren med nest lavest nettverks-ID overtar i `OnPlayerLeft` |
| Oppslag | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Egne hjelpemetoder `GetAuthority()` / `IsAuthority()` som bruker `Player.GetAllPlayers()` |
| Hendelse ved overføring | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, der spilleren som forlater instansen, sendes inn som den som skal utelates |

En CVR-instans har en instanseier, men i gjeldende spillbuild kan skript-API-et ikke finne ut hvem det er. `Networking.GetInstanceOwner()` er en plassholder som ikke returnerer noen faktisk spiller, og `OnInstanceOwnerChange` utløses bare ved endring. Ingen av dem kan derfor brukes til å avgjøre hvem som har styringsrett. [Mønstre for styringsrett](networking.md#authority-patterns) forklarer hjelpemetoden som erstatter dem ved å bruke laveste nettverks-ID. Nettverks-ID-ene er de samme på alle klienter, men rekkefølgen i `Player.GetAllPlayers()` varierer, så tildel aldri roller ut fra plasseringen i listen.

For propper bruker du `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` for å sjekke om det er din prop, altså om du satte den ut. I gjeldende klient får avatarskript eierkonteksten `None` (se [Tillatelser og tilgangskontroll](permissions.md)).

### Egendefinerte hendelser mellom klienter [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Hvis meldingen bare skal sendes til spilleren med styringsrett, hent spilleren fra hjelpemetoden `GetAuthority()` og send inn `new short[] { owner.GetNetworkId() }` som `playerIds`.

## Inndata [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (kjører i U#, selv om VRC begrenser funksjonen) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`, sammenlignet med `WasButtonDown` for å oppdage et trykk (`WasPressedThisFrame` utløses også når knappen slippes, i gjeldende CCK-modul) |
| VRCs inndatahendelser (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Les `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` osv. fra `Update` |
| Inndata angitt via `UdonInputEventArgs.floatValue` | Skriv med `CVRInput.SetMovement(...)`. Dette har bare virkning fra verdensskript |

[CVR-inndata](api/cvr-input.md) forklarer når inndataverdiene oppdateres, og hvilke skript som kan skrive til dem.

## Lagring [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Varig lagring i verdenen | Ingen innebygd funksjon. URL/VRCString brukes som omvei via eksterne tjenester | `WasmScripting.FileStorage`: bare verdensskript, etter at spilleren har gitt tillatelse og innenfor lagringskvoten spilleren velger |
| Varig lagring per spiller | Ingen innebygd funksjon | Inngår i løsningen ovenfor. Filene ligger på spillerens egen datamaskin, slik at hvert sett med lagrede data allerede er knyttet til én spiller |
| Tilstand under økten | Felt med `[UdonSynced]` | Vanlige felt som hver klient beholder lokalt, med `Networking.SendMessage` for å dele tilstanden |

CVRs fillagring er en fordel når data skal bevares innenfor én verden. Se [Fillagring](file-storage.md) og eksemplene [Spill med passiv framdrift](examples/world/idle.md) og [Rollespill](examples/world/rpg.md).

## HTTP og eksterne inn- og utdata [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Nettforespørsler | `VRCImageDownloader` / `VRCStringDownloader`, med begrensninger og domenekontroll | Intet HTTP-API for skript i gjeldende spillbuild. Verdenstillatelsene `HttpApiAllowed` og `HttpAllowedDomains` finnes, men lagres bare. Se [Verdenstillatelser](world-permissions.md). |
| Innlasting av teksturer fra URL | `VRCImageDownloader.DownloadImage` | Foreløpig ikke mulig. Legg teksturene ved verdenen |
| Rå sockets | Ikke mulig | Ikke mulig |

## Språkfunksjoner [#language-features]

| Funksjon | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generiske typer og metoder (`List<T>`, `Dictionary<K,V>`) | Delvis støtte, bare innebygde, ingen egendefinerte generiske typer eller metoder | Full støtte (via NativeAOT) |
| LINQ | Uten støtte | Full støtte |
| `try` / `catch` / `finally` | Begrenset / deaktivert | Full støtte. Fang `Exception` og les `e.GetBaseException()`, fordi spillfeil og Debug-builds endrer unntakstypen (se [Unntak i skriptet](errors-and-debugging.md#exceptions-in-your-script)) |
| `async` / `await` | Uten støtte | Kompilerer, men alt kjører på én tråd, så arbeidet skjer ikke parallelt |
| Egendefinerte klasser (utenom skriptkomponenter) | Via `[System.Serializable]`, med bestemte regler | Merk klassen eller strukturen med `[System.Serializable]` og `partial`. Hvert felt må kunne serialiseres, ellers utelates hele typen (se [Serialisering](serialization.md#your-own-classes-and-structs)). En klasse med `[WasmSerialized]` kan også bygges, men da verken viser eller lagrer Unity feltet. |
| Grensesnitt | Uten støtte | Støttes |
| Arv | Bare direkte underklasser av `UdonSharpBehaviour` (ingen abstrakte mellomledd) | Vilkårlig arvekjede, også med abstrakte mellomledd |
| `struct` | Delvis støtte | Full støtte, også for skrivebeskyttede strukturer og record-strukturer |
| Delegater / `Action` / `Func` | Uten støtte | Støttes |
| Unsafe-kode og pekere | Uten støtte | Tillatt. Pekerne peker inn i skriptets eget minne |
| Refleksjon | Etterlignes bare for `GetProgramVariable` / `SendCustomEvent` | Deaktivert som standard. `enableReflection` på `CCKWasmProjectDescriptor` aktiverer refleksjon |
| `Span<T>` / `ReadOnlySpan<T>` | Uten støtte | Full støtte. Nettverksmeldinger og filinnhold mottas som utsnitt |

Som tommelfingerregel fungerer vanlig C#-kode i WASM hvis du støter på en begrensning i UdonSharp. Det motsatte er sjeldnere.

## Attributter [#attributes]

| UdonSharp-attributt | Tilsvarende i CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Ingen tilsvarende attributter. Send egne nettverksmeldinger |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Ikke relevant |
| `[FieldChangeCallback("PropertyName")]` | Skriv en egenskap som kapsler inn feltet, og la egenskapens setter utføre de nødvendige sideeffektene |
| `[RecursiveMethod]` | Ikke nødvendig, siden WASM støtter vanlig rekursjon |
| `[SerializeField]` | Fungerer som i Unity. Det private feltet vises i Inspector, og verdien når frem til skriptet |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Støttes, men fjernes fra WASM-modulen med mindre du legger til `UNITY_EDITOR_ATTRIBUTES` som betinget kompileringssymbol i prosjektet. Se [Tilgjengelige attributter](api/available-attributes.md). |
| `[ExternallyVisible]` | Påkrevd for metoder spillet kaller ved navn fra lagrede UnityEvent-lyttere (Button.onClick osv.) eller Method Call-handlinger i `CVRInteractable`. Bruk en offentlig metode uten argument eller med ett argument av typen `int`, `float`, `string`, `bool` eller `Object`. Uten attributtet har kallet ingen virkning og gir ingen feilmelding. Animasjonshendelser kan ikke kalle skriptet direkte, fordi spillet fjerner alle animasjonshendelser bortsett fra en kort innebygd liste. Gi hendelsen navnet `CustomTrigger`, og legg en `CVRInteractable` på samme objekt som Animator, med en On Custom Trigger-handling som utfører en Method Call. Spillet finner livssyklushendelser (`Start`, `Update`, ...) og spillhendelser (`OnPlayerJoined`, `OnPlayerLeft`, ...) ved navn, så de trenger ikke attributtet. Se [Skriptkall fra Unity-hendelser](unity-events-rewiring.md#externallyvisible-is-required). |

## Vanlige porteringsmønstre [#common-porting-patterns]

### Teller med manuell synkronisering [#manual-sync-counter]

I Udon:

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

I CVR (én spiller med styringsrett, den med lavest nettverks-ID):

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

[Eksemplet med en nettverkssynkronisert teller](examples/06-networked-counter.md) forklarer mønsteret for styringsrett trinn for trinn.

### Poengtavle med spillerliste [#player-list-scoreboard]

I Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

I CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` fungerer i verdener, propper og avatarer. Hvis skriptet beholder listen, oppdater den ved hjelp av spillhendelsene `OnPlayerJoined` / `OnPlayerLeft` slik at du slipper å hente den på nytt med jevne mellomrom.

### Stasjoner og seter [#station--chair]

Udon har innebygde stasjoner (`VRCStation`), som CVR mangler. Bruk de egne stol- og setekomponentene i CVR (`CVRSeat` fra CCK), og koble dem til en `WasmBehaviour` med UnityEvents. Setekomponenten håndterer at spilleren setter seg, mens WASM-skriptet bare lytter etter UnityEvent-hendelsen.

## Funksjoner som krever tilpasning ved portering [#things-that-dont-port-cleanly]

| Funksjon i Udon | Løsning i CVR |
| --- | --- |
| Utjevning av synkroniserte verdier i Udon | `[UdonSynced(UdonSyncMode.Linear)]` og `Smooth` interpolerer synkroniserte flyttall. CVR har ingen tilsvarende funksjon, så interpoler selv ut fra tiden på klienten og den mottatte tilstanden. |
| VRChats samhandlingssystem (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR bruker CCK-komponentene `CVRPointer` / `CVRInteractable` med vedvarende kall i UnityEvents. |
| Stasjoner | CVR har ingen innebygd funksjon. Bruk setekomponentene i CCK. |
| Quest-kompatibilitet i VRChat | Samme WASM-skript leveres på alle plattformer, uten egne plattformvarianter. |
| Innlasting fra URL | CVR har foreløpig ikke noe HTTP-API for skript, bare verdenstillatelsene for HTTP. Endre derfor skriptet slik at innholdet følger med verdenen istedenfor å lastes ned. |
| `OnPlayerHeldItemPickupDrop` | Ingen tilsvarende hendelse. |

## CVR-funksjoner uten motstykke i Udon [#things-cvr-has-that-udon-doesnt]

| Funksjon | Bruksområde |
| --- | --- |
| `FileStorage` | Varig lagring av data per verden. |
| Bred støtte for C# | Generiske typer og metoder, LINQ, asynkron kjøring og full støtte for try/catch. |
| Hendelser med presis kjørerekkefølge | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` kjører etter alle systemene i Unity og CVR. |
| `BufferWriter` / `BufferReader` | Pakking av nettverksmeldinger i et kompakt binærformat. |
| API-et `WorldPermissions` | Funksjoner som spilleren godkjenner per verden: faktiske bruker-ID-er, fillagring og lagringskvote. |
| `CVRInput` med skrivetilgang (bare verdensskript) | Styring av den lokale spillerens inndata fra kode. |
| Én skriptmodul per innholdsenhet (felles for alle komponenter) | Skriptkomponentene i en verden kan dele tilstand direkte uten et eget program per komponent. |
| Inspector-verdier lagret under bygging | Feltverdiene fra Inspector når frem til skriptet uten refleksjon. |

## Muligheten for et oversettelseslag [#is-a-translation-layer-feasible]

En direkte kodeoversetter fra UdonSharp til WASM er lite praktisk, fordi kjøremiljøene er grunnleggende forskjellige. Udons eierskap per GameObject har ingen direkte erstatning i WASM. Hvilken løsning som passer, avhenger av om du ønsker at én spiller skal ha styringsrett (den med lavest nettverks-ID), at spilleren som satte ut proppen skal styre den, eller at klientene skal dele styringsretten seg imellom. For hvert felt med `[UdonSynced]` må du ta valg som en oversetter ikke kan utlede, som hvor ofte meldinger kringkastes, om de inneholder differanser eller øyeblikksbilder, og hvordan spillere som blir med senere, får oppdatert tilstand. Udon-kode bruker heller ikke generiske typer og metoder, LINQ eller try/catch, fordi Udon har deaktivert dem. Portering i motsatt retning kan derfor føre til at koden slutter å virke.

Portering for hånd er derimot gjennomførbart med denne siden og eksemplene som veiledning. [Eksemplene](/wasm/examples/) viser kjente mønstre fra Udon, som klikketellere, turbaserte spill, nettverkssynkronisert tilstand og fillagring. [Skriptvalidatoren](validator.mdx) finner de vanligste feilene ved portering fra UdonSharp: tilgang til egenskaper (`player.displayName` i stedet for `player.GetUsername()`), kall som gjelder eierskap, og typer uten binding.

## Relatert dokumentasjon [#related]

[Arkitektur](architecture.md) beskriver hvordan WASM-kjøremiljøet er satt sammen, og [Tillatelser og tilgangskontroll](permissions.md) forklarer hva skript i verdener, propper og avatarer kan kalle og få tilgang til. [Hendelser](events.md) har den fullstendige hendelsesoversikten med signaturer, og [Nettverk](networking.md) beskriver sending og mottak av meldinger. [Eksempler](/wasm/examples/) har mønstre for vanlige spillmekanikker som du kan prøve med en gang, og [API-er som ikke er tilgjengelige](api/not-exposed.md) viser hva sandkassen i CVR blokkerer.
