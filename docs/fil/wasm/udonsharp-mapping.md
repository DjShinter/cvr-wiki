---
title: Pagtutugma ng mga feature ng UdonSharp at CVR WASM
description: "Reperensiya sa pag-port para sa mga creator ng VRChat, na nagpapakita ng katumbas sa CVR WASM ng mga base class, event, networking, ownership at input ng UdonSharp."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Magagamit sa pag-script sa CVR ang karamihan sa mga konseptong pamilyar na sa mga creator na gumagamit ng UdonSharp sa VRChat. Limitadong bahagi ng C# ang kino-compile ng UdonSharp bilang Udon bytecode ng VRChat, samantalang sa CVR WASM, mas malawak na bahagi ng C# ang kino-compile bilang WebAssembly gamit ang NativeAOT at pinapatakbo sa Wasmtime. Subclass ng base behaviour ang gamit sa pag-script sa parehong sistema, na kapwa may API na kahawig ng `Player`, mga event para sa manlalaro, prop at world, at paraan para magpadala ng mensahe sa network.

Malaki ang pagkakaiba ng dalawa sa pag-sync at sa saklaw ng C#. Awtomatikong sini-sync ng Udon ang mga field, samantalang sa WASM, kailangang tahasang magpadala ng mensahe para sa anumang shared na state. Suportado rin sa WASM ang generics, LINQ, inheritance, try/catch at binary serialization, na pawang wala sa Udon. Nasa mga talahanayan sa ibaba ang mga katumbas sa bawat sistema para ma-port ang script nang paisa-isang bahagi.

