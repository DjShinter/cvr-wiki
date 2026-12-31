---
title: Pagpapatakbo ng mga script
description: "Runtime ng WASM script sa ChilloutVR, ibinabahagi sa ibang script, dahilan ng mga handle para sa object reference, budget sa oras bawat tawag at exception."
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a2be016b7f87"
---

Kapag nag-build ng world, prop o avatar, kino-compile ng CCK ang lahat ng script nito sa iisang WebAssembly module, at pinapatakbo ng laro ang module na iyon sa sandbox kasama ng content. Inilalarawan sa pahinang ito kung ano ang pinagsasaluhan at naa-access ng mga script, kung bakit bahagyang naiiba ang pag-andar ng mga reference sa object kumpara sa karaniwang Unity, kung gaano katagal puwedeng tumakbo ang isang tawag, at kung ano ang ginagawa ng laro kapag nag-throw ng exception ang code.

## Isang module bawat content [#one-module-per-content]

Ang bawat naka-load na kopya ng world, prop o avatar ay may sariling tumatakbong kopya ng module nito.

| Content | Mga tumatakbong kopya |
| --- | --- |
| World | Isa sa bawat client, hangga't naka-load ang world. |
| Prop | Isa sa bawat na-spawn na prop, sa bawat client na naglo-load nito at nagpapahintulot na tumakbo ang mga script nito. Walang pinagsasaluhan ang dalawang kopya ng parehong prop. |
| Avatar | Isa sa bawat manlalarong gumagamit ng avatar, sa bawat client na naglo-load ng avatar ng manlalarong iyon at nagpapahintulot na tumakbo ang mga script nito. |

Pinagsasaluhan ng lahat ng script sa iisang content ang kanilang module. Puwede silang magtago ng reference sa isa't isa sa mga field, maghanapan gamit ang `GetComponent<T>()`, tumawag sa public na method ng isa't isa at magsalo ng mga `static` na field. Sa loob lamang ng module nangyayari ang mga tawag na iyon, kaya kapareho ang gastos ng mga ito sa anumang ibang tawag sa C#. Hindi nakikita ng mga script mula sa magkakaibang content ang isa't isa. Hindi puwedeng tumawag ang prop sa world script, at mga script lamang sa sariling content ang mahahanap ng `GetComponent<T>()` para sa isang type ng script.

