---
title: Reperensiya ng API
description: Mga puwedeng tawagin mula sa ChilloutVR WASM script, pagbasa ng impormasyon kung gumagana ang mga member sa world, prop at avatar sa mga pahina ng type, mga object na puwedeng baguhin, at resulta ng mga tawag na hindi gumagana sa kinalalagyan ng script.
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "fe451dd01c74"
---

Bukod sa karaniwang C#, may tatlong API na magagamit sa mga script na `WasmBehaviour`, ang ChilloutVR API, mga helper sa `WasmScripting`, at malaking bahagi ng Unity API. Saklaw ng pahinang ito ang laman ng bawat isa, pagbasa ng impormasyon kung saan gumagana ang mga member sa mga pahina ng type, mga object na puwedeng baguhin at resulta ng mga tawag na hindi gumagana sa kinalalagyan ng script.

Saklaw ng seksiyong ito ang CCK 4.0.3-Preview.2-WASM (CCK WASM module 0.0.86) at public-scripting build ng laro noong 2026-12-31 (build 27800895).

## Mga puwedeng tawagin [#what-you-can-call]

| Bahagi | Mga namespace | Nilalaman | Reperensiya |
| --- | --- | --- | --- |
| ChilloutVR API | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput`, pati `Networking` at `SendType` (nasa `CVR` sa build at nasa `WasmScripting` sa Unity, kaya i-import ang parehong namespace) | [API ng CVR](cvr-bindings.md) |
| Mga helper para sa pag-script | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader` at mga attribute para sa serialization at mga event | [API ng CVR](cvr-bindings.md), [BufferReader at BufferWriter](buffer-reader-writer.md), [Mga Attribute na Magagamit sa WASM](available-attributes.md) |
| Unity API | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | Humigit-kumulang 320 type para sa mga transform, physics, rendering, audio, animation, UI, text at navigation | [Saklaw ng mga Binding ng UnityEngine](unity-surface.md), [Reperensiya ng mga Type](/wasm/api/types/), [Saklaw ng mga Binding](bindings-surface.mdx) |
| Karaniwang C# | `System` at iba pang bahagi ng .NET | Math, mga string, collection, LINQ at mga value type ng Unity gaya ng `Vector3`, `Quaternion` at `Color` | Tumatakbo sa loob mismo ng script nang walang tawag sa laro, kaya gumagana sa lahat ng uri ng content |

Walang ibang magagamit, gaya ng `Application`, `PlayerPrefs` o mga coroutine. Nasa [Mga API na Hindi Available](not-exposed.md) ang mga karaniwang kulang at mga puwedeng gamitin bilang kapalit.

## Code na nako-compile sa Unity at sa build [#write-code-that-compiles-in-unity-and-in-the-build]

Dalawang beses kino-compile ang script. Kino-compile muna ito ng Unity gamit ang kopya ng API sa CCK para ma-edit ang script at malagyan ng mga value ang mga field nito sa Inspector. Sa pag-build, kino-compile ito ulit ng CCK gamit ang API na pinapatakbo ng laro, ang CCK WASM module 0.0.86. Ang ikalawang pag-compile ang mahalaga, at may mga pagkakaiba sa dalawang API.

