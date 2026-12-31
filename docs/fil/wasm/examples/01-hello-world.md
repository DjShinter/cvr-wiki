---
title: "01: Hello World"
description: "Simpleng WASM script na nagsusulat sa log sa Start, nagbibilang ng mga frame sa Update at nagsusulat ulit sa log sa OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

Ito ang unang script na dapat i-build upang matiyak na gumagana ang setup bago magsulat ng ibang script. Nagsusulat ito ng isang linya sa log ng laro sa pagsisimula, isa pa kada 60 frame, at isang huling linya kapag na-destroy ang script. Gumagana ito sa world o prop.

## Pag-set up ng scene [#scene-setup]

1. Gumawa ng bakanteng GameObject sa world o prop (para sa prop, ilagay ito sa ilalim ng object na may `CVR Spawnable`).
2. Idagdag dito ang component na `HelloWorld`.
3. Panatilihin ang value ng `Log Every N Frames` na `60`, o baguhin ito.

## Code ng script [#code]

Tumatakbo ang script na ito sa world o prop.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    public int logEveryNFrames = 60;

    [WasmSerialized] private int frames;

    void Start()
    {
        Debug.Log("HelloWorld: script started.");
    }

    void Update()
    {
        if (logEveryNFrames <= 0) return;
        frames++;
        if (frames % logEveryNFrames == 0)
        {
            Debug.Log($"HelloWorld: frame {frames}, t={Time.time:F2}s");
        }
    }

    void OnDestroy()
    {
        Debug.Log("HelloWorld: script stopped.");
    }
}
```

Puwede ring i-download ang script bilang [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs).

## Mga mensahe sa log [#what-you-should-see]

Pagka-load ng content, lalabas sa log ng laro ang `HelloWorld: script started.` at pagkatapos ay isang linya kada `logEveryNFrames` na frame, halos isang beses kada segundo sa 60 fps. Itakda ang field sa `0` o mas mababa upang ihinto ang pana-panahong pagsulat sa log. Kapag na-destroy ang object, halimbawa kapag na-unload ang world o binura ang prop, lalabas sa log ang `HelloWorld: script stopped.`

## Pagsubok sa script [#test-it]

Gamitin ang Build & Test sa builder ng CCK para sa isang world. Ilo-load nito ang world sa lokal na client ng ChilloutVR. Sa kasalukuyang build ng laro, hindi nakakapag-spawn ng prop ang Build & Test (ipinapakita ng ChilloutVR ang "Loading local test prop" at walang lumalabas na prop), kaya i-upload at i-spawn ang prop upang masubukan ang script dito. Buksan pagkatapos ang log ng laro ayon sa [Mga log ng laro](/logs/) at hanapin ang `HelloWorld`. Walang sariling tag ang mga linya ng WASM sa log, kaya nagsisimula ang mga mensahe sa pangalan ng script.

Kung walang lumalabas, tiyaking scripting branch ng laro ang ginagamit (public-scripting o public-nightly), at hanapin sa log kung may exception noong mga oras na nag-load ang content.

## Paliwanag sa code [#walkthrough]

Public na field ang `public int logEveryNFrames = 60;`, kaya nase-save sa pag-build ang value na itinakda sa Inspector at iyon ang unang value na gagamitin ng script.

Private na field ang `[WasmSerialized] private int frames;`, kaya nase-save lamang ito dahil sa attribute. Sa bawat pag-load ng content, nagsisimula ito sa value noong i-build ang content. Walang napapanatiling value sa pagitan ng mga session.

Nagsusulat sa log ng laro ang `Debug.Log`. Ang `Time.time` ay ang `Time.time` ng Unity, ang bilang ng segundong lumipas mula nang magsimula ang laro, kaya hindi zero ang value nito kapag nag-load ang content.

## Mga sinusuportahang uri ng content [#where-it-works]

Parehong napapatakbo sa mga world at prop ang script na ito nang walang pagbabago. Sa avatar, gumagana ang `Debug.Log` pero naglalabas ng exception ang `Time.time` sa kasalukuyang build ng laro, kaya hindi lumalabas ang pana-panahong linya sa log. Nasa [Mga Halimbawa para sa Context ng Avatar](avatar/index.md) ang paliwanag.

## Mga karagdagang pagsubok [#things-to-try]

Baguhin ang `logEveryNFrames` sa Inspector, i-build ulit at tiyaking ginagamit ang bagong value. Idagdag ang `void OnEnable() => Debug.Log("Enabled");` at `void OnDisable() => Debug.Log("Disabled");` at i-enable at i-disable ang GameObject upang makita kung kailan tinatawag ang mga method. Kapag nilagyan ang `logEveryNFrames` ng `[NonWasmSerialized]`, hindi na nase-save ang value mula sa Inspector at ginagamit ng script ang default na value mula sa code.

Nakalista sa [Mga Event](../events.md) ang iba pang event ng Unity na puwedeng idagdag, at nasa [Serialization](../serialization.md) ang mga tuntunin sa paggamit ng attribute.
