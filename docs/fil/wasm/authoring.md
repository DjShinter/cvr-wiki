---
title: Pagsulat ng WASM Script
description: "Paano gumawa ng CVR WASM script mula sa simula, mula sa paggawa ng C# file at subclass ng WasmBehaviour hanggang sa pagkabit ng mga event at pagrehistro sa project descriptor."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Ang WASM script ay isang C# class na nagmamana sa `WasmBehaviour`. Gawin ito sa Unity project na may CCK Wasm package (`Assets > Create > CVR Wasm Behavior (C#)`). Maglagay ng `CCKWasmProjectDescriptor` sa root ng avatar, prop o world. Pagkatapos, puwede mong ilagay ang component sa kahit anong child o idagdag ang script sa listahang `includedScripts` ng descriptor. Awtomatikong nakikilala at tinatawag sa runtime ang mga method na kapangalan ng isang value sa enum na `UnityEvents` o `GameEvents`.

## Mga kailangan

Kailangan mo ang bersiyon ng Unity na tugma sa CVR CCK, at dapat naka-import sa project mo ang package na `CVR.CCK.Wasm`. Kailangan din ng koneksiyon sa internet sa unang build. Dina-download ng pipeline ang .NET 10 preview SDK, WASI SDK 25 at CCK WASM module 0.0.86 sa `ChilloutVR/CVRBuildTools/` sa loob ng lokal mong application data folder (`%LOCALAPPDATA%` sa Windows).

## Gumawa ng behaviour

