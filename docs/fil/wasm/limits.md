---
title: Mga limitasyon
description: "Budget sa oras, memory, storage at bandwidth ng WASM script sa ChilloutVR, epekto ng paglampas at mga tawag sa Unity na nililimitahan o tinatanggihan."
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "10ec856e43ee"
---

May ilang limitasyon ang pagpapatakbo ng bawat script. May budget sa oras para sa bawat tawag sa code, mga guard para sa mga tawag sa Unity na mas mapanganib, quota sa storage ng bawat world at budget sa network ng bawat content. Nakalista rito ang mga limitasyon, ang mga nangyayari kapag lumampas sa mga ito at ang mga paraan upang maiwasan iyon.

## Compute budget [#compute-budget]

May iisang budget sa oras na pinagsasaluhan ng lahat ng behaviour sa bawat naka-load na kopya ng content (ang world, bawat prop na na-spawn at bawat avatar). Kumukuha rito ng oras ang bawat tawag sa mga script, gaya ng isang `Update`, physics callback, event ng manlalaro o natanggap na mensahe. Ang kabuuang aktuwal na oras mula sa pagpasok sa code hanggang sa pagbabalik nito ang sinusukat, kasama ang oras na ginugugol sa mga tawag sa Unity at CVR.

| Setting | World | Prop o avatar |
| --- | --- | --- |
| Budget kapag puno | 10000 ms | 500 ms |
| Rate ng pagdagdag sa budget | 200 ms bawat segundo | 50 ms bawat segundo |
| Pinakamaikling oras na inilaan bawat tawag | 10 ms | 2 ms |
| Pinakamahabang oras na inilaan bawat tawag | 200 ms | 50 ms |

Bago ang bawat tawag, nadaragdagan ang natitirang budget ayon sa oras na lumipas mula sa nakaraang tawag, hanggang mapuno ito. Maaaring tumakbo ang tawag hanggang maubos ang natitirang budget, ngunit laging nasa pagitan ng nakasaad na minimum at maximum ang oras na inilaan dito. Pagkatapos, ibinabawas sa budget ang nagamit na oras. Sa praktika, maaaring gumamit ang script ng world ng humigit-kumulang 200 ms ng compute time bawat segundo ng aktuwal na oras (20 %), at ang script ng prop o avatar ng humigit-kumulang 50 ms (5 %). Kapag higit pa rito ang nakokonsumo, mauubos ang budget at minimum na oras na lamang ang ilalaan sa bawat susunod na tawag.

May pagbubukod sa unang frame. Hangga't hindi pa tumatakbo ang unang physics frame ng content, maaaring gamitin ng isang tawag ang buong natitirang budget nang walang maximum bawat tawag. Kaya maaaring umabot sa 10 s sa world o 0.5 s sa prop o avatar ang paggawa ng mga behaviour, pagpapanumbalik ng mga value ng field at unang hanay ng mga event.

### Epekto ng paglampas sa budget ng isang tawag [#what-a-call-that-runs-over-does]

Pinatitigil agad ng laro ang tawag at makikita sa log ang `TrapException`. Depende sa kung kailan ito nangyari ang kasunod na epekto.

| Kailan | Epekto |
| --- | --- |
| Habang ginagawa ang mga behaviour at ibinabalik ang mga naka-save na value ng field | Lumalabas sa log ang `WasmVM threw a trap exception:` kasama ang dahilan. Minamarkahang nag-crash ang mga script ng content at wala nang matatanggap na event ang alinmang behaviour sa content na iyon. |
| Sa anumang event pagkatapos nito | Lumalabas sa log ang `TrapException`. Patuloy na tumatawag ang laro sa content, ngunit hindi na nakababawi ang module na napahinto sa gitna ng pagpapatakbo ng code. Agad na mabibigo ang bawat susunod na tawag sa content na iyon at magkakaroon ulit ng `TrapException`, kaya wala nang tatakbo sa mga script nito hanggang i-load muli ang content. Mananatiling hindi kumpleto ang anumang ina-update ng naputol na tawag. |

