---
title: Mga limitasyon
description: Mga limitasyon sa oras, memory, storage at bandwidth ng mga WASM script sa CVR, pati ang mga tawag sa Unity na may takdang saklaw at mga feature ng WASM na naka-disable.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Bawat tawag sa script ay may budget na sinusukat sa millisecond at kinukuha sa compute bucket ng VM. Sa world, 10 hanggang 200 ms ang budget bawat tawag mula sa bucket na may kapasidad na 10 s, samantalang sa prop at avatar, 2 hanggang 50 ms ang budget mula sa bucket na may kapasidad na 0.5 s. Kapag lumampas sa budget ang tawag, nagkakaroon ng trap. Naglalagay rin ang mga guard class ng limitasyon sa mga tawag sa Unity na may mas malaking panganib. Bawat world ay may default na quota sa storage ng file na 4 MB, at hanggang 8 KB/s bawat VM ang pagpapadala sa network.

## Compute budget [#compute-budget]

Nasa `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`) ang mekanismo ng compute budget. Ang mga pangalan ng lokal na variable sa talahanayan ay mula sa bersiyon ng class sa CCK.

May compute bucket ang bawat `WasmVM`, at sa millisecond sinusukat ang laman nito. Bago ang bawat tawag, nadaragdagan ang laman ng bucket ayon sa aktuwal na oras na lumipas mula sa nakaraang tawag, hanggang mapuno ang bucket. Mula sa laman ng bucket kinukuha ang budget ng tawag, na nililimitahan sa pagitan ng minimum at maximum. Pagbalik ng tawag, ibinabawas sa bucket ang oras na nagamit nito.

| Setting | VM ng world | VM ng prop o avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms bawat segundo | 50 ms bawat segundo |
| `minEpochTime` (minimum bawat tawag) | 10 ms | 2 ms |
| `maxEpochTime` (maximum bawat tawag) | 200 ms | 50 ms |

Sa karaniwang takbo, maaaring gumamit ang script ng world ng average na 200 ms ng compute time sa bawat segundo ng aktuwal na oras (20 %), samantalang 50 ms bawat segundo (5 %) ang para sa script ng prop o avatar. Kapag lumampas sa average na ito ang paggamit, mauubos ang laman ng bucket at minimum na budget na lamang ang maibibigay sa mga susunod na tawag. Pagkatapos ng unang frame, laging nasa pagitan ng minimum at maximum ang budget ng bawat tawag, kahit ubos na ang laman ng bucket.

May pagbubukod sa unang frame. Hanggang matapos ang unang pag-dispatch ng `PostFixedUpdate`, buong laman ng bucket ang budget at hindi pa inilalapat ang minimum at maximum bawat tawag. Nagsisimula ang bagong VM na puno ang bucket, kaya maaaring gumamit ang setup (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) at ang mga event sa unang frame ng hanggang 10 s sa world o 0.5 s sa prop o avatar. Aktuwal na oras mula sa pagpasok sa guest hanggang sa pagbalik mula rito ang sinusukat, kaya kasama sa budget ang oras na ginugugol sa mga host binding.

Ipinapatupad ng thread na `WasmEpochTimer` sa `WasmManager` ang limitasyon. Kapag lumipas na ang oras na inilaan sa tawag, tinatawag ng thread ang `Engine.IncrementEpoch()`. Dahil 1 epoch ang deadline ng store, nagkakaroon ng trap sa susunod na pagsusuri ng guest sa epoch.

### Epekto ng trap [#what-a-trap-does]

Depende sa kung kailan nangyari ang trap ang epekto nito sa VM. Kapag nangyari ito habang nagse-set up (`CreateInstance` o `DeserializeInstance`), sinasalo ng VM ang `TrapException`, isinusulat ito sa log at itinatakda ang `IsCrashed = true`. Mula roon, wala nang natatanggap na event ang nag-crash na VM.

Sa kasalukuyang build ng laro, hindi sinasalo ng `WasmVM` ang trap na nangyayari sa pag-dispatch ng event (`Update`, physics, mga event sa laro at mga event ng script). Napupunta sa log ng Unity ang exception, pero patuloy na tumatanggap ang VM ng mga susunod na event. Kung lumalampas sa budget ang script sa bawat frame, nauulit din ang trap sa bawat frame.

Para sadyang pahintuin ang VM, tawagin ang `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`) upang markahan ang VM bilang nag-crash.

