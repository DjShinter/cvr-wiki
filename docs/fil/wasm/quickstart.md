---
title: Mabilisang pagsisimula
description: 'Mga hakbang sa pagsulat, pag-build at pagpapatakbo ng unang CVR WASM script, na nagsusulat ng "Hello, world!" sa log.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Ipinapakita ng gabay na ito kung paano patakbuhin ang unang CVR WASM script mula sa simula. I-install ang package na CCK Wasm at idagdag ang `CCKWasmProjectDescriptor` sa root ng content bago magsulat ng `WasmBehaviour` na nagsusulat ng "Hello, world!" sa log. Saka i-build at i-upload ang content. Matatapos ang proseso sa wala pang limang minuto kung may karanasan na sa pagsulat ng script sa Unity.

## Mga kinakailangan [#what-you-need]

Gamitin ang bersiyon ng Unity na tugma sa CVR CCK at tiyaking naka-import sa project ang package na `CVR.CCK.Wasm`. Kailangan din ng koneksiyon sa internet sa unang build dahil dina-download ng build pipeline ang .NET 10 preview SDK, WASI SDK 25 at CCK WASM module 0.0.86 sa `ChilloutVR/CVRBuildTools/` sa loob ng lokal na folder ng application data.

## Kalagayan ng WASM [#status]

Gumagana na ang mga WASM script sa public-nightly at sa public-scripting, ang branch na sumusunod sa stable na release ng laro. Nasa saradong testing pa ang WASM CCK na kailangan para i-build ang mga script, at sa pamamagitan lamang ng imbitasyon makasasali rito. Sa kalaunan, planong palitan ng WASM ang sistema ng pag-script sa Lua ng CVR.

## Hakbang 1. Paggawa ng script [#step-1-create-the-script]

Sa Unity, piliin ang `Assets > Create > CVR Wasm Behavior (C#)` at pangalanang `HelloWorld.cs` ang file. Ganito ang laman ng file na gagawin ng Unity.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Ito ang tatlong bahaging dapat tandaan sa template.

| Bahagi | Gamit |
| --- | --- |
| `using WasmScripting;` | Ito ang namespace na kinalalagyan ng `WasmBehaviour` at ng mga attribute para sa serialization. |
| `: WasmBehaviour` | Dito nag-i-inherit ang bawat script na puwedeng i-build para sa WASM, sa halip na direktang mag-inherit sa `MonoBehaviour`. |
| `partial` | Kailangan ito dahil gumagawa ang generator ng serialization ng isa pang bahagi ng class habang nagbi-build. |

## Hakbang 2. Mensahe sa log [#step-2-say-hello]

Sa loob ng `Start()`, idagdag ang tawag na magsusulat ng mensahe sa log.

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

Dahil naka-bind ang `Debug.Log(string)` sa sistema ng pag-log ng CVR, lalabas ang string sa Unity Console sa Play Mode at sa log ng laro kapag tumatakbo ang script sa CVR.

## Hakbang 3. Pagkabit ng script sa GameObject [#step-3-attach-to-a-gameobject]

1. Idagdag ang primitive na Cube sa scene gamit ang `GameObject > 3D Object > Cube`.
2. Piliin ang bagong Cube sa scene.
3. Sa Inspector, buksan ang Add Component, hanapin ang `HelloWorld` at idagdag ito sa Cube.

## Hakbang 4. Pag-set up ng descriptor ng content [#step-4-wire-a-content-descriptor]

Kailangang may `CCKWasmProjectDescriptor` sa GameObject na root ng avatar, prop o world. Gumamit ng prop o world sa unang pagsubok dahil sa kasalukuyang client, naglalabas ng exception ang bawat tawag ng avatar script na may pagsusuri ng access. Kabilang dito ang halos lahat ng tawag sa Unity (tingnan ang [Mga Pahintulot at Pagkontrol sa Access](permissions.md#layer-2-the-script-context)). Gagana rin sa avatar ang halimbawang ito dahil walang pagsusuri ng access ang `Debug.Log`, ngunit malamang na mabigo ang susunod na tawag na susubukan.

1. Piliin ang GameObject na root ng content.
2. Idagdag ang descriptor mula sa Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Panatilihin ang mga default na value ng lahat ng setting, dahil awtomatikong hahanapin ng build processor ang mga component na `WasmBehaviour`.

Kung hindi pa child ng root ng content ang GameObject na `HelloWorld`, ilipat ito sa ilalim ng root.

## Hakbang 5. Pag-build ng content [#step-5-build]

Sundin ang karaniwang proseso ng CCK sa pag-build. Para sa prop, piliin ang `CVRSpawnable` at i-click ang Upload, at para sa avatar o world, gamitin ang katumbas na button sa pag-upload. Sa unang build, makikita sa Unity Console ang mga progress bar na `Installing .NET SDK` at `Installing WASI SDK` habang isinasagawa ang minsanang setup na tumatagal nang ilang minuto. Sa mga susunod na build, gagamitin na ng build pipeline ang cache kaya ilang segundo na lamang ang kailangan.

Isinusulat ng build pipeline ang output sa `Assets/WasmModule.wasm` at nagdaragdag sa root ng content ng `WasmVMAnchor` na nakaturo sa file na iyon.

## Hakbang 6. Pagsuri sa log [#step-6-see-the-log]

Kapag pumasok ang client sa instance na may content na na-build na, ilo-load ng CVR ang WASM module at idi-dispatch ang `Start`. Dapat lumabas ang sumusunod na mensahe sa log ng laro, o sa Unity Console kung sa Play Mode ginawa ang pagsubok.

```text
Hello, world!
```

## Mga susunod na babasahin [#what-to-read-next]

Saklaw ng [Pagsulat ng WASM Script](authoring.md) ang buong proseso, pati ang mga attribute para sa serialization at ang mga field ng descriptor. Nakalista sa [Mga Event](events.md) ang iba pang event na puwedeng pangasiwaan ng script (`Update`, `OnPlayerJoined`, mga trigger at iba pa). Sa [Mga Pahintulot at Pagkontrol sa Access](permissions.md), makikita kung bakit naglalabas ng exception ang ilang tawag at kung paano isaayos ang code upang gumana sa loob ng sandbox.

May sunod-sunod na hakbang sa [Mga halimbawa ng WASM](/wasm/examples/) hanggang sa makabuo ng kumpletong sistema ng karera, at tinatalakay sa [Bilis ng mga WASM script](performance.md) kung paano mapananatiling mabilis ang script habang nadaragdagan ang code nito.

## Mga problema sa unang paggamit ng WASM [#if-something-went-wrong]

Tinatalakay sa [Pag-aayos ng problema](troubleshooting.md) ang mga karaniwang problema sa unang pagsubok, kabilang ang pag-download na natitigil sa unang build, ang `error CS0103` sa type na tila naka-import na, ang `WasmAccessDeniedException`, at ang script na matagumpay na nako-compile ngunit walang ginagawa ni ipinapakitang error.
