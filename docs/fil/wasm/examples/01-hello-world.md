---
title: "01: Hello World"
description: "Simpleng WASM script na nagla-log sa Start, nagbibilang ng mga frame sa Update at nagla-log ulit sa OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

I-build mo muna ang script na ito para masigurong gumagana ang toolchain mo bago ka magsulat ng sarili mong script. Subclass ito ng `WasmBehaviour`. Nagla-log ito gamit ang `Debug.Log`, binabasa ang `Time.time` at nagse-serialize ng isang private na `int`. Pinapayagan ang lahat ng ito sa mga script ng world at prop.

## Pag-set up ng scene

Kailangan mo ng isang GameObject sa root ng content at ng `CCKWasmProjectDescriptor` sa mismong root. Ikabit ang script na `HelloWorld` sa GameObject o idagdag ito sa `includedScripts` ng descriptor.

## Code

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

Nasa `examples/01_HelloWorld.cs` ang source file.

## Ano ang makikita mo

Pagka-load ng content, lalabas sa console ang `HelloWorld: script started.` at susundan ito ng isang linya sa log tuwing lilipas ang `logEveryNFrames` na frame. Ang default ay 60, kaya sa 60 fps, halos isang beses kada segundo ito nagla-log. Itakda ang value sa `0` o mas mababa para ihinto ang paulit-ulit na pag-log. Kapag inalis ang instance, halimbawa kung nag-teleport ka palayo o na-unload ang world, lalabas ang `HelloWorld: script stopped.`

## Paano gumagana ang script

Public na field ang `public int logEveryNFrames = 60;`, kaya naka-serialize ito bilang default at puwede mo itong baguhin sa Inspector ng Unity.

Private ang `[WasmSerialized] private int frames;`, kaya nase-serialize lang ito dahil sa attribute. Bina-bake sa module ang value nito sa build. Kapag nag-reload ang content, doon ulit magsisimula ang bilang.

Ang `Debug.Log` ay binding na mano-manong isinulat para sa laro (`DebugLinks`). Nagsusulat ito sa log ng laro. Ang `Time.time` ay read-only na property na may binding at nagbabalik ng bilang ng segundong lumipas mula nang mag-load ang scene.

## Mga pahintulot

Walang pagsusuri ng access sa `Debug.Log`. May check sa `Time.time`, pero pasado ang anumang may-ari at target, kaya gumagana ang `HelloWorld` sa mga world at prop. Tingnan ang [Context ng Avatar](avatar/index.md) para sa kasalukuyang suporta sa mga script ng avatar.

## Mga puwedeng subukan

Kapag gumagana na ang script, baguhin ang `logEveryNFrames` sa Inspector at tingnan kung nasasama ang bagong value sa susunod na build. Puwede mo ring idagdag ang `void OnEnable() => Debug.Log("Enabled");` at `void OnDisable() => Debug.Log("Disabled");` para makita kung kailan ito nae-enable at nadi-disable. Kapag minarkahan mo ang `logEveryNFrames` ng `[NonWasmSerialized]`, hindi na makakarating sa runtime ang mga pagbabago mo sa Inspector.

Nasa [Mga Event](../events.md) ang iba pang event ng Unity na puwede mong idagdag. Nasa [Serialization](../serialization.md) ang mga tuntunin sa paggamit ng mga attribute.
