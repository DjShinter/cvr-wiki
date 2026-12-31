---
title: Pagtutugma ng mga feature ng UdonSharp at CVR WASM
description: "Reperensiya sa pag-port para sa mga creator ng VRChat: katumbas ng UdonSharp base class, event, networking, ownership at input sa CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

Para sa mga creator na mula sa VRChat, magagamit din sa CVR ang karamihan sa mga kaalaman tungkol sa UdonSharp. Limitadong bahagi ng C# ang kino-compile ng UdonSharp bilang Udon bytecode ng VRChat, samantalang halos buong C# ang kino-compile sa pag-script ng CVR WASM bilang WebAssembly. Pinapatakbo ito ng laro sa sandbox na may limitasyon sa oras ng bawat tawag. Parehong gumagamit ng subclass ng base behaviour ang dalawang sistema at parehong may API na kahawig ng `Player`, mga event para sa manlalaro, prop at world, at pagpapadala ng mga mensahe sa network.

Malaki ang pagkakaiba ng dalawa sa pag-sync at sa saklaw ng C#. Awtomatikong sini-sync ng Udon ang mga field, habang sa WASM, kailangang tahasang magpadala ng mga mensahe para sa anumang shared na state. Suportado rin sa WASM ang generics, LINQ, inheritance, try/catch at binary serialization, na pawang hindi suportado sa Udon. Nasa mga talahanayan sa ibaba ang mga katumbas sa bawat sistema para ma-port ang script nang paisa-isang bahagi.

