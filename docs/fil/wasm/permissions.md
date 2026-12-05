---
title: Mga Pahintulot at Pagkontrol ng Access
description: Paano nililimitahan ng CVR ang naa-access ng WASM script gamit ang world o prop linker, context ng may-ari, context ng saklaw at pagsusuri ng access sa bawat binding.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

Dalawang layer ang nagtatakda kung ano ang maa-access ng WASM script mo. Una, nakadepende sa uri ng content ang gagamiting linker, kaya walang API na para lang sa world sa mga prop at avatar. Pagkatapos, sa bawat binding, inihahambing ng `WasmAccessManager.CheckAccess` ang context ng may-ari ng script at ang saklaw ng target na object sa mga mask na nakatakda mismo sa code ng binding. Nagti-throw ito ng `WasmAccessDeniedException` kapag hindi tugma ang mga ito.

## Layer 1. Ang linker

Mula noong CCK 4.0.2 Preview.3, wala nang pagsusuri sa context ng object sa runtime. Ginagamit ang world linker para gumawa ng mga instance ng world at ang prop linker para sa mga prop at avatar (tingnan ang [Arkitektura](architecture.md#two-linkers-world-and-prop)). Sa world linker lang naka-define ang mga function na para lang sa world, gaya ng `Object.Instantiate`, `FileStorage.WriteFile` o `RenderSettings.fog = ...`. Kapag nag-load ang script, pinupunan ng stub na walang laman ang import nito sa prop linker. Kaya kapag tinawag mo ito sa prop o avatar, default na value lang ang makukuha mo at walang exception, na puwedeng makalito sa unang pagkakataon.

| Content | Linker | May mga API na para lang sa world |
| --- | --- | --- |
| World | World linker | Oo |
| Prop | Prop linker | Hindi |
| Avatar | Prop linker | Hindi |

Para pumili ng code na iko-compile ayon sa uri ng content, gamitin ang mga define na `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` at `CVR_SCRIPTING_CONTEXT_AVATAR` (tingnan ang [Paggawa ng Script](authoring.md#compile-defines)).

## Layer 2. Ang context ng script

Inuuri ng `CVRScriptContext` ang VM ayon sa component na `ICleanableContent` ng root.

| Component ng root | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` na na-spawn ng lokal na manlalaro | `Prop` | `Self` |
| `CVRSpawnable` na na-spawn ng iba | `Prop` | `Other` |
| Iba pang component, kabilang ang `CVRAvatar` | `None` | `None` |

Ang mga enum ay `CVRScriptObjectContext` at ang mga kaugnay nitong enum. Nasa `WasmScripting.CVRScriptObjectContext` ang mga kopya sa CCK.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

Inalis na ang `Avatar` sa mga value ng `CVRScriptObjectContext`. Sa context pa rin ng object nakadepende ang compute budget (tingnan ang [Mga Limitasyon](limits.md#compute-budget)).

:::caution[Mga avatar script sa build na ito]
`None` ang context ng may-ari kapag avatar ang root, at walang mask ng may-ari na tugma sa `None`, kahit ang `Any`. Kaya sa build ng laro na public-scripting 2026-11-28 (build 27001621), pumapalya sa mga avatar script ang bawat binding na tumatawag sa `CheckAccess`. Puwede pa ring gamitin ng mga avatar script ang mga binding na lumalaktaw sa pagsusuri. Kabilang dito ang karamihan sa mga getter ng CVR, gaya ng `Player.GetAllPlayers` at `Avatar.GetWearer`, pati ang mga tawag sa networking. Kahit ang mga simpleng getter gaya ng `Transform.position` ay nagti-throw ng `WasmAccessDeniedException` sa mga awtomatikong nabuong Unity binding. Laging `Self` / `Any` ang gamit sa test mode ng CCK editor, kaya makikita mo lang ito kapag nag-test ka sa client.
:::

## Saklaw ng target na object

Kapag binalot ng host ang isang object sa isang handle, itinatala ng `WasmAccessManager.GetWrappedObjectScope` ang saklaw nito ayon sa unang tuntuning tumutugma.

1. Bahagi ng prefab asset. `None` ang saklaw at walang tumatanggap nito.
2. Internal na object ng CVR (`ContentTools.IsInternalObject`). `ExternalContent` ang saklaw.
3. Prop VM at child ng root ng prop ang object. `Self` ang saklaw.
4. World VM at nasa scene ng world ang object (wala sa `DontDestroyOnLoad`). `Self` ang saklaw.
5. Lahat ng iba pa, gaya ng ibang mga manlalaro, avatar at prop. `ExternalContent` ang saklaw.

Palaging `Self` ang saklaw ng mga behaviour handle na ipinapasa sa script mo. Makikita ang `GameInternal` sa enum at sa mga error message, pero walang code sa build na ito na nag-a-assign nito.

Sa script, gamitin ang `WasmUtils.GetScopeContext(obj)` para malaman ang saklaw ng object at ang `WasmUtils.GetOwnerContext()` para malaman ang context ng may-ari ng script.

## CheckAccess

Nasa `WasmScripting.WasmAccessManager` ang pagsusuri.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Saklaw muna ang sinusuri. Nagti-throw ito kapag zero ang `scopeContextMask & targetScopeContext`. Pagkatapos, sinusuri nito ang may-ari at nagti-throw kapag zero ang `ownerContextMask & OwnerContext`. Kapag bumagsak ang pagsusuri ng saklaw, may mensaheng gaya ng `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Kapag sa may-ari bumagsak, may mensaheng gaya ng `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Tinatawag ito ng mga binding sa pamamagitan ng `WasmBindingUtils.CheckAccess`. Sinasalo ng binding ang exception at ipinapasa ito sa guest gamit ang `WasmBindingUtils.RaiseException`, kaya puwede mo itong saluhin gamit ang `try`/`catch`. Nila-log din ng host bilang error ang bawat exception na ipinapasa nito.

## Mga halimbawa

### Transform.position

Sa `TransformLinks`, magkaiba ang mask ng saklaw na ginagamit ng getter at setter.

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

Puwede mong basahin ang posisyon ng anumang transform na makukuhanan mo ng handle (maliban sa mga prefab asset). Sa sarili mong content, puwede mo ring galawin ang mga transform.

### Prop.Destroy

Sa `PropBindings`, kailangan ang `Self` na context ng may-ari at puwede ang anumang saklaw. Magagamit ito ng mga world script (may-aring `Any`) at ng prop na tumatakbo sa client ng nag-spawn sa kanya. Sa client lang na iyon ito magagamit ng prop.

### LocalPlayer.Respawn

Sinusuri ng `LocalPlayerBindings` ang `(Any, Any, Any)` at nasa parehong linker ang function, kaya parehong makakapag-respawn ng lokal na manlalaro ang mga world at prop script.

## Mga karaniwang patakaran

Ganito ang karamihan sa mga nabuong binding, bagaman puwedeng iba ang patakaran ng ilang binding.

| Uri ng tawag | May-ari | Saklaw |
| --- | --- | --- |
| Mga getter ng instance | `Any` | `Self` o `ExternalContent` |
| Mga setter ng instance at mga method na nagbabago rito | `Any` | `Self` |
| Mga parameter na object na binalot sa handle | `Any` | Karaniwang sinusuri gamit ang parehong mask ng target |
| Mga static helper sa mga value type (`Vector3`, `Mathf`, `Quaternion`) | Wala | Wala, tumatakbo sila sa loob ng guest |
| Mga getter ng CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Karaniwang walang pagsusuri | Karaniwang walang pagsusuri |
| Mga mutator ng CVR (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, `Self` para sa `Prop.Destroy` | `Any` o ang saklaw ng target |

Malaya kang magbasa at sa sarili mong content ka lang puwedeng magsulat. Kapag pumalya ang tawag, makikita mo sa resulta kung aling pagsusuri ang humarang dito.

| Sintomas | Sanhi at solusyon |
| --- | --- |
| "requires Self scope" | Nag-access ka ng object na nasa labas ng root ng content mo. Gumamit ng reference sa child ng sarili mong root. |
| "requires Self owner context" | Sa client lang na may-ari ng content gumagana ang tawag. Suriin muna ang `WasmUtils.GetOwnerContext()`. |
| Walang exception pero walang nangyayari | Para lang sa world ang function at nasa prop o avatar ang script mo. |

## Source

| Type | Gamit |
| --- | --- |
| `CVRScriptContext` | Context ng object at may-ari mula sa component ng root. |
| `WasmAccessManager` | Talaan ng mga handle, `GetWrappedObjectScope`, at `CheckAccess`. |
| `WasmBindingUtils` | Wrapper ng `CheckAccess`, `RaiseException`, at mga pangalan ng saklaw at may-ari. |
| `WasmAccessDeniedException` | Type ng exception. |
| `WasmScripting.CVRScriptContext` | Kopya sa CCK, kasama ang fallback na `Self` / `Any` na para lang sa editor. |

## Kaugnay na mga page

Nasa [Mga Pahintulot ng World](world-permissions.md) ang mga kakayahang nangangailangan ng pahintulot ng user bukod sa mga pagsusuring ito. Ipinapaliwanag sa [Arkitektura](architecture.md) kung paano hinahati ang mga API sa dalawang linker. Nakalista sa [Mga Host Function ng CVR](api/cvr-bindings.md) ang mga mask ng bawat function.
