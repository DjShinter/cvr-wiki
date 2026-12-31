---
title: Bilis ng mga WASM script
description: "Pagpapabilis ng WASM script sa ChilloutVR: gastos ng tawag sa laro, caching at batching, pag-iwas sa allocation bawat frame at paraan ng pagsukat."
tags: [wasm, performance]
sourceHash: "adf1ab8b0383"
---

Mabilis tumakbo ang purong C# sa loob ng script. Ang bawat tawag mula sa script papunta sa Unity o CVR ang umuubos ng oras. Kaya nakatuon ang mga payo sa pahinang ito sa tatlong gawain: i-cache ang nakuhang data, gumamit ng mga tawag na sabay-sabay na nagpoproseso ng data, at iwasan ang allocation sa code na tumatakbo sa bawat frame. Lahat ng ito ay ibinabawas sa budget sa oras na nakasaad sa [Mga limitasyon](limits.md#compute-budget).

## Gastos ng mga tawag sa laro [#what-a-call-into-the-game-costs]

Tumatakbo ang script sa sarili nitong sandbox. Sa bawat paggamit ng member ng Unity o CVR, kabilang ang pagbasa ng property gaya ng `transform.position`, lumalabas ang tawag sa sandbox. Kinokopya palabas ang mga argument, sinusuri ng laro kung pinapayagang gamitin ng script ang object, isinasagawa ang mismong tawag sa Unity at kinokopya pabalik ang resulta. Ang pagkalkula gamit ang `Vector3`, `Quaternion` at `Mathf`, pagproseso ng mga string at collection, at paggamit ng LINQ sa sariling data ng script ay pawang nagaganap sa loob ng script.

Hanggang 50 ms bawat tawag at humigit-kumulang 50 ms bawat segundo ang budget ng script ng prop o avatar. Para sa world, hanggang 200 ms bawat tawag at humigit-kumulang 200 ms bawat segundo. Kung mas mabilis maubos ng script ang budget, lilimitahan ito sa 2 ms bawat tawag (o 10 ms sa world) hanggang mapunan muli ang budget.

## Pag-cache ng nakuhang data [#cache-what-you-fetched]

Kung muling binabasa ang isang property mula sa laro sa bawat paggamit, nauulit din ang gastos ng pagtawag sa laro. Basahin ito nang isang beses sa isang lokal na variable at gamitin muli ang value.

### Paulit-ulit na pagkuha ng reference [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Muling paggamit ng reference [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

Panatilihin ang naka-cache na data sa pinakamalawak na saklaw na angkop sa gamit nito.

| Saklaw | Data na ika-cache |
|-------|---------------|
| Isang beses sa `Start` | Mga component na ginagamit ng script (`Rigidbody`, `Animator`, `TextMeshProUGUI`), ang `transform` ng sarili nitong object, at mga value na hindi nagbabago. |
| Isang beses kada event | Data na paulit-ulit na kailangan ng handler ng event na iyon, gaya ng `gameObject` ng collider o avatar ng manlalaro. |
| Hindi sa bawat frame | Mga lookup gamit ang `GameObject.Find` at `GetComponent`. Gawin ang mga ito nang isang beses at itabi ang resulta. |

Posibleng ma-destroy ang mga naka-cache na object ng Unity. Suriin ang mga ito gamit ang `== null` (o `IsDestroyed()`) bago gamitin, at kunin muli ang mga reference na maaaring magbago, gaya ng `Camera.main` kapag lumilipat ang manlalaro sa desktop o VR.

## Sabay-sabay na pagproseso ng data sa iisang tawag [#use-calls-that-do-more-at-once]

Mas maliit ang gastos ng isang tawag na naglalaman ng lahat ng data kaysa sa ilang magkakahiwalay na tawag sa laro.

