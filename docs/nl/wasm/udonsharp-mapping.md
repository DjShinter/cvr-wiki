---
title: Van UdonSharp naar WASM
description: "Naslag voor het overzetten van VRChat-scripts naar CVR WASM, met de equivalenten voor UdonSharp-basisklassen, gebeurtenissen, netwerkcommunicatie, eigenaarschap en invoer."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Veel van de kennis die makers in VRChat met UdonSharp opdoen, komt ook van pas bij CVR WASM. UdonSharp compileert een beperkt deel van C# naar de Udon-bytecode van VRChat, terwijl CVR WASM via NativeAOT een groter deel van C# naar WebAssembly compileert en de code in Wasmtime uitvoert. In beide omgevingen erft het script van een basisklasse en beschikt het over een spelers-API zoals `Player`, gebeurtenissen voor spelers, props en werelden en netwerkberichten.

De grootste verschillen zitten in de synchronisatie en de taalondersteuning. Udon synchroniseert velden automatisch, terwijl WASM-scripts voor alle gedeelde toestand zelf berichten moeten versturen. WASM ondersteunt bovendien generieke typen, LINQ, overerving, try/catch en binaire serialisatie, die bij Udon ontbreken. De tabellen geven per onderdeel aan hoe een UdonSharp-script naar CVR WASM kan worden overgezet.

