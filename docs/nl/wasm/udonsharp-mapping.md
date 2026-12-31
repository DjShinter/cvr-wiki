---
title: Van UdonSharp naar WASM
description: "Naslag voor VRChat-makers: equivalenten in CVR WASM voor UdonSharp-basisklassen, gebeurtenissen, netwerkcommunicatie, eigenaarschap en invoer."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

Veel van de kennis die makers in VRChat met UdonSharp opdoen, komt ook van pas bij CVR WASM. UdonSharp compileert een beperkt deel van C# naar de Udon-bytecode van VRChat, terwijl CVR WASM vrijwel heel C# naar WebAssembly compileert. Het spel voert de code uit in een sandbox met een tijdslimiet per aanroep. In beide omgevingen erft het script van een basisklasse en beschikt het over een API zoals `Player`, gebeurtenissen voor spelers, props en werelden en netwerkberichten.

De grootste verschillen zitten in de synchronisatie en de taalondersteuning. Udon synchroniseert velden automatisch, terwijl WASM-scripts voor alle gedeelde toestand zelf berichten moeten versturen. WASM ondersteunt bovendien generieke typen, LINQ, overerving, try/catch en binaire serialisatie, die bij Udon ontbreken. De onderstaande tabellen laten zien hoe scripts onderdeel voor onderdeel zijn over te zetten.