| Sa Unity | Sa build | Dapat gawin |
| --- | --- | --- |
| Mga member ng Unity na walang binding, gaya ng `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` | Wala. Nabibigo ang build, karaniwang may CS0103, CS0117, CS0246 o CS1061 | Huwag gamitin ang mga ito. Ilagay sa loob ng `#if !CVR_SCRIPTING_ENVIRONMENT` ang mga attribute na para lamang sa Unity |
| Ang `Networking` at `SendType` ay nasa `WasmScripting` | Nasa `CVR` ang mga ito | Isulat ang `using CVR;` at `using WasmScripting;` at gamitin ang maiikling pangalan |
| May `WasmAccessDeniedException` | Wala sa pangalang iyon | Saluhin ang `Exception`, tingnan ang [Mga error na puwedeng saluhin](#errors-you-can-catch) |
| Ang `CVRFile.Bytes` ay `byte[]` | `Span<byte>` ito | Gamitin bilang span |
| May `CVR.CVRCamera` | Wala | Huwag gamitin, tingnan ang [Mga camera ng CVR](cvr-camera.md) |
| Wala ang `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM` | Naroon ang mga ito | Ilagay sa loob ng `#if CVR_SCRIPTING_ENVIRONMENT` ang code na gumagamit ng mga ito. `CVRUtils.CrashVM()` lamang ang may ginagawa, tingnan ang [Mga limitasyon](../limits.md#what-a-call-that-runs-over-does) |
| Ang `CVRLayers` ay nasa `ABI_RC.Core` | `CVR.CVRLayers` ito | Gamitin ang mga numero ng layer mula sa [Mga Layer](/cck/layers#the-layer-table) |

May isang pangalang magkapareho sa dalawang panig. Kapag sabay na ginagamit ang `using CVR;` at `using UnityEngine;`, maaaring tumukoy ang `Avatar` sa `CVR.Avatar` o `UnityEngine.Avatar`, kaya isulat ang `CVR.Avatar` upang hindi mabigo ang pag-compile dahil sa CS0104.

Dine-define din sa build ang isa sa `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` o `CVR_SCRIPTING_CONTEXT_AVATAR` ayon sa uri ng content na bina-build, kaya napipigilan ng `#if CVR_SCRIPTING_CONTEXT_WORLD` na mapasama sa prop ang code na para lamang sa world. Walang dine-define na alinman sa mga ito sa Unity, at makukuha ang parehong impormasyon sa runtime gamit ang `WasmUtils.GetObjectContext()`.

Dine-define ang `CVR_SCRIPTING_ENVIRONMENT` sa bawat build at hindi sa Unity, kaya itinatago ng `#if CVR_SCRIPTING_ENVIRONMENT` sa Unity ang mga pangalang nasa build lamang at inaalis ng `#if !CVR_SCRIPTING_ENVIRONMENT` sa build ang code na para lamang sa Unity (tingnan ang [Mga define sa pag-compile](../authoring.md#compile-defines)).

## Pagbasa sa pahina ng type [#reading-a-type-page]

May pahina sa [Reperensiya ng mga Type](/wasm/api/types/) ang bawat type na may binding. May tatlong badge ang bawat member, tig-isa para sa mga script ng world, prop at avatar.

| Badge | Kahulugan |
| --- | --- |
| Works (gumagana) | Tumatakbo ang tawag. Nakasaad sa kolum na Access kung aling mga object ang tinatanggap |
| Limited (limitado) | Ilang overload lamang, pagbasa lamang o pagsulat lamang ang gumagana rito |
| Does nothing (walang ginagawa) | Para lamang sa world ang member. Nako-compile ito sa prop o avatar pero walang ginagawa at nagbabalik ng default na value |
| Throws (naglalabas ng exception) | Naglalabas ng exception ang tawag dito. Sa mga avatar, nangyayari ito sa bawat member na may pagsusuri ng access |

| Access | Kahulugan |
| --- | --- |
| none | Walang pagsusuri, kaya gumagana rin sa mga avatar script |
| any target | Tumatanggap ng anumang object. Hindi ito naglalabas ng exception sa mga world at prop at palaging naglalabas ng exception sa mga avatar |
| own or other content | Tumatanggap ng sariling content at ibang content sa scene. Naglalabas ng exception kapag prefab asset ang target |
| own content only | Naglalabas ng exception maliban kung kabilang sa sariling content ang object |
| spawner's copy only | Sa prop, tanging ang kopyang tumatakbo para sa manlalarong nag-spawn nito ang puwedeng tumawag. Palaging pumapasa ang mga world script |

Madalas na magkaiba ang mga kondisyon sa pagbasa at pagsulat sa iisang property. Tinatanggap ang ibang content sa pagbasa ng `Transform.position`, pero kailangan itong kabilang sa sariling content para mabago ang value. Nasa [Saklaw ng mga Binding](bindings-surface.mdx) ang parehong impormasyon para sa bawat member sa iisang tool sa paghahanap, pati kung aling mga type ng component ang pinapanatili ng laro sa mga avatar, prop at world.

## Sariling content [#your-own-content]

Sa karamihan ng mga tawag na gumagamit ng object, sinusuri muna kung kaninong object ito.

| Lokasyon ng script | Mga object na kabilang sa sariling content |
| --- | --- |
| World | Bawat object sa sariling scene ng world, kasama ang mga object na ginawa roon ng script |
| Prop | Root object ng prop at lahat ng nasa ilalim nito |
| Avatar | Walang magagamit sa kasalukuyang build ng laro, tingnan ang paliwanag sa ibaba |

Itinuturing na ibang content ang lahat ng iba pa, kabilang ang mga manlalaro at mga avatar nila, iba pang prop, mga portal at sariling mga object ng laro. Karaniwang gumagana ang pagbasa sa ibang content, pero naglalabas ng exception ang pagbabago nito. Tinatanggihan sa bawat tawag ang mga prefab asset na wala sa anumang scene, pati sa pagbasa at sa `Instantiate`. Kaya para mag-spawn ng mga kopya sa isang world, maglagay ng naka-disable na template object sa scene at gumawa ng mga instance nito. Walang target ang mga static na member gaya ng `Physics.Raycast` o `Time.time`, kaya nakadepende lang ang mga ito sa kinalalagyan ng script.

Tumatakbo ang mga prop script sa bawat client kung saan naka-load ang prop at pinapayagan itong tumakbo ng content filter na Scripts (bilang default, sa client ng nag-spawn ng prop at ng mga kaibigan niya). Ang kopya sa computer ng nag-spawn ang may-ari, at nakalaan lamang sa kopya ng may-ari ang ilang tawag, gaya ng `Prop.Destroy()`. Malalaman sa `WasmUtils.GetOwnerContext()` kung aling kopya ang tumatakbo. Tumatakbo rin ang mga world script sa bawat client, at pumapasa ang mga ito sa lahat ng patakaran tungkol sa may-ari.

Naglo-load at tumatakbo ang mga avatar script, pero wala silang itinalagang may-ari sa kasalukuyang build ng laro. Kaya naglalabas ng exception ang bawat tawag na may pagsusuri ng access, kabilang ang bawat member ng Unity maliban sa `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` at `Object.GetHashCode`, at bawat tawag sa CVR na may binabago. Gumagana pa rin ang karaniwang C#, karamihan ng mga getter ng CVR (maliban sa `Player.GetUserId()` o `GetUsername()`), `Networking`, `CVRInput` at mga pagsusuri gamit ang `== null`. May marka ang bawat member sa mga pahina ng type.

Para magsuri bago baguhin ang isang object, tawagin ang `WasmUtils.GetScopeContext(obj)`. Ibinabalik nito ang `Self` para sa sariling content, `ExternalContent` para sa anumang iba pa at `None` para sa prefab asset. Iniikot ng world o prop script na ito ang anumang object na i-assign dito, basta kabilang ito sa parehong world o prop.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SafeRotator : WasmBehaviour
{
    public Transform target;   // any object, set in the inspector

    void Update()
    {
        if (target == null) return;   // never set, or destroyed since

        // Only change objects that belong to this world or prop.
        if (WasmUtils.GetScopeContext(target) != CVRScriptScopeContext.Self) return;

        try
        {
            target.Rotate(0f, 45f * Time.deltaTime, 0f);
        }
        catch (Exception e)
        {
            Exception cause = e.GetBaseException();   // debug builds wrap the error, see below
            Debug.LogWarning("SafeRotator stopped: " + cause.Message);
            target = null;
        }
    }
}
```

Hindi nasusubukan sa Play Mode ng Unity ang alinman sa mga ito. Sa editor, itinuturing ng CCK na sariling content ng script ang bawat object at may-ari ang bawat script, kaya gumagana roon ang tawag na naglalabas ng exception sa laro. Subukan ang mga world script gamit ang Build & Test sa laro. Hindi nag-spawn ng mga prop ang Build & Test sa kasalukuyang build ng laro, kaya i-upload ang prop, i-spawn ito at suriin ulit mula sa ikalawang client na hindi nag-spawn nito. Tumatakbo lamang ang script ng prop sa client na iyon kung kaibigan ng nag-spawn ang manlalaro roon o nakatakda sa Show ang filter na Scripts para sa mga prop.

## Mga resulta ng tawag na hindi gumagana sa kinalalagyan ng script [#when-a-call-does-not-work-where-you-are]

May apat na posibleng mangyari, at ang una lamang ang makikita habang nagbi-build.

| Resulta | Kondisyon | Makikita |
| --- | --- | --- |
| Nabibigo ang build | Wala ang member sa API ng build | Error sa C# sa output ng build ng CCK, karaniwang CS0103, CS0117, CS0246 o CS1061, kahit na-compile ng Unity ang script |
| Walang ginagawa ang tawag | Tinawag mula sa prop o avatar script ang member na para lamang sa world | Walang error. 0 ang ibinabalik na mga numero, false ang `bool` at puno ng zero ang mga struct. `null` ang ibinabalik na string at array mula sa mga member ng Unity, habang mga string at array na walang laman ang ibinabalik ng mga member ng CVR gaya ng `FileStorage`. Ang tawag na dapat magbalik ng object ay nagbabalik ng `null` o object na hindi `null` pero hindi totoong object. Kapag ginamit ito, naglalabas ito ng exception na `Handle resolves to ..., expected ...` o kumikilos sa ibang object ng sariling content |
| Naglalabas ng exception ang tawag | Hindi pumasa sa pagsusuri ng access, naabot ang limitasyon o hindi pa naipatupad ang member | Exception na may mensahe mula sa laro, tingnan sa ibaba |
| Napuputol ang pagpapatakbo ng script | Lumampas sa limitasyon sa oras ang isang tawag | Tingnan ang [Mga limitasyon](../limits.md) |

Sa shared na code na maaaring mapunta sa prop, suriin muna ang `WasmUtils.GetObjectContext()` bago tawagin ang member na para lamang sa world, dahil walang abiso pagkatapos kapag walang ginawa ang tawag.

### Mga error na puwedeng saluhin [#errors-you-can-catch]

Ito ang mga mensaheng pinakamadalas makita.

| Mensahe | Sanhi |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | Binago ng script ang object na hindi kabilang sa sariling content |
| `... requires Self or ExternalContent scope, the target object is None.` | Prefab asset ang object |
| `... requires Any owner context, this script runs as None.` | Tumawag ang avatar script ng member na may pagsusuri ng access |
| `... requires Self owner context, this script runs as Other.` | Tumawag ang kopya ng prop na hindi sa nag-spawn nito ng member na para lamang sa may-ari |
| `The method or operation is not implemented.` | Naroon ang member pero wala pa itong ginagawa (`World`, `Player.SetOriginPosition`) |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` at iba pa | Limitasyon para sa kaligtasan, tingnan ang [Mga limitasyon at patakaran para sa kaligtasan](unity-surface.md#limits-and-safety-rules) |
| `File Storage API is currently not permitted. ...` | Hindi nagbigay ng pahintulot ang manlalaro para sa storage ng file |

Tinutukoy ng unang salita sa mensahe tungkol sa access ang member sa sariling notasyon ng laro, halimbawa, `Transform_set_position_1` para sa setter ng `Transform.position`.

Depende sa paraan ng pag-build kung ano ang matatanggap ng `catch`. Sa karaniwang build (Build & Test, pag-upload), dumarating ang bawat error na iniulat ng laro bilang `WasmScripting.WasmRemoteException` na may mensahe sa itaas. Sa build lamang umiiral ang type na iyon, kaya hindi makapag-compile ang Unity ng `catch` para rito. Sa debug build (Play Mode ng Unity, o kapag naka-on ang debugging sa `CCKWasmProjectDescriptor`), binabalot ng CCK ang bawat exception na inilabas sa loob ng `try` bago ito matanggap ng `catch`, pati ang mga error mula sa sariling code. Hindi na aktuwal na mensahe ang `e.Message` (walang sariling mensahe ang wrapper, at kung hindi naka-on ang reflection, kahawig ng `Exception_WasThrown, ...` ang mababasa rito), at nasa `e.InnerException` ang aktuwal na exception. Kaya saluhin palagi ang `Exception` sa halip na partikular na type, at basahin ang `e.GetBaseException().Message`, gaya ng halimbawa sa itaas. Tumutugma ang `catch` na may partikular na type gaya ng `catch (IndexOutOfRangeException)` sa karaniwang build, pero hindi sa debug build.

Isinusulat din ng laro ang linyang gaya ng `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` at ang buong exception sa log nito, nasalo man o hindi ang exception. Nasa log din ang exception na hindi nasalo (mula sa `OnWorldPermissionsChanged`, lumalabas ito bilang `TrapException`, tingnan ang [Mga pahintulot sa world](../world-permissions.md#when-your-script-learns-the-answer)). Sa event na sabay-sabay na ipinapadala sa lahat ng script, gaya ng `Update`, tinatapos din nito ang event para sa iba pang script. Hindi matatanggap ng mga behaviour na naghihintay pa ng `Update` sa parehong world o prop ang event sa frame na iyon.

### Mga hawak na object [#objects-you-hold]

Ang mga object na nakukuha sa API ay mga reference sa mga object sa laro, na nakatala sa isang table para sa script sa client na ito. Suriin ang mga ito gamit ang `== null`, na nagtatanong sa laro kung naroon pa ang object. Sariling C# variable lamang ng script ang tinitingnan ng `is null`, `?.` at `??`. Katumbas ng `null` sa paghahambing ang na-destroy na object, at naglalabas ng exception ang mga tawag dito.

Walang kahulugan ang isang reference sa labas ng script sa client na ito, kaya huwag itong i-save sa storage ng file o ipadala sa mensahe sa network. Magpadala ng value na hindi basta nagbabago, gaya ng `Player.GetNetworkId()` o index sa array ng mga object ng sariling content. Ang mga ibinabalik na array, gaya ng mula sa `Player.GetAllPlayers()` o `GetComponents<T>()`, ay mga kopyang ginawa sa oras ng tawag. Kaya tumawag ulit kapag kailangan ng bagong data, at itago sa mga field ang nakuhang data para hindi na humingi nito sa bawat frame (tingnan ang [Bilis ng mga WASM script](../performance.md)).

Tumatakbo ang lahat ng code ng script sa main thread ng laro, sa loob ng event na tumawag dito. Naka-off ang reflection maliban kung i-on ito sa `CCKWasmProjectDescriptor`, na nagpapalaki nang husto sa module.

## Mga pahina ayon sa paksa [#where-to-find-each-area]

| Gawain | Pahina |
| --- | --- |
| Paghahanap ng mga manlalaro, prop, avatar at portal | [API ng CVR](cvr-bindings.md) |
| Paggalaw ng lokal na manlalaro, pagbabago sa bilis, pagtalon o gravity | [LocalPlayer.CharacterController](character-controller.md) |
| Pagbasa o pag-override sa mga kontrol ng manlalaro | [CVR Input](cvr-input.md) |
| Pagtatago ng mga prop o ibang manlalaro | [Mga Setting ng World](world-settings.md) |
| Paggamit ng camera ng manlalaro o sariling mga camera | [Mga camera ng CVR](cvr-camera.md) |
| Pagpapadala ng data sa ibang manlalaro | [Networking](../networking.md) at [BufferReader at BufferWriter](buffer-reader-writer.md) |
| Pag-save ng data sa pagitan ng mga pagbisita | [Storage ng file](../file-storage.md) at [Mga pahintulot sa world](../world-permissions.md) |
| Pagtatakda ng mga field sa Inspector, pagtawag ng mga method mula sa mga button | [Mga Attribute na Magagamit sa WASM](available-attributes.md) at [Serialization](../serialization.md) |
| Pagtugon sa pagsali ng mga manlalaro, mga trigger at input | [Mga Event](../events.md) |
| Paggamit sa mga type ng Unity at pag-alam sa mga limitasyon nito | [Saklaw ng mga Binding ng UnityEngine](unity-surface.md) |
| Pag-alam kung bakit may kulang | [Mga API na Hindi Available](not-exposed.md) |
| Pagsusuri ng partikular na member | [Reperensiya ng mga Type](/wasm/api/types/) o [Saklaw ng mga Binding](bindings-surface.mdx) |