Batay ang paghahambing sa UdonSharp (https://github.com/vrchat-community/UdonSharp) at sa mga stub class na `CVR` at `WasmScripting` (`Assembly-CSharp.dll`) na kasama sa CCK Wasm package.

## Pangkalahatang arkitektura [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Base class | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (kailangang ideklara bilang `partial`) |
| Runtime | Udon VM (espesyal na binuo at nakabatay sa stack) | Wasmtime 34, na gumagamit ng epoch para mapahinto ang pagpapatakbo |
| Saklaw ng C# | Limitadong bahagi ng C#, walang generics, LINQ o try/catch at karaniwang walang suporta sa mga delegate | Buong C# gamit ang NativeAOT, kabilang ang generics, LINQ, try/catch at async sa iisang thread |
| Resulta ng pag-compile | Udon assembly na naka-save sa `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Bilang ng mga script sa bawat object | Tig-isang `UdonSharpBehaviour` sa bawat component | Iisang VM na pinagsasaluhan ng maraming behaviour sa bawat root ng content (avatar, prop o world) |
| Reflection | Tinutularan ang reflection gamit ang mga stub na binubuo ng compiler | Naka-disable bilang default (`<IlcDisableReflection>true</IlcDisableReflection>`), pero puwedeng i-enable sa bawat project |
| Paggamit ng mga thread | Iisang thread | Iisang thread dahil naka-disable ang mga WASM thread |

Mas detalyado ang paliwanag sa bawat aspeto ng CVR sa [Arkitektura ng WASM](architecture.md), [Lifecycle ng runtime](runtime-lifecycle.md) at [Pagsulat ng WASM Script](authoring.md).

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

Madaling maligtaan ang `partial`, pero kailangan ito sa bawat subclass ng `WasmBehaviour` dahil bumubuo ang source generator ng isa pang partial na deklarasyon ng class para sa serialization (tingnan ang [Pagsulat ng WASM Script](authoring.md#create-a-behaviour)).

## Mga konsepto [#concepts]

| Konsepto | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokal na manlalaro | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Mga remote na manlalaro | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Display name ng manlalaro | `player.displayName` | `player.GetUsername()` |
| User ID na nananatili sa pagitan ng mga session | `player.userId` (hindi na inirerekomendang gamitin sa public API at maaaring magbago sa pagitan ng mga session) | `player.GetUserId()`, na nangangailangan ng pahintulot sa world na `AccessUserIdentity` |
| Network ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| World at scene | `VRC.SDKBase.Utilities.IsValid(...)` | Para sa world script, laging nasa saklaw na "Self" ang scene, at nasa `CVR.World` ang mga getter ng world |
| Pagsusuri kung lokal na manlalaro ang may-ari | `Networking.IsOwner(gameObject)` o `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Walang ownership sa antas ng bawat GameObject. Sa world, magkakahiwalay na pumipili ang mga client, pero iisang manlalaro ang napipili nilang may awtoridad dahil pinakamababang network ID ang batayan (tingnan ang [Mga paraan ng pagtatalaga ng awtoridad](networking.md#authority-patterns)). Sa kasalukuyang build ng laro, walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()`. Sa prop, matutukoy kung ang lokal na manlalaro ang nag-spawn nito gamit ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. |
| Paglipat ng ownership | `Networking.SetOwner(player, gameObject)` | Walang built-in na katumbas. Kung pinakamababang network ID ang batayan, kusang lumilipat ang awtoridad sa `OnPlayerLeft` kapag umalis ang manlalarong may hawak nito. |
| Pagsulat sa log | `Debug.Log(...)` | `Debug.Log(...)` (manu-manong bina-bind ng `WasmScripting.Bindings.Manual.DebugLinks`) |

Nasa seksiyong [Player sa Mga Host Function ng CVR](api/cvr-bindings.md#player) ang buong API para sa manlalaro, at nasa [Mga Pahintulot at Pagkontrol sa Access](permissions.md) ang mga tuntunin sa ownership at saklaw.

## Mga callback para sa mga event [#event-callbacks]

| Event ng UdonSharp | Katumbas sa CVR WASM | Mga detalye |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Magkaparehong pangalan | Nagbibigay din ang WASM ng `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate` para sa code na kailangang tumakbo pagkatapos ng mga system ng Unity at CVR (tingnan ang [Pagkakasunod ng pagpapatakbo](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Magkaparehong pangalan | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Magkaiba ang type ng parameter sa dalawang API |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | May hulaping `-ed` ang pangalan sa CVR |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | Iisang argument ang ipinapasa ng CVR, kaya walang impormasyong nagsasaad kung aling trigger ang nagpasimula ng event. Para sa hiwalay na pag-dispatch sa bawat trigger, gamitin ang `OnTriggerEnter(Collider)` ng Unity (tingnan ang [Mga event ng manlalaro](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Pareho | Physics event ng Unity na pareho ang pag-andar sa UdonSharp at CVR WASM |
| `OnCollisionEnter(Collision)` | Pareho | |
| `OnPickup`, `OnDrop` (VRCPickup) | Walang direktang katumbas | Ikinokonekta ang mga interaksiyon sa CVR gamit ang `CVRPointer` o `CVRInteractable` at mga persistent na UnityEvent |
| `OnPreSerialization`, `OnDeserialization` | Walang katumbas | Awtomatiko ang pag-sync sa Udon, samantalang sa CVR, kailangang tahasang gamitin ang `Networking.SendMessage` at `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | May `OnInstanceOwnerChange(CVR.Player)`, pero walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro, kaya ibatay ang awtoridad sa pinakamababang network ID at ilipat ito sa `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | Para sa input sa `CVRInput`, basahin ang resulta ng `CVRInput.GetButtonDown(CVRButton.Jump)` sa `Update` o mag-subscribe sa `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Walang direktang katumbas | Kunin ang value mula sa `LocalPlayer.PlayerObject.GetCurrentHeight()` at kalkulahin ang diperensiya sa naunang value |
| `OnStationEntered(VRCPlayerApi)` | Walang direktang katumbas | Sariling mga component para sa upuan ang gamit ng CVR dahil wala itong built-in na station API |
| `VRCPlayerApi.IsUserInVR()` | Walang direktang binding, pero puwedeng gamiting palatandaan ang `LocalPlayer.GetPlaySpaceOffset()`. Ibinabalik ng `PlayerSetup.GetPlayerPlaySpaceOffset` ang `Vector3.zero` kapag `isUsingVr == false`. Kaya laging zero ang value sa desktop, samantalang sa VR, hindi na zero ang value kapag gumalaw ang user sa loob ng playspace. Zero rin ang resulta kapag nakatigil ang user na nasa VR sa mismong gitna ng tracking area. |

Nakalista sa [Mga Event](events.md) ang lahat ng event ng CVR.

## Networking [#networking]

Pinakamalaki ang agwat ng UdonSharp at CVR WASM sa paraan ng networking.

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

Ang Udon ang humahawak sa wire format, sa iskedyul ng serialization at sa pag-sync ng state para sa mga manlalarong sumali kalaunan. Sa CVR, kailangang isulat ang code para sa tatlong iyon.

### Pag-sync ng state sa network sa CVR [#networked-state-cvrs-approach]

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

Kailangang magtakda ng protocol, pumili ng SendType at tiyaking may awtoridad ang nagpadala. Itinuturing itong bentahe ng team ng CVR dahil mahuhulaan ang konsumo ng bandwidth at tahasang nakasaad sa script ang lahat ng ginagawa para sa pag-sync, bagaman mas maraming paulit-ulit na code ang kailangang isulat. Nasa [Counter na naka-sync sa network](examples/06-networked-counter.md) ang kumpletong bersiyon. Ipinapaliwanag sa [BufferReader at BufferWriter](api/buffer-reader-writer.md) kung paano binubuo ang mensahe, at sa [Networking](networking.md) naman ang mga budget at ang mga kundisyon kung kailan itinatapon ang mensahe.

### Modelo ng ownership [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Saklaw ng ownership | Bawat `GameObject` | Walang built-in na ownership, kaya ang script ang nagtatalaga ng iisang may awtoridad para sa buong instance |
| Pagkuha ng ownership | `Networking.SetOwner(player, gameObject)` | Walang paraan para kunin ang ownership. Nasa manlalarong may pinakamababang network ID ang awtoridad. |
| Pagbitiw sa ownership | Kusa kapag naputol ang koneksiyon ng may-ari | Kusa kapag naputol ang koneksiyon ng manlalarong may awtoridad. Sa `OnPlayerLeft`, pumapalit ang manlalarong may pinakamababang network ID sa mga natitira. |
| Pagtukoy sa may-ari | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Mga helper function na `GetAuthority()` / `IsAuthority()` na isinusulat sa script at gumagamit ng `Player.GetAllPlayers()` |
| Event sa paglipat ng ownership | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, na nagpapasa sa umaalis na manlalaro para hindi siya isama sa pagpili |

May nakatalagang may-ari ang instance sa CVR, pero walang paraan para matukoy siya gamit ang script API sa kasalukuyang build ng laro. Placeholder ang `Networking.GetInstanceOwner()` kaya wala itong ibinabalik na aktuwal na manlalaro, at nangyayari lamang ang `OnInstanceOwnerChange` kapag nagbago ang may-ari. Dahil dito, hindi magagamit ang dalawang iyon bilang batayan ng awtoridad. Nasa [Mga paraan ng pagtatalaga ng awtoridad](networking.md#authority-patterns) ang paliwanag sa helper function na pumipili sa manlalarong may pinakamababang network ID. Pare-pareho ang mga network ID sa lahat ng client, pero maaaring magkaiba ang pagkakasunod-sunod ng mga manlalaro sa resulta ng `Player.GetAllPlayers()`, kaya huwag magtalaga ng role batay sa posisyon sa listahan.

Sa prop, sinusuri ng `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` kung ang lokal na manlalaro ang nag-spawn ng prop. Sa kasalukuyang client naman, `None` ang context ng may-ari para sa mga script ng avatar (tingnan ang [Mga Pahintulot at Pagkontrol sa Access](permissions.md)).

### Mga custom na event sa pagitan ng mga client [#custom-events-across-clients]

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

Para sa manlalarong may awtoridad lamang ipadala ang mensahe, kunin ang manlalaro sa tulong ng helper function na `GetAuthority()` at ipasa ang `new short[] { owner.GetNetworkId() }` bilang `playerIds`.

## Input [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (gumagana sa U# bagaman nililimitahan ng VRC ang paggamit nito) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| Mga event ng VRC para sa input (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Basahin ang `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` at iba pa sa `Update` |
| Pagtatakda ng input gamit ang `UdonInputEventArgs.floatValue` | Isulat ang value gamit ang `CVRInput.SetMovement(...)`, na may epekto lamang kapag tinawag mula sa world script |

Saklaw ng [CVR Input](api/cvr-input.md) ang paggamit ng dalawang buffer sa memory at kung aling mga script ang pinapayagang magsulat ng input.

## Storage [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Save data ng world sa pagitan ng mga session | Walang built-in na storage, kaya ginagamit na workaround ang URL/VRCString sa tulong ng mga panlabas na serbisyo | Para lamang sa mga world ang `WasmScripting.FileStorage`, na may quota para sa bawat world at nagsusulat ng naka-encrypt na data sa disk |
| Pagpapanatili ng data sa pagitan ng mga session para sa bawat manlalaro | Walang built-in na storage | Parehong storage ang gamit. Hatiin ang data sa loob ng save file ayon sa `Player.GetUserId()`. |
| State sa loob ng isang session | Mga field na may `[UdonSynced]` | `[WasmSerialized]` sa mga private na field, kasama ang `Networking.SendMessage` para mag-sync sa pagitan ng mga client |

Malaking bentahe ang storage ng CVR para sa data na kailangang manatili sa iisang world sa pagitan ng mga session. Makikita ang detalye sa [Storage ng file](file-storage.md) at ang paggamit nito sa mga halimbawang [Larong idle](examples/world/idle.md) at [Single-player na RPG](examples/world/rpg.md).

## HTTP at panlabas na I/O [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Mga kahilingan sa web | `VRCImageDownloader` / `VRCStringDownloader`, na limitado ang magagawa at gumagana lamang sa mga pinapayagang domain | Naka-save na ang mga pahintulot sa world na `HttpApiAllowed` at `HttpAllowedDomains`, bagaman walang HTTP host function sa build na ito. Tingnan ang [Mga pahintulot sa world](world-permissions.md). |
| Pag-load ng mga texture mula sa URL | `VRCImageDownloader.DownloadImage` | Hindi pa puwedeng mag-load mula sa URL, kaya isama ang mga texture sa world |
| Mga raw socket | Hindi magagamit | Hindi magagamit |

## Mga feature ng C# [#language-features]

| Feature | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generics (`List<T>`, `Dictionary<K,V>`) | Mga built-in na generic type lamang ang suportado, kaya hindi puwedeng gumawa ng sariling generics | Buong suporta sa pamamagitan ng NativeAOT |
| LINQ | Walang suporta | Buong suporta |
| `try` / `catch` / `finally` | Limitado o naka-disable | Buong suporta, at tumatawid palabas ng WASM ang mga exception pabalik sa host |
| `async` / `await` | Walang suporta | Suportado sa C#, pero sa iisang thread lamang (sa mismong tawag pa rin tumatakbo ang mga continuation) |
| Mga custom na class na hindi behaviour | Gamit ang `[System.Serializable]`, na may mga partikular na tuntunin | Ilagay ang `[WasmSerialized]` sa class para ma-serialize ang mga field ayon sa karaniwang tuntunin |
| Mga interface | Walang suporta | May suporta |
| Inheritance | Direktang subclass lamang ng `UdonSharpBehaviour`, kaya walang abstract type sa pagitan | Suportado ang anumang bilang ng antas ng inheritance, pati ang mga abstract na class sa pagitan |
| `struct` | Limitado ang suporta | Buong suporta, pati sa mga readonly struct at record struct |
| Mga delegate / `Action` / `Func` | Walang suporta | May suporta |
| Unsafe na code at mga pointer | Walang suporta | Walang suporta dahil bina-block ng WASM, at wala ring raw pointer dito |
| Reflection | Tinutularan lamang para sa `GetProgramVariable` at `SendCustomEvent` | Naka-disable bilang default (`IlcDisableReflection=true`), pero puwedeng i-enable sa bawat project |
| `Span<T>` / `ReadOnlySpan<T>` | Walang suporta | Buong suporta at ginagamit sa buong sandbox |

Kapag may limitasyon sa UdonSharp, malamang na gumana sa WASM ang bersiyon ng code na gumagamit ng karaniwang C#. Mas bihirang gumana sa UdonSharp ang katumbas na code na gumagana sa WASM.

## Mga attribute [#attributes]

| Attribute ng UdonSharp | Katumbas sa CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Walang katumbas, kaya isulat mismo sa script kung paano magpapadala at tatanggap ng mga mensahe sa network |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Hindi naaangkop |
| `[FieldChangeCallback("PropertyName")]` | Idaan sa isang property ang pag-access sa field at ilagay sa setter nito ang mga karagdagang aksiyong kailangang mangyari sa pagtatakda ng value |
| `[RecursiveMethod]` | Hindi na kailangan dahil suportado ng WASM ang karaniwang recursion |
| `[SerializeField]` | Pareho ang pag-andar sa Unity at sa WASM |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Suportado ang mga attribute na ito, pero inaalis ang mga ito sa WASM module kung wala ang `UNITY_EDITOR_ATTRIBUTES` sa mga define ng project. Tingnan ang [Mga Attribute na Magagamit sa WASM](api/available-attributes.md). |
| `[ExternallyVisible]` | Kailangan ang attribute sa mga method na tinatawag ng host ayon sa pangalan, gaya ng mga persistent listener ng UnityEvent (Button.onClick at iba pa) at mga method na tinatawag mula sa `CVRInteractable` o animation event. Kung wala ang attribute, walang mangyayari sa pagtawag at walang lalabas na error. Hindi ito kailangan sa mga lifecycle event (`Start`, `Update`, ...) at mga event sa laro (`OnPlayerJoined`, `OnPlayerLeft`, ...) dahil hinahanap ang mga ito ayon sa mga pangalan sa enum. Tingnan ang [Pag-redirect ng mga UnityEvent](unity-events-rewiring.md#externallyvisible-is-required). |

## Mga karaniwang paraan ng pag-port [#common-porting-patterns]

### Counter na may manual na pag-sync [#manual-sync-counter]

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

Sa CVR (iisang may awtoridad, ang manlalarong may pinakamababang network ID)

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

Nasa [Counter na naka-sync sa network](examples/06-networked-counter.md) ang buong bersiyon sa CVR para madaling maihambing sa halimbawa ng Udon.

### Scoreboard mula sa listahan ng mga manlalaro [#player-list-scoreboard]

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

Gumagana ang `Player.GetAllPlayers()` sa mga world, prop at avatar. Kung kailangang panatilihing napapanahon ang listahan, i-update ito kapag tinawag ang mga callback para sa mga event sa laro na `OnPlayerJoined` / `OnPlayerLeft` para hindi kailangang paulit-ulit na kunin ang listahan.

### Mga station at upuan [#station--chair]

May built-in na station ang Udon (`VRCStation`). Sa CVR, walang built-in na station, kaya gamitin ang mga component nito para sa upuan (`CVRSeat` sa CCK) at ikonekta ang mga ito sa `WasmBehaviour` gamit ang mga UnityEvent. Nakikinig lamang sa UnityEvent ang script ng WASM, at ang component ang humahawak sa mismong pag-upo.

## Mga feature na mahirap i-port [#things-that-dont-port-cleanly]

| Feature ng Udon | Katumbas sa CVR |
| --- | --- |
| Interpolation sa pag-sync ng Udon | Ini-interpolate ng `[UdonSynced(UdonSyncMode.Linear)]` at `Smooth` ang mga float na naka-sync. Dahil walang katumbas nito sa CVR, kailangang mag-interpolate sa script batay sa lokal na timing at sa natanggap na state. |
| Interactable layer ng VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | Mga CCK component na `CVRPointer` o `CVRInteractable` ang gamit ng CVR, na ikinakabit sa pamamagitan ng mga persistent na UnityEvent. |
| Mga station | Walang built-in na station sa CVR, kaya gamitin ang mga component ng CCK para sa upuan. |
| Compatibility ng VRChat sa Quest | Iisang bersiyon ng bawat script ng WASM ang kasama sa lahat ng platform, kaya walang hiwalay na bersiyon para sa bawat platform. |
| Pag-load ng content mula sa URL | Sa CVR, mga flag pa lamang para sa pahintulot sa world ang mayroon para sa HTTP at wala pang binding, kaya isama muna sa world ang content na ida-download sana. |
| `OnPlayerHeldItemPickupDrop` | Walang katumbas sa CVR. |

## Mga feature ng CVR na wala sa Udon [#things-cvr-has-that-udon-doesnt]

| Feature | Gamit |
| --- | --- |
| `FileStorage` | Pinananatili ang save data ng bawat world sa pagitan ng mga session. |
| Mas malawak na saklaw ng C# | Suporta sa generics, LINQ at async, pati buong suporta sa try/catch. |
| Mga event para sa mas tiyak na timing | Tumatakbo ang `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` pagkatapos ng lahat ng system ng Unity at CVR. |
| `BufferWriter` / `BufferReader` | Pagbuo ng mga mensahe sa network sa binary format na matipid sa byte. |
| API na `WorldPermissions` | Nangangailangan ng pag-apruba ng user ang mga karagdagang kakayahan para sa pagkakakilanlan ng user, HTTP at quota sa storage. |
| Pagsulat sa `CVRInput` (para lamang sa mga script ng world) | Puwedeng kontrolin sa code ang input ng lokal na manlalaro. |
| Iisang VM sa bawat root ng content | Puwedeng magtulungan at gumamit ng shared na state ang daan-daang behaviour sa isang world nang walang dagdag na overhead mula sa pagpapatakbo ng sariling VM sa bawat component. |
| Serialization na pinangangasiwaan ng source generator | Mas kaunting byte ang kailangan kaysa sa pag-sync ng Udon na gumagamit ng reflection. |

## Mga limitasyon ng awtomatikong pag-convert ng code [#is-a-translation-layer-feasible]

Hindi praktikal ang converter na direktang nagsasalin ng code mula UdonSharp tungong WASM dahil magkaiba ang mismong paraan ng paggana ng mga runtime. Walang direktang katumbas sa WASM ang ownership ng Udon sa bawat GameObject, kaya depende sa disenyo kung iisang manlalaro ang may awtoridad batay sa pinakamababang network ID, kung ang nag-spawn ang may hawak nito, o kung ipinamamahagi ito sa mga peer. Para sa bawat field na may `[UdonSynced]`, kailangang magpasya kung gaano kadalas magba-broadcast, kung delta o snapshot ang ipapadala at kung paano isi-sync ang state para sa mga manlalarong sumali kalaunan. Hindi mahihinuha ng converter ang mga desisyong ito. May panganib ding masira ang code sa pag-port pabalik sa Udon dahil naka-disable roon ang generics, LINQ at try/catch, kaya hindi kailanman nagagamit ng code ng Udon ang mga ito.

Mas praktikal na i-port ang code nang mano-mano gamit ang pahinang ito at ang mga kasamang halimbawa. Makikita sa [mga halimbawa](/wasm/examples/) ang mga paraang ginagamit din sa Udon para sa counter ng mga click, mga larong turn-based, state na naka-sync sa network at storage ng file. Tinutukoy ng [Validator ng Script](validator.mdx) ang mga karaniwang pagkakamali sa pag-port mula sa UdonSharp, gaya ng maling pag-access sa property (`player.displayName` sa halip na `player.GetUsername()`), mga tawag na may kinalaman sa ownership at mga type na walang binding.

## Mga kaugnay na pahina [#related]

Inilalarawan sa [Arkitektura ng WASM](architecture.md) kung paano binuo ang WASM runtime, habang saklaw ng [Mga Pahintulot at Pagkontrol sa Access](permissions.md) ang paghihiwalay ng mga linker at ang mga pagsusuri sa may-ari at saklaw. Nasa [Mga Event](events.md) ang kumpletong katalogo ng mga event at mga signature nito, at nasa [Networking](networking.md) ang paliwanag sa pagpapadala at pagtanggap ng mga mensahe. Nasa [Mga Halimbawa](/wasm/examples/) ang mga paraang handang subukan para sa mga karaniwang pangangailangan sa gameplay, at nakalista sa [Mga API na Hindi Available](api/not-exposed.md) ang mga hindi pinapayagan ng sandbox sa CVR.
