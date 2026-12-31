---
title: Paggawa ng WASM script
description: "Pagsulat ng WASM script para sa ChilloutVR, mga tuntunin para sa bawat script class, paghahanap at pagtawag sa ibang script, pagdagdag ng mga script sa runtime, mga define sa pag-compile at mga feature ng C# at Unity na hindi available."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "1f767d644438"
---

Ang WASM script ay isang C# class na nagmamana sa `WasmBehaviour` at nakakabit bilang component sa isang object sa loob ng world, prop o avatar. Halos kapareho ng pagsulat ng Unity `MonoBehaviour` ang paggawa nito, pero may ilang tuntunin dahil kino-compile ito bilang module na tumatakbo sa sandbox. Saklaw ng pahinang ito ang mga tuntuning iyon at mga pattern para sa mga script na nagtutulungan.

## Paggawa ng behaviour [#create-a-behaviour]

Sa Project window, piliin ang Create > CVR Wasm Behavior (C#). Ginagawa ng Unity ang `NewWasmBehavior.cs` mula sa template na ito, na ang pangalan ng class ay kapareho ng pangalan ng file:

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Idagdag ang script bilang component sa alinmang object sa loob ng content at i-build ito. Awtomatikong hinahanap ng CCK ang lahat ng script component sa content, kabilang ang nasa mga inactive na object, kaya wala nang ibang kailangang i-set up. Opsyonal ang CCK Wasm Project Descriptor at mga setting ng build lang ang laman nito (tingnan ang [Pag-build](build-pipeline.md#project-descriptor)).

## Mga tuntunin para sa mga script class [#rules-for-script-classes]

| Tuntunin | Mangyayari kung hindi ito susundin |
| --- | --- |
| Magmana sa `WasmBehaviour`, nang direkta o sa pamamagitan ng sariling base class. | Hindi mako-compile sa module ang class na nagmamana sa `MonoBehaviour` dahil sa `CS7036`, kaya hindi ito tatakbo sa laro. |
| Ideklara ang class bilang `partial`. | Idinaragdag ng build ang kabilang bahagi ng class at nabibigo ito dahil sa `CS0260`. |
| Gumamit ng public na constructor na walang parameter, o huwag nang magsulat ng constructor. | Nabibigo ang build sa constructor na may parameter dahil sa `CS7036` sa isang file na binuo ng build. Sa `private` o `protected` na constructor na walang parameter, `WASM0001` ang error. Gawin ang pag-set up sa `Awake` o `Start`. |
| Maglagay ng isang script class sa bawat file at gamitin ang pangalan ng file bilang pangalan ng class. | Kailangang magkapareho ang mga pangalan para magamit ng Unity bilang component ang mga class. Puwede ring maging mali ang script na ginagawa ng laro kapag may ekstrang script class sa isang file dahil binibigyan ng numero ng build ang mga script class batay sa pangalan. |
| Gumamit ng natatanging pangalan para sa bawat script class, kahit magkakaiba ang namespace. | Pangalan lamang ang batayan ng build sa pagtukoy sa mga script class, kaya nabibigo ito kapag magkapangalan ang dalawang script class kahit magkaiba ang namespace. May warning na `CS8785` na nagsasabing kailangang natatangi ang pangalan ng binuong file, na sinusundan ng `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`. |
| Ideklara bilang `protected` ang mga method ng event sa shared na base class. | Nabibigo ang build sa `private` na method ng event sa base class dahil sa `CS0122`. |
| Huwag gawing `readonly` ang mga public na field. | Nabibigo ang build dahil sa `CS0192` (tingnan ang [Serialization](serialization.md#which-fields-are-included)). |

Puwedeng gumamit ng abstract na base class basta hindi abstract ang mga class na ikinakabit sa mga object. Puwede rin ang file-scoped na namespace.

## Pagtutulungan ng mga script [#how-scripts-work-together]

Tumatakbo sa iisang module ang lahat ng script ng isang content, kaya nagtutulungan ang mga ito gaya ng mga script ng Unity. Lumilitaw sa Inspector ang field na ang type ay ang mismong script class, at sa laro, ang object ng kabilang script ang laman nito. Hinahanap ng `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()` at ng mga bersiyon ng mga ito na nagbabalik ng maraming component ang mga script sa sariling content batay sa kanilang class. Shared sa lahat ng script ng content ang mga `static` na field. Karaniwang tawag sa C# method ang pagtawag sa method ng ibang script at wala itong dagdag na gastos sa pagproseso.

Gumagana ang dalawang script na ito sa mga world at prop:

```csharp
using UnityEngine;
using WasmScripting;

public partial class Scoreboard : WasmBehaviour
{
    public int score;

    public void AddPoints(int points)
    {
        score += points;
        Debug.Log("[Scoreboard] score is now " + score);
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Target : WasmBehaviour
{
    public Scoreboard scoreboard;   // drag the object with the Scoreboard here
    public int points = 10;

    void Start()
    {
        if (scoreboard == null)
            scoreboard = GetComponentInParent<Scoreboard>();
    }

    [ExternallyVisible]
    public void Hit()
    {
        if (scoreboard != null)
            scoreboard.AddPoints(points);
    }
}
```

Sa `[ExternallyVisible]`, puwedeng tawagin ng UI button o CVR Interactable ang `Hit` (tingnan ang [Pag-redirect ng mga UnityEvent](unity-events-rewiring.md)). Hindi maa-access ang mga script ng ibang content. Halimbawa, hindi puwedeng maghanap o tumawag ang prop sa script ng world. Para makipag-ugnayan sa mga kopya ng sariling content sa ibang client, magpadala ng mensahe gamit ang [Networking](networking.md).

## Pagdagdag ng mga script sa runtime [#adding-scripts-at-run-time]

Nako-compile ang `AddComponent<T>()` kapag ginamit sa sariling script class at gumagana ito sa test mode ng CCK sa editor, pero naglalabas ito ng exception sa mga script ng world at prop sa kasalukuyang build ng laro. Ikabit na ang script sa object sa Unity, alisin ang check sa component nito, itakda ang mga field mula sa code at i-enable ito gamit ang `enabled = true`. Tatakbo agad ang `OnEnable`, at tatakbo ang `Start` bago ang susunod na `Update` nito. Gumagana ang dalawang script na ito sa mga world at prop:

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinnerSwitch : WasmBehaviour
{
    public Spinner spinner;   // a Spinner in this prop or world, unticked in the inspector

    [ExternallyVisible]
    public void StartSpinning()
    {
        if (spinner == null) return;

        spinner.degreesPerSecond = 180f;
        spinner.enabled = true;   // OnEnable runs now, Start before its next Update
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Spinner : WasmBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
```

Sa mga world lamang puwedeng magdagdag ng mga component ng Unity gaya ng `Light` (tingnan ang [Mga tawag na para lamang sa mga script ng world](architecture.md#what-only-world-scripts-can-call)). Walang maidadagdag ang mga script ng avatar sa kasalukuyang build ng laro.

## Mga define sa pag-compile [#compile-defines]

Eksaktong isang symbol para sa uri ng content ang itinatakda ng build, kaya puwedeng hindi isama ang code na hindi naaangkop:

| Define | Nakatakda kapag nagbi-build ng |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | World |
| `CVR_SCRIPTING_CONTEXT_PROP` | Prop |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | Avatar |
| `CVR_SCRIPTING_ENVIRONMENT` | Palaging nakatakda sa WASM build, pero hindi sa sariling pag-compile ng Unity |

Ilagay sa loob ng `#if CVR_SCRIPTING_CONTEXT_WORLD` ang mga tawag na para lamang sa world. Nako-compile ang mga ito sa prop o avatar pero walang epekto. Gamitin ang `#if !CVR_SCRIPTING_ENVIRONMENT` para sa code na dapat makita lamang ng Unity, gaya ng mga helper para sa editor o mga attribute na wala sa module. Sa Project Defines ng project descriptor nagmumula ang mga sariling define.

Para sa world o prop ang halimbawang ito. Sa avatar, naglalabas ng exception ang `lamp.enabled = true` sa kasalukuyang build ng laro (tingnan ang [Mga script ng avatar](permissions.md#avatar-scripts)).

```csharp
using UnityEngine;
using WasmScripting;

public partial class Lamp : WasmBehaviour
{
    public Light lamp;

    void Start()
    {
#if CVR_SCRIPTING_CONTEXT_WORLD
        RenderSettings.fog = true;   // world only, so it is left out of prop and avatar builds
#endif
        lamp.enabled = true;
    }

#if !CVR_SCRIPTING_ENVIRONMENT
    // Compiled by Unity for the inspector, never compiled into the module.
    [ContextMenu("Find Lamp")]
    void FindLamp()
    {
        lamp = GetComponentInChildren<Light>();
    }
#endif
}
```

## Mga feature na hindi available [#what-is-not-available]

| Hindi available | Alternatibong paraan |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | Hindi nako-compile ang mga ito. Sukatin ang lumipas na oras sa `Update`. |
| Mga thread at `async` na code na naghihintay | Walang thread ang module at walang magpapatuloy sa method na naghihintay (tingnan ang [Pagpapatakbo ng mga script](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO`, `System.Net`, `UnityEngine.Application` at iba pang API sa labas ng sandbox | Nakalista sa [Mga API na Hindi Available](api/not-exposed.md) ang mga kapalit, gaya ng [Storage ng file](file-storage.md) sa mga world. |
| Reflection (`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | Gumamit ng `switch` o mga delegate, o i-on ang Enable Reflection (tingnan ang [Pag-build](build-pipeline.md#reflection)). |
| `OnMouseDown` at iba pang event ng mouse, `OnGUI` | Gumamit ng UI button, CVR Interactable o `CVRInput` (tingnan ang [Mga Event](events.md#mouse-events)). |
| `Debug.DrawLine` at `Debug.DrawRay` | Nako-compile ang mga ito pero walang iginuguhit. |
| Data sa sariling mga ScriptableObject asset | Ilagay ang shared na data sa mga field ng isang script. |
| Mga script sa mga prefab asset sa labas ng scene | Ilagay ang object sa scene o prop, gawing inactive kung kailangan, at kopyahin ito gamit ang `Instantiate` (sa mga world lamang). |
| Pag-animate ng mga field ng script gamit ang `Animator` | Baguhin ang mga value mula sa code o basahin ang mga parameter ng Animator. |

## Mga dapat suriin bago mag-build [#before-you-build]

Tiyaking nagmamana sa `WasmBehaviour` at nakadeklara bilang `partial` ang bawat class na nakakabit sa object, nasa loob ng `#if CVR_SCRIPTING_CONTEXT_WORLD` ang mga tawag na para lamang sa world sa mga shared na script, at may `[ExternallyVisible]` ang bawat method na tinatawag ng button. Sinusuri ng [Validator ng Script](validator.mdx) ang pagsunod ng script sa mga tuntuning ito bago simulan ang build sa Unity.

## Mga kaugnay na pahina [#related]

Nakalista sa [Mga Event](events.md) ang bawat event at ang signature nito. Nasa [Serialization](serialization.md) ang mga field na nakakarating sa laro, nasa [Mga Pahintulot at Pagkontrol sa Access](permissions.md) ang mga dahilan kung bakit maaaring tanggihan ang tawag, at nasa [Pag-build](build-pipeline.md) ang nangyayari kapag pinindot ang build button.
