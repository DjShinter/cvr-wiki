---
title: Paggawa ng WASM script
description: "Paggawa ng CVR WASM script mula sa simula, mula sa paglikha ng C# file at subclass ng WasmBehaviour hanggang sa pag-set up ng mga event at pagrehistro ng script sa project descriptor."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Ang WASM script ay isang C# class na nagmamana sa `WasmBehaviour`. Gawin ang class sa Unity project na may CCK Wasm package (`Assets > Create > CVR Wasm Behavior (C#)`) at maglagay ng `CCKWasmProjectDescriptor` sa root ng avatar, prop o world. Pagkatapos, ikabit ang component sa alinmang child ng root o idagdag ang script sa listahang `includedScripts` ng descriptor. Awtomatikong hinahanap ang mga method na kapangalan ng value sa enum na `UnityEvents` o `GameEvents` upang matawag ang mga ito sa runtime.

## Mga kinakailangan [#prerequisites]

Kailangan ang bersiyon ng Unity na tugma sa CVR CCK at ang package na `CVR.CCK.Wasm` na naka-import sa project. Kailangan din ng koneksiyon sa internet sa unang build dahil dina-download ng pipeline ang .NET 10 preview SDK, WASI SDK 25 at CCK WASM module 0.0.86 sa `ChilloutVR/CVRBuildTools/` sa loob ng lokal na folder ng application data (`%LOCALAPPDATA%` sa Windows).

## Paggawa ng behaviour [#create-a-behaviour]