| Iwasan | Gamitin |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`, `a.position.y`, `a.position.z` | Basahin nang isang beses ang `a.position` sa isang lokal na `Vector3`. |
| Pagbabago ng `mesh.vertices[i]` sa loop (kinokopya ang buong array sa bawat pagbasa ng `mesh.vertices`) | Magpanatili ng sariling `Vector3[]` o `List<Vector3>`, baguhin ito sa script at ipasa nang isang beses sa `mesh.SetVertices(...)`. |
| `renderer.material.SetFloat(...)` sa maraming renderer (gumagawa ng kopya ng material ang bawat `.material`) | Magpanatili ng `MaterialPropertyBlock`, itakda ang mga value nito at ilapat gamit ang `renderer.SetPropertyBlock(block)`. |

## Pagproseso ng data sa loob ng script [#push-the-work-into-your-script]

Sa loob lamang ng script nagaganap ang pagkalkula, pagproseso ng mga string, pag-sort, pag-parse at paggamit ng LINQ sa sariling mga collection nito. Basahin nang isang beses ang mga kailangang value, iproseso ang mga ito at isulat pabalik ang resulta nang isang beses.

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

Ihambing ito sa bersiyong tumatawag muli sa laro para sa bawat bahagi.

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Pag-iwas sa allocation sa bawat frame [#keep-allocations-out-of-per-frame-code]

May allocation sa bawat `new T[]`, concatenation o interpolation ng string at `.ToArray()` ng LINQ. Tumatakbo ang garbage collector sa loob ng script sa iisang thread din, kaya maaaring lumampas sa limitasyon sa oras ang isang tawag kapag malaki ang saklaw ng garbage collection. Hindi ibinabalik ang nadagdag na memory ng script habang naka-load ang content.

| Code sa `Update` o `FixedUpdate` | Gastos |
|------|------|
| `$"{a} / {b}"` | Nag-a-allocate ng string. I-update ang text nang ilang beses bawat segundo sa halip na sa bawat frame (tingnan ang [04: Sistema ng karerang may mga lap](examples/04-racing-system.md)). |
| `list.ToArray()`, `list.ToList()` | Nag-a-allocate ng bagong collection. |
| `new` para sa isang class | May allocation. Gumamit ng struct para sa panandaliang mga value kung maaari. |
| Mga lambda na kumukuha ng mga lokal na variable (`() => localVar`) | Nag-a-allocate ng closure sa bawat pagkakataon. |

Kung kailangan ng pansamantalang storage sa bawat frame, mag-allocate ng buffer nang isang beses at panatilihin ito sa behaviour. Bahagi ito ng state sa runtime, kaya hindi kailangan ang `[WasmSerialized]`.

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Mga event na tumatakbo sa bawat frame [#what-runs-every-frame-anyway]

Habang may kahit isang naka-enable na behaviour ang content, tumatawag ang laro rito sa bawat frame para sa `Update`, `PostUpdate`, `LateUpdate` at `PostLateUpdate`, at sa bawat physics step para sa `FixedUpdate` at `PostFixedUpdate`. Dumadaan ang bawat tawag sa lahat ng naka-enable na behaviour sa content, naka-define man o wala ang ganoong method. Maliit ang gastos sa bawat behaviour, pero lumalaki ito kapag daan-daan na ang mga behaviour. I-disable ang mga behaviour (o ang mga object ng mga ito) na walang kailangang gawin, at ilagay ang logic na tumatakbo sa bawat frame sa ilang behaviour lamang.

Tumatakbo lamang ang ibang event para sa mga behaviour kung saan naka-define ang mga iyon. Kabilang dito ang mga collision at trigger (ang mga variant na Stay ay tumatakbo sa bawat physics step habang may nakadikit), `OnWillRenderObject` at `OnRenderObject` para sa bawat camera na nagre-render ng object, at mga event ng manlalaro at prop. Kahit walang laman ang naiwang `OnTriggerStay` o `OnCollisionStay`, tinatawag pa rin ito sa bawat physics step, kaya alisin ang mga event method na hindi ginagamit.

## Pagkuha ng sample sa angkop na phase [#sample-at-the-right-phase]

| Phase | Gamit |
|-------|---------|
| `PostLateUpdate` | Pagkuha ng pinal na pose ng manlalaro pagkatapos ng avatar IK at network IK. Sa `Update` at `LateUpdate`, nakukuha ang pose bago tumakbo ang mga iyon. |
| `FixedUpdate` | Mga operasyong may kinalaman sa physics. Umaayon ang rate ng physics sa refresh rate ng bawat manlalaro (30 hanggang 144 step bawat segundo), kaya gamitin ang `Time.fixedDeltaTime` sa halip na ipagpalagay na 50 Hz ang rate. |
| `Update` | Mga visual, input at iba pang operasyong walang kinalaman sa physics. |

Bilang halimbawa, ang 20 simpleng `Update` behaviour na tumatakbo sa 60 Hz at tumatawag sa laro nang tigdalawang beses ay gumagawa ng 2400 tawag bawat segundo, na hindi problema. Kung 200 ang `Update` behaviour at tig-20 ang tawag, aabot sa 240 000 tawag bawat segundo at masusukat na ang epekto nito.

## Pagsukat ng bilis [#measuring]

Walang profiler para sa mga script, kaya gumamit ng mga timer sa pagsukat. Ang pagbasa ng `Time.realtimeSinceStartup` sa simula at dulo ng isang block ng code ay nangangailangan ng isang tawag bawat pagbasa, na napakaliit na gastos kumpara sa sinusukat nito. Gumagana rin ang `System.Diagnostics.Stopwatch` sa loob ng script at walang kailangang tawag sa Unity. Limitahan ang paggamit ng `Debug.Log` habang nagsusukat, dahil may tawag din sa bawat linya ng log at kailangang isulat iyon ng laro sa `Player.log`.

Magsukat sa loob ng laro gamit ang Build & Test, habang naka-off ang Enable Debugging sa `CCKWasmProjectDescriptor`. Palaging gumagawa ng Debug module ang CCK test mode sa Unity, gayundin kapag naka-on ang Enable Debugging. Walang optimization ang Debug module at may dagdag itong pagtatala sa bawat statement para sa mga ulat ng error, kaya mas mabagal itong tumakbo kaysa sa module na ina-upload.

## Halimbawa [#worked-example]

Mula mismo sa gabay ng CVR team ang sumusunod na paraan.

```csharp
private void OnWillRenderObject()
{
    // 2 calls to find the camera's transform, once
    Transform camTransform = Camera.current.transform;

    // 2 calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 2 calls: this object's transform and one write for both values
    transform.SetPositionAndRotation(pos, rot);
}
```

Anim na tawag ang kailangan dito. Sa simpleng bersiyon, kung susundan ang `transform.position = Camera.current.transform.position;` ng kaparehong linya para sa `rotation`, sampu ang tawag. Mas madaling basahin din ang logic ng halimbawa.

## Mga kaugnay na pahina [#related]

Nasa [Mga limitasyon](limits.md) ang compute budget at ang mangyayari kapag lumampas dito ang isang tawag. Ipinapakita sa [Lifecycle ng runtime](runtime-lifecycle.md) kung kailan tumatakbo ang bawat event. Saklaw ng [Mga Event](events.md) ang mga event pagkatapos ng phase at ang pagkakasunod-sunod ng pagpapatakbo.
