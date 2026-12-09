---
title: Mga Pahintulot at Pagkontrol sa Access
description: Mga limitasyon ng CVR sa access ng WASM script ayon sa world o prop linker, context ng may-ari, context ng saklaw at pagsusuri ng access sa bawat binding.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "12ac8b74d05c"
---

Sa dalawang antas nililimitahan ng CVR ang access ng isang WASM script. Una, ang uri ng content ang nagtatakda kung aling linker ang gagamitin, kaya hindi kasama sa mga API ng prop at avatar ang para lamang sa world. Sa ikalawang antas, sinusuri ng `WasmAccessManager.CheckAccess` sa bawat binding kung tugma ang context ng may-ari ng script at ang saklaw ng target na object sa mga mask na nakatakda mismo sa code ng binding. Naglalabas ito ng `WasmAccessDeniedException` kapag may hindi tugma.

## Antas 1. Linker [#layer-1-the-linker]

Mula CCK 4.0.2 Preview.3, hindi na sinusuri ang context ng object sa runtime. Sa paggawa ng mga instance, ginagamit ang world linker para sa mga world at ang prop linker para sa mga prop at avatar (tingnan ang [Arkitektura ng WASM](architecture.md#two-linkers-world-and-prop)). Wala sa prop linker ang mga function na para lamang sa world, gaya ng `Object.Instantiate`, `FileStorage.WriteFile` o `RenderSettings.fog = ...`. Sa pag-load, stub na walang ginagawa ang pumupuno sa import ng ganitong function. Dahil dito, default na value lamang ang ibinabalik kapag tinawag ang function mula sa prop o avatar at walang inilalabas na exception, kaya maaaring makalito ang resulta sa unang paggamit.

| Uri ng content | Linker | Access sa mga API na para lamang sa world |
| --- | --- | --- |
| World | World linker | Mayroon |
| Prop | Prop linker | Wala |
| Avatar | Prop linker | Wala |

Gamitin ang mga define na `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` at `CVR_SCRIPTING_CONTEXT_AVATAR` upang matukoy sa pag-compile kung aling code ang isasama para sa bawat uri ng content (tingnan ang [Pagsulat ng WASM Script](authoring.md#compile-defines)).

## Antas 2. Context ng script [#layer-2-the-script-context]

Inuuri ng `CVRScriptContext` ang VM batay sa `ICleanableContent` na component ng root.

| Component ng root | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` na na-spawn ng lokal na manlalaro | `Prop` | `Self` |
| `CVRSpawnable` na na-spawn ng ibang manlalaro | `Prop` | `Other` |
| Lahat ng iba pa, kabilang ang `CVRAvatar` | `None` | `None` |

Ginagamit sa pag-uuring ito ang `CVRScriptObjectContext` at ang mga kaugnay nitong enum, na may mga kopya sa CCK sa `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

Wala na ang `Avatar` sa mga value ng `CVRScriptObjectContext`, at ang context ng object pa rin ang batayan ng compute budget (tingnan ang [Mga limitasyon](limits.md#compute-budget)).

:::caution[Mga script ng avatar sa build na ito]
Kapag avatar ang root, `None` ang context ng may-ari, at walang mask ng may-ari na tumutugma sa `None`, kahit ang `Any`. Kaya sa public-scripting build ng laro noong 2026-12-08 (build 27217775), hindi gumagana sa mga script ng avatar ang anumang binding na tumatawag sa `CheckAccess`. Magagamit pa rin ng mga script na ito ang mga binding na lumalaktaw sa pagsusuri, kabilang ang mga tawag sa networking at karamihan sa mga getter ng CVR, gaya ng `Player.GetAllPlayers` at `Avatar.GetWearer`. Sa mga awtomatikong binuong Unity binding, kahit ang mga simpleng getter gaya ng `Transform.position` ay naglalabas ng `WasmAccessDeniedException`. Palaging `Self` / `Any` ang ginagamit sa test mode ng CCK editor, kaya sa pagsubok lamang sa client makikita ang problemang ito.
:::

## Saklaw ng target na object [#scope-of-a-target-object]

Kapag gumawa ang host ng handle para sa isang object, itinatala ng `WasmAccessManager.GetWrappedObjectScope` ang saklaw ng object batay sa unang kondisyong natutugunan sa pagkakasunod na ito.

1. Kung bahagi ng prefab asset ang object, `None` ang saklaw at walang pagsusuring tatanggap dito.
2. Kung internal na object ng CVR (`ContentTools.IsInternalObject`), `ExternalContent` ang saklaw.
3. Kung VM ng prop ang ginagamit at child ng root ng prop ang object, `Self` ang saklaw.
4. Kung VM ng world ang ginagamit at nasa scene ng world ang object (wala sa `DontDestroyOnLoad`), `Self` ang saklaw.
5. Para sa lahat ng iba pa, gaya ng ibang manlalaro, avatar at prop, `ExternalContent` ang saklaw.

Palaging `Self` ang saklaw na itinatakda sa mga handle ng behaviour na ipinapasa sa script. Kasama ang `GameInternal` sa enum at lumilitaw ito sa mga mensahe ng error, ngunit walang code sa build na ito na nagtatalaga ng saklaw na iyon.

Mula sa script, makukuha ang saklaw ng isang object sa `WasmUtils.GetScopeContext(obj)` at ang context ng may-ari ng mismong script sa `WasmUtils.GetOwnerContext()`.

## CheckAccess [#checkaccess]

Ganito ang deklarasyon ng pagsusuri sa `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Saklaw muna ang sinusuri ng method, at naglalabas ito ng exception kung zero ang `scopeContextMask & targetScopeContext`. Pagkatapos, sinusuri nito ang context ng may-ari at naglalabas ng exception kung zero ang `ownerContextMask & OwnerContext`. Kung sa pagsusuri ng saklaw nabigo ang tawag, lalabas ang mensaheng gaya ng `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Kung sa pagsusuri ng may-ari nabigo ang tawag, halimbawa ng mensahe ang `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Sa `WasmBindingUtils.CheckAccess` dumaraan ang pagsusuri sa bawat binding na tumatawag dito. Kapag sumalo ng exception ang binding, ipinapasa nito ang exception sa guest gamit ang `WasmBindingUtils.RaiseException`, kaya maaari itong saluhin ng script sa `try`/`catch`. Itinatala rin ng host sa log bilang error ang bawat exception na ipinapasa sa guest.

## Mga halimbawa ng pagsusuri ng access [#worked-examples]

### Transform.position [#transformposition]

Magkaiba ang mga mask ng saklaw na ginagamit ng getter at setter sa `TransformLinks`.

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

Maaaring basahin ng script ang posisyon ng anumang transform na makukuhanan nito ng handle, maliban sa mga prefab asset. Ang mga transform lamang na nasa loob ng sariling content ng script ang maaaring galawin.

### Prop.Destroy [#propdestroy]

Sa `PropBindings`, kailangan ang `Self` na context ng may-ari, at pinapayagan ang anumang saklaw. Maaaring tumawag sa function ang mga script ng world (na may `Any` na context ng may-ari). Para sa mga script ng prop, sa client lamang ng manlalarong nag-spawn ng prop maaaring tumawag sa function.

### LocalPlayer.Respawn [#localplayerrespawn]

Gumagamit ang `LocalPlayerBindings` ng `(Any, Any, Any)` sa pagsusuri. Dahil nasa dalawang linker ang function, maaaring i-respawn ang lokal na manlalaro mula sa mga script ng world at prop.

## Mga karaniwang tuntunin sa access [#rules-of-thumb]

Naaangkop ang mga tuntunin sa talahanayan sa karamihan ng mga awtomatikong binuong binding, bagaman maaaring iba ang mga kondisyon sa ilang binding.

| Uri ng tawag | Context ng may-ari | Saklaw |
| --- | --- | --- |
| Mga getter ng instance | `Any` | `Self` o `ExternalContent` |
| Mga setter at iba pang method na nagbabago sa instance | `Any` | `Self` |
| Mga parameter na object na nasa handle | `Any` | Kadalasang ang mask ng target din ang gamit sa pagsusuri |
| Mga static helper ng mga value type (`Vector3`, `Mathf`, `Quaternion`) | Wala | Wala dahil sa loob ng guest tumatakbo ang mga ito |
| Mga getter ng CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Kadalasang walang pagsusuri | Kadalasang walang pagsusuri |
| Mga mutator ng CVR (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, at `Self` para sa `Prop.Destroy` | `Any` o ang saklaw ng target |

Sa pangkalahatan, malayang makapagbabasa ang script at makapagsusulat lamang sa loob ng sariling content. Kapag nabigo ang isang tawag, ipinahihiwatig ng sintomas kung aling pagsusuri ang humarang dito.

| Sintomas | Sanhi at solusyon |
| --- | --- |
| "requires Self scope" | Nag-access ang script ng object na nasa labas ng root ng content nito. Gumamit ng reference sa isang child ng root ng content ng script. |
| "requires Self owner context" | Gumagana lamang ang tawag sa client na may-ari ng content. Suriin muna ang `WasmUtils.GetOwnerContext()`. |
| Walang exception at walang epekto | Para lamang sa world ang function, samantalang nasa prop o avatar ang script. |

## Pinagmulan [#source]

| Uri | Gamit |
| --- | --- |
| `CVRScriptContext` | Mga context ng object at may-ari batay sa component ng root. |
| `WasmAccessManager` | Talaan ng mga handle, `GetWrappedObjectScope` at `CheckAccess`. |
| `WasmBindingUtils` | Wrapper ng `CheckAccess`, `RaiseException` at mga pangalan ng saklaw at may-ari. |
| `WasmAccessDeniedException` | Type ng inilalabas na exception. |
| `WasmScripting.CVRScriptContext` | Kopya sa CCK, kasama ang fallback na `Self` / `Any` na ginagamit lamang sa editor. |

## Mga kaugnay na pahina [#related]

Tinatalakay sa [Mga Pahintulot ng World](world-permissions.md) ang mga kakayahang nangangailangan din ng pahintulot ng user bukod sa mga pagsusuring ito. Ipinapaliwanag sa [Arkitektura ng WASM](architecture.md) ang paghahati ng mga API sa dalawang linker, at nakalista sa [Mga Host Function ng CVR](api/cvr-bindings.md) ang mga mask ng bawat function.
