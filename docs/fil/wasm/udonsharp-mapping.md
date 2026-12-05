---
title: Pagtutugma ng UdonSharp at CVR WASM
description: "Reperensiya sa pag-port para sa mga creator ng VRChat. Tingnan kung ano ang katumbas ng mga base class, event, networking, ownership at input ng UdonSharp sa pag-script gamit ang CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Kung galing ka sa VRChat, magagamit mo pa rin ang karamihan sa alam mo sa UdonSharp. Kino-compile ng UdonSharp ang limitadong bahagi ng C# sa Udon bytecode ng VRChat. Sa pag-script gamit ang CVR WASM, mas malawak na bahagi ng C# ang kino-compile sa WebAssembly sa pamamagitan ng NativeAOT at pinapatakbo sa Wasmtime. Sa pareho, gagawa ka ng subclass ng base behaviour at may API na parang `Player`, mga event para sa manlalaro, prop at world, at pagpapadala ng mensahe sa network.

Dalawa ang pangunahing pagkakaiba. Awtomatikong sini-sync ng Udon ang mga field mo. Sa WASM, ikaw ang magpapadala ng mga mensahe para sa anumang shared na state. Suportado rin sa WASM ang generics, LINQ, inheritance, try/catch at binary serialization. Wala ang mga ito sa Udon. Makikita mo sa mga table sa ibaba ang magkatumbas na bahagi para makapag-port ka ng script nang paisa-isa.

