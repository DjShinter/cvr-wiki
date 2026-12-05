---
title: Från UdonSharp till CVR WASM
description: "Referens för dig som porterar VRChat-skript. Se hur basklasser, händelser, nätverk, ägarskap och insignaler i UdonSharp motsvaras i CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Om du kommer från VRChat har du nytta av det mesta du redan kan om UdonSharp. UdonSharp kompilerar en begränsad delmängd av C# till VRChats Udon-bytekod. CVR WASM använder NativeAOT för att kompilera en större del av C# till WebAssembly, som körs i Wasmtime. I båda fallen ärver skriptet från en basklass och får tillgång till ett API i stil med `Player`, händelser för spelare, props och världar samt nätverksmeddelanden.

Två skillnader påverkar porteringen särskilt mycket. Udon synkroniserar fält åt dig. I WASM skickar du själv meddelanden för allt delat tillstånd. WASM har också stöd för generiska typer och metoder, LINQ, arv, try/catch och binär serialisering där Udon har begränsningar. Använd tabellerna nedan för att portera skripten del för del.

Jämförelsen utgår från UdonSharp (https://github.com/vrchat-community/UdonSharp) och, på CVR-sidan, stubbklasserna i `CVR` och `WasmScripting` (`Assembly-CSharp.dll`) som följer med WASM-paketet i CCK.

## Arkitektur i stora drag

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basklass | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (måste vara `partial`) |
| Körmiljö | Udons egen stackbaserade VM | Wasmtime 34 med epokavbrott |
| Språkstöd | En delmängd av C#. Generiska typer, de flesta delegater, LINQ och try/catch saknar stöd | Hela C# via NativeAOT, inklusive generiska typer, LINQ, try/catch och asynkron kod på en enda tråd |
| Kompilerat resultat | Udon-assembly, lagras i en `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Fördelning av skript | En `UdonSharpBehaviour` per komponent | En VM per innehållsrot (avatar, prop eller värld), som delas av flera skriptkomponenter |
| Reflektion | Emuleras med stubbar som kompilatorn genererar | Av som standard (`<IlcDisableReflection>true</IlcDisableReflection>`). Kan aktiveras per projekt |
| Trådar | En enda tråd | En enda tråd (WASM-trådar är avstängda) |

För CVR går [Arkitektur](architecture.md), [Modulens livscykel](runtime-lifecycle.md) och [Arbeta med skript](authoring.md) igenom hur det här fungerar i praktiken.

## Motsvarande basklasser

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

Kom ihåg `partial`. Underklasser till `WasmBehaviour` behöver det för att kodgeneratorn ska kunna skapa den andra delen av klassen, som sköter serialiseringen (se [Arbeta med skript](authoring.md#create-a-behaviour)).

## Begrepp

| Begrepp | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokal spelare | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Fjärrspelare | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Spelarens visningsnamn | `player.displayName` | `player.GetUsername()` |
| Beständigt användar-ID | `player.userId` (utfasat i det publika API:t och kan ändras mellan sessioner) | `player.GetUserId()` kräver världsbehörigheten `AccessUserIdentity` |
| Nätverks-ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Värld eller scen | `VRC.SDKBase.Utilities.IsValid(...)` | Scenen har alltid åtkomstomfånget "Self" för ett världsskript. Läsmetoder för världen finns i `CVR.World` |
| Kontrollera ägarskap | `Networking.IsOwner(gameObject)` eller `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Ägarskap per GameObject saknas. I en värld ger varje klient själv skrivrätten till samma spelare, den med lägst nätverks-ID (se [Mönster för skrivrätt](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` ger ingen verklig spelare i det aktuella spelbygget. I en prop använder du `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` för spelaren som spawnade propen |
| Överlåt ägarskap | `Networking.SetOwner(player, gameObject)` | En inbyggd motsvarighet saknas. När spelaren med lägst nätverks-ID lämnar förs skrivrätten över i `OnPlayerLeft` |
| Logga | `Debug.Log(...)` | `Debug.Log(...)` (binds manuellt av `WasmScripting.Bindings.Manual.DebugLinks`) |

Hela spelar-API:t finns under [Spelare i CVR:s värdfunktioner](api/cvr-bindings.md#player). Reglerna för ägarskap och åtkomstomfång finns i [Behörigheter](permissions.md).

## Återanrop för händelser

| UdonSharp-händelse | Motsvarighet i CVR WASM | Kommentar |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Samma namn | WASM har även `PostUpdate`, `PostLateUpdate` och `PostFixedUpdate`, som körs efter Unitys och CVR:s system (se [Körordning](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Samma namn | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Parametertypen skiljer sig |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Lägg märke till ändelsen `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | Det enda argumentet i CVR är spelaren. Använd Unitys `OnTriggerEnter(Collider)` när du vill hantera varje utlösare för sig (se [Spelarhändelser](events.md#player-events)) |
| `OnTriggerEnter(Collider)` | Samma | Unitys fysikhändelse fungerar likadant |
| `OnCollisionEnter(Collision)` | Samma | |
| `OnPickup`, `OnDrop` (VRCPickup) | Direkt motsvarighet saknas | I CVR kopplar du interaktioner via `CVRPointer` och `CVRInteractable` med beständiga anrop via UnityEvent |
| `OnPreSerialization`, `OnDeserialization` | Motsvarighet saknas | Udon synkroniserar automatiskt. I CVR skickar och tar du emot meddelanden med `Networking.SendMessage` och `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` finns, men `Networking.GetInstanceOwner()` ger ingen verklig spelare i det aktuella spelbygget. Ge skrivrätten till spelaren med lägst nätverks-ID och överlåt den i `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | Med `CVRInput` kan du läsa `CVRInput.GetButtonDown(CVRButton.Jump)` i `Update` eller prenumerera på `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Direkt motsvarighet saknas | Läs `LocalPlayer.PlayerObject.GetCurrentHeight()` och jämför själv med föregående värde |
| `OnStationEntered(VRCPlayerApi)` | Direkt motsvarighet saknas | CVR använder komponenter för stolar och säten. Ett inbyggt API för stationer saknas |
| `VRCPlayerApi.IsUserInVR()` | Direkt bindning saknas. Du kan använda `LocalPlayer.GetPlaySpaceOffset()` som en ledtråd. `PlayerSetup.GetPlayerPlaySpaceOffset` ger `Vector3.zero` när `isUsingVr == false`. På skrivbordet är värdet därför alltid noll, medan det blir något annat än noll när en VR-spelare förflyttar sig från spårningens mittpunkt i sin spelyta. En stillastående VR-spelare exakt i mittpunkten får också noll. |

Alla CVR-händelser finns i [Händelser](events.md).

## Nätverk

De största skillnaderna märks när du synkroniserar tillstånd över nätverket.

### Tillstånd som synkroniseras över nätverket i Udon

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

Udon sköter överföringsformatet, när serialiseringen sker och hur spelare som ansluter senare får aktuellt tillstånd. I CVR skriver du den delen själv.

### Tillstånd som synkroniseras över nätverket i CVR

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

Du utformar protokollet, väljer sändningstyp via SendType och kontrollerar att avsändaren har skrivrätt. CVR-teamet har valt det här upplägget för att göra bandbredden förutsägbar och ge dig kontroll över när data skickas. Det kräver också mer kod. [Exemplet Nätverkssynkroniserad räknare](examples/06-networked-counter.md) visar en komplett lösning. [BufferReader och BufferWriter](api/buffer-reader-writer.md) beskriver paketeringen och [Nätverk](networking.md) går igenom budgetarna och när meddelanden kasseras.

### Ägarskapsmodell

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Omfattning | Ett ägarskap per `GameObject` | Inget inbyggt ägarskap per objekt. Skriptet ger en spelare skrivrätt för hela instansen |
| Ta över ägarskap | `Networking.SetOwner(player, gameObject)` | Skrivrätten tillhör alltid spelaren med lägst nätverks-ID |
| Släppa ägarskap | Sker automatiskt när spelaren kopplar från | Sker automatiskt när spelaren kopplar från. Spelaren med näst lägst nätverks-ID tar över i `OnPlayerLeft` |
| Kontrollera | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Skriv egna hjälpfunktioner `GetAuthority()` / `IsAuthority()` som utgår från `Player.GetAllPlayers()` |
| Händelse vid överlåtelse | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`. Undanta spelaren som lämnar när du väljer nästa spelare med skrivrätt |

CVR har en instansägare, men skript-API:t kan inte läsa av vem det är i det aktuella spelbygget. `Networking.GetInstanceOwner()` är en platshållare som inte ger någon verklig spelare och `OnInstanceOwnerChange` körs bara när ägaren byts. Därför kan du inte använda dem för att avgöra vem som har skrivrätt. I [Mönster för skrivrätt](networking.md#authority-patterns) hittar du hjälpfunktionen som väljer spelaren med lägst nätverks-ID. Klienterna ser samma nätverks-ID:n, men `Player.GetAllPlayers()` kan ge olika ordning. Utgå därför aldrig från platsen i listan när du delar ut roller.

För att se om du spawnade en prop kontrollerar du `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Avatarskript får ägarkontexten `None` i den aktuella klienten (se [Behörigheter](permissions.md)).

### Egna händelser mellan klienter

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

Om du bara vill skicka till spelaren med skrivrätt hämtar du spelaren från `GetAuthority()` och anger `new short[] { owner.GetNetworkId() }` som `playerIds`.

## Insignaler

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (går att köra i U#, med begränsningar i VRC) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRC-händelser för insignaler (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Läs `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` och liknande från `Update` |
| Sätt insignaler via `UdonInputEventArgs.floatValue` | Skriv med `CVRInput.SetMovement(...)`. Det får bara effekt från världsskript |

[CVR:s insignaler](api/cvr-input.md) beskriver dubbelbuffringen och vilka skript som får skriva.

## Lagring

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Beständig lagring per värld | Inbyggd lagring saknas. Du kan använda URL eller VRCString ihop med en extern tjänst som genväg | `WasmScripting.FileStorage` fungerar bara i världar, med en lagringskvot per värld och krypterad lagring på disk |
| Beständig lagring per spelare | Inbyggd lagring saknas | Samma API som ovan. Dela upp sparfilen efter `Player.GetUserId()` |
| Tillstånd under sessionen | Fält med `[UdonSynced]` | `[WasmSerialized]` på privata fält och `Networking.SendMessage` för synkronisering mellan klienter |

CVR:s fillagring gör det enklare att spara data mellan besök i samma värld. Se [Fillagring](file-storage.md) och exemplen [Idle-spel](examples/world/idle.md) och [Rollspel för en spelare](examples/world/rpg.md).

## HTTP och extern I/O

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Webbförfrågningar | `VRCImageDownloader` / `VRCStringDownloader`, med begränsad funktion och domänkontroll | I det här bygget finns ingen värdfunktion för HTTP. Världsbehörigheterna `HttpApiAllowed` och `HttpAllowedDomains` lagras redan. Se [Världsbehörigheter](world-permissions.md) |
| Läs in texturer från URL | `VRCImageDownloader.DownloadImage` | Saknar stöd i dag. Paketera texturerna med världen |
| Råa nätverkssocklar | Saknar stöd | Saknar stöd |

## Språkfunktioner

| Funktion | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generiska typer (`List<T>`, `Dictionary<K,V>`) | Delvis. Bara inbyggda generiska typer stöds | Fullt stöd via NativeAOT |
| LINQ | Saknar stöd | Fullt stöd |
| `try` / `catch` / `finally` | Begränsat eller avstängt | Fullt stöd. Undantag kan passera från WASM-modulen tillbaka till värden |
| `async` / `await` | Saknar stöd | Stöds i C# på en enda tråd. Fortsättningen körs inom samma anrop |
| Egna klasser som saknar skriptbeteende | Via `[System.Serializable]` med särskilda regler | Sätt `[WasmSerialized]` på klassen. Fälten serialiseras enligt vanliga regler |
| Gränssnitt | Saknar stöd | Stöds |
| Arv | Bara direkt arv från `UdonSharpBehaviour`, utan abstrakta mellanklasser | Valfri arvskedja, även med abstrakta mellanklasser |
| `struct` | Delvis stöd | Fullt stöd, även för skrivskyddade strukturer och record-strukturer |
| Delegater / `Action` / `Func` | Saknar stöd | Stöds |
| Osäker kod och pekare | Saknar stöd | WASM blockerar osäker kod och råa pekare saknas |
| Reflektion | Emuleras enbart för `GetProgramVariable` och `SendCustomEvent` | Av som standard (`IlcDisableReflection=true`). Kan aktiveras per projekt |
| `Span<T>` / `ReadOnlySpan<T>` | Saknar stöd | Fullt stöd. Används genomgående i sandlådan |

Om du stöter på en begränsning i UdonSharp fungerar den vanliga C#-lösningen oftast i WASM. Det omvända är ovanligare.

## Attribut

| UdonSharp-attribut | Motsvarighet i CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Motsvarighet saknas. Skicka nätverksmeddelanden själv |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Ej tillämpligt |
| `[FieldChangeCallback("PropertyName")]` | Lägg en egenskap runt fältet och utför sidoeffekterna i dess sättmetod |
| `[RecursiveMethod]` | Behövs inte eftersom WASM stöder vanlig rekursion |
| `[SerializeField]` | Fungerar som i Unity |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Stöds, men tas bort från WASM-modulen om `UNITY_EDITOR_ATTRIBUTES` saknas bland projektets preprocessorsymboler. Se [Tillgängliga attribut](api/available-attributes.md) |
| `[ExternallyVisible]` | Krävs för alla metoder som värden anropar med namn, till exempel beständiga UnityEvent-lyssnare (Button.onClick med flera), `CVRInteractable` och animationshändelser. Utan attributet gör anropet ingenting och inget fel visas. Livscykelhändelser (`Start`, `Update`, ...) och spelhändelser (`OnPlayerJoined`, `OnPlayerLeft`, ...) hittas genom en sökning på namn i uppräkningstyperna och behöver inget attribut. Se [Omkoppling av Unity-händelser](unity-events-rewiring.md#externallyvisible-is-required) |

## Vanliga mönster vid portering

### Räknare med manuell synkronisering

I Udon synkroniserar du räknaren så här.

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

I CVR ger du spelaren med lägst nätverks-ID skrivrätt.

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

I [exemplet Nätverkssynkroniserad räknare](examples/06-networked-counter.md) kan du jämföra med hela CVR-versionen.

### Spelarlista för en resultattavla

Så hämtar du spelarnamnen i Udon.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

Så gör du samma sak i CVR.

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` fungerar i världar, props och avatarer. Om du vill behålla en spelarlista, uppdatera den vid spelhändelserna `OnPlayerJoined` och `OnPlayerLeft`. Då behöver du bara hämta listan när spelare ansluter eller lämnar.

### Station eller stol

Udon har inbyggda stationer (`VRCStation`). I CVR använder du spelets egna komponenter för stolar och säten (CCK:s `CVRSeat`) och kopplar dem till en `WasmBehaviour` via UnityEvent. Komponenten hanterar själva sittandet. WASM-skriptet lyssnar bara efter händelsen.

## Funktioner som kräver anpassning vid portering

| Funktion i Udon | Så fungerar det i CVR |
| --- | --- |
| Udons utjämning vid synkronisering | `[UdonSynced(UdonSyncMode.Linear)]` och `Smooth` interpolerar synkroniserade flyttal. CVR saknar en motsvarighet, så du får själv interpolera med lokal tid och det mottagna tillståndet |
| VRChats interaktionslager (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR använder CCK-komponenterna `CVRPointer` och `CVRInteractable` med beständiga anrop via UnityEvent |
| Stationer | CVR har inga inbyggda stationer. Använd CCK:s säteskomponenter |
| VRChats Quest-kompatibilitet | Samma WASM-skript levereras på alla plattformar |
| Inläsning från URL | CVR har världsbehörigheter för HTTP men ännu ingen bindning. Paketera tills vidare innehållet med världen |
| `OnPlayerHeldItemPickupDrop` | Motsvarighet saknas |

## Funktioner som finns i CVR men saknas i Udon

| Funktion | Vad du får |
| --- | --- |
| `FileStorage` | Beständiga sparfiler per värld |
| Stöd för en större del av C# | Generiska typer, LINQ, asynkron kod och fullt stöd för try/catch |
| Fler händelser för uppdateringsfaser | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, som körs efter alla system i Unity och CVR |
| `BufferWriter` / `BufferReader` | Kompakt binärt format för nätverksmeddelanden |
| API:t `WorldPermissions` | Användaren godkänner åtkomst till identitet, HTTP och lagringskvot |
| `CVRInput` med skrivåtkomst (bara världsskript) | Styr den lokala spelarens insignaler från kod |
| En VM per innehållsrot | Hundratals samverkande skriptkomponenter i en värld kan dela tillstånd och använda samma VM |
| Serialisering via kodgeneratorn | Effektivare än Udons reflektionsbaserade synkronisering |

## Går det att bygga ett översättningslager?

En direkt kodöversättare från UdonSharp till WASM är opraktisk eftersom körmiljöerna fungerar på olika sätt. Udons ägarskap per GameObject saknar en direkt motsvarighet i WASM. Du behöver själv välja om spelaren med lägst nätverks-ID eller den som spawnade innehållet ska ha skrivrätt, eller om klienterna ska dela på ansvaret. För varje `[UdonSynced]`-fält måste du avgöra hur ofta uppdateringar skickas, om du ska skicka ändringar eller hela tillståndet och hur spelare som ansluter senare ska komma ikapp. Det går inte att avgöra automatiskt. Udon stänger dessutom av generiska typer, LINQ och try/catch, så Udon-kod använder dem aldrig. Vid portering åt andra hållet kan kod som förlitar sig på dem sluta fungera.

Portera för hand med den här sidan och exemplen som stöd. I [exemplen](/wasm/examples/) hittar du mönster du känner igen från Udon, som klickräknare, turordning, tillstånd som synkroniseras över nätverket och fillagring. [Skriptvalideraren](validator.mdx) fångar vanliga missar när du porterar från UdonSharp, som att läsa egenskapen `player.displayName` i stället för att anropa `player.GetUsername()`, använda anrop för ägarskap eller använda typer som saknar bindning.

## Relaterat

[Arkitektur](architecture.md) beskriver hur WASM-körmiljön är uppbyggd. [Behörigheter](permissions.md) går igenom de olika länkarna och kontrollerna för ägare och åtkomstomfång. I [Händelser](events.md) hittar du alla händelser och deras signaturer. [Nätverk](networking.md) visar hur du skickar och tar emot meddelanden. I [Exempel](/wasm/examples/) finns kod du kan prova för vanliga spelmekaniker och [API:er som saknas](api/not-exposed.md) listar vad sandlådan i CVR spärrar.