De vergelijking berust op UdonSharp (https://github.com/vrchat-community/UdonSharp) en op de stubklassen `CVR` en `WasmScripting` (`Assembly-CSharp.dll`) uit het WASM-pakket van de CCK.

## Architectuuroverzicht [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basisklasse | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (de subklasse moet `partial` zijn) |
| Runtime | Eigen Udon-VM die op een stack werkt | Wasmtime 34 met onderbreking van de uitvoering op basis van epochs |
| Ondersteunde C#-functies | Beperkt tot een deel van C#, zonder generieke typen, LINQ of try/catch en doorgaans zonder delegates | Volledige C#-ondersteuning via NativeAOT, met generieke typen, LINQ, try/catch en async op één thread |
| Uitvoer van de compiler | Udon-assembly in een `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Verdeling van scripts | Eén `UdonSharpBehaviour` per component | Meerdere scriptinstanties delen één VM per hoofdobject van de content (avatar, prop of wereld). |
| Reflectie | De compiler bootst reflectie na met gegenereerde stubs. | Standaard uitgeschakeld (`<IlcDisableReflection>true</IlcDisableReflection>`), per project in te schakelen |
| Threads | Eén thread | Eén thread, met WASM-threads uitgeschakeld |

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

De aanduiding `partial` is verplicht op subklassen van `WasmBehaviour`, omdat de brongenerator voor de serialisatie een aanvullend deel van de klasse genereert (zie [Ontwikkeling van WASM-scripts](authoring.md#create-a-behaviour)).

## Begrippen [#concepts]

| Begrip | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokale speler | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Andere spelers | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Weergavenaam van de speler | `player.displayName` | `player.GetUsername()` |
| Blijvend gebruikers-ID | `player.userId` (verouderd in de openbare API en niet stabiel tussen sessies) | Voor `player.GetUserId()` is het wereldrecht `AccessUserIdentity` vereist. |
| Netwerk-ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Wereld of scène | `VRC.SDKBase.Utilities.IsValid(...)` | Voor een wereldscript valt de scène altijd binnen de scope "Self". `CVR.World` biedt de getters voor de wereld. |
| Eigenaarscontrole | `Networking.IsOwner(gameObject)` of `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | CVR kent geen eigenaarschap per GameObject. In een wereld kiest elke client zelf welke speler de gedeelde toestand bepaalt. Door het laagste netwerk-ID te kiezen, komen alle clients bij dezelfde speler uit (zie [Keuze van de speler die de toestand bepaalt](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` geeft in de huidige build van het spel geen echte speler terug. Een propscript controleert met `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` of de lokale speler de prop heeft gespawnd. |
| Overdracht van eigenaarschap | `Networking.SetOwner(player, gameObject)` | CVR biedt hiervoor geen rechtstreeks equivalent. Als het laagste netwerk-ID bepaalt welke speler de toestand beheert, volgt de overdracht vanzelf in `OnPlayerLeft` zodra die speler vertrekt. |
| Logmeldingen | `Debug.Log(...)` | `Debug.Log(...)` (handmatige binding via `WasmScripting.Bindings.Manual.DebugLinks`) |

De volledige spelers-API staat onder [Player in CVR-hostfuncties](api/cvr-bindings.md#player). [Rechten](permissions.md) beschrijft de regels voor eigenaarschap en scopes.

## Callbacks voor gebeurtenissen [#event-callbacks]

| UdonSharp-gebeurtenis | Equivalent in CVR WASM | Toelichting |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Dezelfde namen | WASM biedt ook `PostUpdate`, `PostLateUpdate` en `PostFixedUpdate` om code na de systemen van Unity en CVR uit te voeren (zie [Uitvoeringsvolgorde](events.md#execution-order)). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Dezelfde namen | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | De parameter heeft een ander type. |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | De naam van de CVR-methode eindigt op `-ed`. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | In CVR krijgt deze methode alleen de speler als argument, zodat de trigger onbekend blijft. Gebruik `OnTriggerEnter(Collider)` van Unity om de gebeurtenis per trigger af te handelen (zie [Spelergebeurtenissen](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Dezelfde methode | Fysicagebeurtenis van Unity met dezelfde werking |
| `OnCollisionEnter(Collision)` | Dezelfde methode | |
| `OnPickup`, `OnDrop` (VRCPickup) | Geen rechtstreeks equivalent | In CVR lopen interacties via `CVRPointer` of `CVRInteractable`, gekoppeld met opgeslagen UnityEvent-aanroepen. |
| `OnPreSerialization`, `OnDeserialization` | Geen equivalent | Udon synchroniseert automatisch, terwijl CVR-scripts zelf berichten versturen en ontvangen via `Networking.SendMessage` en `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | CVR biedt `OnInstanceOwnerChange(CVR.Player)`, maar `Networking.GetInstanceOwner()` geeft in de huidige build van het spel geen echte speler terug. Laat daarom de speler met het laagste netwerk-ID de toestand bepalen en regel de overdracht in `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | Gebruik `CVRInput` en lees `CVRInput.GetButtonDown(CVRButton.Jump)` uit in `Update` of registreer een callback voor `OnInputReady`. |
| `OnAvatarEyeHeightChanged` | Geen rechtstreeks equivalent | Vraag de hoogte op met `LocalPlayer.PlayerObject.GetCurrentHeight()` en vergelijk de uitkomst met de vorige waarde. |
| `OnStationEntered(VRCPlayerApi)` | Geen rechtstreeks equivalent | CVR werkt met componenten voor stoelen en zitplaatsen en heeft geen ingebouwde API voor stations. |
| `VRCPlayerApi.IsUserInVR()` | Er is geen rechtstreekse binding, maar `LocalPlayer.GetPlaySpaceOffset()` kan als indicatie dienen. Omdat `PlayerSetup.GetPlayerPlaySpaceOffset` de waarde `Vector3.zero` teruggeeft als `isUsingVr == false`, is de waarde in desktopmodus altijd nul. In VR wijkt de waarde af van nul zodra de speler in de speelruimte beweegt. Voor een speler die in VR precies in het midden van de trackingruimte stilstaat, is de waarde eveneens nul. |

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

Udon verzorgt de byte-indeling van de berichten, bepaalt wanneer de serialisatie plaatsvindt en synchroniseert de toestand met spelers die later aansluiten. In CVR moet het script dat zelf regelen.

### Gedeelde toestand in CVR [#networked-state-cvrs-approach]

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

In CVR ligt het protocol in het script vast, dat ook het verzendtype (SendType) kiest en controleert of de afzender de toestand mag bepalen. Volgens het CVR-team is het een voordeel dat de synchronisatie zo volledig via het script verloopt en het bandbreedteverbruik voorspelbaar blijft, al is er meer standaardcode nodig. Het voorbeeld [Gesynchroniseerde teller](examples/06-networked-counter.md) bevat de volledige uitwerking. [BufferReader en BufferWriter](api/buffer-reader-writer.md) beschrijft hoe gegevens worden ingepakt. [Netwerkcommunicatie](networking.md) vermeldt welke budgetten gelden en wanneer het spel berichten verwerpt.

### Eigenaarschap [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Bereik | Per `GameObject` | CVR biedt geen ingebouwd equivalent. Het script kiest voor de hele instantie één speler die de toestand bepaalt. |
| Overname van eigenaarschap | `Networking.SetOwner(player, gameObject)` | Overname is niet mogelijk, omdat het laagste netwerk-ID bepaalt welke speler de toestand beheert. |
| Afstand van eigenaarschap | Automatisch zodra de verbinding wegvalt | Automatisch zodra de verbinding wegvalt. In `OnPlayerLeft` neemt de overgebleven speler met het laagste netwerk-ID het beheer over. |
| Bepaling van de eigenaar | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Hulpfuncties in het script, `GetAuthority()` en `IsAuthority()`, op basis van `Player.GetAllPlayers()` |
| Gebeurtenis bij overdracht | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`. Geef de vertrekkende speler mee, zodat de hulpfunctie die overslaat. |

Hoewel CVR een instantie-eigenaar heeft, kan de script-API die in de huidige build van het spel niet uitlezen. `Networking.GetInstanceOwner()` is een tijdelijke implementatie die geen echte speler teruggeeft en `OnInstanceOwnerChange` wordt alleen bij een wisseling van eigenaar aangeroepen. Geen van beide is daardoor geschikt om te bepalen welke speler de toestand beheert. [Keuze van de speler die de toestand bepaalt](networking.md#authority-patterns) legt uit hoe de hulpfunctie die taak overneemt door de speler met het laagste netwerk-ID te kiezen. Netwerk-ID's zijn op alle clients gelijk, terwijl de volgorde van `Player.GetAllPlayers()` per client kan verschillen. Wijs rollen daarom nooit toe op basis van de positie in die lijst.

Bij props geeft `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` aan of de lokale speler de prop heeft gespawnd. In de huidige client krijgen avatarscripts de eigenaarscontext `None` (zie [Rechten](permissions.md)).

### Eigen gebeurtenissen tussen clients [#custom-events-across-clients]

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

Als alleen de speler die de toestand bepaalt het bericht moet ontvangen, haal die speler dan op met de hulpfunctie `GetAuthority()` en geef `new short[] { owner.GetNetworkId() }` mee als `playerIds`.

## Invoer [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (werkt in U#, met beperkingen van VRChat) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRC-invoergebeurtenissen (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Lees `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` en andere invoerwaarden uit in `Update`. |
| Invoer via `UdonInputEventArgs.floatValue` instellen | Stel de invoer in met `CVRInput.SetMovement(...)`. Alleen aanroepen vanuit wereldscripts hebben effect. |

[CVR-invoer](api/cvr-input.md) legt uit hoe het geheugen met twee buffers werkt en welke scripts ernaar mogen schrijven.

## Opslag [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Blijvende opslag per wereld | Geen ingebouwde opslag, met URL/VRCString via externe diensten als omweg | `WasmScripting.FileStorage` werkt uitsluitend in werelden en hanteert een opslagquotum per wereld. De gegevens staan versleuteld op schijf. |
| Blijvende opslag per speler | Geen ingebouwde opslag | Gebruik dezelfde bestandsopslag en groepeer de gegevens in het opslagbestand per `Player.GetUserId()`. |
| Toestand binnen een sessie | Velden met `[UdonSynced]` | `[WasmSerialized]` op privévelden, met `Networking.SendMessage` om de toestand tussen clients te synchroniseren |

De ingebouwde opslag van CVR heeft als voordeel dat gegevens binnen dezelfde wereld tussen sessies bewaard blijven. Zie [Bestandsopslag](file-storage.md) en de voorbeelden [Idle-spel](examples/world/idle.md) en [RPG voor één speler](examples/world/rpg.md).

## HTTP en externe I/O [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Webverzoeken | `VRCImageDownloader` en `VRCStringDownloader` bieden beperkte mogelijkheden en werken alleen voor toegestane domeinen. | Deze build biedt nog geen HTTP-hostfunctie, hoewel de wereldrechten `HttpApiAllowed` en `HttpAllowedDomains` al worden opgeslagen. Zie [Wereldrechten](world-permissions.md). |
| Texturen vanaf een URL laden | `VRCImageDownloader.DownloadImage` | Dat is nog niet mogelijk. Lever de texturen mee met de wereld. |
| Ruwe sockets | Niet beschikbaar | Niet beschikbaar |

## Taalfuncties [#language-features]

| Functie | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generieke typen (`List<T>`, `Dictionary<K,V>`) | Alleen ingebouwde generieke typen, zonder ondersteuning voor eigen generieke typen | NativeAOT biedt volledige ondersteuning. |
| LINQ | Niet ondersteund | Volledig ondersteund |
| `try` / `catch` / `finally` | Beperkt beschikbaar of uitgeschakeld | Volledig ondersteund, waarbij uitzonderingen vanuit WASM teruggaan naar de host |
| `async` / `await` | Niet ondersteund | Ondersteund op C#-niveau, met uitvoering op één thread. De uitvoering wordt binnen dezelfde aanroep hervat. |
| Eigen klassen die niet van een basisklasse voor scripts erven | Via `[System.Serializable]`, waarop specifieke regels van toepassing zijn | Via `[WasmSerialized]` op de klasse, met de gebruikelijke serialisatieregels voor de velden |
| Interfaces | Niet ondersteund | Ondersteund |
| Overerving | Alleen rechtstreekse subklassen van `UdonSharpBehaviour`, zonder abstracte tussenklassen | Vrije overervingshiërarchie waarin ook abstracte tussenklassen mogelijk zijn |
| `struct` | Gedeeltelijk ondersteund | Volledig ondersteund, ook voor readonly structs en record structs |
| Delegates / `Action` / `Func` | Niet ondersteund | Ondersteund |
| Unsafe-code en pointers | Niet ondersteund | Niet ondersteund. WASM blokkeert deze functies en biedt geen ruwe pointers. |
| Reflectie | Alleen nagebootst voor `GetProgramVariable` en `SendCustomEvent` | Standaard uitgeschakeld (`IlcDisableReflection=true`), per project in te schakelen |
| `Span<T>` / `ReadOnlySpan<T>` | Niet ondersteund | Volledig ondersteund en op veel plaatsen in de sandbox in gebruik |

Waar UdonSharp op een taalbeperking stuit, werkt de gewone C#-variant doorgaans wel in WASM. Het komt minder vaak voor dat alleen de UdonSharp-variant werkt.

## Attributen [#attributes]

| UdonSharp-attribuut | Equivalent in CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Geen equivalent. Regel de synchronisatie met netwerkberichten vanuit het script. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Niet van toepassing |
| `[FieldChangeCallback("PropertyName")]` | Maak een eigenschap voor het veld en laat de setter de gewenste neveneffecten uitvoeren. |
| `[RecursiveMethod]` | Dit attribuut is overbodig omdat WASM gewone recursie ondersteunt. |
| `[SerializeField]` | De werking is gelijk aan die in Unity. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Deze attributen worden ondersteund, maar blijven alleen in de WASM-module als `UNITY_EDITOR_ATTRIBUTES` als preprocessorsymbool voor het project is ingesteld. Zie [Beschikbare attributen](api/available-attributes.md). |
| `[ExternallyVisible]` | De host vereist dit attribuut op elke methode die op naam wordt aangeroepen, bijvoorbeeld vanuit een opgeslagen UnityEvent-listener (zoals Button.onClick), `CVRInteractable` of een animatiegebeurtenis. Zonder het attribuut heeft de aanroep geen effect en verschijnt er geen melding. De host zoekt levenscyclusgebeurtenissen (`Start`, `Update`, ...) en spelgebeurtenissen (`OnPlayerJoined`, `OnPlayerLeft`, ...) op aan de hand van de namen in de enums, zodat het attribuut daarvoor niet nodig is. Zie [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md#externallyvisible-is-required). |

## Veelvoorkomende patronen bij het overzetten [#common-porting-patterns]

### Teller met handmatige synchronisatie [#manual-sync-counter]

De Udon-versie van de teller ziet er als volgt uit.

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

In CVR mag alleen de speler met het laagste netwerk-ID de teller verhogen.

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

Het voorbeeld [Gesynchroniseerde teller](examples/06-networked-counter.md) bevat de volledige CVR-versie voor een vergelijking met de Udon-code.

### Scorebord met spelerslijst [#player-list-scoreboard]

In Udon vraagt het scorebord de spelerslijst als volgt op.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

In CVR volstaat één aanroep om de spelerslijst op te vragen.

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` is beschikbaar in werelden, props en avatars. Als het script zelf een spelerslijst bijhoudt, werk die dan bij op basis van de spelgebeurtenissen `OnPlayerJoined` en `OnPlayerLeft` in plaats van de lijst telkens opnieuw op te vragen.

### Stations en stoelen [#station--chair]

Udon biedt ingebouwde stations (`VRCStation`), waarvoor CVR de eigen componenten voor stoelen en zitplaatsen gebruikt, zoals `CVRSeat` uit de CCK. Koppel die componenten via UnityEvents aan een `WasmBehaviour`. De component handelt het zitten af, zodat het WASM-script alleen naar de UnityEvent hoeft te luisteren.

## Udon-functies zonder rechtstreeks equivalent [#things-that-dont-port-cleanly]

| Udon-functie | Aanpak in CVR |
| --- | --- |
| Interpolatie van gesynchroniseerde waarden | `[UdonSynced(UdonSyncMode.Linear)]` en `Smooth` interpoleren gesynchroniseerde floatwaarden. CVR biedt geen equivalent, dus laat het script interpoleren op basis van de lokale timing en de ontvangen toestand. |
| Interactielaag van VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | Gebruik in CVR de CCK-componenten `CVRPointer` en `CVRInteractable` met opgeslagen UnityEvent-aanroepen. |
| Stations | CVR heeft geen ingebouwde stations. Gebruik de CCK-componenten voor zitplaatsen. |
| Quest-compatibiliteit in VRChat | WASM-scripts worden op elk platform in dezelfde vorm geleverd, zonder afzonderlijke platformvarianten. |
| Laden vanaf een URL | CVR heeft de bijbehorende vlaggen voor wereldrechten al, maar biedt nog geen HTTP-binding. Pas het script voorlopig aan om meegeleverde content te gebruiken in plaats van die te downloaden. |
| `OnPlayerHeldItemPickupDrop` | Geen equivalent |

## CVR-functies zonder Udon-equivalent [#things-cvr-has-that-udon-doesnt]

| Functie | Mogelijkheden |
| --- | --- |
| `FileStorage` | Opgeslagen gegevens per wereld tussen sessies bewaren |
| Ruimere C#-ondersteuning | Generieke typen, LINQ en async, met volledige ondersteuning voor try/catch |
| Extra gebeurtenissen in de uitvoeringsvolgorde | Code uitvoeren via `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, nadat alle systemen van Unity en CVR zijn uitgevoerd |
| `BufferWriter` / `BufferReader` | Gegevens compact verpakken in binaire netwerkberichten |
| `WorldPermissions`-API | De gebruiker bepaalt welke rechten de wereld krijgt voor identiteit, HTTP en het opslagquotum. |
| `CVRInput` met schrijftoegang (alleen wereldscripts) | De invoer van de lokale speler vanuit een script aansturen |
| Eén VM per hoofdobject van de content | Honderden scriptinstanties in een wereld kunnen in dezelfde VM samenwerken en toestand delen, zonder de extra kosten van een VM per component. |
| Serialisatie via een brongenerator | Efficiëntere serialisatie dan bij de synchronisatie op basis van reflectie in Udon |

## Haalbaarheid van een automatische vertaallaag [#is-a-translation-layer-feasible]

Door de fundamentele verschillen tussen de runtimes is een letterlijke codevertaler van UdonSharp naar WASM weinig praktisch. Voor het eigenaarschap per GameObject in Udon bestaat geen rechtstreeks WASM-equivalent. Welke aanpak past, hangt af van wie de toestand moet bepalen. Die taak kan bij de speler met het laagste netwerk-ID liggen, bij de speler die de prop heeft gespawnd of verdeeld zijn over gelijkwaardige clients. Voor elk veld met `[UdonSynced]` zijn ontwerpkeuzes nodig die een codevertaler niet kan raden, zoals hoe vaak een broadcast wordt verstuurd, of die alleen wijzigingen of een volledige momentopname bevat en hoe spelers die later aansluiten worden gesynchroniseerd. Udon-code gebruikt geen generieke typen, LINQ of try/catch, omdat Udon die niet ondersteunt. Bij het overzetten van WASM naar Udon kan code die daarvan gebruikmaakt daardoor stukgaan.

Handmatig overzetten is wel haalbaar aan de hand van deze pagina en de [voorbeelden](/wasm/examples/), die bekende Udon-patronen uitwerken, zoals een klikteller, een beurtspel, gedeelde toestand via het netwerk en bestandsopslag. De [scriptvalidator](validator.mdx) signaleert veelvoorkomende fouten bij het overzetten vanuit UdonSharp, zoals het uitlezen van een eigenschap met `player.displayName` waar `player.GetUsername()` nodig is, aanroepen voor eigenaarschap en het gebruik van typen zonder binding.

## Verwante onderwerpen [#related]

[Architectuur](architecture.md) beschrijft de opbouw van de WASM-runtime. [Rechten](permissions.md) behandelt de taakverdeling tussen de linkers en de eigenaars- en scopecontroles. [Gebeurtenissen](events.md) bevat het volledige overzicht met signaturen en [Netwerkcommunicatie](networking.md) legt uit hoe scripts berichten versturen en ontvangen. [Voorbeelden](/wasm/examples/) bevat scripts voor veelvoorkomende spelmechanieken die direct te testen zijn. [Niet beschikbaar](api/not-exposed.md) vermeldt wat de sandbox in CVR blokkeert.