Iba ang nangyayari sa unhandled na exception sa code. Sinasalo ito ng laro sa pagtatapos ng event, isinusulat sa log at nagpapatuloy sa pagpapatakbo (tingnan ang [Mga error ng compiler at pag-debug](errors-and-debugging.md#exceptions-in-your-script)). Para sadyang patigilin ang mga script ng content, tawagin ang `CVRUtils.CrashVM()` mula sa namespace na `CVR`. Lumalabas sa log ang `Purposely crashing the WasmVM.` at wala nang matatanggap na event ang alinmang behaviour sa content na iyon. Sa WASM build lamang umiiral ang `CVRUtils` at wala ito sa kopya ng API sa CCK na ginagamit ng Unity sa pag-compile ng mga script, kaya ilagay ang tawag sa loob ng `#if CVR_SCRIPTING_ENVIRONMENT`:

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### Rate ng physics [#physics-rate]

Hindi tumatakbo ang `FixedUpdate` sa karaniwang 50 step bawat segundo ng Unity. Itinatakda ng laro ang `Time.fixedDeltaTime` batay sa refresh rate ng headset sa VR at sa limitasyon ng frame rate sa desktop (144 kapag walang limitasyon), mula 30 hanggang 144 step bawat segundo. Unti-unti nitong ibinababa ang rate sa mga takdang antas kapag mas matagal ang bawat frame. Nagkakaiba ito sa bawat manlalaro at maaaring magbago habang tumatakbo ang laro, kaya basahin ang `Time.fixedDeltaTime` sa halip na umasa sa isang tiyak na value.

## Mga thread at memory [#threads-and-memory]

Iisang thread lamang ang ginagamit ng mga script. Walang worker thread at sa parehong thread nagpapatuloy ang `async` na code, kaya walang parallel na gawaing napapatakbo sa `await`.

Walang sariling limitasyon ang laro sa memory ng script. Hindi isinusuko ang memory na ini-allocate ng script habang naka-load ang content, kahit na na-release na ito ng garbage collector sa loob ng script. Kaya kapag nag-allocate ng malaking array nang isang beses, mananatiling nakalaan ang memory na iyon sa buong session.

## Mga guard [#guards]

Sinusuri ng laro ang mga argument ng ilang tawag sa Unity na maaaring makasama sa laro o sa ibang content. Kapag tinanggihan ang isang tawag, naglalabas ito ng exception sa script na may mensaheng nakalista sa ibaba (pinapangalanan itong `InvalidOperationException` sa log, at nasa [Mga exception sa script](errors-and-debugging.md#exceptions-in-your-script) ang paraan ng pagsalo rito). Kapag nilimitahan sa range ang isang value, binabago ito nang walang error. Sa world lamang magagamit ang karamihan sa mga tawag na ito.

| Mga tawag | Limitasyon | Mensahe kapag tinanggihan |
| --- | --- | --- |
| Paggawa ng mga texture at render texture | Hanggang 16384 pixel sa bawat gilid at 1 GiB bawat texture | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` o `RenderTexture size is too large: ...` |
| Paggawa ng mga texture gamit ang `createUninitialized: true` | Tinatanggihan | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | Mga ID lamang na ibinalik ng `Shader.PropertyToID` para sa pangalang nagsisimula sa `_CCK`, `_AudioTexture` o `_Udon` | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Pagtatakda ng `Physics.gravity` o `Physics2D.gravity` | Hanggang 1000 ang magnitude at kailangang finite ito | `Physics.gravity magnitude is capped at 1000.` (o `Physics2D`) |
| `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split`, mga cost ng NavMesh area at `NavMesh.avoidancePredictionTime` | Kailangang finite ang mga value. Nililimitahan ang shadow distance sa 0 hanggang 10000, ang mga split sa 0 hanggang 1 at ang prediction time sa 0 hanggang 60 | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`, `NavMesh.SetAreaCost` | Index ng layer o area na 0 hanggang 31 | `Layer index must be 0..31.` o `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | Mga setting lamang ng agent na ginawa ng mga script ng world | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | Laging inaalis sa mask ang mga layer 13 hanggang 15 | Wala, binabago ang value |
| `AudioClip.Create` | 1 hanggang 8 channel, 1000 hanggang 192000 Hz, hindi bababa sa isang sample, at hanggang 48,000,000 ang produkto ng bilang ng sample at channel | `AudioClip.Create: invalid length/channels/frequency.` o `AudioClip.Create: clip is too large to be created at runtime.` |

Dumadaan sa mixer ng laro para sa mga sound effect ng world ang mga audio source na idinaragdag ng script gamit ang `AddComponent`. Itinuturing namang audio ng world ang `AudioSource.PlayClipAtPoint` kapag tinawag ng script ng world, at audio ng prop sa ibang uri ng script.

Kapag na-unload ang world, ibinabalik ng laro ang mga global na setting na binago ng mga script ng world. Ibinabalik ang `Time.timeScale` sa 1, ang gravity sa `(0, -9.81, 0)`, at ang mga 2D layer collision mask at mga setting ng shadow sa mga default na value. Nire-reset ang mga global na shader property na sinulatan ng script, nire-release ang mga pansamantalang render texture na pinanatili nito at inaalis ang mga NavMesh data, link at setting ng agent na ginawa nito.

## Storage ng file [#file-storage]

Nasa [Storage ng file](file-storage.md) ang buong API.

| Limitasyon | Value |
| --- | --- |
| Quota | Ayon sa pinili ng manlalaro sa pahina ng mga pahintulot. 4 MB kung tinanggap ang default sa kahilingan at 0 kung hindi sumagot. Kasama sa bilang ng byte ng bawat naka-save na file ang data nito, karagdagang 129 byte at ang pangalan nito. Naglalabas ng exception kapag lumampas sa quota ang pagsulat at walang naisusulat na data. |
| Mga file | 1000 bawat world, kasama ang sariling index file ng laro. |
| Mga pangalan ng file | Hanggang 100 character na ASCII, maliban sa mga character na hindi pinapayagan ng Windows sa mga pangalan ng file. |
| Saklaw | Para lamang sa mga script ng world, kapag pinayagan ng manlalaro ang File Storage. Kailangan din ang Read User Files upang gumawa ng file sa kasalukuyang build ng laro. |

## Networking [#networking]

Ipinaliliwanag sa [Networking](networking.md) kung paano ginagamit ang mga limitasyong ito sa queue at batching. May sariling budget ang bawat naka-load na kopya ng content.

| Limitasyon | Value | Epekto ng paglampas sa limitasyon |
| --- | --- | --- |
| Laki ng mensahe | 8113 byte ng payload | Itinatapon ang mensahe sa pagtawag sa `SendMessage`, nang walang error |
| Tuloy-tuloy na rate | 8 KB bawat segundo | Naghihintay sa queue ang mga mensahe |
| Burst | 32 KB | Naghihintay ang mga mensahe hanggang madagdagan ang natitirang budget |
| Queue | 256 KB | Itinatapon ang mga bagong mensahe nang walang error |

## Dagdag na gawain sa unang pag-build at pag-load [#startup-cost]

Sa unang CCK build sa isang computer, dina-download ang .NET SDK, WASI SDK at CCK WASM module sa folder ng mga build tool ng CVR. Ginagamit muli ang mga ito sa mga susunod na build. Ganito rin ang ginagawa ng laro. Sa unang pag-load ng content, kino-compile nito ang module at inilalagay sa cache ang resulta. Ginagamit ang cache sa mga susunod na pag-load kaya mas mabilis ang mga ito.

## Mga paraan upang hindi lumampas sa mga limitasyon [#staying-inside-the-limits]

| Dapat iwasan | Dahilan at maaaring gawin |
| --- | --- |
| Mahabang loop sa loob ng iisang event | Sa mga prop at avatar, hanggang 50 ms lamang ang budget bawat tawag at 2 ms kapag ubos na ang budget. Hatiin ang gawain sa ilang frame. |
| Pag-allocate ng malalaking array sa bawat frame | Lumalaki ang memory na ginagamit at hindi na ito isinusuko. Mag-allocate nang isang beses at gamitin muli ang array. |
| Maraming tawag sa Unity o CVR sa bawat frame ng bawat behaviour | May dagdag na gastos sa bawat paglipat ng pagpapatakbo sa laro. I-cache ang mga value at pagsama-samahin sa mga batch ang mga operasyon (tingnan ang [Bilis ng mga WASM script](performance.md)). |
| Pag-poll sa lahat ng manlalaro sa bawat frame | Magpanatili ng sariling listahan gamit ang `OnPlayerJoined` at `OnPlayerLeft`. |
| Pagpapadala ng state sa bawat frame | Magpadala kapag nagbago ang state at panatilihing maliit ang mga mensaheng madalas ipadala. |

## Mga kaugnay na pahina [#related]

Tinalakay sa [Bilis ng mga WASM script](performance.md) kung paano hindi lalampas sa compute budget, nakalista sa [Lifecycle ng runtime](runtime-lifecycle.md) ang mga tawag na gumagamit nito, at ipinapakita sa [Mga error ng compiler at pag-debug](errors-and-debugging.md) ang mga linyang lumalabas sa log kapag lumampas sa mga limitasyong ito.