De vergelijking berust op UdonSharp (https://github.com/vrchat-community/UdonSharp) en, aan de kant van CVR, op de klassen `CVR` en `WasmScripting` waartegen scripts worden gecompileerd. Deze worden meegeleverd met de WASM-module van de CCK.

## Architectuuroverzicht [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basisklasse | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (de subklasse moet `partial` zijn) |
| Runtime | Eigen Udon-VM die op een stack werkt | WebAssembly in een sandbox met een tijdslimiet per aanroep (zie [Limieten](limits.md#compute-budget)) |
| Ondersteunde C#-functies | Beperkt tot een deel van C#, zonder generieke typen, LINQ of try/catch en doorgaans zonder delegates | Vrijwel heel C#, vooraf gecompileerd (generieke typen, LINQ, try/catch, async op één thread) |
| Uitvoer van de compiler | Udon-assembly in een `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Verdeling van scripts | Eén `UdonSharpBehaviour` per component | Eén scriptmodule per content (wereld, prop of avatar), die alle scriptinstanties delen, met één rekenbudget en één netwerkkanaal |
| Reflectie | De compiler bootst reflectie na met gegenereerde stubs. | Standaard uitgeschakeld. Schakel `enableReflection` op de `CCKWasmProjectDescriptor` in. De module wordt daardoor groter. |
| Threads | Eén thread | Eén thread, zonder workerthreads |

[Architectuur](architecture.md), [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) en [Ontwikkeling van WASM-scripts](authoring.md) gaan dieper in op elk van deze aspecten van CVR WASM.

## Basisklassen in UdonSharp en CVR WASM [#base-class-mapping]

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

De aanduiding `partial` wordt vaak vergeten. Die is verplicht op subklassen van `WasmBehaviour`, omdat de CCK het aanvullende deel van de klasse genereert dat de waarden uit de Inspector herstelt en gebeurtenissen afhandelt (zie [Ontwikkeling van WASM-scripts](authoring.md#create-a-behaviour)).

## Begrippen [#concepts]

| Begrip | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokale speler | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Andere spelers | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Weergavenaam van de speler | `player.displayName` | `player.GetUsername()` |
| Blijvend gebruikers-ID | `player.userId` (verouderd in de openbare API en niet stabiel tussen sessies) | Voor `player.GetUserId()` is het wereldrecht `AccessUserIdentity` vereist. |
| Netwerk-ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Vernietigde objecten | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` of `obj.IsDestroyed()`. Een wereldscript mag alles in de eigen wereldscène wijzigen. |
| Eigenaarscontrole | `Networking.IsOwner(gameObject)` of `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | CVR kent geen eigenaarschap per GameObject. In een wereld kiest elke client zelf dezelfde speler die de toestand bepaalt, namelijk de speler met het laagste netwerk-ID (zie [Keuze van de speler die de toestand bepaalt](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` geeft in de huidige build van het spel geen echte speler terug. In een prop geldt `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` voor de speler die de prop heeft gespawnd. |
| Overdracht van eigenaarschap | `Networking.SetOwner(player, gameObject)` | Geen rechtstreeks equivalent. Als het laagste netwerk-ID bepaalt welke speler de toestand beheert, volgt de overdracht vanzelf in `OnPlayerLeft` zodra die speler vertrekt. |
| Logmeldingen | `Debug.Log(...)` | `Debug.Log(...)`, schrijft naar `Player.log` van het spel (zie [Compileerfouten en foutopsporing](errors-and-debugging.md#where-the-log-is)). |

De volledige spelers-API staat onder [Player in de CVR-API](api/cvr-bindings.md#player). [Rechten](permissions.md) beschrijft de regels voor eigenaarschap en scopes.

## Callbacks voor gebeurtenissen [#event-callbacks]

| UdonSharp-gebeurtenis | Equivalent in CVR WASM | Toelichting |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Dezelfde namen | WASM biedt ook `PostUpdate`, `PostLateUpdate` en `PostFixedUpdate` om code na de systemen van Unity en CVR uit te voeren (zie [Uitvoeringsvolgorde](events.md#execution-order)). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Dezelfde namen | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | De parameter heeft een ander type. |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | De naam van de CVR-methode eindigt op `-ed`. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | In CVR krijgt deze methode maar één argument, waardoor niet bekend is welke collider de speler is binnengegaan. Ook wordt `OnTriggerEnter(Collider)` van Unity nooit aangeroepen voor spelercolliders. Plaats elke triggerzone op een afzonderlijk GameObject met een eigen script (zie [Spelergebeurtenissen](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Dezelfde methode | Fysicagebeurtenis van Unity met dezelfde werking |
| `OnCollisionEnter(Collision)` | Dezelfde methode | |
| `OnPickup`, `OnDrop` (VRCPickup) | Geen rechtstreeks equivalent | In CVR lopen interacties via `CVRPointer` of `CVRInteractable`, gekoppeld met opgeslagen UnityEvent-aanroepen. |
| `OnPreSerialization`, `OnDeserialization` | Geen equivalent | Udon synchroniseert automatisch. CVR-scripts versturen en ontvangen zelf berichten via `Networking.SendMessage` en `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | CVR biedt `OnInstanceOwnerChange(CVR.Player)`, maar `Networking.GetInstanceOwner()` geeft in de huidige build van het spel geen echte speler terug. Laat daarom de speler met het laagste netwerk-ID de toestand bepalen en regel de overdracht in `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | Gebruik `CVRInput` en lees `CVRInput.GetButtonDown(CVRButton.Jump)` uit in `Update` of registreer een callback voor `OnInputReady`. |
| `OnAvatarEyeHeightChanged` | Geen rechtstreeks equivalent | Vraag de hoogte op met `LocalPlayer.PlayerObject.GetCurrentHeight()` en vergelijk de uitkomst met de vorige waarde. |
| `OnStationEntered(VRCPlayerApi)` | Geen rechtstreeks equivalent | CVR werkt met componenten voor stoelen en zitplaatsen en heeft geen ingebouwde API voor stations. |
| `VRCPlayerApi.IsUserInVR()` | Geen rechtstreeks equivalent. `LocalPlayer.GetPlaySpaceOffset()` kan als indicatie dienen. Het spel geeft in desktopmodus altijd een offset van nul terug. Bij een VR-speler wijkt de offset af van nul zodra de speler zich in de speelruimte verplaatst. Bij een VR-speler die precies in het midden van de trackingruimte stilstaat, is de waarde eveneens nul. |

[Gebeurtenissen](events.md) bevat het volledige overzicht van CVR-gebeurtenissen.

## Netwerkcommunicatie [#networking]

De grootste verschillen tussen Udon en CVR zitten in de netwerkcommunicatie.

### Gedeelde toestand in Udon [#networked-state-udons-approach]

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

Udon regelt het berichtformaat, het moment van serialisatie en de synchronisatie voor spelers die later aansluiten. In CVR moet het script die taken zelf uitvoeren.

### Gedeelde toestand in CVR [#networked-state-cvrs-approach]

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

Het script bepaalt het protocol, kiest de SendType en controleert of de afzender de toestand mag bepalen. Het CVR-team beschouwt dit als een voordeel, omdat het bandbreedtegebruik voorspelbaar blijft en er geen onverwacht netwerkverkeer ontstaat. Wel is er meer standaardcode nodig. Het voorbeeld [Gesynchroniseerde teller](examples/06-networked-counter.md) bevat een volledige versie. [BufferReader en BufferWriter](api/buffer-reader-writer.md) behandelt het verpakken van gegevens en [Netwerkcommunicatie](networking.md) beschrijft de budgetten en de voorwaarden waaronder berichten worden verworpen.

### Eigenaarschap [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Niveau | Per `GameObject` | Geen ingebouwde regeling. Het script wijst één speler aan die de toestand voor de hele instantie bepaalt. |
| Eigenaarschap overnemen | `Networking.SetOwner(player, gameObject)` | Kan niet. De speler met het laagste netwerk-ID bepaalt de toestand. |
| Eigenaarschap opgeven | Automatisch bij het verbreken van de verbinding | Automatisch bij het verbreken van de verbinding. De speler met het volgende laagste netwerk-ID neemt de taak over in `OnPlayerLeft`. |
| Eigenaarschap opvragen | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Zelfgeschreven hulpfuncties `GetAuthority()` / `IsAuthority()` op basis van `Player.GetAllPlayers()` |
| Gebeurtenis voor overdracht | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, waarbij de vertrekkende speler wordt uitgesloten |

CVR heeft wel een instantie-eigenaar, maar de script-API kan die in de huidige build van het spel niet opvragen. `Networking.GetInstanceOwner()` is een tijdelijke aanduiding die geen echte speler teruggeeft en `OnInstanceOwnerChange` treedt alleen op bij een wijziging. Beide zijn daardoor ongeschikt om te bepalen welke speler de toestand beheert. [Keuze van de speler die de toestand bepaalt](networking.md#authority-patterns) beschrijft de vervangende hulpfunctie op basis van het laagste netwerk-ID. De netwerk-ID's zijn op alle clients gelijk, maar de volgorde van `Player.GetAllPlayers()` verschilt. Wijs daarom nooit rollen toe op basis van de positie in de lijst.

Voor props controleert `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` of de lokale speler de prop heeft gespawnd. Voor avatarscripts is de eigenaarscontext in de huidige client `None` (zie [Rechten](permissions.md)).

### Eigen gebeurtenissen tussen clients [#custom-events-across-clients]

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

Stuur een bericht alleen naar de speler die de toestand bepaalt door die speler op te vragen met de hulpfunctie `GetAuthority()` en `new short[] { owner.GetNetworkId() }` mee te geven als `playerIds`.

## Invoer [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (werkt in U#, al stelt VRC beperkingen) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`, vergeleken met `WasButtonDown` om een druk op de knop te detecteren (`WasPressedThisFrame` reageert in de huidige CCK-module ook bij het loslaten) |
| VRC-invoergebeurtenissen (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Lees `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` enzovoort uit in `Update`. |
| Invoer instellen via `UdonInputEventArgs.floatValue` | Stel de invoer in met `CVRInput.SetMovement(...)`. Dit heeft alleen effect vanuit wereldscripts. |

[CVR-invoer](api/cvr-input.md) legt uit wanneer invoerwaarden worden bijgewerkt en welke scripts ze mogen instellen.

## Opslag [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Permanente opslag per wereld | Geen ingebouwde voorziening. Omweg via URL/VRCString met externe diensten. | `WasmScripting.FileStorage`, alleen voor wereldscripts nadat de speler toestemming heeft gegeven en binnen het door die speler gekozen opslagquotum |
| Permanente opslag per speler | Geen ingebouwde voorziening | Inbegrepen bij de bovenstaande opslag. De bestanden staan op de eigen computer van elke speler, zodat alle gegevens al per speler worden opgeslagen. |
| Toestand tijdens een sessie | Velden met `[UdonSynced]` | Gewone velden die elke client zelf bijhoudt, met `Networking.SendMessage` om de waarden te delen |

Voor permanente opslag binnen één wereld biedt de bestandsopslag van CVR een groot voordeel. Zie [Bestandsopslag](file-storage.md) en de voorbeelden [Idle-spel](examples/world/idle.md) en [RPG](examples/world/rpg.md).

## HTTP en externe I/O [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Webverzoeken | `VRCImageDownloader` / `VRCStringDownloader`, met beperkingen en domeincontrole | De huidige build van het spel biedt geen HTTP-API voor scripts. De wereldrechten `HttpApiAllowed` en `HttpAllowedDomains` bestaan, maar worden alleen opgeslagen. Zie [Wereldrechten](world-permissions.md). |
| Texturen laden vanaf een URL | `VRCImageDownloader.DownloadImage` | Nog niet mogelijk. Lever de texturen mee met de wereld. |
| Directe socketverbindingen | Niet mogelijk | Niet mogelijk |

## Taalfuncties [#language-features]

| Functie | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generieke typen (`List<T>`, `Dictionary<K,V>`) | Gedeeltelijk, alleen ingebouwde generieke typen | Volledig ondersteund (via NativeAOT) |
| LINQ | Niet ondersteund | Volledig ondersteund |
| `try` / `catch` / `finally` | Beperkt of uitgeschakeld | Volledig ondersteund. Vang `Exception` af en lees `e.GetBaseException()` uit, omdat fouten in het spel en Debug-builds het type van de uitzondering veranderen (zie [Uitzonderingen in scripts](errors-and-debugging.md#exceptions-in-your-script)). |
| `async` / `await` | Niet ondersteund | Compileert, maar alles wordt op één thread uitgevoerd, zodat er geen werk parallel wordt uitgevoerd. |
| Eigen klassen (geen scriptinstanties) | Via `[System.Serializable]` met specifieke regels | Markeer de klasse of struct met `[System.Serializable]` en `partial`. Elk veld moet zelf serialiseerbaar zijn, anders wordt het hele type overgeslagen (zie [Serialisatie](serialization.md#your-own-classes-and-structs)). Een klasse met `[WasmSerialized]` kan ook worden gebouwd, maar Unity toont het veld dan niet en slaat het ook niet op. |
| Interfaces | Niet ondersteund | Ondersteund |
| Overerving | Alleen rechtstreekse subklassen van `UdonSharpBehaviour` (geen tussenliggende abstracte typen) | Vrije overervingsketen, inclusief tussenliggende abstracte typen |
| `struct` | Gedeeltelijk | Volledig ondersteund, inclusief readonly structs en record structs |
| Delegates / `Action` / `Func` | Niet ondersteund | Ondersteund |
| Unsafe / pointers | Niet ondersteund | Toegestaan, pointers wijzen naar het eigen geheugen van het script. |
| Reflectie | Alleen nagebootst voor `GetProgramVariable` en `SendCustomEvent` | Standaard uitgeschakeld. Met `enableReflection` op de `CCKWasmProjectDescriptor` is reflectie in te schakelen. |
| `Span<T>` / `ReadOnlySpan<T>` | Niet ondersteund | Volledig ondersteund. Netwerkberichten en bestandsinhoud komen binnen als spans. |

Als vuistregel geldt dat gewone C#-code voor iets wat UdonSharp niet ondersteunt, waarschijnlijk wel werkt in WASM. Het omgekeerde komt minder vaak voor.

## Attributen [#attributes]

| UdonSharp-attribuut | Equivalent in CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Geen equivalent. Regel de synchronisatie zelf via netwerkberichten. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Niet van toepassing |
| `[FieldChangeCallback("PropertyName")]` | Maak een eigenschap voor het veld en laat de setter de gewenste neveneffecten uitvoeren. |
| `[RecursiveMethod]` | Dit attribuut is overbodig omdat WASM gewone recursie ondersteunt. |
| `[SerializeField]` | De werking is gelijk aan die in Unity. Het private veld verschijnt in de Inspector en de waarde komt beschikbaar in het script. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Deze attributen worden ondersteund, maar blijven alleen in de WASM-module als `UNITY_EDITOR_ATTRIBUTES` als preprocessorsymbool voor het project is ingesteld. Zie [Beschikbare attributen](api/available-attributes.md). |
| `[ExternallyVisible]` | Verplicht op elke methode die het spel op naam aanroept, zoals methoden waarnaar opgeslagen UnityEvent-listeners (Button.onClick enzovoort) verwijzen en methoden die via Method Call-acties van `CVRInteractable` worden aangeroepen. De methode moet openbaar zijn en geen argument of één argument van het type `int`, `float`, `string`, `bool` of `Object` accepteren. Zonder het attribuut heeft de aanroep geen effect en verschijnt geen melding. Animatiegebeurtenissen kunnen een script niet rechtstreeks aanroepen, omdat het spel alle animatiegebeurtenissen verwijdert, behalve die op een korte ingebouwde lijst. Noem de gebeurtenis `CustomTrigger` en plaats een `CVRInteractable` op het object van de Animator, met een On Custom Trigger-actie die een Method Call uitvoert. Het spel vindt levenscyclusgebeurtenissen (`Start`, `Update`, ...) en spelgebeurtenissen (`OnPlayerJoined`, `OnPlayerLeft`, ...) op naam, zodat het attribuut daarvoor niet nodig is. Zie [Scriptaanroepen vanuit UnityEvents](unity-events-rewiring.md#externallyvisible-is-required). |

## Veelvoorkomende patronen bij het overzetten [#common-porting-patterns]

### Teller met handmatige synchronisatie [#manual-sync-counter]

In Udon:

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

In CVR bepaalt één speler de toestand, namelijk de speler met het laagste netwerk-ID:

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

Het voorbeeld [Gesynchroniseerde teller](examples/06-networked-counter.md) behandelt stap voor stap hoe één speler de toestand bepaalt.

### Scorebord met spelerslijst [#player-list-scoreboard]

In Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

In CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` werkt in werelden, props en avatars. Als het script zelf een lijst bijhoudt, werk die dan bij op basis van de spelgebeurtenissen `OnPlayerJoined` en `OnPlayerLeft` in plaats van de lijst telkens opnieuw op te vragen.

### Stations en stoelen [#station--chair]

Udon biedt ingebouwde stations (`VRCStation`). CVR gebruikt daarvoor eigen componenten voor stoelen en zitplaatsen, zoals `CVRSeat` uit de CCK. Koppel die componenten via UnityEvents aan een `WasmBehaviour`. De component handelt het zitten af en het WASM-script luistert alleen naar de UnityEvent.

## Udon-functies zonder rechtstreeks equivalent [#things-that-dont-port-cleanly]

| Udon-functie | Aanpak in CVR |
| --- | --- |
| Interpolatie van gesynchroniseerde waarden | `[UdonSynced(UdonSyncMode.Linear)]` en `Smooth` interpoleren gesynchroniseerde floatwaarden. CVR biedt geen equivalent. Laat het script interpoleren op basis van de lokale timing en de ontvangen toestand. |
| Interactielaag van VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR gebruikt de CCK-componenten `CVRPointer` en `CVRInteractable` met opgeslagen UnityEvent-aanroepen. |
| Stations | CVR heeft geen ingebouwde stations. Gebruik de CCK-componenten voor zitplaatsen. |
| Quest-compatibiliteit in VRChat | WASM-scripts worden op elk platform in dezelfde vorm geleverd, zonder afzonderlijke platformvarianten. |
| Laden vanaf een URL | CVR biedt nog geen HTTP-API voor scripts, alleen de bijbehorende vlaggen voor wereldrechten. Pas downloads voorlopig aan om meegeleverde content te gebruiken. |
| `OnPlayerHeldItemPickupDrop` | Geen equivalent. |

## CVR-functies zonder Udon-equivalent [#things-cvr-has-that-udon-doesnt]

| Functie | Mogelijkheden |
| --- | --- |
| `FileStorage` | Opgeslagen gegevens per wereld tussen sessies bewaren |
| Ruimere C#-ondersteuning | Generieke typen, LINQ en async, met volledige ondersteuning voor try/catch |
| Extra gebeurtenissen in de uitvoeringsvolgorde | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` uitvoeren nadat alle systemen van Unity en CVR zijn uitgevoerd |
| `BufferWriter` / `BufferReader` | Gegevens compact verpakken in binaire netwerkberichten |
| `WorldPermissions`-API | De speler bepaalt per wereld welke rechten de wereld krijgt voor echte gebruikers-ID's en bestandsopslag, inclusief het opslagquotum. |
| `CVRInput` met schrijftoegang (alleen wereldscripts) | De invoer van de lokale speler vanuit een script aansturen |
| Eén scriptmodule per content (in plaats van per component) | Scriptinstanties in een wereld delen rechtstreeks hun toestand, zonder een apart programma per component. |
| Inspectorwaarden vastgelegd tijdens de build | Veldwaarden uit de Inspector komen zonder reflectie beschikbaar in het script. |

## Haalbaarheid van een automatische vertaallaag [#is-a-translation-layer-feasible]

Door de fundamentele verschillen tussen de runtimes is een letterlijke codevertaler van UdonSharp naar WASM weinig praktisch. Voor het eigenaarschap per GameObject in Udon bestaat geen rechtstreeks WASM-equivalent. Welke aanpak past, hangt af van wie de toestand moet bepalen. Die taak kan bij één speler liggen (met het laagste netwerk-ID), bij de speler die de prop heeft gespawnd of verdeeld zijn over gelijkwaardige clients. Voor elk veld met `[UdonSynced]` zijn ontwerpkeuzes nodig die een codevertaler niet kan raden, zoals hoe vaak een broadcast wordt verstuurd, of die alleen wijzigingen of een volledige momentopname bevat en hoe spelers die later aansluiten worden gesynchroniseerd. Udon schakelt generieke typen, LINQ en try/catch uit, zodat Udon-code die functies nooit gebruikt. Bij het overzetten in de omgekeerde richting kan code daardoor stukgaan.

Handmatig overzetten is wel haalbaar aan de hand van deze pagina en de voorbeelden. De [voorbeelden](/wasm/examples/) werken bekende Udon-patronen uit, zoals een klikteller, een beurtspel, gedeelde toestand via het netwerk en bestandsopslag. De [scriptvalidator](validator.mdx) signaleert veelvoorkomende fouten bij het overzetten vanuit UdonSharp, zoals het uitlezen van een eigenschap met `player.displayName` waar `player.GetUsername()` nodig is, aanroepen voor eigenaarschap en het gebruik van typen zonder binding.

## Verwante onderwerpen [#related]

[Architectuur](architecture.md) beschrijft de opbouw van de WASM-runtime. [Rechten](permissions.md) behandelt welke aanroepen werelden, props en avatars mogen uitvoeren en tot welke objecten ze toegang hebben. [Gebeurtenissen](events.md) bevat het volledige overzicht met signaturen en [Netwerkcommunicatie](networking.md) legt uit hoe scripts berichten versturen en ontvangen. [Voorbeelden](/wasm/examples/) bevat scripts voor veelvoorkomende spelmechanieken die direct te testen zijn. [Niet beschikbaar](api/not-exposed.md) vermeldt wat de sandbox in CVR blokkeert.