### Rate ng FixedUpdate sa bawat client [#variable-fixedupdate-rate]

Sa CVR, nakabatay ang `Time.fixedDeltaTime` sa refresh rate ng display ng user, kaya maaaring magkakaiba ang value sa mga client. Basahin ang `Time.fixedDeltaTime` dahil maaaring hindi ito katumbas ng default ng Unity na `0.02`.

## Mga feature flag ng WASM [#wasm-feature-flags]

Itinatakda ang mga flag na ito sa `WasmManager.Awake()`.

| Feature | Katayuan |
| --- | --- |
| Epoch interruption | Naka-enable |
| Mga reference type | Naka-enable |
| Multi-value | Naka-enable |
| Bulk memory | Naka-enable |
| Impormasyon para sa pag-debug | Naka-enable |
| SIMD | Naka-enable |
| Mga exception ng WASM | Naka-enable (`WithWasmExceptions(true)` sa config ng `CVR.Wasmtime`) |
| Mga thread | Hindi naka-enable |

## Memory [#memory]

Walang nakatakdang limitasyon sa memory o limiter sa store, kaya sinusunod ang mga default ng Wasmtime. Kung tuloy-tuloy na pinalalaki ng `memory.grow` ang memory, ang mga limitasyon lamang ng Wasmtime at ng host process ang pumipigil sa paglaki nito.

## Mga guard [#guards]

Para sa ilang member ng Unity, idinadaan ng mga awtomatikong binuong binding ang tawag sa mga guard class sa namespace na `WasmScripting`, na may mga kopya rin sa CCK. Kapag lumabag sa limitasyon ang tawag, naglalabas ang guard ng `InvalidOperationException` na natatanggap ng script gaya ng karaniwang exception.

| Guard | Ipinapatupad na limitasyon |
| --- | --- |
| `WasmTextureGuards` | Hanggang 16384 ang sukat sa bawat axis at hanggang 1 GiB ang laki ng bawat texture o render texture. Tinatanggihan ang paggawa ng texture nang walang initialization (`createUninitialized: true`). Sinusubaybayan ang mga resultang ibinabalik ng `RenderTexture.GetTemporary` upang ma-release ang mga ito kapag na-unload ang world. |
| `WasmShaderGuards` | Tumatanggap lamang ang `Shader.SetGlobal*` ng mga property ID na mula sa `Shader.PropertyToID` at nakabatay sa mga pangalang nagsisimula sa `_CCK`, `_AudioTexture` o `_Udon`. Kapag na-unload ang world, nire-reset ang mga global na binago. |
| `WasmGlobalStateGuards` | Hanggang 1000 ang magnitude ng `Physics.gravity` at `Physics2D.gravity`, at nililimitahan ang shadow distance sa 0 hanggang 10000 at ang mga cascade split sa 0 hanggang 1. Kailangang finite ang mga value. Sinusubaybayan din ang NavMesh data, mga link at mga setting ng agent na nililikha ng mga script. |
| `WasmEngineGuards` | Laging inaalis ang mga layer 13 hanggang 15 sa `Light.cullingMask` (mask na `57344`). Tumatanggap ang `AudioClip.Create` ng 1 hanggang 8 channel at 1000 hanggang 192000 Hz. Kapag minultiply ang bilang ng sample sa bilang ng channel, hindi dapat lumampas sa 48,000,000 ang resulta. Iniuugnay ng `AddComponent<AudioSource>` ang source sa SFX mixer group ng world, habang inaalis ng `Destroy` ang object sa listahan ng lilinisin para sa content. |
| `WasmInputGate` | Mga default na value ang ibinabalik ng `Input.GetKey`, `GetAxis`, `GetMouseButton` at mga kaugnay na tawag habang nakatakda ang `WasmInputGate.BlockInput`. |

Sa pag-unload ng world, tinatawag ng `WorldManager` ang `WasmGlobalStateGuards.RestoreAll()` upang i-reset ang `Time.timeScale` sa 1 at ang gravity sa `(0, -9.81, 0)`. Ibinabalik din ng tawag ang mga 2D layer collision mask at mga setting ng shadow, at inaalis ang anumang NavMesh data, link at setting ng agent na nilikha ng script.

