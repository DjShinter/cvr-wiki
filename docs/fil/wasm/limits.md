---
title: Mga Limitasyon
description: Gaano karaming oras, memory, storage at bandwidth ang nakukuha ng WASM script sa CVR, aling mga tawag sa Unity ang nililimitahan sa isang range, at aling mga feature ng WASM ang naka-disable.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

May budget sa millisecond ang bawat tawag sa script, at galing ito sa compute bucket ng VM nito. Nakakakuha ang world ng 10 hanggang 200 ms bawat tawag mula sa 10 s na bucket. Sa prop at avatar, 2 hanggang 50 ms iyon mula sa 0.5 s na bucket. Nagkakaroon ng trap kapag lumampas sa budget ang tawag. Nililimitahan din ng mga guard class ang mga tawag sa Unity na mas delikado. Ang default na storage ng file ay 4 MB bawat world, at hanggang 8 KB/s bawat VM ang networking.

## Compute budget

Mula ito sa `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). Ginagamit ng kopya ng class sa CCK ang mga pangalan ng lokal na variable sa ibaba.

May compute bucket ang bawat `WasmVM` na sinusukat sa millisecond. Bago ang bawat tawag, nadaragdagan ang laman ng bucket ayon sa aktuwal na oras na lumipas mula sa huling tawag, hanggang sa kapasidad nito. Ang laman ng bucket ang batayan ng budget sa tawag, na nililimitahan sa range mula sa minimum hanggang sa maximum. Pagbalik mula sa tawag, ibinabawas sa bucket ang oras na aktuwal na nagamit.

| Setting | VM ng world | VM ng prop o avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms bawat segundo | 50 ms bawat segundo |
| `minEpochTime` (minimum bawat tawag) | 10 ms | 2 ms |
| `maxEpochTime` (maximum bawat tawag) | 200 ms | 50 ms |

Sa praktika, puwedeng gumamit ang world script ng average na 200 ms na compute time bawat segundo ng aktuwal na oras (20 %). Sa prop o avatar script, 50 ms bawat segundo iyon (5 %). Kung mas marami ang nagamit mo, mauubos ang laman ng bucket at minimum na budget na lang ang makukuha ng mga susunod na tawag. Pagkatapos ng unang frame, laging nasa pagitan ng minimum at maximum ang budget ng isang tawag, kahit walang laman ang bucket.

Iba ang unang frame. Hangga't hindi pa tapos ang unang pag-dispatch ng `PostFixedUpdate`, magagamit ang buong laman ng bucket nang walang limitasyon sa range. Puno ang bucket ng bagong VM, kaya puwedeng gumamit ang setup (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) at ang mga event sa unang frame ng hanggang 10 s sa world o 0.5 s sa prop o avatar. Aktuwal na oras ang sinusukat mula sa pagpasok sa guest hanggang sa pagbalik, kaya kasama sa budget ang oras sa loob ng mga host binding.

Ang `WasmEpochTimer` thread sa `WasmManager` ang nagpapatupad ng limitasyon. Hinihintay nitong maubos ang budget bago tawagin ang `Engine.IncrementEpoch()`. 1 epoch ang deadline ng store, kaya magkakaroon ng trap sa guest sa susunod nitong epoch check.

### Ano ang nangyayari kapag may trap

Depende ito sa kung kailan nangyari ang trap. Habang nagse-set up (`CreateInstance` o `DeserializeInstance`), sinasalo ng VM ang `TrapException`, nila-log ito at sine-set ang `IsCrashed = true`. Wala nang matatanggap na event ang nag-crash na VM.

Habang nagdi-dispatch ng event (`Update`, physics, mga event sa laro at mga event ng script), hindi sinasalo ng `WasmVM` ang trap sa build na ito ng laro. Napupunta ang exception sa log ng Unity at patuloy na nakakatanggap ang VM ng mga susunod na event. Kung lumalampas sa budget ang script sa bawat frame, magkakaroon din ito ng trap sa bawat frame.

Kung gusto mong ihinto ang VM, gamitin ang `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`) para markahan itong nag-crash.

### Nag-iiba ang rate ng FixedUpdate

Sa CVR, sumusunod ang `Time.fixedDeltaTime` sa refresh rate ng display ng user, kaya puwedeng magkaiba ito sa bawat client. Basahin ang `Time.fixedDeltaTime` dahil puwedeng iba ito sa default ng Unity na `0.02`.

## Mga feature flag ng WASM

Sine-set ang mga ito sa `WasmManager.Awake()`.

| Feature | Setting |
| --- | --- |
| Epoch interruption | Naka-enable |
| Mga reference type | Naka-enable |
| Multi-value | Naka-enable |
| Bulk memory | Naka-enable |
| Debug info | Naka-enable |
| SIMD | Naka-enable |
| Mga exception ng WASM | Naka-enable (`WithWasmExceptions(true)` sa config ng `CVR.Wasmtime`) |
| Mga thread | Hindi naka-enable |

## Memory

Walang naka-configure na limitasyon sa memory o limiter sa store, kaya ang mga default ng Wasmtime ang nasusunod. Kung patuloy na lumalaki ang memory dahil sa `memory.grow`, ang mga limitasyon lang ng Wasmtime at ng host process ang pipigil dito.

## Mga guard

Dumadaan ang ilang miyembro ng Unity sa mga guard class sa namespace na `WasmScripting` sa pamamagitan ng mga awtomatikong ginawang binding. May mga kopya ng mga class na ito sa CCK. Kapag lumabag sa limitasyon, magto-throw ng `InvalidOperationException`, na makikita ng script mo bilang ordinaryong exception.

| Guard | Ipinapatupad na limitasyon |
| --- | --- |
| `WasmTextureGuards` | Hanggang 16384 ang sukat sa bawat axis at hanggang 1 GiB bawat texture o render texture. Bawal gumawa ng texture nang walang initialization (`createUninitialized: true`). Sinusubaybayan ang mga resulta ng `RenderTexture.GetTemporary` at nire-release kapag na-unload ang world. |
| `WasmShaderGuards` | Tumatanggap lang ang `Shader.SetGlobal*` ng mga property ID mula sa `Shader.PropertyToID` para sa mga pangalang nagsisimula sa `_CCK`, `_AudioTexture` o `_Udon`. Nire-reset ang mga global na sinulatan kapag na-unload ang world. |
| `WasmGlobalStateGuards` | Hanggang 1000 ang magnitude ng `Physics.gravity` at `Physics2D.gravity`. Nasa 0 hanggang 10000 ang range ng shadow distance at nasa 0 hanggang 1 ang range ng cascade splits. Kailangang finite ang mga value. Sinusubaybayan ang NavMesh data, mga link at mga setting ng agent na ginagawa ng mga script. |
| `WasmEngineGuards` | Laging inaalis ng `Light.cullingMask` ang mga layer 13 hanggang 15 (mask na `57344`). Kailangan ng `AudioClip.Create` ng 1 hanggang 8 channel at 1000 hanggang 192000 Hz, at hanggang 48,000,000 lang ang produkto ng bilang ng sample at bilang ng channel. Dinadaan ng `AddComponent<AudioSource>` ang source sa SFX mixer group ng world. Inaalis ng `Destroy` ang object sa cleanup list ng content. |
| `WasmInputGate` | Nagbabalik ng mga default na value ang `Input.GetKey`, `GetAxis`, `GetMouseButton` at iba pang kaugnay na tawag habang naka-set ang `WasmInputGate.BlockInput`. |

Kapag na-unload ang world, tinatawag ng `WorldManager` ang `WasmGlobalStateGuards.RestoreAll()`. Nire-reset nito ang `Time.timeScale` sa 1 at ang gravity sa `(0, -9.81, 0)`. Ibinabalik din nito ang mga 2D layer collision mask at ang mga setting ng shadow, at inaalis ang anumang NavMesh data, link at setting ng agent na ginawa ng script.

Para lang sa world ang karamihan sa mga miyembrong may guard. Nasa [Arkitektura ng WASM](architecture.md#what-only-the-world-linker-has) ang listahan.

## Storage ng file

Nasa [Storage ng File](file-storage.md) ang buong API. Ito ang mga limitasyon.

| Limitasyon | Value |
| --- | --- |
| Default na quota | `4194304` byte (4 MB) bawat world (`WorldPermissions.FileStorageStorageLimit`). Puwedeng baguhin ng user ang quota sa page ng mga pahintulot ng world. |
| Pahintulot | Kailangan ang pahintulot ng world na `FileStorageApiAllowed`, at nasa world linker lang ang API. Kailangan mo rin ng `FileStorageReadRawFiles` para gumawa ng file sa kasalukuyang build ng laro. |
| Pangalan at bilang ng file | 100 ang `MaxFileNameCharacterLimit` at 1000 file ang `MaxFileLimit` (`FileStorageManager`). Inaalis ang mga character mula sa `Path.GetInvalidFileNameChars()` bago suriin ang haba ng pangalan. |

## Networking

Galing sa `WasmNetworkManager` ang mga constant na ito. Nasa [Networking](networking.md) kung paano ginagamit ang mga ito sa queue at batching.

| Constant | Value | Kahulugan |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Rate ng tuloy-tuloy na pagpapadala bawat VM. Sa rate na ito rin nababawasan ang counter ng mga naipadalang byte. |
| `MaxBytesSendSpike` | 32768 | Pinaghihintay ang batch habang lalampas sa value na ito ang counter kung ipapadala ito. |
| `MaxBytesQueued` | 262144 | Dina-drop ang mga mensahe kung lalampas sa value na ito ang queue ng VM. |
| `MaxBatchBytes` | 8128 | Pinakamalaking batch. Kailangang magkasya ang isang mensahe kasama ang 15 byte ng mga header, kaya dina-drop ang payload na higit sa 8113 byte. |

## Gastos sa unang pag-build at pag-load

Sa unang CCK build sa isang computer, dina-download ang .NET SDK, WASI SDK at CCK WASM module sa folder ng mga build tool ng CVR. Ginagamit ulit ang mga ito sa mga susunod na build. Ganoon din sa client. Sa unang pag-load, kino-compile nito ang module at nagsusulat ng naka-serialize na kopya sa cache. Sa mga susunod na pag-load, mas mabilis na dahil dini-deserialize na lang ang kopyang iyon.

## Mga dapat iwasan

| Iwasan | Bakit at ano ang puwede mong gawin |
| --- | --- |
| Mahahabang loop sa iisang event | Sa prop at avatar, hanggang 50 ms lang ang puwedeng makuha ng bawat tawag. 2 ms lang ang makukuha mo kapag ubos ang laman ng bucket. |
| Pag-allocate ng malalaking array bawat frame | Lumalaki ang guest memory at hindi na lumiliit. |
| Maraming tawag sa host bawat frame sa bawat behaviour | Bawat tawag ay paglipat sa host. I-cache ang mga value at pagsama-samahin ang trabaho sa mga batch. |
| Pag-poll sa bawat manlalaro kada frame | Magpanatili ng sarili mong listahan gamit ang `OnPlayerJoined` at `OnPlayerLeft`. |

## Source

| Type | Saklaw |
| --- | --- |
| `WasmVM` | Compute bucket at pag-handle ng trap. |
| `WasmManager` | Mga feature flag at thread ng epoch timer. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Mga guard. |
| `WasmNetworkManager` | Mga constant ng networking. |
| `FileStorageManager` | Mga limitasyon sa bilang at pangalan ng file. |

## Kaugnay na mga page

Nasa [Arkitektura ng WASM](architecture.md) kung saan makikita ang timer at mga linker. Nasa [Lifecycle ng Runtime](runtime-lifecycle.md) ang mga tawag na gumagamit ng budget mula sa bucket, at nasa [Performance](performance.md) kung paano manatili sa loob ng budget.