Batay ang paghahambing sa UdonSharp (https://github.com/vrchat-community/UdonSharp) at, para sa CVR, sa mga stub class na `CVR` at `WasmScripting` (`Assembly-CSharp.dll`) na kasama sa CCK Wasm package.

## Buod ng arkitektura

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Base class | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (kailangang `partial`) |
| Runtime | Udon VM (custom, nakabatay sa stack) | Wasmtime 34 na may epoch preemption |
| Saklaw ng wika | Bahagi lang ng C#. Walang generics, LINQ o try/catch. Karamihan sa mga delegate ay hindi suportado. | Buong C# gamit ang NativeAOT (generics, LINQ, try/catch at async sa iisang thread) |
| Output ng pag-compile | Udon assembly na naka-store sa isang `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Bilang ng script bawat object | Isang `UdonSharpBehaviour` bawat component | Isang VM bawat root ng content (avatar, prop o world), na pinaghahatian ng maraming behaviour |
| Reflection | Ginagaya gamit ang mga stub na ginagawa ng compiler | Naka-disable bilang default (`<IlcDisableReflection>true</IlcDisableReflection>`). Puwede mo itong i-enable sa bawat project. |
| Threading | Iisang thread | Iisang thread (naka-disable ang mga WASM thread) |

Para sa mas detalyadong paliwanag tungkol sa CVR, tingnan ang [Arkitektura ng WASM](architecture.md), [Lifecycle ng runtime](runtime-lifecycle.md) at [Pagsulat ng WASM Script](authoring.md).

## Magkatumbas na base class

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

Madaling makalimutan ang `partial`. Kailangan ito sa mga subclass ng `WasmBehaviour` dahil gumagawa ang source generator ng isa pang partial na bahagi ng class para sa serialization (tingnan ang [Pagsulat ng WASM Script](authoring.md#create-a-behaviour)).

## Mga konsepto

| Konsepto | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokal na manlalaro | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Mga remote na manlalaro | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Display name ng manlalaro | `player.displayName` | `player.GetUsername()` |
| User ID na nananatili sa pagitan ng mga session | `player.userId` (deprecated sa public API at puwedeng magbago sa bawat session) | `player.GetUserId()`, kailangan ang pahintulot na `AccessUserIdentity` sa world |
| Network ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| World / scene | `VRC.SDKBase.Utilities.IsValid(...)` | Laging "Self" ang saklaw ng scene mula sa world script. Nasa `CVR.World` ang mga getter para sa world. |
| Ikaw ba ang may-ari? | `Networking.IsOwner(gameObject)` o `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Walang hiwalay na may-ari ang bawat GameObject. Sa world, iisang manlalaro ang pinipili ng bawat client bilang may awtoridad, ang may pinakamababang network ID (tingnan ang [Mga paraan ng pagpili ng awtoridad](networking.md#authority-patterns)). Walang totoong manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro. Sa prop, gamitin ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (ang nag-spawn). |
| Paglipat ng ownership | `Networking.SetOwner(player, gameObject)` | Walang built-in na katumbas. Kapag ang manlalarong may pinakamababang network ID ang may awtoridad, kusa itong lilipat sa `OnPlayerLeft` kapag umalis ang manlalarong iyon. |
| Log | `Debug.Log(...)` | `Debug.Log(...)` (manu-manong nilalagyan ng binding ng `WasmScripting.Bindings.Manual.DebugLinks`) |

Nasa [Player sa Mga Host Function ng CVR](api/cvr-bindings.md#player) ang buong API para sa manlalaro. Nasa [Mga Pahintulot](permissions.md) ang mga tuntunin sa ownership at saklaw.

## Mga callback ng event

| Event sa UdonSharp | Katumbas sa CVR WASM | Mga detalye |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Parehong pangalan | Available din sa WASM ang `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate` para magpatakbo ng code pagkatapos ng mga system ng Unity at CVR (tingnan ang [Pagkakasunod ng pagpapatakbo](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Parehong pangalan | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Magkaiba ang type ng parameter |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Pansinin ang hulaping `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | Iisa ang argument sa CVR, kaya hindi mo malalaman kung aling trigger ang nagpaandar ng event. Gamitin ang `OnTriggerEnter(Collider)` ng Unity para hiwalay ang pag-dispatch sa bawat trigger (tingnan ang [Mga event ng manlalaro](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Pareho | Physics event ng Unity na pareho ang kilos |
| `OnCollisionEnter(Collision)` | Pareho | |
| `OnPickup`, `OnDrop` (VRCPickup) | Walang direktang katumbas | Ikinakabit ang interaksiyon sa CVR gamit ang `CVRPointer` / `CVRInteractable` at mga persistent na UnityEvent |
| `OnPreSerialization`, `OnDeserialization` | Walang katumbas | Awtomatikong nag-si-sync ang Udon. Sa CVR, ikaw ang gagamit ng `Networking.SendMessage` / `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | May `OnInstanceOwnerChange(CVR.Player)`, pero walang totoong manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro. Ibigay ang awtoridad sa may pinakamababang network ID at ilipat ito sa `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | Sa `CVRInput`, basahin ang `CVRInput.GetButtonDown(CVRButton.Jump)` sa `Update`, o mag-subscribe sa `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Walang direktang katumbas | Basahin ang `LocalPlayer.PlayerObject.GetCurrentHeight()` at ikumpara mo ito sa naunang value |
| `OnStationEntered(VRCPlayerApi)` | Walang direktang katumbas | Mga chair at seat component ng CVR ang ginagamit dahil wala itong built-in na station API |
| `VRCPlayerApi.IsUserInVR()` | Walang direktang binding. Puwede mong gamitin ang `LocalPlayer.GetPlaySpaceOffset()` bilang palatandaan. Nagbabalik ang `PlayerSetup.GetPlayerPlaySpaceOffset` ng `Vector3.zero` kapag `isUsingVr == false`, kaya laging zero sa desktop at nagiging non-zero kapag gumalaw ang VR user sa playspace niya. Zero rin ang mababasa kung nakatigil ang VR user sa mismong gitna ng tracking area. |

Nasa [Mga Event](events.md) ang kumpletong listahan ng mga event ng CVR.

## Networking

Sa networking pinakamalaki ang pagkakaiba ng dalawa.

### State na naka-sync sa network sa Udon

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

Udon na ang bahala sa wire format, sa iskedyul ng serialization at sa pag-sync para sa mga manlalarong nahuling sumali. Sa CVR, ikaw ang magsusulat ng bahaging iyon.

### State na naka-sync sa network sa CVR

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

Ikaw ang magdidisenyo ng protocol, pipili ng SendType at magsusuri kung may awtoridad ang nagpadala. Para sa CVR team, bentahe ito dahil matatantiya mo ang gagamiting bandwidth at kontrolado mo kung kailan may ipinapadala, pero mas maraming code ang kailangan mong isulat. Nasa [Halimbawa ng Counter na Naka-sync sa Network](examples/06-networked-counter.md) ang kumpletong bersiyon. Tingnan ang [BufferReader at BufferWriter](api/buffer-reader-writer.md) para sa pag-pack ng data, at ang [Networking](networking.md) para sa mga budget at tuntunin sa pag-drop ng mensahe.

### Modelo ng ownership

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Saklaw ng ownership | Bawat `GameObject` | Walang built-in na ownership. Pumipili ang script mo ng iisang may awtoridad para sa buong instance. |
| Pagkuha ng ownership | `Networking.SetOwner(player, gameObject)` | Hindi puwede. Kung sino ang may pinakamababang network ID, siya ang may awtoridad. |
| Pagbitaw sa ownership | Kusa kapag nag-disconnect ang may-ari | Kusa kapag nag-disconnect ang may awtoridad. Pumapalit sa `OnPlayerLeft` ang may susunod na pinakamababang network ID. |
| Pagsuri sa may-ari | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Sarili mong `GetAuthority()` / `IsAuthority()` na helper na gumagamit ng `Player.GetAllPlayers()` |
| Event sa paglipat ng ownership | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, kung saan ipapasa mo sa helper ang umaalis na manlalaro para malaktawan siya |

May may-ari ang instance sa CVR, pero hindi ito mababasa ng script API sa kasalukuyang build ng laro. Placeholder ang `Networking.GetInstanceOwner()` at wala itong ibinabalik na totoong manlalaro. Tumatakbo lang ang `OnInstanceOwnerChange` kapag nagbago ang may-ari, kaya hindi sapat ang alinman sa dalawa sa pagpili ng may awtoridad. Ipinapaliwanag sa [Mga paraan ng pagpili ng awtoridad](networking.md#authority-patterns) ang helper na gumagamit ng pinakamababang network ID. Pareho ang mga network ID sa lahat ng client, pero puwedeng magkaiba ang ayos ng `Player.GetAllPlayers()`. Huwag magtalaga ng role batay sa puwesto sa listahan.

Para malaman kung sa iyo ang prop, suriin ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Totoo ito kung ikaw ang nag-spawn ng prop. Sa kasalukuyang client, `None` ang context ng may-ari para sa mga avatar script (tingnan ang [Mga Pahintulot](permissions.md)).

### Mga custom event sa pagitan ng mga client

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

Para sa may awtoridad lang ipadala ang mensahe, kunin ang manlalaro mula sa helper mong `GetAuthority()` at ipasa ang `new short[] { owner.GetNetworkId() }` bilang `playerIds`.

## Input

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (gumagana sa U# kahit nililimitahan ito ng VRC) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| Mga input event ng VRC (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Basahin ang `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` at iba pa mula sa `Update` |
| Input na sine-set gamit ang `UdonInputEventArgs.floatValue` | Magsulat gamit ang `CVRInput.SetMovement(...)`. May epekto lang ito mula sa mga world script. |

Ipinapaliwanag sa [CVR Input](api/cvr-input.md) kung paano gumagana ang memory model na gumagamit ng dalawang buffer at kung aling mga script ang puwedeng magsulat.

## Storage

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Save ng world na nananatili sa pagitan ng mga session | Walang built-in. Puwedeng gawing workaround ang URL/VRCString gamit ang mga external na serbisyo. | `WasmScripting.FileStorage` ay para lang sa world, may quota bawat world, at naka-encrypt sa disk |
| Pagpapanatili ng data ng bawat manlalaro sa pagitan ng mga session | Walang built-in | Gaya ng nasa itaas. Paghiwa-hiwalayin ang data sa save file mo gamit ang `Player.GetUserId()`. |
| State habang nasa session | Mga field na may `[UdonSynced]` | `[WasmSerialized]` sa mga private na field at `Networking.SendMessage` para sa pag-sync sa pagitan ng mga client |

May bentahe ang storage ng CVR kapag kailangan mong magpanatili ng data sa iisang world sa pagitan ng mga session. Tingnan ang [Storage ng File](file-storage.md) at ang mga halimbawa ng [Larong Idle](examples/world/idle.md) at [Larong RPG](examples/world/rpg.md).

## HTTP / external na I/O

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Mga web request | `VRCImageDownloader` / `VRCStringDownloader`, limitado at para lang sa mga pinapayagang domain | Walang HTTP host function sa build na ito. Sine-save na ang mga pahintulot sa world na `HttpApiAllowed` at `HttpAllowedDomains`. Tingnan ang [Mga Pahintulot sa World](world-permissions.md). |
| Pag-load ng texture mula sa URL | `VRCImageDownloader.DownloadImage` | Hindi pa puwede. Isama ang mga texture sa world. |
| Mga raw socket | Hindi puwede | Hindi puwede |

## Mga feature ng wika

| Feature | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generics (`List<T>`, `Dictionary<K,V>`) | Bahagya lang ang suporta, para sa mga built-in na generic type lang | Ganap na suportado (gamit ang NativeAOT) |
| LINQ | Hindi suportado | Ganap na suportado |
| `try` / `catch` / `finally` | Limitado o naka-disable | Ganap na suportado. Dumaraan pabalik sa host ang mga exception mula sa WASM. |
| `async` / `await` | Hindi suportado | Suportado sa C# pero iisang thread lang ang gamit (nasa parehong tawag ang mga continuation) |
| Mga custom class (bukod sa mga behaviour) | Gamit ang `[System.Serializable]` at may mga partikular na tuntunin | Ilagay ang `[WasmSerialized]` sa class. Susundin ng mga field ang karaniwang tuntunin sa serialization. |
| Mga interface | Hindi suportado | Suportado |
| Inheritance | Direktang subclass lang ng `UdonSharpBehaviour` (walang abstract type sa pagitan) | Puwedeng magmana sa ilang antas, kasama ang mga abstract na class sa pagitan |
| `struct` | Bahagyang suportado | Ganap na suportado, kasama ang mga readonly struct at record struct |
| Mga delegate / `Action` / `Func` | Hindi suportado | Suportado |
| Unsafe code / mga pointer | Hindi suportado | Hindi suportado (hina-block ng WASM at wala ring raw pointer) |
| Reflection | Ginagaya lang para sa `GetProgramVariable` / `SendCustomEvent` | Naka-disable bilang default (`IlcDisableReflection=true`). Puwede mo itong i-enable sa bawat project. |
| `Span<T>` / `ReadOnlySpan<T>` | Hindi suportado | Ganap na suportado at ginagamit sa iba't ibang bahagi ng sandbox |

Kung may limitasyon kang natamaan sa UdonSharp, malamang gumagana sa WASM ang bersiyon na karaniwang C# lang ang gamit. Mas bihira ang kabaligtaran.

## Mga attribute

| Attribute sa UdonSharp | Katumbas sa CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Walang katumbas. Isulat mo ang networking code para mag-sync. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Hindi naaangkop |
| `[FieldChangeCallback("PropertyName")]` | Gumawa ng property para sa field at ilagay sa setter ang mga karagdagang aksiyong dapat mangyari kapag may pagbabago |
| `[RecursiveMethod]` | Hindi kailangan dahil suportado ng WASM ang karaniwang recursion |
| `[SerializeField]` | Pareho ang gamit sa Unity |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Suportado, pero inaalis sa WASM module maliban kung idagdag mo ang `UNITY_EDITOR_ATTRIBUTES` sa mga define ng project. Tingnan ang [Mga Available na Attribute](api/available-attributes.md). |
| `[ExternallyVisible]` | Kailangan sa bawat method na tinatawag ng host gamit ang pangalan nito, gaya ng mga persistent listener ng UnityEvent (Button.onClick at iba pa), `CVRInteractable` at animation event. Kapag wala ito, walang epekto ang tawag at walang error. Hinahanap ang mga lifecycle event (`Start`, `Update`, ...) at mga event sa laro (`OnPlayerJoined`, `OnPlayerLeft`, ...) gamit ang mga pangalan sa enum, kaya hindi nila ito kailangan. Tingnan ang [Pag-redirect ng mga Event ng Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## Mga karaniwang paraan ng pag-port

### Counter na manual ang pag-sync

Sa Udon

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

Sa CVR (ang manlalarong may pinakamababang network ID ang tanging may awtoridad)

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

Nasa [Halimbawa ng Counter na Naka-sync sa Network](examples/06-networked-counter.md) ang buong bersiyon para maikumpara mo ito sa bersiyon ng Udon.

### Scoreboard na may listahan ng mga manlalaro

Sa Udon

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

Sa CVR

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

Gumagana ang `Player.GetAllPlayers()` sa mga world, prop at avatar. Kung may listahan kang kailangang panatilihing updated, i-update ito tuwing tatakbo ang mga event sa laro na `OnPlayerJoined` / `OnPlayerLeft` para hindi mo kailangang mag-poll.

### Station / chair

May built-in na station ang Udon (`VRCStation`). Sa CVR, gamitin ang mga chair at seat component nito (`CVRSeat` sa CCK) at ikonekta ang mga iyon sa `WasmBehaviour` gamit ang mga UnityEvent. Nakikinig lang sa UnityEvent ang WASM script mo. Ang component ang bahala sa mismong pag-upo.

## Mga feature na mahirap i-port

| Feature ng Udon | Sa CVR |
| --- | --- |
| Pag-smooth ng sync sa Udon | Ini-interpolate ng `[UdonSynced(UdonSyncMode.Linear)]` at `Smooth` ang mga float na naka-sync. Walang katumbas nito sa CVR, kaya ikaw ang mag-interpolate gamit ang lokal na timing at ang natanggap na state. |
| Interactable layer ng VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | Gumagamit ang CVR ng mga CCK component na `CVRPointer` / `CVRInteractable` na nakakonekta sa pamamagitan ng mga persistent na UnityEvent. |
| Mga station | Walang built-in sa CVR. Gamitin ang mga seat component ng CCK. |
| Compatibility sa Quest sa VRChat | Parehong WASM script ang kasama sa lahat ng platform. |
| Pag-load mula sa URL | Wala pang HTTP binding ang CVR. Nandoon na ang mga flag para sa pahintulot sa world. Sa ngayon, isama sa world ang content na dati mong dina-download. |
| `OnPlayerHeldItemPickupDrop` | Walang katumbas. |

## Mga feature na nasa CVR at wala sa Udon

| Feature | Gamit |
| --- | --- |
| `FileStorage` | Nananatili ang save data ng bawat world sa pagitan ng mga session. |
| Malawak na suporta sa C# | Generics, LINQ, async at buong suporta sa try/catch. |
| Mas detalyadong mga event | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, na tumatakbo pagkatapos ng lahat ng system ng Unity at CVR. |
| `BufferWriter` / `BufferReader` | Pag-pack ng mga mensahe sa network sa compact na binary format. |
| API na `WorldPermissions` | Mga dagdag na kakayahang kailangang aprubahan ng user (identity, HTTP at quota sa storage). |
| `CVRInput` na puwedeng sulatan (para lang sa mga world script) | Kontrolin sa code ang input ng lokal na manlalaro. |
| Isang VM bawat root ng content | Puwedeng magkaroon ang world ng daan-daang behaviour na gumagamit ng shared na state at nagtutulungan, nang walang dagdag na gastos ng isang VM sa bawat component. |
| Serialization gamit ang source generator | Mas compact kaysa sa sync ng Udon na gumagamit ng reflection. |

## Praktikal ba ang awtomatikong pag-convert ng code?

Hindi praktikal ang direktang pag-convert ng code mula UdonSharp papuntang WASM dahil malaki ang pagkakaiba ng mga runtime. Walang direktang katumbas sa WASM ang ownership ng bawat GameObject sa Udon. Depende ang kapalit sa gusto mong setup. Puwedeng ang manlalarong may pinakamababang network ID o ang nag-spawn ang may awtoridad. Puwede ring paghati-hatian ng mga peer ang awtoridad. Sa bawat field na may `[UdonSynced]`, kailangan mong magpasya kung gaano kadalas magba-broadcast, kung delta o snapshot ang ipapadala, at kung paano hahawakan ang mga manlalarong nahuling sumali. Hindi mahuhulaan ng converter ang mga desisyong iyon. Kung pabalik sa Udon ang pag-port, puwedeng pumalya ang code dahil naka-disable roon ang generics, LINQ at try/catch, kaya hindi kailanman nagagamit ng Udon code ang mga ito.

Mas praktikal na ikaw mismo ang mag-port gamit ang page na ito at ang mga halimbawa. May mga paraang makikilala mo mula sa Udon sa [mga halimbawa](/wasm/examples/), gaya ng click counter, larong turn-based, state na naka-sync sa network at storage ng file. Itinuturo ng [validator ng script](validator.mdx) ang mga karaniwang sablay sa pag-port mula sa UdonSharp, gaya ng pag-access sa property (`player.displayName` sa halip na `player.GetUsername()`), mga tawag tungkol sa ownership, at mga type na walang binding.

## Mga kaugnay na page

Ipinapaliwanag sa [Arkitektura ng WASM](architecture.md) kung paano binuo ang WASM runtime. Nasa [Mga Pahintulot](permissions.md) ang pagkakaiba ng mga linker at ang mga pagsusuri sa may-ari at saklaw. Nasa [Mga Event](events.md) ang kumpletong listahan ng mga event at ang mga signature nito. Tinatalakay sa [Networking](networking.md) ang pagpapadala at pagtanggap ng mga mensahe. May mga pattern sa [Mga Halimbawa](/wasm/examples/) na puwede mong subukan para sa mga karaniwang kailangan sa gameplay. Nasa [Mga API na Hindi Available](api/not-exposed.md) ang mga hindi pinapayagan ng sandbox sa CVR.
