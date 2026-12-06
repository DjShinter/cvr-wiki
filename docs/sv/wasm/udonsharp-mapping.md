---
title: Från UdonSharp till CVR WASM
description: "Referens för portering av VRChat-skript, med motsvarigheter i CVR WASM för UdonSharps basklasser, händelser, nätverk, ägarskap och insignaler."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Det mesta som är bekant från arbetet med UdonSharp i VRChat går att använda även i CVR WASM. UdonSharp kompilerar en begränsad delmängd av C# till VRChats Udon-bytekod, medan CVR WASM använder NativeAOT för att kompilera en större del av språket till WebAssembly, som sedan körs i Wasmtime. I båda miljöerna ärver skriptklassen från en basklass, och skriptet har tillgång till ett API av samma slag som `Player`, händelser för spelare, props och världar samt nätverksmeddelanden.

Två skillnader är särskilt viktiga vid portering. Udon synkroniserar fält automatiskt, medan allt delat tillstånd i WASM behöver skickas uttryckligen i meddelanden. WASM stöder dessutom generiska typer och metoder, LINQ, arv, try/catch och binär serialisering, där Udon saknar motsvarande stöd. Tabellerna visar vilka delar som motsvarar varandra så att ett skript kan porteras stegvis.

Jämförelsen utgår från UdonSharp (https://github.com/vrchat-community/UdonSharp) och från stubbklasserna i namnrymderna `CVR` och `WasmScripting` (`Assembly-CSharp.dll`) som följer med CCK:s WASM-paket.

## Översikt över arkitekturen [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basklass | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (underklassen måste deklareras som `partial`) |
| Körmiljö | Udons egen stackbaserade virtuella maskin | Wasmtime 34 med epokavbrott |
| Språkstöd | Delmängd av C# utan generiska typer och metoder, LINQ, try/catch och de flesta delegater | Hela C# via NativeAOT, inklusive generiska typer och metoder, LINQ, try/catch och asynkron kod på en enda tråd |
| Kompilerat resultat | Udon-assembly som lagras i en `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Fördelning av skript | En `UdonSharpBehaviour` per komponent | En VM per innehållsrot (avatar, prop eller värld) som delas av flera skriptkomponenter |
| Reflektion | Kompilatorn emulerar reflektion med genererade stubbar | Avstängd som standard (`<IlcDisableReflection>true</IlcDisableReflection>`) och kan aktiveras per projekt |
| Trådar | Körning på en enda tråd | Körning på en enda tråd eftersom WASM-trådar är avstängda |

CVR:s lösning beskrivs närmare i [Arkitektur](architecture.md), [Modulens livscykel](runtime-lifecycle.md) och [Skriptarbete i WASM](authoring.md).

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

Det är lätt att missa `partial`, som krävs på underklasser till `WasmBehaviour` eftersom kodgeneratorn skapar en kompletterande klassdel som sköter serialiseringen. Se [Skriptarbete i WASM](authoring.md#create-a-behaviour).

## Begrepp och API-motsvarigheter [#concepts]

| Begrepp | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokal spelare | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Andra spelare | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Spelarens visningsnamn | `player.displayName` | `player.GetUsername()` |
| Beständigt användar-ID | `player.userId` (utfasat i det publika API:t och inte stabilt mellan sessioner) | `player.GetUserId()` förutsätter världsbehörigheten `AccessUserIdentity` |
| Nätverks-ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Värld eller scen | `VRC.SDKBase.Utilities.IsValid(...)` | För ett världsskript har scenen alltid åtkomstomfånget "Self". Läsmetoder för uppgifter om världen finns i `CVR.World` |
| Kontroll av ägarskap | `Networking.IsOwner(gameObject)` eller `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | CVR saknar ägarskap per GameObject. I en värld ger varje klient skrivrätten till spelaren med lägst nätverks-ID och kommer därför fram till samma spelare (se [Mönster för skrivrätt](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` returnerar ingen verklig spelare i den aktuella spelbuilden. För en prop identifierar `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` klienten för spelaren som spawnade propen |
| Överlåtelse av ägarskap | `Networking.SetOwner(player, gameObject)` | Det finns ingen inbyggd motsvarighet. När spelaren med lägst nätverks-ID lämnar instansen övertas skrivrätten automatiskt i `OnPlayerLeft` |
| Loggning | `Debug.Log(...)` | `Debug.Log(...)` (binds manuellt av `WasmScripting.Bindings.Manual.DebugLinks`) |

Det fullständiga spelar-API:t finns under [Spelare i CVR:s värdfunktioner](api/cvr-bindings.md#player). Reglerna för ägarskap och åtkomstomfång beskrivs i [Behörigheter](permissions.md).

## Återanrop för händelser [#event-callbacks]

| UdonSharp-händelse | Motsvarighet i CVR WASM | Kommentar |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Samma namn | WASM har även `PostUpdate`, `PostLateUpdate` och `PostFixedUpdate` för kod som ska köras efter Unitys och CVR:s system (se [Körordning](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Samma namn | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | CVR använder en annan parametertyp |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Namnet i CVR har ändelsen `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR skickar bara spelaren som argument, så det framgår inte vilken utlösare som aktiverades. Unitys `OnTriggerEnter(Collider)` kan användas när varje utlösare behöver hanteras separat (se [Spelarhändelser](events.md#player-events)) |
| `OnTriggerEnter(Collider)` | Samma händelse | Unitys fysikhändelse har samma beteende |
| `OnCollisionEnter(Collision)` | Samma händelse | |
| `OnPickup`, `OnDrop` (VRCPickup) | Ingen direkt motsvarighet | I CVR kopplas interaktioner via komponenterna `CVRPointer` och `CVRInteractable` med beständiga anrop via Unity-händelser |
| `OnPreSerialization`, `OnDeserialization` | Ingen motsvarighet | Udon synkroniserar automatiskt, medan CVR-skript skickar och tar emot meddelanden med `Networking.SendMessage` och `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` finns, men i den aktuella spelbuilden returnerar `Networking.GetInstanceOwner()` ingen verklig spelare. Skrivrätten behöver därför tilldelas spelaren med lägst nätverks-ID och överlåtas i `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | Med `CVRInput` går det att läsa knappens tillstånd med `CVRInput.GetButtonDown(CVRButton.Jump)` i `Update` eller prenumerera på `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Ingen direkt motsvarighet | Skriptet läser `LocalPlayer.PlayerObject.GetCurrentHeight()` och jämför resultatet med föregående värde |
| `OnStationEntered(VRCPlayerApi)` | Ingen direkt motsvarighet | CVR har komponenter för stolar och säten men saknar ett inbyggt API för stationer |
| `VRCPlayerApi.IsUserInVR()` | En direkt bindning saknas, men `LocalPlayer.GetPlaySpaceOffset()` kan ge en fingervisning. Eftersom `PlayerSetup.GetPlayerPlaySpaceOffset` returnerar `Vector3.zero` när `isUsingVr == false` är värdet alltid noll i skrivbordsläge. I VR avviker det från noll när spelaren förflyttar sig från spårningens mittpunkt i spelytan. Värdet är också noll för en VR-spelare som står stilla exakt i mittpunkten. |

Den fullständiga förteckningen över CVR-händelser finns i [Händelser](events.md).

## Nätverk [#networking]

Skillnaden mellan miljöerna märks mest i hur tillstånd synkroniseras över nätverket.

### Synkronisering av tillstånd över nätverket i Udon [#networked-state-udons-approach]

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

Udon sköter överföringsformatet, avgör när serialiseringen ska ske och ser till att spelare som ansluter senare får det aktuella tillståndet. I CVR behöver skriptet hantera allt detta.

### Synkronisering av tillstånd över nätverket i CVR [#networked-state-cvrs-approach]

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

Skriptet behöver definiera protokollet, ange sändningstypen med SendType och kontrollera att avsändaren har skrivrätt. CVR-teamet ser upplägget som en fördel eftersom bandbreddsanvändningen blir förutsägbar och ingen synkronisering sker automatiskt i bakgrunden, även om det kräver mer rutinkod. En komplett version finns i exemplet [Nätverkssynkroniserad räknare](examples/06-networked-counter.md). Paketeringen beskrivs i [BufferReader och BufferWriter](api/buffer-reader-writer.md), och sändningsbudgetarna och reglerna för när meddelanden kasseras finns i [Nätverk](networking.md).

### Ägarskapsmodell [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Omfattning | Ägarskap per `GameObject` | CVR saknar inbyggt ägarskap per objekt, så skriptet utser en spelare med skrivrätt för hela instansen |
| Övertagande av ägarskap | `Networking.SetOwner(player, gameObject)` | Ägarskapet kan inte övertas med ett anrop. Skrivrätten tillhör spelaren med lägst nätverks-ID |
| Ägarskap vid frånkoppling | Ägarskapet upphör automatiskt när spelaren kopplar från | Skrivrätten upphör automatiskt när spelaren kopplar från, och spelaren med näst lägst nätverks-ID tar över i `OnPlayerLeft` |
| Kontroll av ägarskap | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Egna hjälpfunktioner `GetAuthority()` / `IsAuthority()` som utgår från `Player.GetAllPlayers()` |
| Händelse vid överlåtelse | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, där spelaren som lämnar skickas som den spelare som ska undantas vid valet av efterträdare |

CVR har en instansägare, men skript-API:t kan inte läsa av vem det är i den aktuella spelbuilden. `Networking.GetInstanceOwner()` är en platshållare som inte returnerar någon verklig spelare, och `OnInstanceOwnerChange` utlöses bara vid ett ägarbyte. Därför går det inte att använda dem för att avgöra vem som har skrivrätt. Hjälpfunktionen som väljer spelaren med lägst nätverks-ID beskrivs i [Mönster för skrivrätt](networking.md#authority-patterns). Nätverks-ID:n är desamma på alla klienter, men `Player.GetAllPlayers()` kan ge olika ordning. Roller får därför aldrig tilldelas efter listordningen.

För en prop visar `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` om den lokala spelaren spawnade propen. Avatarskript får ägarkontexten `None` i den aktuella klienten (se [Behörigheter](permissions.md)).

### Egna händelser mellan klienter [#custom-events-across-clients]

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

Om meddelandet bara ska gå till spelaren med skrivrätt hämtas spelaren med `GetAuthority()`, och `new short[] { owner.GetNetworkId() }` anges som `playerIds`.

## Insignaler [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (kan köras i U# men begränsas av VRC) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| Händelser för insignaler i VRC (`OnInputJump`, `OnInputMoveHorizontal`, ...) | `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` och liknande läses i `Update` |
| Skrivning av insignaler via `UdonInputEventArgs.floatValue` | `CVRInput.SetMovement(...)` ändrar insignalen endast när anropet kommer från ett världsskript |

I [CVR:s insignaler](api/cvr-input.md) beskrivs den dubbelbuffrade minnesmodellen och vilka skript som får skriva till insignalerna.

## Lagring [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Beständig lagring per värld | Inbyggd lagring saknas. En extern tjänst kan användas som kringlösning via URL eller VRCString | `WasmScripting.FileStorage` är bara tillgängligt i världar. Varje värld har en egen lagringskvot, och data lagras krypterat på disk |
| Beständig lagring per spelare | Ingen inbyggd lagring | Samma API används, med data uppdelade efter `Player.GetUserId()` i sparfilen |
| Tillstånd under sessionen | Fält med attributet `[UdonSynced]` | Privata fält med `[WasmSerialized]` och synkronisering mellan klienterna med `Networking.SendMessage` |

En fördel med CVR:s fillagring är att data kan sparas mellan besök i samma värld. Se [Fillagring](file-storage.md) och exemplen [Idle-spel](examples/world/idle.md) och [Rollspel för en spelare](examples/world/rpg.md).

## HTTP och extern I/O [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Webbförfrågningar | `VRCImageDownloader` / `VRCStringDownloader`, med begränsat stöd och åtkomst till vissa domäner | Den aktuella builden saknar en värdfunktion för HTTP, men lagrar redan världsbehörigheterna `HttpApiAllowed` och `HttpAllowedDomains`. Se [Världsbehörigheter](world-permissions.md) |
| Inläsning av texturer från en URL | `VRCImageDownloader.DownloadImage` | Stöd saknas ännu, så texturerna behöver paketeras med världen |
| Råa nätverkssocklar | Stöd saknas | Stöd saknas |

## Språkfunktioner [#language-features]

| Funktion | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generiska typer och metoder (`List<T>`, `Dictionary<K,V>`) | Stöd enbart för de inbyggda varianterna | Fullt stöd via NativeAOT |
| LINQ | Stöd saknas | Fullt stöd |
| `try` / `catch` / `finally` | Begränsat eller avstängt stöd | Fullt stöd, och undantag kan föras vidare från WASM-modulen till värden |
| `async` / `await` | Stöd saknas | Stöds i C# med en enda tråd, där fortsättningen körs inom samma anrop |
| Egna klasser som inte är skriptkomponenter | Stöds via `[System.Serializable]` enligt särskilda regler | Klassen märks med `[WasmSerialized]` så att fälten serialiseras enligt de vanliga reglerna |
| Gränssnitt | Stöd saknas | Stöds |
| Arv | Endast direkt arv från `UdonSharpBehaviour`, utan abstrakta mellanklasser | Valfria arvskedjor, även med abstrakta mellanklasser |
| `struct` | Delvis stöd | Fullt stöd, även för skrivskyddade strukturer och record-strukturer |
| Delegater / `Action` / `Func` | Stöd saknas | Stöds |
| Osäker kod och pekare | Stöd saknas | WASM blockerar osäker kod och stöder inga råa pekare |
| Reflektion | Emuleras bara för `GetProgramVariable` och `SendCustomEvent` | Avstängd som standard (`IlcDisableReflection=true`) och kan aktiveras per projekt |
| `Span<T>` / `ReadOnlySpan<T>` | Stöd saknas | Fullt stöd, med genomgående användning i sandlådan |

När UdonSharp sätter en gräns går det oftast att använda den vanliga C#-lösningen i WASM. Begränsningar i motsatt riktning är ovanligare.

## Attribut [#attributes]

| UdonSharp-attribut | Motsvarighet i CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Ingen motsvarighet. Skriptet behöver skicka egna nätverksmeddelanden |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Inte tillämpligt |
| `[FieldChangeCallback("PropertyName")]` | Fältet kapslas in i en egenskap vars skrivmetod också utför sidoeffekterna |
| `[RecursiveMethod]` | Attributet behövs inte eftersom WASM stöder vanlig rekursion |
| `[SerializeField]` | Samma beteende som i Unity |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Attributen stöds men tas bort ur WASM-modulen om `UNITY_EDITOR_ATTRIBUTES` saknas bland projektets preprocessorsymboler. Se [Tillgängliga attribut](api/available-attributes.md) |
| `[ExternallyVisible]` | Attributet krävs på alla metoder som värden anropar med namn, exempelvis beständiga lyssnare för Unity-händelser (som Button.onClick), anrop från `CVRInteractable` och animationshändelser. Om attributet saknas får anropet ingen effekt och inget fel rapporteras. Värden hittar livscykelhändelser (`Start`, `Update`, ...) och spelhändelser (`OnPlayerJoined`, `OnPlayerLeft`, ...) via deras namn i uppräkningstyperna, så de behöver inget attribut. Se [Omkoppling av Unity-händelser](unity-events-rewiring.md#externallyvisible-is-required) |

## Vanliga mönster vid portering [#common-porting-patterns]

### Räknare med manuell synkronisering [#manual-sync-counter]

Så här synkroniseras räknaren i Udon.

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

I CVR tilldelas skrivrätten en enda spelare, den med lägst nätverks-ID.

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

Hela CVR-versionen finns som jämförelse i exemplet [Nätverkssynkroniserad räknare](examples/06-networked-counter.md).

### Spelarlista för en resultattavla [#player-list-scoreboard]

Så här hämtas spelarnamnen i Udon.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

I CVR ser motsvarande kod ut så här.

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` fungerar i världar, props och avatarer. En spelarlista som ska hållas aktuell kan uppdateras när spelhändelserna `OnPlayerJoined` och `OnPlayerLeft` utlöses, så att skriptet slipper fråga efter listan med jämna mellanrum.

### Stationer och stolar [#station--chair]

Udon har inbyggda stationer (`VRCStation`). I CVR, som saknar inbyggda stationer, används spelets egna komponenter för stolar och säten, som CCK-komponenten `CVRSeat`. Komponenten kopplas till en `WasmBehaviour` via Unity-händelser och hanterar själva sittandet. WASM-skriptets enda uppgift i kopplingen är att lyssna efter Unity-händelsen.

## Funktioner som kräver anpassning vid portering [#things-that-dont-port-cleanly]

| Funktion i Udon | Motsvarighet i CVR |
| --- | --- |
| Utjämning vid synkronisering | `[UdonSynced(UdonSyncMode.Linear)]` och `Smooth` interpolerar synkroniserade flyttal. CVR saknar en sådan funktion, så skriptet behöver interpolera utifrån lokal tid och mottaget tillstånd |
| VRChats interaktionssystem (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR använder CCK-komponenterna `CVRPointer` och `CVRInteractable`, som kopplas med beständiga anrop via Unity-händelser |
| Stationer | CVR saknar inbyggda stationer. Motsvarande funktion byggs med CCK:s säteskomponenter |
| VRChats Quest-kompatibilitet | Samma WASM-skript levereras på alla plattformar, utan plattformsspecifika varianter |
| Inläsning från URL | CVR har redan världsbehörigheter för HTTP, men bindningen saknas ännu. Tills vidare behöver innehållet paketeras med världen |
| `OnPlayerHeldItemPickupDrop` | Ingen motsvarighet |

## Funktioner i CVR som saknar motsvarighet i Udon [#things-cvr-has-that-udon-doesnt]

| Funktion | Användning och egenskaper |
| --- | --- |
| `FileStorage` | Beständiga spardata per värld |
| Bredare språkstöd för C# | Generiska typer och metoder, LINQ, asynkron kod och fullt stöd för try/catch |
| Händelser för fler uppdateringsfaser | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` körs efter alla system i Unity och CVR |
| `BufferWriter` / `BufferReader` | Kompakt binär paketering av nätverksmeddelanden |
| API:t `WorldPermissions` | Användaren godkänner behörigheter för åtkomst till identitet, HTTP och lagringskvot |
| `CVRInput` med skrivåtkomst (endast för världsskript) | Skriptet kan styra den lokala spelarens insignaler |
| En VM per innehållsrot | Hundratals samverkande skriptkomponenter i en värld kan dela tillstånd utan den extra kostnaden för en separat VM per komponent |
| Serialisering med kodgenerering | Effektivare serialisering än med Udons reflektionsbaserade synkronisering |

## Möjligheten till automatisk kodöversättning [#is-a-translation-layer-feasible]

En automatisk översättning av UdonSharp-kod direkt till WASM är opraktisk eftersom körmiljöerna skiljer sig åt i grunden. Udons ägarskap per GameObject saknar en direkt motsvarighet i WASM. Vilken modell som passar beror på om skrivrätten ska tillhöra en enda spelare, den med lägst nätverks-ID, om den ska tillhöra spelaren som spawnade innehållet eller om ansvaret ska fördelas mellan klienterna. För varje fält med `[UdonSynced]` behöver porteringen ta ställning till hur ofta tillståndet sänds ut, om utskicken ska innehålla ändringar eller hela tillståndet och hur spelare som ansluter senare får aktuella värden. En kodöversättare kan inte fatta de besluten på egen hand. Eftersom Udon dessutom saknar stöd för generiska typer och metoder, LINQ och try/catch används de aldrig i Udon-kod. Kod som förlitar sig på dem riskerar därför att sluta fungera vid portering åt andra hållet.

Den här sidan och [exemplen](/wasm/examples/) kan användas som stöd vid manuell portering. Exemplen visar välbekanta mönster från Udon, som klickräknare, turordning, tillstånd som synkroniseras över nätverket och fillagring. [Skriptvalideraren](validator.mdx) upptäcker vanliga fel vid portering från UdonSharp, som att skriptet läser egenskapen `player.displayName` i stället för att anropa `player.GetUsername()`, använder anrop för ägarskap eller använder typer som saknar bindning.

## Vidare läsning [#related]

I [Arkitektur](architecture.md) beskrivs hur WASM-körmiljön är uppbyggd, medan [Behörigheter](permissions.md) går igenom uppdelningen mellan proplänkaren och världslänkaren och hur ägarkontext och åtkomstomfång kontrolleras. Den fullständiga händelseförteckningen med signaturer finns i [Händelser](events.md), och [Nätverk](networking.md) beskriver hur meddelanden skickas och tas emot. Avsnittet [Exempel](/wasm/examples/) innehåller färdiga mönster att prova för vanliga spelmekaniker. Under [API:er som saknas](api/not-exposed.md) listas vad sandlådan i CVR spärrar.