Sa world lamang magagamit ang karamihan sa mga member na may guard. Nakalista ang mga ito sa [Arkitektura ng WASM](architecture.md#what-only-the-world-linker-has).

## Storage ng file [#file-storage]

Nakalista ang buong API sa [Storage ng file](file-storage.md). Ito ang mga limitasyon sa paggamit nito.

| Limitasyon | Value |
| --- | --- |
| Default na quota | `4194304` byte (4 MB) bawat world (`WorldPermissions.FileStorageStorageLimit`), na maaaring baguhin ng user sa pahina ng mga pahintulot sa world. |
| Pahintulot | Kailangang may pahintulot na `FileStorageApiAllowed` para magamit ang API, na nasa world linker lamang. Sa kasalukuyang build ng laro, kailangan din ang `FileStorageReadRawFiles` para makagawa ng file. |
| Pangalan at bilang ng mga file | Hanggang 100 character bawat pangalan ang `MaxFileNameCharacterLimit` at hanggang 1000 file ang `MaxFileLimit` (`FileStorageManager`). Bago sukatin ang haba ng pangalan, inaalis ang mga character na ibinabalik ng `Path.GetInvalidFileNameChars()`. |

## Networking [#networking]

Itinatakda sa `WasmNetworkManager` ang mga constant na ito. Tingnan ang [Networking](networking.md) para sa paggamit ng mga ito sa queue at batching.

| Constant | Value | Kahulugan |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Rate ng tuloy-tuloy na pagpapadala na pinapayagan sa bawat VM. Sa rate ding ito binabawasan ang counter ng naipadalang byte. |
| `MaxBytesSendSpike` | 32768 | Ipinagpapaliban ang pagpapadala ng batch hangga't lalampas sa limitasyong ito ang counter kapag ipinadala ang batch. |
| `MaxBytesQueued` | 262144 | Itinatapon ang mga mensaheng magpapalampas sa queue ng VM sa limitasyong ito. |
| `MaxBatchBytes` | 8128 | Pinakamalaking pinapayagang batch. Kailangang magkasya rito ang isang mensahe kasama ang 15 byte para sa mga header, kaya itinatapon ang mensaheng may payload na higit sa 8113 byte. |

## Dagdag na gawain sa unang pag-build at pag-load [#startup-cost]

Sa unang CCK build sa isang computer, dina-download ang .NET SDK, WASI SDK at CCK WASM module sa folder ng mga build tool ng CVR upang magamit muli sa mga susunod na build. Sa unang pag-load naman, kino-compile ng client ang module at isinusulat sa cache ang naka-serialize na kopya nito. Mas mabilis ang mga susunod na pag-load dahil dini-deserialize na lamang ng client ang kopyang iyon.

## Mga dapat iwasan [#things-to-avoid]

| Dapat iwasan | Dahilan at maaaring gawin |
| --- | --- |
| Mahabang loop sa loob ng iisang event | Sa prop at avatar, 50 ms ang pinakamataas na budget bawat tawag at 2 ms lamang kapag ubos na ang laman ng bucket. |
| Pag-allocate ng malalaking array sa bawat frame | Lumalaki ang guest memory sa mga allocation na ito at hindi na lumiliit. |
| Maraming tawag sa host sa bawat frame ng bawat behaviour | Sa bawat tawag, lumilipat sa host ang pagpapatakbo mula sa guest. I-cache ang mga value at pagsama-samahin sa mga batch ang mga operasyon. |
| Pag-poll sa lahat ng manlalaro sa bawat frame | Gumamit ng `OnPlayerJoined` at `OnPlayerLeft` upang magpanatili ng sariling listahan ng mga manlalaro ang script. |

## Pinagmulan [#source]

| Uri | Saklaw |
| --- | --- |
| `WasmVM` | Compute bucket at paghawak sa mga trap. |
| `WasmManager` | Mga feature flag at thread ng epoch timer. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Mga guard. |
| `WasmNetworkManager` | Mga constant para sa networking. |
| `FileStorageManager` | Mga limitasyon sa dami ng file at haba ng pangalan. |

## Mga kaugnay na pahina [#related]

Ipinapakita sa [Arkitektura ng WASM](architecture.md) kung saan nakalagay ang timer at mga linker. Nakalista sa [Lifecycle ng runtime](runtime-lifecycle.md) ang mga tawag na kumukuha ng budget mula sa bucket, at tinalakay sa [Performance](performance.md) kung paano maiiwasang lumampas sa budget.