Batay ang paghahambing sa UdonSharp (https://github.com/vrchat-community/UdonSharp) at, para sa CVR, sa mga class na `CVR` at `WasmScripting` na kasama sa WASM module ng CCK at ginagamit sa pag-compile ng mga script.

## Pangkalahatang arkitektura [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Base class | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (kailangang `partial`) |
| Runtime | Udon VM (espesyal na binuo at nakabatay sa stack) | WebAssembly sa sandbox, na may limitasyon sa oras ng bawat tawag (tingnan ang [Mga limitasyon](limits.md#compute-budget)) |
| Saklaw ng wika | Limitadong bahagi ng C#, walang generics, halos walang suporta sa mga delegate, walang LINQ at try/catch | Halos buong C# na kino-compile bago patakbuhin (generics, LINQ, try/catch, async sa iisang thread) |
| Resulta ng pag-compile | Udon assembly, na naka-save sa `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Bilang ng mga script sa bawat object | Tig-isang `UdonSharpBehaviour` sa bawat component | Iisang script module sa bawat content (world, prop o avatar), na pinagsasaluhan ng lahat ng behaviour nito at may iisang budget sa oras at iisang channel sa network |
| Reflection | Tinutularan gamit ang mga stub na binubuo ng compiler | Naka-disable bilang default. I-enable ang `enableReflection` sa `CCKWasmProjectDescriptor` at asahang lalaki ang module. |
| Paggamit ng mga thread | Iisang thread | Iisang thread, walang worker thread |

Mas detalyado ang paliwanag tungkol sa bawat aspeto ng CVR sa [Pagpapatakbo ng mga script](architecture.md), [Lifecycle ng script](runtime-lifecycle.md) at [Paggawa ng WASM script](authoring.md).

## Pagtutugma ng mga base class [#base-class-mapping]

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

Madaling makaligtaan ang `partial`. Kailangan ito sa mga subclass ng `WasmBehaviour` dahil binubuo ng CCK ang isa pang bahagi ng class na nagpapanumbalik ng mga value mula sa Inspector at nagdi-dispatch ng mga event (tingnan ang [Paggawa ng WASM script](authoring.md#create-a-behaviour)).

## Mga konsepto [#concepts]

| Konsepto | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokal na manlalaro | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Mga remote na manlalaro | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Display name ng manlalaro | `player.displayName` | `player.GetUsername()` |
| User ID na nananatili sa pagitan ng mga session | `player.userId` (hindi na inirerekomendang gamitin sa public API at maaaring magbago sa pagitan ng mga session) | `player.GetUserId()`, na nangangailangan ng pahintulot sa world na `AccessUserIdentity` |
| Network ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Mga object na na-destroy | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` o `obj.IsDestroyed()`. Puwedeng baguhin ng world script ang anumang nasa sarili nitong world scene. |
| Pagsusuri ng ownership | `Networking.IsOwner(gameObject)` o `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Walang ownership sa antas ng bawat GameObject. Sa world, magkakahiwalay na pumipili ang bawat client ng iisang manlalarong may awtoridad, ang may pinakamababang network ID (tingnan ang [Mga paraan ng pagtatalaga ng awtoridad](networking.md#authority-patterns)). Walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro. Sa prop, gamitin ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (ang nag-spawn ng prop) |
| Paglipat ng ownership | `Networking.SetOwner(player, gameObject)` | Walang built-in na katumbas. Kung pinakamababang network ID ang batayan ng awtoridad, kusang lumilipat ito sa `OnPlayerLeft` kapag umalis ang manlalarong may awtoridad. |
| Pagsulat sa log | `Debug.Log(...)` | `Debug.Log(...)`, na isinusulat sa `Player.log` ng laro (tingnan ang [Mga error ng compiler at pag-debug](errors-and-debugging.md#where-the-log-is)) |

Nasa seksiyong [Player sa pahina ng API ng CVR](api/cvr-bindings.md#player) ang buong API para sa manlalaro, at nasa [Mga object na maaaring gamitin ng script](permissions.md) ang mga tuntunin sa ownership at saklaw.

## Mga callback ng event [#event-callbacks]

| Event ng UdonSharp | Katumbas sa CVR WASM | Mga detalye |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Parehong pangalan | May `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate` din sa WASM para sa code na tatakbo pagkatapos ng mga system ng Unity at CVR (tingnan ang [Pagkakasunod-sunod ng pagpapatakbo](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Parehong pangalan | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Magkaiba ang type ng parameter |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | May hulaping `-ed` sa CVR |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | Iisang argument ang ipinapasa sa CVR, kaya hindi matutukoy kung aling collider ang pinasok. Hindi rin kailanman nagti-trigger ang `OnTriggerEnter(Collider)` ng Unity para sa mga collider ng manlalaro. Ilagay ang bawat trigger zone sa sariling GameObject na may sariling script (tingnan ang [Mga event ng manlalaro](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Pareho | Physics event ng Unity na pareho ang pag-andar |
| `OnCollisionEnter(Collision)` | Pareho | |
| `OnPickup`, `OnDrop` (VRCPickup) | Walang direktang katumbas | Ikinokonekta ang mga interaksiyon sa CVR gamit ang `CVRPointer` / `CVRInteractable` at mga persistent na UnityEvent |
| `OnPreSerialization`, `OnDeserialization` | Walang katumbas | Awtomatiko ang pag-sync sa Udon. Sa CVR, tahasang ginagamit ang `Networking.SendMessage` / `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | May `OnInstanceOwnerChange(CVR.Player)`, pero walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro, kaya ibatay ang awtoridad sa pinakamababang network ID at ilipat ito sa `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | Sa `CVRInput`, basahin ang `CVRInput.GetButtonDown(CVRButton.Jump)` sa `Update`, o mag-subscribe sa `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Walang direktang katumbas | Basahin ang `LocalPlayer.PlayerObject.GetCurrentHeight()` at kalkulahin sa script ang diperensiya sa naunang value |
| `OnStationEntered(VRCPlayerApi)` | Walang direktang katumbas | Mga component para sa upuan ang gamit ng CVR dahil wala itong built-in na station API |
| `VRCPlayerApi.IsUserInVR()` | Walang direktang katumbas. Puwedeng gamiting palatandaan ang `LocalPlayer.GetPlaySpaceOffset()`. Laging zero ang offset na ibinibigay ng laro sa desktop, at hindi na ito zero kapag gumalaw ang user na nasa VR sa loob ng playspace. Zero rin ang resulta kung nakatigil ang user na nasa VR sa mismong gitna ng tracking area. |

Nasa [Mga Event](events.md) ang kumpletong katalogo ng mga event ng CVR.

## Networking [#networking]

Sa networking pinakamalaki ang pagkakaiba ng dalawa.

### Pag-sync ng state sa network sa Udon [#networked-state-udons-approach]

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

Udon ang humahawak sa wire format, iskedyul ng serialization at pag-sync para sa mga manlalarong sumali kalaunan. Sa CVR, kailangang isulat ang bahaging iyon sa script.

### Pag-sync ng state sa network sa CVR [#networked-state-cvrs-approach]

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

Kailangang magdisenyo ng protocol, pumili ng SendType at suriin kung may awtoridad ang nagpadala. Itinuturing ito ng CVR team na isang feature dahil mahuhulaan ang paggamit ng bandwidth at walang awtomatikong prosesong paulit-ulit na tumatakbo nang hindi lantad sa creator, pero mas maraming karaniwang code ang kailangang isulat. Nasa [Counter na naka-sync sa network](examples/06-networked-counter.md) ang kumpletong halimbawa. Saklaw ng [BufferReader at BufferWriter](api/buffer-reader-writer.md) ang pag-pack ng data, at nasa [Networking](networking.md) ang mga budget at tuntunin sa pagtatapon ng mensahe.

### Modelo ng ownership [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Saklaw | Bawat `GameObject` | Walang built-in na modelo. Pumipili ang script ng iisang may awtoridad para sa buong instance. |
| Pagkuha ng ownership | `Networking.SetOwner(player, gameObject)` | Hindi puwede. Ang may awtoridad ay ang manlalarong may pinakamababang network ID. |
| Pagbitaw sa ownership | Awtomatiko sa pag-disconnect | Awtomatiko sa pag-disconnect. Sa `OnPlayerLeft`, lilipat ang awtoridad sa manlalarong may susunod na pinakamababang network ID. |
| Pagsusuri | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Sariling helper na `GetAuthority()` / `IsAuthority()` na gumagamit ng `Player.GetAllPlayers()` |
| Event sa paglipat ng awtoridad | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, na ipinapasa ang umaalis na manlalaro bilang hindi isasama sa pagpili |

May sariling may-ari ang instance sa CVR, pero hindi ito mabasa sa script API ng kasalukuyang build ng laro. Placeholder ang `Networking.GetInstanceOwner()` na walang ibinabalik na aktuwal na manlalaro, at kapag may pagbabago lamang nagti-trigger ang `OnInstanceOwnerChange`, kaya hindi magagamit ang alinman bilang batayan ng awtoridad. Ipinaliliwanag sa [Mga paraan ng pagtatalaga ng awtoridad](networking.md#authority-patterns) ang helper na gumagamit ng pinakamababang network ID bilang kapalit. Pareho ang mga network ID sa bawat client, pero maaaring magkaiba ang pagkakasunod-sunod sa `Player.GetAllPlayers()`, kaya huwag kailanman magtalaga ng mga papel batay sa posisyon sa listahan.

Para malaman kung sa lokal na manlalaro ang prop, gamitin ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Ibig sabihin, ang lokal na manlalaro ang nag-spawn nito. `None` ang context ng may-ari ng mga avatar script sa kasalukuyang client (tingnan ang [Mga object na maaaring gamitin ng script](permissions.md)).

### Mga custom na event sa pagitan ng mga client [#custom-events-across-clients]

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

Para sa manlalarong may awtoridad lamang ipadala ang mensahe, kunin ang manlalaro mula sa sariling helper na `GetAuthority()` at ipasa ang `new short[] { owner.GetNetworkId() }` bilang `playerIds`.

## Input [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (gumagana sa U#, bagaman may limitasyon sa VRC) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`, na inihahambing sa `WasButtonDown` para malaman kung pinindot ang button (nagti-trigger din ang `WasPressedThisFrame` kapag binitiwan ang button sa kasalukuyang CCK module) |
| Mga event ng input ng VRC (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Basahin ang `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight`, at iba pa mula sa `Update` |
| Pagtatakda ng input gamit ang `UdonInputEventArgs.floatValue` | Isulat ang value gamit ang `CVRInput.SetMovement(...)`. May epekto lamang mula sa world script. |

Ipinaliliwanag sa [CVR Input](api/cvr-input.md) kung kailan nag-a-update ang mga value ng input at kung aling mga script ang puwedeng magsulat ng mga ito.

## Storage [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Save data ng world na nananatili sa pagitan ng mga session | Walang built-in na paraan. Ginagamit sa di-inaasahang paraan ang URL/VRCString sa pamamagitan ng mga external na serbisyo. | `WasmScripting.FileStorage`: para lamang sa mga world script, matapos pumayag ang manlalaro, at sa loob ng quota na itinakda ng manlalaro |
| Pagpapanatili ng data ng bawat manlalaro sa pagitan ng mga session | Walang built-in na paraan | Kasama na sa paraang nasa itaas. Nasa sariling computer ng bawat manlalaro ang mga file, kaya hiwalay na ang bawat save para sa bawat manlalaro. |
| State sa loob ng session | Mga field na `[UdonSynced]` | Mga karaniwang field na magkakahiwalay na pinapanatili ng bawat client, at `Networking.SendMessage` para ibahagi ang mga ito |

Malaking bentahe ang storage ng CVR para mapanatili ang data ng isang world sa pagitan ng mga session. Tingnan ang [Storage ng file](file-storage.md) at ang mga halimbawang [Idle](examples/world/idle.md) at [RPG](examples/world/rpg.md).

## HTTP at external na I/O [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Mga kahilingan sa web | `VRCImageDownloader` / `VRCStringDownloader`, na may mga limitasyon at pinapayagan lamang para sa ilang domain | Walang HTTP API para sa mga script sa kasalukuyang build ng laro. May mga pahintulot sa world na `HttpApiAllowed` at `HttpAllowedDomains`, pero sine-save lamang ang mga ito. Tingnan ang [Mga pahintulot sa world](world-permissions.md). |
| Pag-load ng mga texture mula sa URL | `VRCImageDownloader.DownloadImage` | Hindi pa puwede. Isama ang mga texture sa world. |
| Mga raw socket | Hindi puwede | Hindi puwede |

## Mga feature ng wika [#language-features]

| Feature | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generics (`List<T>`, `Dictionary<K,V>`) | Bahagya: mga built-in lamang, walang custom na generic | Ganap na suportado (gamit ang NativeAOT) |
| LINQ | Hindi suportado | Ganap na suportado |
| `try` / `catch` / `finally` | Limitado / naka-disable | Ganap na suportado. Saluhin ang `Exception` at basahin ang `e.GetBaseException()`, dahil binabago ng mga error ng laro at ng mga Debug build ang type ng exception (tingnan ang [Mga exception sa script](errors-and-debugging.md#exceptions-in-your-script)) |
| `async` / `await` | Hindi suportado | Nako-compile, pero sa iisang thread tumatakbo ang lahat, kaya walang magkasabay na trabaho sa magkakahiwalay na thread |
| Mga custom na class (hindi behaviour) | Gamit ang `[System.Serializable]` na may mga partikular na tuntunin | Markahan ang class o struct bilang `[System.Serializable]` at `partial`. Kailangang serializable din ang bawat field nito, kung hindi ay lalaktawan ang buong type (tingnan ang [Serialization](serialization.md#your-own-classes-and-structs)). Nagbi-build din ang `[WasmSerialized]` sa class, pero hindi ipinapakita o sine-save ng Unity ang field. |
| Mga interface | Hindi suportado | Suportado |
| Inheritance | Direktang subclass lamang ng `UdonSharpBehaviour` (walang abstract na type sa pagitan) | Anumang hierarchy ng inheritance, kabilang ang mga abstract na class sa pagitan |
| `struct` | Bahagya | Ganap na suportado, kabilang ang mga readonly struct at record struct |
| Mga delegate / `Action` / `Func` | Hindi suportado | Suportado |
| Unsafe / mga pointer | Hindi suportado | Pinapayagan. Nakaturo ang mga pointer sa sariling memory ng script. |
| Reflection | Tinutularan para lamang sa `GetProgramVariable` / `SendCustomEvent` | Naka-disable bilang default. Ine-enable ito ng `enableReflection` sa `CCKWasmProjectDescriptor` |
| `Span<T>` / `ReadOnlySpan<T>` | Hindi suportado | Ganap na suportado. Dumarating bilang mga span ang mga mensahe sa network at laman ng file. |

Sa pangkalahatan, kapag may limitasyon sa UdonSharp, malamang gumana sa WASM ang bersiyon na gumagamit ng karaniwang C#. Mas bihira ang kabaligtaran.

## Mga attribute [#attributes]

| Attribute ng UdonSharp | Katumbas sa CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Walang katumbas. Gumamit ng tahasang pagpapadala ng mensahe sa network |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Hindi naaangkop |
| `[FieldChangeCallback("PropertyName")]` | Gumawa ng sariling property para sa field, na ang setter ang nagpapatupad ng mga karagdagang epekto |
| `[RecursiveMethod]` | Hindi kailangan dahil suportado ng WASM ang karaniwang recursion |
| `[SerializeField]` | Pareho ang pag-andar sa Unity. Makikita sa Inspector ang private na field at makakarating ang value nito sa script |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Suportado, pero inaalis sa WASM module maliban kung idinagdag ang `UNITY_EDITOR_ATTRIBUTES` sa mga define ng project. Tingnan ang [Mga Attribute na Magagamit sa WASM](api/available-attributes.md). |
| `[ExternallyVisible]` | Kailangan sa anumang method na tinatawag ng laro ayon sa pangalan, gaya ng mga persistent listener ng UnityEvent (Button.onClick at iba pa) at mga Method Call action ng `CVRInteractable`. Ilagay ito sa public na method na walang argument o may iisang argument na `int`, `float`, `string`, `bool` o `Object`. Kapag wala ito, walang epekto ang tawag at walang abiso. Hindi direktang matatawag ng mga animation event ang script dahil inaalis ng laro ang lahat ng animation event maliban sa mga nasa maikling built-in na listahan. Pangalanang `CustomTrigger` ang event at maglagay ng `CVRInteractable` sa object ng Animator na may action na On Custom Trigger na gumagamit ng Method Call. Hinahanap ayon sa pangalan ang mga event ng lifecycle (`Start`, `Update`, ...) at mga event ng laro (`OnPlayerJoined`, `OnPlayerLeft`, ...), at hindi kailangan ng mga ito ang attribute. Tingnan ang [Pagtawag sa mga script mula sa mga UnityEvent](unity-events-rewiring.md#externallyvisible-is-required). |

## Mga karaniwang paraan ng pag-port [#common-porting-patterns]

### Counter na mano-manong sini-sync [#manual-sync-counter]

Sa Udon:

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

Sa CVR (iisang may awtoridad, ang may pinakamababang network ID):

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

May sunod-sunod na paliwanag tungkol sa paraan ng pagtatalaga ng awtoridad sa halimbawang [Counter na naka-sync sa network](examples/06-networked-counter.md).

### Scoreboard mula sa listahan ng mga manlalaro [#player-list-scoreboard]

Sa Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

Sa CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

Gumagana ang `Player.GetAllPlayers()` sa mga world, prop at avatar. Kung may listahang kailangang panatilihing napapanahon, i-update ito mula sa mga event ng laro na `OnPlayerJoined` / `OnPlayerLeft` para hindi kailangang paulit-ulit na kunin ang listahan.

### Mga station at upuan [#station--chair]

May mga built-in na station ang Udon (`VRCStation`) at wala nito ang CVR. Gamitin ang sariling mga component ng CVR para sa upuan (`CVRSeat` sa CCK) at ikonekta ang mga ito sa `WasmBehaviour` sa tulong ng mga UnityEvent. Nakikinig lamang sa UnityEvent ang WASM script at hindi nito pinangangasiwaan ang mismong pag-upo.

## Mga feature na mahirap i-port [#things-that-dont-port-cleanly]

| Feature ng Udon | Katumbas sa CVR |
| --- | --- |
| Interpolation sa pag-sync ng Udon | Ini-interpolate ng `[UdonSynced(UdonSyncMode.Linear)]` at `Smooth` ang mga float na naka-sync. Dahil walang katumbas nito sa CVR, mag-interpolate sa script batay sa lokal na timing at sa natanggap na state. |
| Interactable layer ng VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | Mga CCK component na `CVRPointer` / `CVRInteractable` ang gamit ng CVR, na ikinokonekta gamit ang mga persistent na UnityEvent. |
| Mga station | Walang built-in na station sa CVR. Gamitin ang mga component ng CCK para sa upuan. |
| Konsepto ng compatibility sa Quest sa VRChat | Iisang bersiyon ng mga WASM script ang kasama sa lahat ng platform, at walang hiwalay na variant para sa bawat platform. |
| Pag-load mula sa URL | Wala pang HTTP API para sa mga script sa CVR, at mga flag lamang ng pahintulot sa world ang naroon. Isama muna sa content ang mga ida-download sana. |
| `OnPlayerHeldItemPickupDrop` | Walang katumbas. |

## Mga feature ng CVR na wala sa Udon [#things-cvr-has-that-udon-doesnt]

| Feature | Gamit |
| --- | --- |
| `FileStorage` | Save data ng bawat world na nananatili sa pagitan ng mga session. |
| Malawak na saklaw ng C# | Generics, LINQ, async at ganap na suporta sa try/catch. |
| Mga event para sa mas tiyak na timing | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, na tumatakbo pagkatapos ng lahat ng system ng Unity at CVR. |
| `BufferWriter` / `BufferReader` | Pag-pack ng mga mensahe sa network sa binary format na matipid sa byte. |
| API na `WorldPermissions` | Mga kakayahang inaaprubahan ng manlalaro sa bawat world, gaya ng aktuwal na mga user ID, storage ng file at quota nito. |
| `CVRInput` na may pahintulot na magsulat (para lamang sa mga world script) | Pagkontrol sa input ng lokal na manlalaro gamit ang code. |
| Iisang script module sa bawat content (sa halip na sa bawat component) | Direktang nakagagamit ng shared na state ang mga behaviour sa isang world, nang walang hiwalay na program para sa bawat component. |
| Mga value ng Inspector na naisasama sa build | Nakakarating sa script ang mga value ng field mula sa Inspector kahit walang reflection. |

## Mga limitasyon ng awtomatikong pag-convert ng code [#is-a-translation-layer-feasible]

Hindi praktikal ang direktang pag-convert ng code mula UdonSharp tungong WASM dahil magkaiba ang mismong paraan ng paggana ng mga runtime. Walang malinaw na katumbas sa WASM ng ownership ng Udon sa bawat GameObject. Depende sa disenyo kung ang angkop na kapalit ay iisang may awtoridad (ang may pinakamababang network ID), awtoridad ng nag-spawn o distributed na peer-to-peer. Para sa bawat field na may `[UdonSynced]`, kailangang magpasya sa disenyo kung gaano kadalas magba-broadcast, kung delta o snapshot ang ipapadala at kung paano pangangasiwaan ang mga manlalarong sumali kalaunan. Hindi mahuhulaan ng converter ang mga desisyong ito. Dahil hindi pinapayagan sa Udon ang generics, LINQ at try/catch, hindi kailanman nagagamit ng Udon code ang mga ito. May panganib na hindi gumana ang code kung mula WASM naman ang pag-port.

Praktikal ang mano-manong pag-port gamit ang pahinang ito bilang gabay at ang mga kasamang halimbawa. Makikita sa [mga halimbawa](/wasm/examples/) ang mga paraang pamilyar sa Udon (counter ng mga click, turn-based na laro, state na naka-sync sa network, storage ng file), at tinutukoy ng [Validator ng Script](validator.mdx) ang mga karaniwang pagkakamali sa pag-port mula sa UdonSharp, gaya ng pag-access sa property (`player.displayName` sa halip na `player.GetUsername()`), mga tawag na may kinalaman sa ownership at mga type na walang binding.

## Mga kaugnay na pahina [#related]

Ipinaliliwanag sa [Pagpapatakbo ng mga script](architecture.md) kung paano binuo ang WASM runtime, at saklaw ng [Mga object na maaaring gamitin ng script](permissions.md) ang puwedeng tawagin at gamitin ng mga world, prop at avatar. Nasa [Mga Event](events.md) ang kumpletong katalogo ng mga event at mga signature, at nasa [Networking](networking.md) ang pagpapadala at pagtanggap ng mga mensahe. Nasa [Mga Halimbawa](/wasm/examples/) ang mga paraang handang subukan para sa mga karaniwang pangangailangan sa gameplay, at nakalista sa [Mga API na Hindi Available](api/not-exposed.md) ang mga hindi pinapayagan ng sandbox sa CVR.
