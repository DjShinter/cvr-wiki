---
title: Fra UdonSharp til CVR WASM
description: "Oppslagsverk for deg som lager innhold i VRChat og vil portere skript til CVR WASM. Se hva som tilsvarer basisklasser, hendelser, nettverk, eierskap og inndata i UdonSharp."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Hvis du kommer fra VRChat, kan du ta med deg det meste av det du kan om UdonSharp. UdonSharp kompilerer et begrenset utvalg av C# til VRChats Udon-bytekode. CVR WASM kompilerer et større utvalg av C# til WebAssembly med NativeAOT og kjører koden i Wasmtime. I begge lager du en underklasse av en basisklasse for skriptkomponenter. Du får et API på linje med `Player`, hendelser for spillere, rekvisitter og verdener, og meldinger over nettverket.

To forskjeller får særlig betydning når du porterer. Udon synkroniserer felt for deg, mens du i WASM må sende meldinger selv for hver del av tilstanden du vil dele. WASM støtter også generiske typer og metoder, LINQ, arv, try/catch og binær serialisering, som Udon mangler. Bruk tabellene under til å portere én del av skriptet om gangen.

Sammenligningen bygger på UdonSharp (https://github.com/vrchat-community/UdonSharp) og stubklassene i `CVR` og `WasmScripting` (`Assembly-CSharp.dll`), som følger med WASM-pakken i CCK.

## Arkitektur i grove trekk

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basisklasse | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (må være `partial`) |
| Kjøremiljø | Udon VM (egen stakkbasert virtuell maskin) | Wasmtime 34 med epokeavbrudd |
| Språkstøtte | Et delsett av C# uten generiske typer og metoder, LINQ eller try/catch. Delegater støttes stort sett ikke. | Full C#-støtte via NativeAOT (generiske typer og metoder, LINQ, try/catch og asynkron kjøring på én tråd) |
| Resultat av kompileringen | Udon-assembly lagret i en `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Skript per objekt | Én `UdonSharpBehaviour` per komponent | Én VM per innholdsrot (avatar, rekvisitt eller verden), som flere skriptkomponenter deler |
| Refleksjon | Etterlignes med stubber fra kompilatoren | Av som standard (`<IlcDisableReflection>true</IlcDisableReflection>`). Kan slås på per prosjekt. |
| Tråder | Én tråd | Én tråd (WASM-tråder er slått av) |

Du finner mer om CVR i [Arkitektur](architecture.md), [Livssyklusen til skript](runtime-lifecycle.md) og [Skriv et WASM-skript](authoring.md).

## Tilsvarende basisklasse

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

Det er fort gjort å glemme `partial`. Underklasser av `WasmBehaviour` trenger det fordi kildekodegeneratoren lager en ekstra del av klassen med serialiseringskoden (se [Skriv et WASM-skript](authoring.md#create-a-behaviour)).

## Begreper

| Begrep | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokal spiller | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Andre spillere | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Spillerens visningsnavn | `player.displayName` | `player.GetUsername()` |
| Varig bruker-ID | `player.userId` (utfaset i det offentlige API-et, kan endres fra økt til økt) | `player.GetUserId()` krever verdenstillatelsen `AccessUserIdentity` |
| Nettverks-ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Verden eller scene | `VRC.SDKBase.Utilities.IsValid(...)` | Fra et verdensskript har scenen alltid tilgangsområdet «Self». Lesemetodene for verdenen ligger på `CVR.World`. |
| Er du eier? | `Networking.IsOwner(gameObject)` eller `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | CVR har ikke eierskap per GameObject. I en verden velger hver klient selv samme spiller med autoritet, den med lavest nettverks-ID (se [Mønstre for autoritet](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i gjeldende spillbygg. I en rekvisitt bruker du `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (spilleren som satte den ut). |
| Overfør eierskap | `Networking.SetOwner(player, gameObject)` | Det finnes ingen innebygd funksjon for dette. Når autoriteten følger laveste nettverks-ID, skjer overføringen automatisk i `OnPlayerLeft` når spilleren med autoritet forlater instansen. |
| Skriv til loggen | `Debug.Log(...)` | `Debug.Log(...)` (bundet manuelt av `WasmScripting.Bindings.Manual.DebugLinks`) |

Du finner hele spiller-API-et under [Player i CVRs vertsfunksjoner](api/cvr-bindings.md#player). [Tillatelser og tilgangskontroll](permissions.md) beskriver reglene for eierskap og tilgangsområde.

## Tilbakekall for hendelser

| UdonSharp-hendelse | Tilsvarende i CVR WASM | Merknader |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Samme navn | WASM tilbyr også `PostUpdate`, `PostLateUpdate` og `PostFixedUpdate` for kode som skal kjøre etter systemene i Unity og CVR (se [Kjørerekkefølge](events.md#execution-order)). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Samme navn | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Parametertypen er forskjellig. |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Legg merke til endelsen `-ed`. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | I CVR får du bare ett argument, så du får ikke vite hvilken trigger det gjelder. Bruk Unitys `OnTriggerEnter(Collider)` hvis du vil håndtere hendelsen per trigger (se [Spillerhendelser](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Samme | Fysikkhendelse i Unity som virker på samme måte. |
| `OnCollisionEnter(Collision)` | Samme | |
| `OnPickup`, `OnDrop` (VRCPickup) | Ingen direkte tilsvarende hendelse | I CVR kobler du opp samhandlingen med `CVRPointer` eller `CVRInteractable` og vedvarende kall i UnityEvents. |
| `OnPreSerialization`, `OnDeserialization` | Ingen tilsvarende hendelse | Udon synkroniserer automatisk. I CVR må du selv bruke `Networking.SendMessage` og `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` finnes, men `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i gjeldende spillbygg. Gi autoriteten til spilleren med lavest nettverks-ID og overfør den i `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | Med `CVRInput` kan du lese `CVRInput.GetButtonDown(CVRButton.Jump)` i `Update` eller abonnere på `OnInputReady`. |
| `OnAvatarEyeHeightChanged` | Ingen direkte tilsvarende hendelse | Les `LocalPlayer.PlayerObject.GetCurrentHeight()` og regn ut differansen selv. |
| `OnStationEntered(VRCPlayerApi)` | Ingen direkte tilsvarende hendelse | CVR bruker egne stol- og setekomponenter og har ikke et innebygd API for stasjoner. |
| `VRCPlayerApi.IsUserInVR()` | Ingen direkte binding. `LocalPlayer.GetPlaySpaceOffset()` kan gi en pekepinn. `PlayerSetup.GetPlayerPlaySpaceOffset` returnerer `Vector3.zero` når `isUsingVr == false`, så verdien er alltid null i skrivebordsmodus og ulik null når en VR-spiller har flyttet seg i spilleområdet. For en VR-spiller som står helt i ro i selve sporingssenteret, blir verdien også null. |

Du finner hele oversikten over CVR-hendelser i [Hendelser](events.md).

## Nettverk

De største forskjellene finner du i nettverkskoden.

### Nettverkssynkronisert tilstand i Udon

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

Udon tar seg av nettverksformatet, tidspunktet for serialisering og synkroniseringen for spillere som kommer inn senere. I CVR skriver du den delen selv.

### Nettverkssynkronisert tilstand i CVR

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

Du utformer meldingsprotokollen, velger SendType og sjekker at avsenderen har autoritet. CVR-teamet har valgt denne løsningen for å gjøre båndbreddebruken forutsigbar og la deg styre hva som sendes. Til gjengjeld må du skrive mer kode. [Eksemplet Nettverkssynkronisert teller](examples/06-networked-counter.md) viser en fullstendig løsning. [BufferReader og BufferWriter](api/buffer-reader-writer.md) forklarer hvordan du pakker data. I [Nettverk](networking.md) finner du budsjettene og reglene for når meldinger forkastes.

### Eierskapsmodell

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Hva eierskapet gjelder | Per `GameObject` | CVR har ingen innebygd ordning. Skriptet velger én spiller med autoritet for hele instansen. |
| Ta over eierskap | `Networking.SetOwner(player, gameObject)` | Du kan ikke ta det over. Spilleren med lavest nettverks-ID har autoritet. |
| Gi fra seg eierskap | Skjer automatisk ved frakobling | Skjer automatisk ved frakobling. Spilleren med nest lavest nettverks-ID tar over i `OnPlayerLeft`. |
| Slå opp eier | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Egne hjelpefunksjoner `GetAuthority()` / `IsAuthority()` som bruker `Player.GetAllPlayers()`. |
| Hendelse ved overføring | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`. Send inn spilleren som forlater instansen, slik at spilleren utelates fra valget. |

CVR har en instanseier, men skript-API-et kan ikke slå den opp i gjeldende spillbygg. `Networking.GetInstanceOwner()` er en plassholder som ikke returnerer noen faktisk spiller, og `OnInstanceOwnerChange` utløses bare ved eierskifte. Derfor kan du ikke bruke dem til å avgjøre hvem som har autoritet. [Mønstre for autoritet](networking.md#authority-patterns) beskriver hjelpefunksjonen som velger spilleren med lavest nettverks-ID. Nettverks-ID-ene er like på alle klienter. Rekkefølgen fra `Player.GetAllPlayers()` kan variere, så fordel aldri roller etter plass i lista.

For å finne ut om rekvisitten er din, sjekker du `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Hvis vilkåret er oppfylt, satte du den ut selv. Avatarskript får eierkonteksten `None` i gjeldende klient (se [Tillatelser og tilgangskontroll](permissions.md)).

### Egendefinerte hendelser mellom klienter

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

For å sende bare til spilleren med autoritet henter du spilleren fra hjelpefunksjonen `GetAuthority()` og sender inn `new short[] { owner.GetNetworkId() }` som `playerIds`.

## Inndata

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (virker i U#, men VRC begrenser bruken) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRCs inndatahendelser (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Les `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` og lignende fra `Update`. |
| Sett inndata med `UdonInputEventArgs.floatValue` | Skriv med `CVRInput.SetMovement(...)`. Dette virker bare fra verdensskript. |

[Inndata i CVR](api/cvr-input.md) forklarer hvordan minnemodellen med dobbel bufring virker, og hvilke skript som kan skrive inndata.

## Lagring

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Varig lagring for en verden | Ingen innebygd støtte. En omvei er å bruke URL/VRCString via eksterne tjenester. | `WasmScripting.FileStorage` kan bare brukes fra verdener, med lagringskvote per verden og kryptering på disk. |
| Varig lagring per spiller | Ingen innebygd støtte | Samme som over. Del opp innholdet i lagringsfilen etter `Player.GetUserId()`. |
| Tilstand under økten | Felt med `[UdonSynced]` | `[WasmSerialized]` på private felt og `Networking.SendMessage` for synkronisering mellom klienter. |

Varig lagring i én verden er enklere i CVR. Se [Fillagring](file-storage.md) og eksemplene [Spill med passiv framdrift](examples/world/idle.md) og [Rollespill (én spiller)](examples/world/rpg.md).

## HTTP og ekstern inn- og utdata

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Webforespørsler | `VRCImageDownloader` / `VRCStringDownloader`, med begrensninger og bare for tillatte domener | Dette bygget har ingen vertsfunksjon for HTTP. Verdenstillatelsene `HttpApiAllowed` og `HttpAllowedDomains` lagres allerede. Se [Verdenstillatelser](world-permissions.md). |
| Last inn teksturer fra URL | `VRCImageDownloader.DownloadImage` | Støttes foreløpig ikke. Legg teksturene ved verdenen. |
| Rå sokler | Støttes ikke | Støttes ikke |

## Språkfunksjoner

| Funksjon | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generiske typer og metoder (`List<T>`, `Dictionary<K,V>`) | Delvis støtte for innebygde varianter. Egendefinerte varianter støttes ikke. | Full støtte (via NativeAOT). |
| LINQ | Støttes ikke | Full støtte |
| `try` / `catch` / `finally` | Begrenset støtte eller slått av | Full støtte. Unntak krysser WASM-grensen tilbake til verten. |
| `async` / `await` | Støttes ikke | Støttes i C#, men kjører på én tråd. Fortsettelsen skjer i samme kall. |
| Egne klasser (utenom skriptkomponenter) | Via `[System.Serializable]`, med egne regler. | Bruk `[WasmSerialized]` på klassen. Feltene serialiseres etter de vanlige reglene. |
| Grensesnitt | Støttes ikke | Støttes |
| Arv | Bare direkte underklasser av `UdonSharpBehaviour`, uten abstrakte mellomledd. | Valgfri arvekjede, også med abstrakte mellomledd. |
| `struct` | Delvis støtte | Full støtte, også for skrivebeskyttede strukturer og record-strukturer. |
| Delegater / `Action` / `Func` | Støttes ikke | Støttes |
| Unsafe-kode og pekere | Støttes ikke | Støttes ikke. WASM blokkerer dette og har heller ingen rå pekere. |
| Refleksjon | Etterlignes bare for `GetProgramVariable` / `SendCustomEvent`. | Av som standard (`IlcDisableReflection=true`). Kan slås på per prosjekt. |
| `Span<T>` / `ReadOnlySpan<T>` | Støttes ikke | Full støtte. Brukes i hele sandkassen. |

Støter du på en begrensning i UdonSharp, virker den vanlige C#-løsningen som regel i WASM. Det motsatte skjer sjeldnere.

## Attributter

| UdonSharp-attributt | Tilsvarende i CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Ingen tilsvarende attributter. Send nettverksmeldinger selv. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Ikke aktuelt |
| `[FieldChangeCallback("PropertyName")]` | Legg feltet bak en egenskap, og skriv koden som skal kjøres ved endring, i egenskapens setter. |
| `[RecursiveMethod]` | WASM støtter vanlig rekursjon, så attributtet trengs ikke. |
| `[SerializeField]` | Virker som i Unity. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Støttes, men fjernes fra WASM-modulen med mindre du legger til `UNITY_EDITOR_ATTRIBUTES` som betinget kompileringssymbol i prosjektet. Se [Tilgjengelige attributter](api/available-attributes.md). |
| `[ExternallyVisible]` | Kreves på metoder som verten kaller ved navn, for eksempel vedvarende lyttere i UnityEvent (Button.onClick og lignende), `CVRInteractable` og animasjonshendelser. Uten attributtet gjør kallet ingenting og gir ingen feilmelding. Livssyklushendelser (`Start`, `Update`, ...) og spillhendelser (`OnPlayerJoined`, `OnPlayerLeft`, ...) finnes med oppslag på navn fra enumene og trenger det ikke. Se [Omkobling av Unity-hendelser](unity-events-rewiring.md#externallyvisible-is-required). |

## Vanlige mønstre ved portering

### Teller med manuell synkronisering

I Udon gjør du det slik.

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

I CVR har spilleren med lavest nettverks-ID autoritet.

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

[Eksemplet Nettverkssynkronisert teller](examples/06-networked-counter.md) viser hele CVR-versjonen, slik at du kan sammenligne dem.

### Poengtavle med spillerliste

Slik henter du spillerlisten i Udon.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

Slik gjør du det i CVR.

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` virker i verdener, rekvisitter og avatarer. Hvis du beholder en spillerliste, kan du holde den oppdatert med spillhendelsene `OnPlayerJoined` og `OnPlayerLeft` og slippe å hente hele lista på nytt med jevne mellomrom.

### Stasjon eller stol

Udon har innebygde stasjoner (`VRCStation`). I CVR bruker du stol- og setekomponentene fra CCK (`CVRSeat`) og kobler dem til en `WasmBehaviour` med UnityEvents. Selve setekomponenten håndterer det å sette seg. WASM-skriptet ditt lytter bare etter UnityEvent-hendelsen.

## Funksjoner som krever tilpasning ved portering

| Funksjon i Udon | Hvordan det virker i CVR |
| --- | --- |
| Utjevning ved synkronisering | `[UdonSynced(UdonSyncMode.Linear)]` og `Smooth` interpolerer synkroniserte flyttall i Udon. I CVR må du interpolere selv ut fra tiden på klienten og tilstanden du har mottatt. |
| VRChats samhandlingslag (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR bruker CCK-komponentene `CVRPointer` og `CVRInteractable`, koblet opp med vedvarende kall i UnityEvents. |
| Stasjoner | CVR har ingen innebygde stasjoner. Bruk setekomponentene i CCK. |
| VRChats Quest-kompatibilitet | Det samme WASM-skriptet leveres på alle plattformer, uten egne plattformvarianter. |
| Innlasting fra URL | CVR har foreløpig bare verdenstillatelsene for HTTP. Legg innholdet ved verdenen inntil det kommer en HTTP-binding. |
| `OnPlayerHeldItemPickupDrop` | Ingen tilsvarende hendelse. |

## Funksjoner i CVR som Udon mangler

| Funksjon | Hva du kan bruke den til |
| --- | --- |
| `FileStorage` | Lagre data varig per verden. |
| Bred C#-støtte | Bruke generiske typer og metoder, LINQ, async og full try/catch. |
| Hendelser med mer presis timing | Kjøre kode etter alle systemene i Unity og CVR med `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`. |
| `BufferWriter` / `BufferReader` | Pakke nettverksmeldinger i et kompakt binærformat. |
| API-et `WorldPermissions` | Be brukeren om tilgang til identitet, HTTP eller en bestemt lagringskvote. |
| `CVRInput` med skrivetilgang (bare verdensskript) | Styre den lokale spillerens inndata fra kode. |
| Én VM per innholdsrot | La hundrevis av skriptkomponenter i en verden samarbeide og dele tilstand uten kostnaden ved en egen VM per komponent. |
| Serialisering via kildekodegenerator | Mer kompakt enn Udons refleksjonsbaserte synkronisering. |

## Er et oversettelseslag mulig?

En direkte kodeoversetter fra UdonSharp til WASM er lite praktisk fordi kjøremiljøene fungerer så forskjellig. WASM har ingen direkte erstatning for Udons eierskap per GameObject. Hva du bør bruke, avhenger av om du vil gi autoritet til én spiller (den med lavest nettverks-ID), til spilleren som satte ut en rekvisitt, eller fordele autoriteten mellom klientene. For hvert felt med `[UdonSynced]` må du avgjøre hvor ofte du skal kringkaste, om du skal sende differanser eller øyeblikksbilder, og hvordan du tar imot spillere som kommer inn senere. En kodeoversetter kan ikke gjette seg til disse valgene. Udon-koden bruker heller aldri generiske typer og metoder, LINQ eller try/catch, siden Udon ikke støtter dem. Kode som bruker dem, kan derfor slutte å virke hvis du porterer den motsatt vei.

Porter for hånd med denne siden og eksemplene som oppslagsverk. [Eksemplene](/wasm/examples/) viser mønstre du kjenner fra Udon, som klikketellere, turbaserte spill, nettverkssynkronisert tilstand og fillagring. [Skriptvalidatoren](validator.mdx) fanger opp vanlige feil ved portering fra UdonSharp, blant annet tilgang til egenskaper (`player.displayName` i stedet for `player.GetUsername()`), kall som gjelder eierskap, og typer uten binding.

## Se også

[Arkitektur](architecture.md) forklarer hvordan WASM-kjøremiljøet er satt sammen. [Tillatelser og tilgangskontroll](permissions.md) beskriver skillet mellom lenkerne og hvordan eier og tilgangsområde sjekkes. [Hendelser](events.md) viser alle hendelsene med signaturer, og [Nettverk](networking.md) viser hvordan du sender og mottar meldinger. I [Eksempler](/wasm/examples/) finner du oppsett du kan prøve for vanlige spillmekanikker, og [API-er som ikke er tilgjengelige](api/not-exposed.md) viser hva sandkassen i CVR sperrer for.