Sa Unity, piliin ang Assets > Create > CVR Wasm Behavior (C#). Mula sa template na ito ang nilalaman ng bagong file.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Kailangang magmana ang class sa `WasmBehaviour`, direkta man o sa pamamagitan ng ibang class. Para magkaroon ng mga instance sa mga GameObject, hindi puwedeng abstract ang class dahil nilalaktawan ng `WasmBuildProcessor` ang mga abstract na type sa listahan ng descriptor.

Panatilihin ang keyword na `partial` sa subclass ng `WasmBehaviour` at sa anumang custom na class na may `[WasmSerialized]`. Kailangan ito dahil binubuo ng build pipeline ang kabilang bahagi ng class para maiugnay ang class sa serializer. Madaling makaligtaan ang pagkukulang na ito dahil nako-compile pa rin ang class na `WasmBehaviour` kahit walang `partial`, pero hindi tama ang pag-serialize rito.

Puwedeng gumamit ng file-scoped na namespace at maglagay ng isang top-level na type sa bawat file. Mga file lamang sa mga path na nakolekta ng CCK pipeline ang kino-compile nito, kaya hindi nito kino-compile ang buong `asmdef` ng Unity.

## Mga method para sa mga event [#hook-events]

Pangalan ng method ang batayan ng build processor sa pagtukoy ng mga event. Ibigay sa public o private na method ang pangalan ng isang value mula sa alinmang enum, at awtomatikong tatawagin ang method kapag nangyari ang event.

### Mga karaniwang event ng Unity [#unity-events-subset]

Narito ang mga event na karaniwang ginagamit. Nasa pahina ng [Mga Event](./events.md) ang buong listahan.

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### Mga event sa laro [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

Sa pagbabago lamang ng may-ari tinatawag ang `OnInstanceOwnerChange`, at walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro. Kaya walang maaasahang mapagkukunan sa dalawang ito para matukoy ng script ang kasalukuyang may-ari. Para magtakda ng isang manlalarong may awtoridad sa shared na state, gamitin ang pattern sa [Networking](networking.md#authority-patterns) na pumipili sa manlalarong may pinakamababang network ID.

### Mga event ng Unity na hindi pinapayagan [#disallowed-unity-events]

Gumagamit ang `WasmBehaviour` ng mga stub para sa `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` at `OnApplicationPause(bool)`, kaya hindi tatakbo ang mga event na ito kahit may depinisyon para sa mga ito sa script. Nasa block na `#if !CVR_SCRIPTING_ENVIRONMENT` ng `WasmScripting.WasmBehaviour` ang mga stub.

## Serialization ng state [#serialize-state]

Sine-serialize ang mga public na field bilang default, pero puwedeng baguhin ang gawi sa bawat field gamit ang mga attribute sa `WasmScripting`.

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

Kahit walang attribute, sine-serialize bilang default ang mga primitive na type sa C# (`int`, `bool`, `string`, `float`, ...), mga reference sa `UnityEngine.Object`, mga array, `IList<T>` at `IDictionary<K,V>` (batay sa `WasmScripting.allow`). Nasa [Serialization](serialization.md) ang kumpletong mga tuntunin.

## Pagkabit ng descriptor at script sa content [#attach-to-a-content-root]

Kailangang may `CCKWasmProjectDescriptor` ang root GameObject ng avatar, prop o world. Sa Inspector, idagdag ito gamit ang `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Nasa ibaba ang mga field ng descriptor (`WasmScripting.CCKWasmProjectDescriptor`).

| Field | Gamit |
| --- | --- |
| `enableDebugging` | Nagbi-build gamit ang configuration na `Debug`, na mas mabagal at may kasamang mga symbol. Awtomatiko rin itong tina-toggle sa Play Mode. |
| `enableReflection` | Inaalis ang `<IlcDisableReflection>true</IlcDisableReflection>` sa binuong csproj upang ma-enable ang reflection sa runtime, na nagpapalaki nang husto sa `.wasm`. |
| `includedScripts[]` | Mga C# script na isinasama sa pag-compile ng module kahit walang component sa hierarchy na gumagamit sa mga ito. May `isActive` at reference sa `MonoScript` ang bawat entry. |
| `projectDefines[]` | Mga custom na define para sa preprocessor (`isActive` at `define`). Awtomatikong inaayos ang mga pangalan upang matiyak na valid ang mga ito bilang identifier. |
| `externalProjectPath` | Path ng sariling `.csproj` ng project. Kapag itinakda ito, direktang pinapatakbo ng pipeline ang `dotnet publish` sa file at ginagamit ang output bilang module, kaya nilalaktawan ang pagbuo ng csproj. |

Dalawa ang paraan para maisama ang script sa build. Dahil ini-scan ng build processor ang hierarchy, karaniwan ay ikinakabit ang subclass ng `WasmBehaviour` sa alinmang GameObject sa loob ng root. Puwede ring idagdag ang `MonoScript` sa `includedScripts` para sa mga utility type o mga callback na tinatawag nang dynamic at hindi kailanman ikinakabit bilang component.

## Mga define sa pag-compile [#compile-defines]

Ayon sa uri ng content na bina-build, laging nagtatakda ang nabuong csproj ng eksaktong isa sa `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` o `CVR_SCRIPTING_CONTEXT_WORLD`, kasama ang anumang custom na define mula sa `projectDefines`.

Mas malaki na ngayon ang epekto ng define para sa context. Mula sa CCK 4.0.2 Preview.3, sa world linker nagli-link ang mga module ng world, samantalang sa prop linker nagli-link ang mga module ng prop at avatar. Walang binding sa prop linker para sa paggawa ng object, mga global na setting sa pag-render at physics, `Input`, compute, `World`, `WorldSettings`, `WorldPermissions` o `FileStorage`. Nako-compile ang mga tawag sa mga iyon mula sa prop o avatar, pero walang epekto sa runtime, kaya ilagay sa loob ng `#if CVR_SCRIPTING_CONTEXT_WORLD` ang code na para lamang sa world. Ipinaliliwanag ang pagkakaiba ng dalawang linker sa [seksiyon tungkol sa linker sa Mga Pahintulot at Pagkontrol sa Access](permissions.md#layer-1-the-linker).

Nakatakda rin ang `CVR_SCRIPTING_ENVIRONMENT` sa environment ng script (ginagamit ito ng `WasmScripting.WasmBehaviour` sa simula ng file). Sa define na ito, puwedeng ihiwalay ang mga tool sa loob ng Unity Editor sa code na kino-compile para sa WASM. Halimbawa, ilagay sa loob ng `#if !CVR_SCRIPTING_ENVIRONMENT` ang mga type na para lamang sa editor.

## Mga tawag sa method [#invoke-and-call]

Karaniwang tawag sa C# method ang ginagamit sa loob ng script. Kapag galing naman sa system ng `UnityEvent` ng Unity ang tawag sa behaviour (halimbawa, `Button.onClick`), awtomatikong binabago ng build processor ang mga persistent call upang dumaan sa `TriggerScriptEvent(...)`. Nasa [Pag-redirect ng mga UnityEvent](unity-events-rewiring.md) ang detalye ng prosesong ito.

## Mga kasalukuyang limitasyon [#current-limitations]

Gaya ng nabanggit sa itaas, dapat ideklara ang bawat subclass ng `WasmBehaviour` at bawat custom na class na may `[WasmSerialized]` bilang `partial` para magamit ang mga ito ng generator para sa serialization.

Dahil sa limitasyon ng CCK, hindi naisasama sa WASM module ang mga script sa mga prefab na nasa labas ng main scene. Ilagay sa main scene ang mga kailangang object, panatilihing inactive ang mga ito hanggang sa kailanganin, at gumawa ng mga instance mula roon. Naglalabas din ng mga error sa pahintulot kapag sinusundan ng script ang hierarchy ng mga Prefab sa labas ng scene, dahil minamarkahan ng scope resolver bilang `CVRScriptScopeContext.None` ang laman ng prefab at tinatanggihan ang saklaw na iyon sa bawat pagsusuri ng access.

Nabibigo ang mga pagsusuri ng access para sa avatar script sa kasalukuyang client. `None` ang context ng may-ari na natutukoy para sa root ng avatar, kaya naglalabas ng exception sa avatar ang anumang binding na tumatawag sa `CheckAccess`. Ipinaliliwanag ang dahilan sa [seksiyon tungkol sa context ng script sa Mga Pahintulot at Pagkontrol sa Access](permissions.md#layer-2-the-script-context).

Walang suporta para sa mga field na ang type ay `ScriptableObject`. Itago ang shared na data sa mga field na sine-serialize sa isang `WasmBehaviour` component.

Hindi nababago ng `[DefaultExecutionOrder]` kung kailan tatakbo ang script kaugnay ng mga built-in na system ng Unity o CVR. Iwasan ding umasa sa pagkakasunod ng mga behaviour sa loob ng iisang VM. Para magpatakbo ng code pagkatapos ng lahat ng ibang gawain sa phase, gamitin ang `PostUpdate`, `PostLateUpdate` o `PostFixedUpdate` (tingnan ang [Pagkakasunod ng pagpapatakbo sa Mga Event](events.md#execution-order)).

Dahil hindi kayang i-animate ng `Animator` ang mga field ng `WasmBehaviour`, baguhin ang state na iyon sa pamamagitan ng pagtawag sa mga method mula sa script.

Iisang WASM thread ang pinapatakbuhan ng `StartCoroutine` at ng mga async pattern, kaya hindi naibabalik sa Unity ang kontrol sa pagitan ng mga await. Gamitin ang `Update` o `FixedUpdate` para sa mga gawaing kailangang gawin sa regular na pagitan.

## Talaan ng mga dapat suriin bago mag-build [#before-you-build]

Tiyaking may `CCKWasmProjectDescriptor` ang root at ang bawat type na tinutukoy ng `MonoScript` ay subclass ng `WasmBehaviour` na nakadeklara bilang `partial`. Iwasan ang mga API na hindi available, gaya ng `Application`, `System.IO` at `System.Net`, pati ang mga API na para lamang sa world kapag para sa prop o avatar ang script (tingnan ang listahan sa [Mga API na Hindi Available](api/not-exposed.md)). Huwag ding umasa sa mga event ng Unity na nakalista sa itaas bilang hindi pinapayagan.

Ilagay ang state na kailangang mapanatili hanggang sa paglalaro sa mga field na sumusunod sa default na tuntunin ng serialization o may `[WasmSerialized]`. Dapat nasa main scene na ang anumang GameObject na gagawan ng instance sa runtime, kahit naka-disable pa ito. Tiyaking wala ring field ang `WasmBehaviour` na may type na `ScriptableObject`.

## Pinagmulan [#source]

| Pinagmulan | Nilalaman |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Ang base class na `MonoBehaviour` kung saan nagmamana ang mga WASM script. Dito rin nakalagay ang mga stub na walang ginagawa para sa `OnGUI` / `OnApplicationQuit` / `OnApplicationFocus` / `OnApplicationPause` / `OnServerInitialized` / `OnConnectedToServer`. |
| Ang namespace na `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized` at `NonWasmSerialized`) at `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Mga field na bumubuo sa project descriptor (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines` at `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Template para sa bagong file na ginagawa sa `Assets > Create > CVR Wasm Behavior (C#)`. |

## Mga kaugnay na pahina [#related]

Nasa [Mga Event](events.md) ang kumpletong listahan at mga signature ng mga event. Ipinaliliwanag sa [Mga Pahintulot at Pagkontrol sa Access](permissions.md) kung bakit maaaring maglabas ng `WasmAccessDeniedException` ang isang tawag, at inilalarawan sa [Build pipeline ng WASM](build-pipeline.md) ang nangyayari kapag pinindot ang build button ng CCK.