Ang content filter na Scripts ng manlalaro ang nagtatakda kung tatakbo ang mga script ng avatar o prop sa client nito. Bilang default, pinapatakbo lamang ng client ang mga ito para sa sariling avatar at mga prop ng manlalaro at sa mga avatar at prop ng mga kaibigan nito (tingnan ang [Mga client na nagpapatakbo ng script](runtime-lifecycle.md#who-runs-your-code)). Palaging tumatakbo ang mga world script.

Dahil pinapatakbo ng bawat client ang sariling kopya, isang beses tumatakbo ang `Start` sa bawat client, magkakaiba ang mga random na numero sa mga client, at sa client lamang na nagpatakbo ng code nagbabago ang field na binago nito. Tukuyin kung aling client ang may awtoridad (tingnan ang [Lifecycle ng runtime](runtime-lifecycle.md#who-runs-your-code)) at gamitin ang [Networking](networking.md) upang ipaalam sa iba ang mga pagbabago.

## Mga naa-access ng script [#what-a-script-can-reach]

Tatlong tuntunin ang nagtatakda kung gagana ang isang tawag.

Ang uri ng content ang nagtatakda kung aling API ang available. Magagamit sa world script ang lahat. Mas limitado ang API para sa prop at avatar script, na walang paggawa ng object, mga global na setting, input at mga serbisyo ng world na nakalista sa ibaba. Nako-compile at nalo-load ang tawag sa isa sa mga iyon mula sa prop o avatar, pero walang epekto.

Ang tuntunin sa ownership ang nagtatakda kung aling mga object ang puwedeng baguhin. Gumagana ang karamihan sa mga getter sa anumang object na makukuhanan ng reference, pero sa mga object lamang sa sariling content gumagana ang mga setter at method na may binabago. Inilalarawan sa [Mga Pahintulot at Pagkontrol sa Access](permissions.md) ang tuntunin at ang exception na natatanggap kapag nilabag ito.

May natatanging kondisyon para sa mga avatar script sa kasalukuyang build ng laro. Nagti-throw ng exception ang bawat member na nagsusuri ng ownership, na halos lahat ng member ng Unity. Tingnan ang [Mga script ng avatar](permissions.md#avatar-scripts).

### Mga tawag na para lamang sa world script [#what-only-world-scripts-can-call]

| Kategorya | Mga member |
| --- | --- |
| Input at mga operasyon ng GPU | `Input`, `Graphics` (magagamit pa rin sa prop ang overload ng `Graphics.DrawMeshInstanced` na may labindalawang argument at nagtatapos sa `Camera`, `LightProbeUsage` at `LightProbeProxyVolume`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Paggawa ng mga object | `Object.Instantiate`, `GameObject.AddComponent` para sa mga component ng Unity, at mga constructor gaya ng `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, karamihan sa mga overload ng `new Texture2D`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Mga global na setting | Mga setter ng `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, mga setting ng shadow sa `QualitySettings`, `Random.InitState`, data at mga link ng NavMesh, `NavMeshSurface.BuildNavMesh`. |
| Pag-render kapag hiniling | `Camera.Render` at mga variant nito, mga command buffer ng camera, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` at `GetData`. |
| Mga serbisyo ng CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Nagti-throw ng exception ang pagdagdag ng isa sa mga sariling script gamit ang `gameObject.AddComponent<MyScript>()` sa world at prop script sa kasalukuyang build ng laro, at lumalabas sa log ang `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` Ilagay ang script sa object sa Unity, naka-disable kung kailangan, at i-enable ito mula sa code. Nasa [Saklaw ng mga Binding](api/bindings-surface.mdx) ang mga detalye para sa bawat type.

Nagbabalik ng default na value gaya ng `0`, `false`, zero vector o `null` ang tawag na para lamang sa world kapag ginawa sa prop o avatar. Kung nagbabalik ito ng object, reference sa object ang matatanggap na hindi `null` pero walang kapaki-pakinabang na tinutukoy, at nabibigo ang unang tawag dito o may epekto sa maling object. Gamitin ang `#if CVR_SCRIPTING_CONTEXT_WORLD` upang hindi maisama ang mga ganitong tawag sa build ng prop at avatar (tingnan ang [Paggawa ng WASM script](authoring.md#compile-defines)) sa halip na suriin ang resulta.

## Mga handle bilang reference sa object [#object-references-are-handles]

Ang `GameObject`, `Transform`, `Player` o ibang object ng laro sa script ay isang maliit na handle na hinahanap ng laro sa bawat tawag. Tatlo ang epekto nito.

Tinatanong ng `obj == null` at `if (obj)` ang laro kung umiiral pa ang object, kaya kapag na-destroy na ang object, true ang `obj == null` at false ang `if (obj)`, gaya sa Unity. Ang C# reference lamang ang sinusuri ng `obj is null`, `obj?.Member` at `obj ?? other`, at hindi nila natutukoy kung na-destroy na ang object. Tawag sa laro ang bawat `== null` sa object ng laro, kaya huwag itong patakbuhin nang libo-libong beses bawat frame.

Itinuturing na magkapareho ng `==` ang dalawang reference sa iisang object, kahit nakuha ang mga ito mula sa magkaibang tawag. Hindi gumagana rito ang `ReferenceEquals`.

May kahulugan lamang ang handle sa loob ng tumatakbong module na tumanggap nito. Huwag itong i-save gamit ang `FileStorage` o ipadala ang value nito sa mensahe sa network. Magkaiba ang mga handle sa ibang client, o sa parehong client matapos mag-reload. Sa halip, magpadala ng value na hindi nagbabago, gaya ng `player.GetNetworkId()`, index ng child o index sa isang array field.

Itinatago ng prop o world script na ito ang isang `Player` habang tumatakbo ito, at network ID lamang ng manlalaro ang ipinapadala.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LastPresser : WasmBehaviour
{
    public GameObject marker;    // a child of this prop or world
    private Player lastPresser;  // fine to keep while the module runs

    [ExternallyVisible]
    public void Press()
    {
        lastPresser = LocalPlayer.PlayerObject;

        // Send a stable id, never the Player or GameObject reference itself.
        BufferWriter writer = new BufferWriter();
        writer.Write(lastPresser.GetNetworkId());
        Networking.SendMessage(writer, null, SendType.Reliable);
    }

    void Update()
    {
        // == null asks the game, so it is also true once the object is destroyed.
        if (marker == null) return;
        marker.SetActive(lastPresser != null);
    }
}
```

## Iisang thread at isang tawag sa bawat pagkakataon [#one-thread-one-call-at-a-time]

Tinatawag ng laro ang module mula sa main thread ng Unity, paisa-isa ang tawag, at walang sariling thread ang module. Hindi kailanman kailangan ang lock, pero hindi rin puwedeng maghintay sa loob ng isang tawag. Hindi umiiral ang `StartCoroutine`, `Invoke` at `InvokeRepeating` at hindi nako-compile ang mga ito. Wala ring magpapatuloy kalaunan sa isang `async` na method na kailangang maghintay sa `await`, dahil pinapatakbo lamang ng laro ang module kapag nagpapadala ito ng event. Sa halip, hatiin ang gawain sa ilang frame mula sa `Update` gamit ang mga sariling timer.

Sinusuri ng bawat naka-bind na tawag kung tumatakbo ito sa main thread at nagti-throw ng `InvalidOperationException` na may mensaheng `<member> must be called from the main thread.` kung hindi. Hindi ito makikita mula sa karaniwang code ng event.

## Budget sa oras [#the-time-budget]

May limitasyon sa oras ang bawat tawag sa module, gaya ng isang `Update` para sa lahat ng script o isang trigger event. Nakabatay ang limitasyon sa budget na nadaragdagan habang lumilipas ang oras.

| | World | Prop o avatar |
| --- | --- | --- |
| Pinakamatagal na isang tawag | 200 ms | 50 ms |
| Pinakamaikling limitasyon kapag ubos na ang budget | 10 ms | 2 ms |
| Pagdagdag sa budget | 200 ms bawat segundo | 50 ms bawat segundo |
| Laki ng budget | 10 s | 0.5 s |

Kaya sa average, 20 % ng aktuwal na oras ang magagamit ng world script at 5 % ng prop o avatar script. Hangga't hindi pa tumatakbo ang unang frame ng content, puwedeng gamitin ng isang tawag ang buong budget upang magkaroon ng mas maraming oras para sa pag-load at mga unang tawag sa `Start`. Tumatakbo ang orasan mula sa pagpasok ng laro sa module hanggang sa pagbalik nito, kaya kasama rin ang oras na ginugol sa mga tawag sa laro. Nasa [Mga limitasyon](limits.md#compute-budget) ang mga detalye.

Kapag lumampas sa limitasyon ang isang tawag, agad itong pinatitigil ng laro. Wala nang tatakbo pagkatapos ng puntong iyon: walang `catch`, walang `finally`, at malalaktawan ang mga script na hindi pa natatawag sa tawag na iyon. Nagre-record ang laro ng `TrapException` sa log at patuloy na nagpapadala ng mga event, pero hindi na nakakabawi ang module na pinatigil sa gitna ng code. Agad na nabibigo ang bawat kasunod na tawag sa content na iyon na may panibagong `TrapException`, kaya wala nang tatakbong script nito hanggang i-load muli ang content. Ituring ang limitasyon bilang mahigpit na hangganan na may mas malaking epekto kaysa paglaktaw lamang sa isang frame. Kung umabot sa limitasyon habang ginagawa ng laro ang mga script at inilalapat ang mga value mula sa Inspector, tumitigil din ang laro sa pagpapadala ng mga event (tingnan sa ibaba).

## Mga exception mula sa script [#when-your-script-throws]

Depende sa pinagmulan ng exception kung ano ang mangyayari kapag hindi ito na-catch.

| Pinagmulan ng exception | Resulta |
| --- | --- |
| Isang event gaya ng `Start`, `OnTriggerEnter` o isang method na tinatawag ng button | Natatapos ang tawag, nire-record ng module ang exception bilang error sa log, at patuloy na tumatakbo ang script. |
| Isang frame event gaya ng `Update`, `LateUpdate`, `FixedUpdate` o isang `Post` na event, o event na sabay-sabay na ipinapadala sa lahat ng script, gaya ng `OnPlayerJoined`, `OnPropSpawned` o `OnInputReady` | Natatapos kaagad ang tawag para sa lahat ng script. Malalaktawan ang event para sa frame na ito ng mga script na hindi pa natatawag (tingnan ang [Pagkakasunod ng pagpapatakbo](events.md#execution-order)). Tatakbo muli ang lahat sa susunod na pagkakataon. |
| Isang constructor, field initializer o `OnAfterDeserialize` | Tumitigil ang buong module. Lumalabas sa log ang `WasmVM threw a trap exception:` at wala nang script sa content na iyon ang makakatanggap ng isa pang event hanggang i-load muli ang content. |

Nananatiling naka-enable ang mga component sa lahat ng sitwasyon, at walang ipinapakita sa mga manlalaro. Balutin ang code na posibleng mabigo sa `try` at `catch`, at panatilihing simple ang mga constructor at field initializer. Gawin ang pag-set up sa `Awake` o `Start`.

Kapag nabigo ang isang tawag sa laro, halimbawa ang pagsusulat sa object na wala sa sariling content, nire-record ng laro sa log ang `<member> threw <ExceptionType>, dispatching to the wasm module to handle.` at pagkatapos ay nagti-throw ng exception sa script. Sa kasalukuyang build ng laro, palaging `WasmScripting.WasmRemoteException` ang exception na iyon, anuman ang exception mula sa laro, kaya hindi ito kailanman mahuhuli ng `catch (WasmAccessDeniedException)`, at hindi pa ito mabu-build. Sa WASM build, wala ang class na iyon sa namespace na `WasmScripting`, kaya nabibigo ang pag-build ng CCK na may `CS0246`. Sa module lamang umiiral ang `WasmRemoteException`, kaya hindi makakapag-compile ang Unity mismo kapag pinangalanan ito. I-catch ang `Exception` at basahin ang mensahe nito, na siyang mensahe ng laro, gaya ng `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Sa isang Debug build, bawat exception sa loob ng `try` block ay nakakarating sa `catch` na nakabalot sa isa pang exception (tingnan ang [Build pipeline ng WASM](build-pipeline.md#debug-and-release-builds)), kaya basahin ang `e.GetBaseException()`, na siyang parehong exception sa dalawang build.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeCall : WasmBehaviour
{
    public Transform target;

    void Start()
    {
        try
        {
            target.position += Vector3.up;
        }
        catch (Exception e)
        {
            // The same exception in Debug and Release builds.
            Exception cause = e.GetBaseException();
            Debug.LogWarning("[SafeCall] could not move " + target.name + ": " + cause.Message);
        }
    }
}
```

Upang sadyang patigilin ang module, tawagin ang `CVR.CVRUtils.CrashVM()`. Nire-record ng laro sa log ang `Purposely crashing the WasmVM.` at wala nang ipinapadalang event sa content na iyon. Sa module lamang umiiral ang class at wala ito sa Unity Editor, kaya ilagay ang tawag sa loob ng `#if CVR_SCRIPTING_ENVIRONMENT`.

## Naka-disable na reflection [#reflection-is-off]

Binu-build ng CCK ang module nang inaalis ang metadata para sa reflection upang manatiling maliit ito. Hindi gumagana ang code na naghahanap ng type o member ayon sa pangalan sa runtime, gaya ng `Type.GetType`, `GetMethod` o `Activator.CreateInstance`. Gumamit sa halip ng `switch` o table ng mga delegate, o i-enable ang Enable Reflection sa project descriptor at tanggapin ang mas malaking module (tingnan ang [Build pipeline ng WASM](build-pipeline.md#project-descriptor)).

## Mga kaugnay na pahina [#related]

Inilalarawan sa [Lifecycle ng runtime](runtime-lifecycle.md) kung kailan tumatakbo ang bawat bahagi ng script, nasa [Mga Pahintulot at Pagkontrol sa Access](permissions.md) ang tuntunin sa ownership, nasa [Mga Event](events.md) ang bawat event na puwedeng matanggap, at nasa [Mga limitasyon](limits.md) ang mga bilang para sa oras, storage at networking.
