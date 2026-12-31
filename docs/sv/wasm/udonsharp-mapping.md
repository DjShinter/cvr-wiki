---
title: Motsvarigheter mellan UdonSharp och CVR WASM
description: "Referens för portering från VRChat: motsvarigheter till UdonSharps basklasser, händelser, nätverk, ägarskap och insignaler i CVR:s WASM-skriptning."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

För skapare med erfarenhet av VRChat går mycket av kunskaperna om UdonSharp att återanvända. UdonSharp kompilerar en begränsad delmängd av C# till VRChats Udon-bytekod, medan CVR:s WASM-skriptning kompilerar nästan hela C# till WebAssembly, som spelet kör i en sandlåda med en tidsgräns per anrop. I båda fallen ärver skriptet från en basklass för skriptkomponenter och får tillgång till ett API av typen `Player`, spelar-, prop- och världshändelser samt nätverksmeddelanden.

Två skillnader är särskilt stora. Udon synkroniserar fält automatiskt, medan all delning av tillstånd i WASM kräver att skriptet skickar meddelanden. WASM stöder dessutom generiska typer och metoder, LINQ, arv, try/catch och binär serialisering, som Udon saknar stöd för. Tabellerna nedan visar motsvarigheterna så att skript kan porteras en del i taget.

Jämförelsen utgår från UdonSharp (https://github.com/vrchat-community/UdonSharp) och, på CVR-sidan, klasserna i `CVR` och `WasmScripting` som följer med CCK:s WASM-modul och som skripten kompileras mot.

## Övergripande arkitektur [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basklass | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (måste vara `partial`) |
| Körmiljö | Udon VM (egen, stackbaserad) | WebAssembly i en sandlåda med en tidsgräns per anrop (se [Begränsningar](limits.md#compute-budget)) |
| Delmängd av språket | Delmängd av C#, utan generiska typer och metoder, i stort sett utan delegater, utan LINQ och try/catch | Nästan hela C# kompileras i förväg (generiska typer och metoder, LINQ, try/catch, asynkron kod på en enda tråd) |
| Kompileringsresultat | Udon-assembly, lagras i en `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Antal skript per objekt | En `UdonSharpBehaviour` per komponent | En skriptmodul per innehåll (värld, prop eller avatar), gemensam för alla dess skriptkomponenter, med en gemensam beräkningsbudget och en nätverkskanal |
| Reflektion | Emuleras via stubbkod som kompilatorn genererar | Avstängd som standard. Aktivera `enableReflection` på `CCKWasmProjectDescriptor` om en större modul är acceptabel |
| Trådar | En tråd | En tråd, inga arbetstrådar |

CVR:s arkitektur och skripthantering beskrivs närmare i [Arkitektur](architecture.md), [Modulens livscykel](runtime-lifecycle.md) och [Skriptarbete i WASM](authoring.md).

## Motsvarande basklasser [#base-class-mapping]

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

Det är lätt att glömma `partial`. Alla klasser som ärver från `WasmBehaviour` måste ha modifieraren eftersom CCK genererar den andra delen av klassen, som återställer värden från Inspector och vidarebefordrar händelser (se [Skriptarbete i WASM](authoring.md#create-a-behaviour)).

## Begrepp [#concepts]

| Begrepp | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokal spelare | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Andra spelare | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Spelarens visningsnamn | `player.displayName` | `player.GetUsername()` |
| Beständigt användar-ID | `player.userId` (utfasat i den publika versionen, inte stabilt mellan sessioner) | `player.GetUserId()`, kräver världsbehörigheten `AccessUserIdentity` |
| Nätverks-ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Förstörda objekt | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` eller `obj.IsDestroyed()`. Ett världsskript får ändra allt i den egna världens scen. |
| Kontroll av ägarskap | `Networking.IsOwner(gameObject)` eller `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Inget ägarskap per GameObject. I en värld väljer varje klient själv samma spelare med skrivrätt, den med lägst nätverks-ID (se [Modeller för skrivrätt](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` returnerar ingen faktisk spelare i den aktuella spelbuilden. I en prop används `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (spelaren som spawnade propen) |
| Överlåtelse av ägarskap | `Networking.SetOwner(player, gameObject)` | Ingen inbyggd motsvarighet. När spelaren med lägst nätverks-ID lämnar instansen övergår skrivrätten automatiskt i `OnPlayerLeft`. |
| Loggning | `Debug.Log(...)` | `Debug.Log(...)`, skrivs till spelets `Player.log` (se [Kompileringsfel och felsökning](errors-and-debugging.md#where-the-log-is)) |

Hela spelarens API finns under [Player på sidan för CVR:s API](api/cvr-bindings.md#player). Reglerna för ägarskap och åtkomstomfång beskrivs i [Behörigheter](permissions.md).

## Återanrop för händelser [#event-callbacks]

| UdonSharp-händelse | Motsvarighet i CVR WASM | Anmärkningar |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Samma namn | WASM har dessutom `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate` som körs efter Unitys och CVR:s system (se [Körordning](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Samma namn | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Parametertypen skiljer sig |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Observera ändelsen `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR skickar ett enda argument, som inte anger vilken collider spelaren gick in i. Unitys `OnTriggerEnter(Collider)` utlöses aldrig för spelares colliders. Lägg varje utlösarzon på ett eget GameObject med ett eget skript (se [Spelarhändelser](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Samma | Unitys fysikhändelse, med samma beteende |
| `OnCollisionEnter(Collision)` | Samma | |
| `OnPickup`, `OnDrop` (VRCPickup) | Ingen direkt motsvarighet | Interaktion i CVR kopplas via `CVRPointer` / `CVRInteractable` och beständiga anrop via Unity-händelser |
| `OnPreSerialization`, `OnDeserialization` | Ingen motsvarighet | Udon har automatisk synkronisering. CVR använder uttrycklig meddelandehantering med `Networking.SendMessage` / `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` finns, men `Networking.GetInstanceOwner()` returnerar ingen faktisk spelare i den aktuella spelbuilden. Tilldela därför skrivrätten efter lägsta nätverks-ID och överlåt den i `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: läs `CVRInput.GetButtonDown(CVRButton.Jump)` i `Update` eller prenumerera på `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Ingen direkt motsvarighet | Läs `LocalPlayer.PlayerObject.GetCurrentHeight()` och beräkna skillnaden i skriptet |
| `OnStationEntered(VRCPlayerApi)` | Ingen direkt motsvarighet | CVR använder komponenter för stolar och säten och har inget inbyggt API för stationer |
| `VRCPlayerApi.IsUserInVR()` | Ingen direkt motsvarighet. `LocalPlayer.GetPlaySpaceOffset()` ger en ungefärlig indikation. Spelet rapporterar alltid noll för förskjutningen i skrivbordsläge och ett värde som skiljer sig från noll när en VR-spelare rör sig inom sin spelyta. För en VR-spelare som står stilla exakt i spårningsområdets mitt blir värdet också noll. |

Den fullständiga förteckningen över CVR:s händelser finns i [Händelser](events.md).

## Nätverk [#networking]

Nätverkshanteringen är det område där systemen skiljer sig mest åt.

### Nätverkssynkroniserat tillstånd i Udon [#networked-state-udons-approach]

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

Udon sköter överföringsformatet, tidpunkten för serialisering och synkroniseringen för spelare som ansluter senare. I CVR måste skriptet självt hantera allt detta.

### Nätverkssynkroniserat tillstånd i CVR [#networked-state-cvrs-approach]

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

Protokollet utformas i skriptet, där även SendType väljs och avsändarens skrivrätt kontrolleras. CVR:s utvecklare ser detta som en fördel eftersom bandbredden blir förutsägbar och inga data skickas i bakgrunden utan skriptets vetskap, men det kräver mer kod. [Exemplet Nätverkssynkroniserad räknare](examples/06-networked-counter.md) innehåller en fullständig version, [BufferReader och BufferWriter](api/buffer-reader-writer.md) beskriver datapaketering och [Nätverk](networking.md) tar upp nätverksbudgetar och regler för när meddelanden kasseras.

### Ägarskapsmodell [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Omfattning | Per `GameObject` | Ingen inbyggd modell. Skriptet väljer en spelare med skrivrätt för hela instansen |
| Övertagande av ägarskap | `Networking.SetOwner(player, gameObject)` | Går inte. Skrivrätten tillhör spelaren med lägst nätverks-ID |
| Avstående från ägarskap | Automatiskt vid frånkoppling | Automatiskt vid frånkoppling. Spelaren med näst lägst nätverks-ID tar över i `OnPlayerLeft` |
| Kontroll | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Egna hjälpmetoder `GetAuthority()` / `IsAuthority()` som utgår från `Player.GetAllPlayers()` |
| Händelse vid överlåtelse | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, där spelaren som lämnar anges som den som ska undantas |

CVR har en instansägare, men skript-API:t kan inte läsa av vem det är i den aktuella spelbuilden. `Networking.GetInstanceOwner()` är en platshållare som inte returnerar någon faktisk spelare, och `OnInstanceOwnerChange` utlöses bara vid en förändring. Därför kan ingen av dem användas för att avgöra vem som har skrivrätt. I [Modeller för skrivrätt](networking.md#authority-patterns) beskrivs i stället hjälpmetoden som väljer lägsta nätverks-ID. Spelarnas nätverks-ID är desamma på alla klienter, men ordningen i `Player.GetAllPlayers()` kan skilja sig. Tilldela därför aldrig roller efter listposition.

För att avgöra om en prop spawnades av den lokala spelaren används `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Avatarskript har ägarkontexten `None` i den aktuella klienten (se [Behörigheter](permissions.md)).

### Egna händelser mellan klienter [#custom-events-across-clients]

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

För att bara skicka till spelaren med skrivrätt hämtas spelaren via hjälpmetoden `GetAuthority()`. Ange sedan `new short[] { owner.GetNetworkId() }` som `playerIds`.

## Insignaler [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (fungerar i U# trots VRC:s begränsningar) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`, jämförs med `WasButtonDown` för att upptäcka en knapptryckning (`WasPressedThisFrame` utlöses även när knappen släpps i den aktuella CCK-modulen) |
| VRC:s insignalhändelser (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Läs `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` osv. från `Update` |
| Insignaler anges via `UdonInputEventArgs.floatValue` | Skriv med `CVRInput.SetMovement(...)`. Ändringen får bara effekt från världsskript |

[CVR Input](api/cvr-input.md) beskriver när insignaler uppdateras och vilka skript som får skriva till dem.

## Lagring [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Beständiga spardata för världen | Inget inbyggt stöd. URL/VRCString används för ändamålet via externa tjänster | `WasmScripting.FileStorage`: bara för världsskript, efter att spelaren har godkänt det och inom den lagringskvot spelaren väljer |
| Beständig lagring per spelare | Inget inbyggt stöd | Ingår i funktionen ovan. Filerna lagras på varje spelares egen dator, så alla spardata är redan individuella |
| Tillstånd under sessionen | Fält med `[UdonSynced]` | Vanliga fält som varje klient håller lokalt och `Networking.SendMessage` för att dela värdena |

CVR:s fillagring är en stor fördel när data ska sparas mellan besök i samma värld. Se [Fillagring](file-storage.md) och exemplen [Idle](examples/world/idle.md) och [RPG](examples/world/rpg.md).

## HTTP och extern in- och utmatning [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Webbförfrågningar | `VRCImageDownloader` / `VRCStringDownloader`, med begränsningar och domänkontroll | Inget HTTP-API för skript i den aktuella spelbuilden. Världsbehörigheterna `HttpApiAllowed` och `HttpAllowedDomains` finns, men de sparas bara. Se [Världsbehörigheter](world-permissions.md). |
| Inläsning av texturer från URL | `VRCImageDownloader.DownloadImage` | Ännu inte möjligt. Paketera texturerna med världen |
| Råa sockets | Inte möjligt | Inte möjligt |

## Språkfunktioner [#language-features]

| Funktion | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generiska typer och metoder (`List<T>`, `Dictionary<K,V>`) | Delvis: bara inbyggda generiska typer, inga egendefinierade | Fullt stöd (via NativeAOT) |
| LINQ | Stöd saknas | Fullt stöd |
| `try` / `catch` / `finally` | Begränsat eller avstängt | Fullt stöd. Fånga `Exception` och läs `e.GetBaseException()`, eftersom fel från spelet och Debug-builds ändrar undantagstypen (se [Undantag i skript](errors-and-debugging.md#exceptions-in-your-script)) |
| `async` / `await` | Stöd saknas | Koden går att kompilera, men allt körs på en enda tråd, så inget arbete sker parallellt |
| Egna klasser (utan basklass för skriptkomponenter) | Via `[System.Serializable]` enligt särskilda regler | Märk klassen eller strukturen med `[System.Serializable]` och `partial`. Varje fält måste kunna serialiseras, annars hoppas hela typen över (se [Serialisering](serialization.md#your-own-classes-and-structs)). En klass med `[WasmSerialized]` går också att bygga, men Unity varken visar eller sparar då fältet. |
| Gränssnitt | Stöd saknas | Stöds |
| Arv | Bara direkt arv från `UdonSharpBehaviour` (inga mellanliggande abstrakta typer) | Godtycklig arvskedja, även med mellanliggande abstrakta typer |
| `struct` | Delvis | Fullt stöd, även för readonly struct och record struct |
| Delegater / `Action` / `Func` | Stöd saknas | Stöds |
| Osäker kod och pekare | Stöd saknas | Tillåts. Pekarna pekar in i skriptets eget minne |
| Reflektion | Emuleras bara för `GetProgramVariable` / `SendCustomEvent` | Avstängd som standard. Aktiveras med `enableReflection` på `CCKWasmProjectDescriptor` |
| `Span<T>` / `ReadOnlySpan<T>` | Stöd saknas | Fullt stöd. Nätverksmeddelanden och filinnehåll tas emot som spans |

När UdonSharp har en begränsning fungerar i regel den vanliga C#-lösningen i WASM. Det omvända är mer ovanligt.

## Attribut [#attributes]

| UdonSharp-attribut | Motsvarighet i CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Ingen motsvarighet. Skicka nätverksmeddelanden från skriptet |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Inte tillämpligt |
| `[FieldChangeCallback("PropertyName")]` | Kapsla in fältet i en egenskap vars skrivmetod även hanterar sidoeffekterna |
| `[RecursiveMethod]` | Behövs inte eftersom WASM stöder vanlig rekursion |
| `[SerializeField]` | Fungerar som i Unity. Det privata fältet syns i Inspector och värdet överförs till skriptet |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Stöds men tas bort ur WASM-modulen om `UNITY_EDITOR_ATTRIBUTES` inte anges bland projektets kompileringssymboler. Se [Tillgängliga attribut](api/available-attributes.md). |
| `[ExternallyVisible]` | Krävs på alla metoder som spelet anropar via namn, alltså vid beständiga UnityEvent-lyssnare (Button.onClick osv.) och Method Call-åtgärder i `CVRInteractable`. Metoden ska vara publik och ta antingen inget argument eller ett argument av typen `int`, `float`, `string`, `bool` eller `Object`. Om attributet saknas får anropet ingen effekt och inget fel visas. Animationshändelser kan inte anropa skript direkt eftersom spelet tar bort alla animationshändelser utom ett fåtal inbyggda funktioner. Ge händelsen namnet `CustomTrigger` och lägg till en `CVRInteractable` på samma objekt som Animator, med en On Custom Trigger-åtgärd som utför en Method Call. Livscykelhändelser (`Start`, `Update`, ...) och spelhändelser (`OnPlayerJoined`, `OnPlayerLeft`, ...) hittas via sina namn och behöver inget attribut. Se [Skriptanrop från Unity-händelser](unity-events-rewiring.md#externallyvisible-is-required). |

## Vanliga mönster vid portering [#common-porting-patterns]

### Räknare med manuell synkronisering [#manual-sync-counter]

Udon:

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

CVR (en spelare med skrivrätt, den med lägst nätverks-ID):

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

[Exemplet Nätverkssynkroniserad räknare](examples/06-networked-counter.md) går igenom hur skrivrätten hanteras, steg för steg.

### Resultattavla med spelarlista [#player-list-scoreboard]

Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` fungerar i världar, props och avatarer. En spelarlista som sparas i skriptet kan uppdateras utifrån spelhändelserna `OnPlayerJoined` / `OnPlayerLeft` i stället för att hämtas med jämna mellanrum.

### Stationer och stolar [#station--chair]

Udon har inbyggda stationer (`VRCStation`). CVR använder i stället sina egna komponenter för stolar och säten (CCK:s `CVRSeat`), som kopplas till en `WasmBehaviour` via Unity-händelser. Sittandet sköts av säteskomponenten och WASM-skriptet lyssnar bara efter Unity-händelsen.

## Funktioner som kräver anpassning vid portering [#things-that-dont-port-cleanly]

| Funktion i Udon | Motsvarighet i CVR |
| --- | --- |
| Utjämning vid synkronisering | `[UdonSynced(UdonSyncMode.Linear)]` och `Smooth` interpolerar synkroniserade flyttal. CVR saknar motsvarighet, så skriptet får interpolera utifrån lokal tid och mottaget tillstånd. |
| VRChats interaktionssystem (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR använder CCK-komponenterna `CVRPointer` / `CVRInteractable`, som kopplas via beständiga anrop via Unity-händelser. |
| Stationer | Ingen inbyggd motsvarighet i CVR. Använd CCK:s säteskomponenter. |
| VRChats Quest-kompatibilitet | WASM-skripten är identiska på alla plattformar, utan plattformsspecifika varianter. |
| Inläsning från URL | CVR har ännu inget HTTP-API för skript, bara flaggorna för världsbehörigheter. Paketera tills vidare det innehåll som annars skulle laddas ner. |
| `OnPlayerHeldItemPickupDrop` | Ingen motsvarighet. |

## Funktioner i CVR som saknar motsvarighet i Udon [#things-cvr-has-that-udon-doesnt]

| Funktion | Användning och egenskaper |
| --- | --- |
| `FileStorage` | Beständiga spardata per värld. |
| Brett språkstöd för C# | Generiska typer och metoder, LINQ, asynkron kod och fullt stöd för try/catch. |
| Händelser för fler uppdateringsfaser | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, som körs efter alla system i Unity och CVR. |
| `BufferWriter` / `BufferReader` | Kompakt binär paketering av nätverksmeddelanden. |
| API:t `WorldPermissions` | Funktioner som spelaren godkänner per värld: faktiska användar-ID:n, fillagring och dess lagringskvot. |
| `CVRInput` med skrivåtkomst (endast världsskript) | Styr den lokala spelarens insignaler från skriptet. |
| En skriptmodul per innehåll (i stället för per komponent) | Skriptkomponenterna i en värld delar tillstånd direkt, utan separata program per komponent. |
| Inspector-värden sparas när innehållet byggs | Fältvärden från Inspector överförs till skriptet utan reflektion. |

## Möjligheten till automatisk kodöversättning [#is-a-translation-layer-feasible]

Direkt kodöversättning från UdonSharp till WASM är opraktisk eftersom körmiljöerna skiljer sig åt på grundläggande punkter. Udons ägarskap per GameObject saknar en entydig motsvarighet i WASM. Valet av ersättning beror på om skrivrätten ska tillhöra en enda spelare (den med lägst nätverks-ID), spelaren som spawnade innehållet eller fördelas mellan klienterna. För varje fält med `[UdonSynced]` behöver porteringen ta ställning till hur ofta data ska sändas ut, om ändringar eller ögonblicksbilder ska skickas och hur spelare som ansluter senare ska få aktuella värden. En kodöversättare kan inte avgöra detta på egen hand. Eftersom Udon dessutom saknar stöd för generiska typer och metoder, LINQ och try/catch används dessa funktioner aldrig i Udon-kod. Portering åt andra hållet riskerar därför att leda till kod som inte fungerar.

Manuell portering är däremot praktiskt genomförbar med den här sidan och exemplen som stöd. [Exemplen](/wasm/examples/) visar välbekanta mönster från Udon (klickräknare, turordning, nätverkssynkroniserat tillstånd och fillagring). [Skriptvalideraren](validator.mdx) upptäcker de vanligaste felen vid portering från UdonSharp, som att läsa en egenskap (`player.displayName` i stället för `player.GetUsername()`), använda anrop för ägarskap eller använda typer som saknar bindning.

## Vidare läsning [#related]

[Arkitektur](architecture.md) beskriver hur WASM-körmiljön är uppbyggd, och [Behörigheter](permissions.md) går igenom vilka anrop och vilken åtkomst som är tillåtna för världar, props och avatarer. I [Händelser](events.md) finns den fullständiga händelseförteckningen med signaturer, och [Nätverk](networking.md) beskriver hur meddelanden skickas och tas emot. [Exempel](/wasm/examples/) innehåller färdiga mönster att prova för vanliga spelmekaniker, och [API:er som saknas](api/not-exposed.md) listar vad sandlådan i CVR spärrar.
