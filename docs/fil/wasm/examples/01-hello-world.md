---
title: "01: Hello World"
description: "Simpleng WASM script na nagla-log sa Start, nagbibilang ng frame sa Update at nagla-log muli sa OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

I-build muna ang halimbawang ito para matiyak na gumagana ang toolchain bago magsulat ng ibang script. Subclass ito ng `WasmBehaviour` na nagla-log gamit ang `Debug.Log`, nagbabasa ng `Time.time` at nagse-serialize ng isang private na `int`. Pinapayagan ang tatlong operasyong ito sa mga script ng world at prop.

## Pag-set up ng scene [#scene-setup]

Maglagay ng isang GameObject sa root ng content at idagdag ang `CCKWasmProjectDescriptor` sa mismong root. Ikabit ang script na `HelloWorld` sa GameObject o idagdag ang script sa `includedScripts` ng descriptor.

## Code ng script [#code]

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

Ang source file ay `examples/01_HelloWorld.cs`.

## Mga mensahe sa console [#what-to-look-for]

Pagka-load ng content, lalabas sa console ang mensaheng `HelloWorld: script started.` bago ito magsimulang mag-log tuwing makalipas ang `logEveryNFrames` na frame. Ang default na value ay 60, kaya halos isang beses kada segundo lumalabas ang mensahe sa 60 fps. Itakda ang value sa `0` o mas mababa para ihinto ang pag-log sa bawat takdang bilang ng frame. Kapag inalis ang instance, halimbawa dahil nag-teleport palayo ang lokal na manlalaro o na-unload ang world, lalabas ang `HelloWorld: script stopped.`

## Mga field at binding ng script [#walkthrough]

Dahil public na field ang `public int logEveryNFrames = 60;`, kasama ito sa serialization bilang default at puwedeng baguhin sa Inspector ng Unity.

Private na field ang `[WasmSerialized] private int frames;`, kaya kasama lamang ito sa serialization dahil sa attribute. Isinasama sa module ang value ng field noong i-build ang script. Sa tuwing magre-reload ang content, sa value na iyon muling magsisimula ang bilang.

Ang `Debug.Log` ay binding sa laro na isinulat nang mano-mano (`DebugLinks`) para magsulat sa log ng laro. Ang `Time.time` naman ay read-only na property na may binding at nagbabalik ng bilang ng segundong lumipas mula nang mag-load ang scene.

## Mga pahintulot [#permission-model]

Walang pagsusuri ng access ang `Debug.Log`, at pumapasa naman ang anumang may-ari at target sa pagsusuri ng `Time.time`. Kaya gumagana ang `HelloWorld` sa mga world at prop. Inilalarawan sa [Mga Halimbawa para sa Context ng Avatar](avatar/index.md) ang kasalukuyang suporta sa mga script ng avatar.

## Mga pagsubok sa script [#things-to-try]

Kapag gumagana na ang script, baguhin ang `logEveryNFrames` sa Inspector at suriin kung kasama ang bagong value sa susunod na build. Puwede ring idagdag ang `void OnEnable() => Debug.Log("Enabled");` at `void OnDisable() => Debug.Log("Disabled");` para makita sa log kung kailan nae-enable o nadi-disable ang behaviour. Kapag nilagyan naman ang `logEveryNFrames` ng `[NonWasmSerialized]`, hindi na makararating sa runtime ang mga pagbabagong ginawa sa Inspector.

Nakalista sa [Mga Event](../events.md) ang iba pang event ng Unity na puwedeng idagdag sa script, at nasa [Serialization](../serialization.md) ang mga tuntunin sa paggamit ng mga attribute.