Sa Unity, gamitin ang Assets > Create > CVR Wasm Behavior (C#). Ganito ang template ng bagong file.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Dapat magmana ang class sa `WasmBehaviour`, direkta man o sa pamamagitan ng ibang class. Kung gusto mong magkaroon ng mga instance sa mga GameObject, huwag gawing abstract ang class dahil nilalaktawan ng `WasmBuildProcessor` ang mga abstract na type sa listahan ng descriptor.

Panatilihin ang keyword na `partial`. Dapat partial ang subclass ng `WasmBehaviour` pati ang anumang custom class na minarkahan mo ng `[WasmSerialized]`. Ginagawa kasi ng build pipeline ang kabilang bahagi ng class para ikonekta ito sa serializer. Nako-compile pa rin ang `WasmBehaviour` class na walang `partial`, pero hindi tama ang pag-serialize nito kaya madaling makaligtaan ang pagkakamaling ito.

Puwede ang file-scoped namespace at puwede rin ang isang top-level na type sa bawat file. Ang mga path lang na kinokolekta ng CCK pipeline ang kino-compile nito at hindi ang buong Unity `asmdef`.

## Ikabit ang mga event

Hinahanap ng build processor ang mga event ayon sa pangalan ng method. Gamitin ang pangalan ng isang value mula sa alinmang enum bilang pangalan ng public o private na method para awtomatiko itong matawag.

### Ilang event ng Unity

Ito ang mga karaniwang ginagamit. Nasa pahina ng [Mga Event](./events.md) ang buong listahan.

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

### Mga event sa laro

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

Tumatakbo lang ang `OnInstanceOwnerChange` kapag nagbago ang may-ari, at walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro. Kaya walang masasabi ang dalawa sa script tungkol sa kung sino ang may-ari. Para ibigay sa isang manlalaro ang kontrol sa shared na state, gamitin ang pattern na pumipili sa may pinakamababang network ID mula sa [Networking](networking.md#authority-patterns).

### Mga event ng Unity na hindi pinapayagan

Mga stub ang gamit ng `WasmBehaviour` para sa `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` at `OnApplicationPause(bool)`, kaya hindi tatakbo ang mga ito kahit i-define mo sila. Nasa block na `#if !CVR_SCRIPTING_ENVIRONMENT` ng `WasmScripting.WasmBehaviour` ang mga stub.

## I-serialize ang state

Sine-serialize ang mga public na field bilang default. Puwede mong baguhin iyon para sa bawat field gamit ang mga attribute sa `WasmScripting`.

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

Kahit walang attribute, sine-serialize bilang default ang mga C# primitive (`int`, `bool`, `string`, `float`, ...), mga reference sa `UnityEngine.Object`, mga array, `IList<T>` at `IDictionary<K,V>` (source: `WasmScripting.allow`). Nasa [Serialization](serialization.md) ang buong tuntunin.

## Ikabit sa root ng content

Dapat may `CCKWasmProjectDescriptor` ang root na GameObject ng avatar, prop o world. Idagdag ito mula sa Inspector gamit ang `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Ito ang mga field nito (`WasmScripting.CCKWasmProjectDescriptor`).

| Field | Gamit |
| --- | --- |
| `enableDebugging` | Mag-build sa config na `Debug` (mas mabagal at may kasamang mga symbol). Awtomatiko ring tina-toggle sa Play Mode. |
| `enableReflection` | Alisin ang `<IlcDisableReflection>true</IlcDisableReflection>` sa awtomatikong ginawang csproj. Ine-enable nito ang reflection sa runtime, pero lalaki nang husto ang `.wasm`. |
| `includedScripts[]` | Mga C# script na isinasama sa pag-compile ng module kahit walang component na gumagamit sa mga ito sa hierarchy. Bawat entry ay may `isActive` at reference sa `MonoScript`. |
| `projectDefines[]` | Mga custom na preprocessor define (`isActive` at `define`). Awtomatikong inaayos ang mga pangalan para maging valid na identifier. |
| `externalProjectPath` | Path sa sarili mong `.csproj`. Kapag may value ito, direktang pinapatakbo ng pipeline ang `dotnet publish` sa path na iyon, nilalaktawan ang paggawa ng csproj, at ginagamit ang output bilang module. |

Dalawa ang paraan para maisama ng pipeline ang isang script. Karaniwan, ilalagay mo ang subclass ng `WasmBehaviour` sa kahit anong GameObject sa loob ng root dahil ini-scan ng build processor ang hierarchy. Puwede mo ring idagdag ang `MonoScript` sa `includedScripts`. Gamitin ito para sa mga utility type o callback na tinatawag mo nang dynamic pero hindi mo idinaragdag bilang component.

## Mga define sa pag-compile

Laging eksaktong isa sa `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` o `CVR_SCRIPTING_CONTEXT_WORLD` ang dine-define sa awtomatikong ginawang csproj, ayon sa uri ng content na bina-build. Kasama rin ang anumang custom na define mula sa `projectDefines`.

Mas mahalaga na ngayon ang define para sa context. Simula sa CCK 4.0.2 Preview.3, nagli-link ang world module sa world linker, at nagli-link naman ang mga prop at avatar module sa prop linker. Sa prop linker, walang paggawa ng object, mga global na setting para sa pag-render at physics, `Input`, compute, `World`, `WorldSettings`, `WorldPermissions` o `FileStorage`. Nako-compile ang mga tawag sa mga ito mula sa prop o avatar pero walang epekto sa runtime, kaya ilagay ang code na para lang sa world sa loob ng `#if CVR_SCRIPTING_CONTEXT_WORLD`. Nasa [seksyon ng linker sa Mga Pahintulot](permissions.md#layer-1-the-linker) ang paliwanag sa pagkakahating ito.

Defined din ang `CVR_SCRIPTING_ENVIRONMENT` sa loob ng script environment (ginagamit ito ng `WasmScripting.WasmBehaviour` sa itaas ng file). Magagamit mo ito para paghiwalayin ang Unity tooling sa editor at ang code na kino-compile para sa WASM. Halimbawa, ilagay ang mga type na para lang sa editor sa loob ng `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Pagtawag ng mga method

Karaniwang mga tawag sa C# method ang gamit sa loob ng script mo. Awtomatikong inaasikaso ang mga tawag papunta sa behaviour mo mula sa `UnityEvent` system ng Unity (halimbawa, `Button.onClick`). Nire-rewrite ng build processor ang mga persistent na tawag para dumaan sa `TriggerScriptEvent(...)`. Nasa [Pag-redirect ng mga Event ng Unity](unity-events-rewiring.md) ang paliwanag kung paano ito ginagawa.

## Mga kasalukuyang limitasyon

Bawat subclass ng `WasmBehaviour` at bawat custom class na may `[WasmSerialized]` ay dapat `partial`, dahil kailangan ito ng generator para sa serialization.

Limitasyon ng CCK na hindi nasasama sa WASM module ang mga script sa mga Prefab na nasa labas ng main scene. Ilagay sa main scene ang mga object na kailangan mo, hayaan silang naka-inactive hanggang sa kailanganin, at gumawa ng mga instance mula roon. Nagti-throw din ng mga error sa pahintulot kapag sinundan mo ang hierarchy ng mga Prefab sa labas ng scene. Minamarkahan kasi ng scope resolver ang laman ng prefab bilang `CVRScriptScopeContext.None`, at tinatanggihan iyon ng bawat pagsusuri ng access.

Bumabagsak sa pagsusuri ng access ang mga avatar script sa kasalukuyang client. `None` ang context ng may-ari para sa root ng avatar, kaya nagti-throw ng exception ang anumang binding na tumatawag sa `CheckAccess` para sa avatar. Nasa [seksyon ng context ng script sa Mga Pahintulot](permissions.md#layer-2-the-script-context) ang paliwanag.

Hindi suportado ang mga field na `ScriptableObject`. Ilagay ang shared na data sa mga serialized na field ng isang `WasmBehaviour` component.

Hindi binabago ng `[DefaultExecutionOrder]` ang pagkakasunod ng mga script mo kaugnay ng mga built-in na system ng Unity o CVR. Iwasan ding umasa sa pagkakasunod ng mga behaviour sa iisang VM. Kapag kailangan mong magpatakbo ng isang bagay pagkatapos ng lahat ng iba pa, gamitin ang `PostUpdate`, `PostLateUpdate` o `PostFixedUpdate` (tingnan ang [Pagkakasunod ng pagpapatakbo sa Mga Event](events.md#execution-order)).

Hindi kayang i-animate ng `Animator` ang mga field sa isang `WasmBehaviour`. Kontrolin ang state na iyon sa pamamagitan ng pagtawag ng mga method mula sa script.

Tumatakbo ang `StartCoroutine` at mga async pattern sa iisang WASM thread, at hindi nila ibinabalik ang kontrol sa Unity sa pagitan ng mga await. Gawin sa `Update` o `FixedUpdate` ang mga trabahong kailangang ulit-ulitin.

## Bago ka mag-build

Tiyaking may `CCKWasmProjectDescriptor` ang root. Ang bawat type na tinutukoy ng `MonoScript` ay dapat magmana sa `WasmBehaviour` at maging `partial`. Iwasan sa script ang mga API na hindi available, gaya ng `Application`, `System.IO` at `System.Net`, pati ang mga API na para lang sa world kapag prop o avatar ang gamit mo (nasa [Mga API na Hindi Available](api/not-exposed.md) ang listahan). Huwag ding umasa sa mga event ng Unity na hindi pinapayagan, na nakalista sa itaas.

Ilagay ang state na kailangang madala sa paglalaro sa mga field na sumusunod sa default na tuntunin ng serialization o may `[WasmSerialized]`. Dapat nasa main scene na ang anumang GameObject na gagawan mo ng instance sa runtime (ayos lang kung naka-disable ito), at tiyaking walang field ang `WasmBehaviour` na may type na `ScriptableObject`.

## Source

| Source | Nilalaman |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Ang `MonoBehaviour` base class na pinagmamanahan ng mga WASM script. Nandito rin ang mga stub na walang laman para sa `OnGUI` / `OnApplicationQuit` / `OnApplicationFocus` / `OnApplicationPause` / `OnServerInitialized` / `OnConnectedToServer`. |
| Namespace na `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Mga field ng descriptor (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Ang template na ginagamit ng `Assets > Create > CVR Wasm Behavior (C#)`. |

## Kaugnay na mga pahina

Nasa [Mga Event](events.md) ang buong listahan ng mga event at ang mga signature nila. Nasa [Mga Pahintulot](permissions.md) ang paliwanag kung bakit puwedeng mag-throw ng `WasmAccessDeniedException` ang isang tawag. Tingnan ang [Build Pipeline](build-pipeline.md) para malaman kung ano ang nangyayari kapag pinindot mo ang build button ng CCK.
