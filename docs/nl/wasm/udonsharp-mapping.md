---
title: Van UdonSharp naar WASM
description: "Naslag voor VRChat-makers die scripts overzetten naar CVR WASM, van basisklassen en gebeurtenissen tot netwerkcommunicatie, eigenaarschap en invoer."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Als je uit VRChat komt, kun je veel van je UdonSharp-kennis ook hier gebruiken. UdonSharp compileert een beperkt deel van C# naar de Udon-bytecode van VRChat. CVR WASM ondersteunt meer van C#, compileert via NativeAOT naar WebAssembly en voert de code uit in Wasmtime. In beide gevallen leid je een klasse af van een basisbehaviour en krijg je een API zoals `Player`, gebeurtenissen voor spelers, props en werelden en berichtenverkeer via het netwerk.

Udon synchroniseert velden voor je. In WASM verstuur je zelf berichten om toestand te delen. WASM ondersteunt ook generieke typen, LINQ, overerving, try/catch en binaire serialisatie. Die mogelijkheden biedt Udon niet. In de tabellen hieronder zie je per onderdeel hoe je je script kunt overzetten.

De vergelijking is gebaseerd op UdonSharp (https://github.com/vrchat-community/UdonSharp) en aan de CVR-kant op de stubklassen `CVR` en `WasmScripting` (`Assembly-CSharp.dll`) die bij het WASM-pakket van de CCK zitten.

## Architectuur in grote lijnen

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basisklasse | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (moet `partial` zijn) |
| Runtime | Eigen stackgebaseerde Udon-VM | Wasmtime 34 kan aanroepen onderbreken op basis van epochs |
| Ondersteunde C#-functies | Een deel van C#. Geen generieke typen, LINQ of try/catch en meestal ook geen delegates. | Volledig C# via NativeAOT (generieke typen, LINQ, try/catch en async op één thread) |
| Uitvoer van de compiler | Udon-assembly die is opgeslagen in een `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Verdeling van scripts | Eén `UdonSharpBehaviour` per component | Eén VM per hoofdobject van de content (avatar, prop of wereld), gedeeld door meerdere behaviours |
| Reflectie | Nagebootst met stubs die de compiler genereert | Standaard uitgeschakeld (`<IlcDisableReflection>true</IlcDisableReflection>`). Je kunt reflectie per project aanzetten. |
| Threads | Eén thread | Eén thread (WASM-threads zijn uitgeschakeld) |

Voor de CVR-kant vind je meer uitleg in [Architectuur](architecture.md), [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) en [Een WASM-script schrijven](authoring.md).

## Van basisklasse wisselen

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

Vergeet `partial` niet. Het is verplicht op subklassen van `WasmBehaviour`, omdat de brongenerator een aanvullend deel van de klasse genereert voor de serialisatie (zie [Een WASM-script schrijven](authoring.md#create-a-behaviour)).

## Begrippen

| Begrip | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokale speler | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Andere spelers | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Weergavenaam van de speler | `player.displayName` | `player.GetUsername()` |
| Blijvend gebruikers-ID | `player.userId` (verouderd in de openbare API en niet stabiel tussen sessies) | `player.GetUserId()` vereist het wereldrecht `AccessUserIdentity` |
| Netwerk-ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Wereld of scène | `VRC.SDKBase.Utilities.IsValid(...)` | Vanuit een wereldscript heeft de scène altijd scope "Self". De getters voor de wereld staan op `CVR.World`. |
| Is de speler eigenaar? | `Networking.IsOwner(gameObject)` of `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Er is geen eigenaarschap per GameObject. Elke client kiest in een wereld dezelfde beheerder, de speler met het laagste netwerk-ID (zie [Wie beheert de gedeelde toestand?](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` geeft in de huidige build van het spel geen echte speler terug. In een prop controleer je `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (de speler die de prop heeft gespawnd). |
| Eigenaarschap overdragen | `Networking.SetOwner(player, gameObject)` | Hier is geen ingebouwde functie voor. Als je de speler met het laagste netwerk-ID als beheerder kiest, volgt de overdracht vanzelf in `OnPlayerLeft` wanneer die speler vertrekt. |
| Loggen | `Debug.Log(...)` | `Debug.Log(...)` (handmatig gebonden door `WasmScripting.Bindings.Manual.DebugLinks`) |

De volledige spelers-API staat onder [Player in CVR-hostfuncties](api/cvr-bindings.md#player). De regels voor eigenaarschap en scopes staan in [Rechten](permissions.md).

## Callbacks voor gebeurtenissen

| UdonSharp-gebeurtenis | Equivalent in CVR WASM | Opmerkingen |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Dezelfde namen | WASM biedt ook `PostUpdate`, `PostLateUpdate` en `PostFixedUpdate`, die na de systemen van Unity en CVR draaien (zie [Uitvoeringsvolgorde](events.md#execution-order)). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Dezelfde namen | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Het parametertype verschilt. |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Let op het achtervoegsel `-ed`. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | De methode heeft in CVR één argument. Je krijgt dus niet mee om welke trigger het gaat. Gebruik Unity's `OnTriggerEnter(Collider)` om de gebeurtenis per trigger af te handelen (zie [Spelergebeurtenissen](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Hetzelfde | Fysicagebeurtenis van Unity, werkt op dezelfde manier. |
| `OnCollisionEnter(Collision)` | Hetzelfde | |
| `OnPickup`, `OnDrop` (VRCPickup) | Geen direct equivalent | In CVR koppel je interacties via `CVRPointer` of `CVRInteractable` en opgeslagen UnityEvent-aanroepen. |
| `OnPreSerialization`, `OnDeserialization` | Geen equivalent | Udon synchroniseert automatisch. In CVR gebruik je zelf `Networking.SendMessage` en `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` bestaat, maar `Networking.GetInstanceOwner()` geeft in de huidige build van het spel geen echte speler terug. Kies daarom de speler met het laagste netwerk-ID als beheerder en regel de overdracht in `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | Gebruik `CVRInput`. Lees `CVRInput.GetButtonDown(CVRButton.Jump)` uit in `Update` of abonneer je op `OnInputReady`. |
| `OnAvatarEyeHeightChanged` | Geen direct equivalent | Lees `LocalPlayer.PlayerObject.GetCurrentHeight()` uit en vergelijk de waarde zelf met de vorige. |
| `OnStationEntered(VRCPlayerApi)` | Geen direct equivalent | CVR heeft componenten voor stoelen en zitplaatsen. Een ingebouwde stations-API ontbreekt. |
| `VRCPlayerApi.IsUserInVR()` | Er is geen directe binding. `LocalPlayer.GetPlaySpaceOffset()` geeft wel een aanwijzing. `PlayerSetup.GetPlayerPlaySpaceOffset` geeft `Vector3.zero` terug als `isUsingVr == false`. Op desktop is de waarde dus altijd nul, terwijl de waarde in VR van nul afwijkt zodra je in je speelruimte beweegt. Sta je in VR stil precies in het midden van de trackingruimte, dan is de waarde ook nul. |

De volledige lijst met CVR-gebeurtenissen staat in [Gebeurtenissen](events.md).

## Netwerkcommunicatie

Bij netwerkcommunicatie zijn de verschillen het grootst.

### Hoe Udon toestand via het netwerk deelt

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

Udon regelt de byte-indeling, bepaalt wanneer de serialisatie plaatsvindt en synchroniseert met spelers die later aansluiten. In CVR schrijf je dat deel zelf.

### Hoe CVR toestand via het netwerk deelt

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

Je ontwerpt het protocol, kiest het verzendtype (SendType) en controleert of de afzender de toestand beheert. Volgens het CVR-team blijft het bandbreedteverbruik daardoor voorspelbaar en weet je precies wanneer er berichten worden verstuurd. Je schrijft wel meer vaste code. In het voorbeeld [Gesynchroniseerde teller](examples/06-networked-counter.md) staat de volledige versie. [BufferReader en BufferWriter](api/buffer-reader-writer.md) legt uit hoe je gegevens inpakt. In [Netwerkcommunicatie](networking.md) lees je welke budgetten gelden en wanneer berichten wegvallen.

### Eigenaarschap

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Bereik | Per `GameObject` | Je script kiest één beheerder voor de hele instantie. CVR kiest er zelf geen. |
| Eigenaarschap overnemen | `Networking.SetOwner(player, gameObject)` | Dat kan niet. De speler met het laagste netwerk-ID beheert de toestand. |
| Eigenaarschap opgeven | Automatisch bij vertrek | Automatisch bij vertrek. De speler met het op één na laagste netwerk-ID neemt het beheer over in `OnPlayerLeft`. |
| Eigenaar opvragen | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Je eigen hulpfuncties `GetAuthority()` en `IsAuthority()` gebruiken `Player.GetAllPlayers()`. |
| Gebeurtenis bij overdracht | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`. Geef de vertrekkende speler mee als speler die je overslaat. |

CVR heeft een instantie-eigenaar, maar de script-API kan die in de huidige build van het spel niet uitlezen. `Networking.GetInstanceOwner()` is een tijdelijke implementatie die geen echte speler teruggeeft. `OnInstanceOwnerChange` gaat alleen af bij een wisseling van eigenaar. Deze twee functies zijn daardoor ongeschikt om de beheerder te bepalen. In [Wie beheert de gedeelde toestand?](networking.md#authority-patterns) staat de hulpfunctie die de speler met het laagste netwerk-ID kiest. Netwerk-ID's zijn op elke client hetzelfde, maar de volgorde van `Player.GetAllPlayers()` kan verschillen. Deel rollen dus nooit uit op basis van de positie in die lijst.

Bij props controleer je met `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` of je de prop zelf hebt gespawnd. Avatarscripts krijgen in de huidige client eigenaarscontext `None` (zie [Rechten](permissions.md)).

### Eigen gebeurtenissen tussen clients versturen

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

Wil je het bericht alleen naar de beheerder sturen, haal dan de speler op met je hulpfunctie `GetAuthority()` en geef `new short[] { owner.GetNetworkId() }` mee als `playerIds`.

## Invoer

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (werkt in U#, al legt VRC beperkingen op) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRC-invoergebeurtenissen (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Lees `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` enzovoort uit in `Update`. |
| Invoer instellen via `UdonInputEventArgs.floatValue` | Schrijf met `CVRInput.SetMovement(...)`. Dat heeft alleen effect vanuit wereldscripts. |

In [CVR-invoer](api/cvr-input.md) lees je hoe het geheugen met twee buffers werkt en welke scripts mogen schrijven.

## Opslag

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Blijvende opslag per wereld | Geen ingebouwde opslag. Als omweg kun je URL/VRCString via externe diensten gebruiken. | `WasmScripting.FileStorage` werkt alleen in werelden, met een opslagquotum per wereld. Bestanden zijn versleuteld op schijf. |
| Blijvende opslag per speler | Geen ingebouwde opslag | Gebruik dezelfde bestandsopslag en deel je opslagbestand in op basis van `Player.GetUserId()`. |
| Toestand tijdens een sessie | Velden met `[UdonSynced]` | `[WasmSerialized]` op privévelden, met `Networking.SendMessage` voor synchronisatie tussen clients. |

Met de opslag van CVR kun je gegevens binnen één wereld tussen sessies bewaren. Zie [Bestandsopslag](file-storage.md) en de voorbeelden [Idle-spel](examples/world/idle.md) en [RPG voor één speler](examples/world/rpg.md).

## HTTP en externe I/O

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Webverzoeken | `VRCImageDownloader` / `VRCStringDownloader`, met beperkte mogelijkheden en alleen voor toegestane domeinen | Deze build heeft geen HTTP-hostfunctie. De wereldrechten `HttpApiAllowed` en `HttpAllowedDomains` worden al wel opgeslagen. Zie [Wereldrechten](world-permissions.md). |
| Texturen laden vanaf een URL | `VRCImageDownloader.DownloadImage` | Nog niet mogelijk. Lever de texturen mee met de wereld. |
| Ruwe sockets | Niet mogelijk | Niet mogelijk |

## Taalfuncties

| Functie | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generieke typen (`List<T>`, `Dictionary<K,V>`) | Beperkt tot ingebouwde generieke typen. | Volledig ondersteund via NativeAOT. |
| LINQ | Niet ondersteund | Volledig ondersteund |
| `try` / `catch` / `finally` | Beperkt of uitgeschakeld | Volledig ondersteund. Uitzonderingen gaan vanuit WASM terug naar de host. |
| `async` / `await` | Niet ondersteund | Ondersteund in C#, op één thread. De uitvoering wordt binnen dezelfde aanroep hervat. |
| Eigen klassen (zonder behaviour) | Via `[System.Serializable]`, met specifieke regels | Via `[WasmSerialized]` op de klasse. Voor de velden gelden de gewone serialisatieregels. |
| Interfaces | Niet ondersteund | Ondersteund |
| Overerving | Alleen directe subklassen van `UdonSharpBehaviour`, zonder abstracte tussenklassen | Vrije overervingshiërarchie, ook met abstracte tussenklassen |
| `struct` | Gedeeltelijk ondersteund | Volledig ondersteund, inclusief readonly structs en record structs. |
| Delegates / `Action` / `Func` | Niet ondersteund | Ondersteund |
| Unsafe-code en pointers | Niet ondersteund | WASM blokkeert deze functies en heeft geen ruwe pointers. |
| Reflectie | Alleen nagebootst voor `GetProgramVariable` en `SendCustomEvent` | Standaard uitgeschakeld (`IlcDisableReflection=true`). Je kunt reflectie per project aanzetten. |
| `Span<T>` / `ReadOnlySpan<T>` | Niet ondersteund | Volledig ondersteund en op veel plekken in de sandbox gebruikt. |

Loop je tegen een beperking van UdonSharp aan, dan werkt de gewone C#-variant waarschijnlijk wel in WASM. Het omgekeerde komt minder vaak voor.

## Attributen

| UdonSharp-attribuut | Equivalent in CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Geen equivalent. Verstuur zelf netwerkberichten. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Niet van toepassing |
| `[FieldChangeCallback("PropertyName")]` | Gebruik een eigenschap om het veld heen en laat de setter het gewenste neveneffect uitvoeren. |
| `[RecursiveMethod]` | Overbodig, WASM ondersteunt gewone recursie. |
| `[SerializeField]` | Werkt hetzelfde als in Unity. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Ondersteund, maar deze attributen worden uit de WASM-module verwijderd tenzij je `UNITY_EDITOR_ATTRIBUTES` toevoegt aan de definitiesymbolen van het project. Zie [Beschikbare attributen](api/available-attributes.md). |
| `[ExternallyVisible]` | Verplicht voor elke methode die de host op naam aanroept, bijvoorbeeld via een opgeslagen UnityEvent-aanroep (Button.onClick enzovoort), `CVRInteractable` of een animatiegebeurtenis. Zonder dit attribuut doet de aanroep niets en krijg je geen melding. Gebeurtenissen van de levenscyclus (`Start`, `Update`, ...) en spelgebeurtenissen (`OnPlayerJoined`, `OnPlayerLeft`, ...) worden op naam in de enums opgezocht en hebben het attribuut niet nodig. Zie [Unity-gebeurtenissen omleiden](unity-events-rewiring.md#externallyvisible-is-required). |

## Veelvoorkomende voorbeelden bij het overzetten

### Teller met handmatige synchronisatie

In Udon ziet de code er zo uit.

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

In CVR laat je alleen de speler met het laagste netwerk-ID de teller wijzigen.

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

Het voorbeeld [Gesynchroniseerde teller](examples/06-networked-counter.md) bevat de volledige CVR-versie, zodat je beide versies kunt vergelijken.

### Scorebord met spelerslijst

In Udon ziet de code er zo uit.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

In CVR haal je de spelerslijst op met één aanroep.

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` werkt in werelden, props en avatars. Houd je zelf een lijst bij, werk die dan bij op de spelgebeurtenissen `OnPlayerJoined` en `OnPlayerLeft` in plaats van de lijst steeds opnieuw op te vragen.

### Station of stoel

Udon heeft ingebouwde stations (`VRCStation`). In CVR gebruik je de componenten voor stoelen en zitplaatsen, zoals `CVRSeat` in de CCK. Koppel ze via UnityEvents aan een `WasmBehaviour`. De component regelt het zitten. Je WASM-script luistert alleen naar de UnityEvent.

## Wat je niet rechtstreeks kunt overzetten

| Udon-functie | Hoe het in CVR werkt |
| --- | --- |
| Vloeiende synchronisatie in Udon | `[UdonSynced(UdonSyncMode.Linear)]` en `Smooth` interpoleren gesynchroniseerde floatwaarden. In CVR regel je de interpolatie zelf op basis van de lokale timing en de ontvangen toestand. |
| Interactielaag van VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR gebruikt de CCK-componenten `CVRPointer` en `CVRInteractable`, gekoppeld via opgeslagen UnityEvent-aanroepen. |
| Stations | CVR heeft geen ingebouwde stations. Gebruik de CCK-componenten voor zitplaatsen. |
| Quest-compatibiliteit in VRChat | Op elk platform draait hetzelfde WASM-script. Er zijn geen varianten per platform. |
| Laden vanaf een URL | CVR heeft de vlaggen voor de wereldrechten al, maar nog geen HTTP-binding. Pas je script voorlopig aan zodat het meegeleverde content gebruikt in plaats van downloads. |
| `OnPlayerHeldItemPickupDrop` | Geen equivalent. |

## Wat CVR wel biedt en Udon niet

| Functie | Wat je ermee kunt |
| --- | --- |
| `FileStorage` | Opgeslagen gegevens per wereld bewaren tussen sessies. |
| Brede C#-ondersteuning | Generieke typen, LINQ, async en volledige try/catch-ondersteuning gebruiken. |
| Gebeurtenissen later in de uitvoeringsvolgorde | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` draaien na alle systemen van Unity en CVR. |
| `BufferWriter` / `BufferReader` | Gegevens compact inpakken als binaire netwerkberichten. |
| `WorldPermissions`-API | De gebruiker bepaalt welke rechten de wereld krijgt voor identiteit, HTTP en het opslagquotum. |
| `CVRInput` met schrijftoegang (alleen wereldscripts) | De invoer van de lokale speler vanuit je script aansturen. |
| Eén VM per hoofdobject van de content | Een wereld kan honderden behaviours in dezelfde VM laten samenwerken en toestand laten delen, zonder de extra kosten van een VM per component. |
| Serialisatie via een brongenerator | Efficiënter dan de synchronisatie via reflectie in Udon. |

## Is een automatische vertaallaag haalbaar?

Een programma dat UdonSharp-code letterlijk naar WASM vertaalt is weinig praktisch, omdat de runtimes fundamenteel verschillen. Voor eigenaarschap per GameObject in Udon is er geen rechtstreeks equivalent in WASM. De juiste aanpak hangt af van wat je wilt. Je kunt één speler met het laagste netwerk-ID de toestand laten beheren, die taak geven aan de speler die de prop heeft gespawnd of de taak verdelen over de clients. Voor elk veld met `[UdonSynced]` moet je keuzes maken die een vertaalprogramma niet kan raden. Denk aan hoe vaak je een broadcast stuurt, of je wijzigingen of een volledige momentopname verstuurt en hoe je spelers synchroniseert die later aansluiten. Udon ondersteunt geen generieke typen, LINQ of try/catch, dus Udon-code gebruikt die mogelijkheden nooit. Bij het overzetten in de andere richting kan code die ze gebruikt stukgaan.

Je kunt scripts wel met de hand overzetten aan de hand van deze pagina en de voorbeelden. De [voorbeelden](/wasm/examples/) laten patronen zien die je uit Udon kent, zoals een klikteller, spelen in beurten, gedeelde toestand via het netwerk en bestandsopslag. De [scriptvalidator](validator.mdx) wijst op gebruikelijke fouten bij het overzetten vanuit UdonSharp, zoals hoe je eigenschappen uitleest (`player.displayName` in plaats van `player.GetUsername()`), aanroepen voor eigenaarschap en typen zonder binding.

## Zie ook

[Architectuur](architecture.md) beschrijft hoe de WASM-runtime in elkaar zit. [Rechten](permissions.md) gaat in op de twee linkers en de eigenaars- en scopecontroles. [Gebeurtenissen](events.md) bevat alle gebeurtenissen met hun signatuur. In [Netwerkcommunicatie](networking.md) lees je hoe je berichten verstuurt en ontvangt. In [Voorbeelden](/wasm/examples/) vind je scripts voor veelvoorkomende spelmechanieken die je meteen kunt testen. [Niet beschikbaar](api/not-exposed.md) laat zien wat de sandbox in CVR blokkeert.
