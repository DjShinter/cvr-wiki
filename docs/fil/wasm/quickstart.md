---
title: Mabilisang pagsisimula
description: 'Isulat, i-build at patakbuhin ang una mong CVR WASM script na nagla-log ng "Hello, world!".'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Dito mo gagawin ang una mong CVR WASM script mula umpisa. I-install ang CCK Wasm package, magdagdag ng `CCKWasmProjectDescriptor` sa root ng content mo, at magsulat ng `WasmBehaviour` na nagla-log ng "Hello, world!". Pagkatapos, i-build at i-upload ang content. Kung nakapagsulat ka na ng Unity script, wala itong limang minuto.

## Mga kailangan mo

Gamitin ang bersiyon ng Unity na tugma sa CVR CCK at i-import ang package na `CVR.CCK.Wasm` sa project mo. Kailangan din ng internet sa unang build dahil dina-download ng build pipeline ang .NET 10 preview SDK, WASI SDK 25 at CCK WASM module 0.0.86 sa `ChilloutVR/CVRBuildTools/` sa loob ng lokal na folder ng application data mo.

## Status

Gumagana na ang mga WASM script sa public-scripting branch ng laro, na sumusunod sa stable release, at sa public-nightly. Kailangan mo pa rin ng imbitasyon para makasali sa saradong testing ng WASM CCK na ginagamit sa pag-build. Balak na palitan ng sistemang ito ang pag-script sa Lua ng CVR sa kalaunan.

## Hakbang 1. Gumawa ng script

Sa Unity, piliin ang `Assets > Create > CVR Wasm Behavior (C#)` at pangalanan ang file na `HelloWorld.cs`. Ito ang lalabas na template.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

May tatlong mahalagang bahagi ang template.

| Bahagi | Gamit |
| --- | --- |
| `using WasmScripting;` | Ito ang namespace na kinalalagyan ng `WasmBehaviour` at ng mga attribute para sa serialization. |
| `: WasmBehaviour` | Dito nag-i-inherit ang bawat script na puwedeng i-build para sa WASM, sa halip na direktang mag-inherit sa `MonoBehaviour`. |
| `partial` | Kailangan ito dahil gumagawa ang generator ng serialization ng isa pang bahagi ng class habang nagbi-build. |

## Hakbang 2. Mag-log ng pagbati

Maglagay ng tawag para mag-log sa `Start()`.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

Nakabind ang `Debug.Log(string)` sa logging system ng CVR. Lalabas ang string sa Unity console habang nasa Play Mode at sa log ng laro habang naglalaro ka.

## Hakbang 3. Ikabit sa GameObject

1. Maglagay ng primitive sa scene gamit ang `GameObject > 3D Object > Cube`.
2. Piliin ang Cube.
3. Sa Inspector, i-click ang Add Component, hanapin ang `HelloWorld`, at idagdag ito.

## Hakbang 4. I-set up ang descriptor ng content

Kailangan ng `CCKWasmProjectDescriptor` ang GameObject na root ng content mo (avatar, prop o world). Gumamit ng prop o world sa unang test mo. Sa kasalukuyang client, nagti-throw ng exception ang mga avatar script sa bawat tawag na may pagsusuri ng access, na saklaw ang halos lahat ng tawag sa Unity (tingnan ang [Mga pahintulot](permissions.md#layer-2-the-script-context)). Walang pagsusuri ng access ang `Debug.Log`, kaya gagana rin sa avatar ang halimbawang ito. Malamang na pumalya ang susunod mong subukang tawag.

1. Piliin ang root ng content.
2. Piliin ang Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Iwan sa default ang lahat ng setting. Awtomatikong mahahanap ng build processor ang mga component mong `WasmBehaviour`.

Kung hindi pa child ng root ng content ang GameObject mong `HelloWorld`, ilipat ito roon.

## Hakbang 5. I-build ang content

Sundin ang karaniwang proseso ng pag-build sa CCK. Para sa prop, piliin ang `CVRSpawnable` at i-click ang Upload. Para sa avatar o world, gamitin ang katumbas na button para mag-upload. Sa unang build, lalabas sa Unity console ang mga progress bar na `Installing .NET SDK` at `Installing WASI SDK`. Ilang minuto ang setup na ito at isang beses lang itong ginagawa. Pagkatapos, gagamitin na ng build pipeline ang cache kaya ilang segundo na lang ang bawat build.

Mapupunta ang output sa `Assets/WasmModule.wasm`, at magdaragdag ang build ng `WasmVMAnchor` sa root ng content na nakaturo sa file na iyon.

## Hakbang 6. Tingnan ang log

Kapag sumali ka sa instance na may content na na-build mo, ilo-load ng CVR ang WASM module at idi-dispatch ang `Start`. Dapat lumabas ito sa log ng client, o sa Unity console kung nag-test ka sa Play Mode.

```text
Hello, world!
```

## Susunod na babasahin

Makikita sa [Pagsulat ng WASM script](authoring.md) ang buong proseso, ang mga attribute para sa serialization at ang mga field ng descriptor. Nasa [Mga event](events.md) ang iba pang puwede mong saluhin (`Update`, `OnPlayerJoined`, mga trigger at iba pa). Ipinapaliwanag sa [Mga pahintulot](permissions.md) kung bakit nagti-throw ng exception ang ilang tawag at kung paano ayusin ang code para gumana sa loob ng sandbox.

Sa [Mga halimbawa](/wasm/examples/), bubuo ka ng isang buong racing system nang paisa-isang hakbang. Nasa [Performance](performance.md) kung paano panatilihing mabilis ang script mo habang lumalaki ito.

## Kapag may pumalya

Nasa [Pag-aayos ng problema](troubleshooting.md) ang mga karaniwang sabit sa unang paggamit. Kabilang dito ang download na natitigil sa unang build, `error CS0103` sa type na mukhang naka-import na, `WasmAccessDeniedException`, at script na nakaka-compile pero walang ginagawa at walang error.
