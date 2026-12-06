---
title: Bilis ng mga WASM script
description: "Pagpapabilis ng mga CVR WASM script sa pamamagitan ng pagbawas sa mga tawag sa pagitan ng guest at host, pag-cache ng nabasang data at pag-iwas sa allocation sa bawat frame."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Karamihan sa oras na inuubos ng mabagal na CVR WASM script ay napupunta sa mga tawag sa pagitan ng guest at host, dahil kailangang dumaan sa marshalling sa binder layer ang bawat tawag sa Unity o CVR. Kung ihahambing, maliit ang gastos ng mga operasyong nananatili sa guest (`Mathf`, `Vector3` at LINQ sa mga collection sa guest). Para mapabilis ang script, i-cache ang data na nakuha na, gumamit ng mga API na tumatanggap ng batch kung mayroon at iwasang mag-allocate ng memory sa code na tumatakbo sa bawat frame.

## Gastos ng mga tawag sa pagitan ng guest at host [#the-interop-cost-model]

Ganito sa pangkalahatan ang proseso sa bawat tawag ng script sa Unity o CVR API.

```text
1. Guest C# calls a method on a shimmed type (e.g. Transform.position)
2. The shim marshals args into guest linear memory and invokes an imported host function
3. Host delegate runs, reads args from guest memory
4. Host calls WasmAccessManager.CheckAccess (owner and scope check)
5. Host calls the real UnityEngine/CVR method
6. Host writes result back into guest memory
7. Guest reads the result

   VM -> CVR Links -> Unity -> CVR Links -> VM
```

Bawat tawag mula sa guest papunta sa host at pabalik ay dumaraan sa prosesong ito, at ibinabawas ang buong gastos nito sa compute budget ng VM. Para sa mga prop at avatar, hanggang 50 ms bawat tawag at 50 ms bawat segundo ang budget, samantalang para sa mga world, hanggang 200 ms bawat tawag at 200 ms bawat segundo. Kung mas mabilis gamitin ng script ang budget kaysa sa bilis ng pagdagdag dito, mauubos ang natitirang budget at ang minimum na lamang ang mailalaan sa bawat tawag (2 ms o 10 ms). Nasa [Mga limitasyon](limits.md#compute-budget) ang mga detalye.

## Pag-cache ng nabasang data [#cache-what-you-fetched]

Kung sa host muling binabasa ang isang property sa bawat paggamit, inuulit din ang buong proseso ng pagtawag. Basahin nang isang beses ang property, ilagay ang value sa lokal na variable at gamitin muli ang nakaimbak na value.

### Paulit-ulit na pagkuha ng reference [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Muling paggamit ng reference [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Panatilihin ang data sa cache hanggang sa pinakamahabang panahong angkop sa gamit nito.

| Saklaw | Data na ika-cache |
|-------|---------------|
| Isang beses sa Start | Mga reference sa mga component na pag-aari ng script (`Rigidbody`, `Animator`, `TextMeshProUGUI`), ang `transform` ng root ng script at ang panimulang posisyon. |
| Isang beses kada event | Mga pansamantalang reference para lamang sa handler ng event na iyon (ang `gameObject` ng collider o ang handle ng avatar ng manlalaro). |
| Hindi sa Update | Iwasang ulitin sa bawat frame ang mga lookup gaya ng `GameObject.Find`. |

## Mga API na tumatanggap ng batch [#use-batched-apis]

Mas maliit ang gastos kapag kasama na ang lahat ng data sa isang tawag kaysa kapag hiwalay ang tawag sa host para sa bawat value.

| Iwasan | Gamitin |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Magkakahiwalay na tawag sa `Material.SetFloat` / `SetColor` / `SetVector` | Bumuo ng isang `MaterialPropertyBlock` at ilapat ito sa iisang tawag sa `Renderer.SetPropertyBlock`. |
| Pagbasa o pagsulat nang paisa-isa sa mga element ng malaking array | Isang tawag sa `ReadBlock` / `WriteBlock` gamit ang `Span<T>` |
| `a.position.x`, `a.position.y`, `a.position.z` | Basahin nang isang beses ang `a.position` at itabi ang value sa lokal na `Vector3`. |

Bago gumamit ng mga property na humahawak ng tig-iisang value, tingnan muna sa [Reperensiya ng API](/wasm/api/) kung may katumbas na tumatanggap ng batch.

## Pagproseso ng data sa guest [#push-computation-into-the-guest]

Ang mga operasyong purong C#, gaya ng pagkalkula, pagbabago ng mga string, pag-sort, pag-parse at paggamit ng LINQ sa mga collection sa guest, ay tumatakbo nang buo sa loob ng WASM module. Dahil walang tawag sa host, kasingbilis ng .NET na na-compile gamit ang AOT ang mga operasyong ito. Basahin nang isang beses ang mga kailangang value, iproseso ang mga ito sa guest at isulat pabalik sa host ang resulta nang isang beses.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Sa kabilang halimbawa, may hiwalay na tawag sa host para sa bawat bahagi ng vector.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Mga allocation sa bawat frame [#watch-per-frame-allocations]

May allocation ng memory sa bawat `new T[]`, interpolation ng `string` o tawag sa `.ToArray()` ng LINQ. Dahil sa nag-iisang thread ng guest tumatakbo ang garbage collector, maaaring umabot sa epoch deadline ang isang tawag kung magtatagal ang garbage collection.

### Mga allocation na dapat iwasan sa `Update` / `FixedUpdate` [#allocation-offenders-to-avoid-in-update--fixedupdate]

| Code | Epekto sa allocation |
|------|------|
| `$"{a} / {b}"` | May allocation sa string interpolation, kaya limitahan sa humigit-kumulang 10 Hz ang pag-update ng HUD (tingnan ang [04: Sistema ng karerang may mga lap](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | May allocation ng memory. |
| `new` para sa reference type | May allocation ng memory, kaya kung maaari, gumamit ng mga struct na value type. |
| Mga closure na kumukuha ng mga lokal na variable (`() => localVar`) | Nag-a-allocate ng isang instance ng closure. |

Kung kailangan ng pansamantalang storage sa bawat frame, mag-allocate ng buffer nang isang beses at panatilihin ito sa behaviour para magamit muli.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Pag-subscribe sa mga kailangang event [#dont-subscribe-what-you-dont-need]

Nagtatakda ang build scanner ng bit flag para sa bawat pangalan ng event method na makita nito, at para sa bawat naka-enable na bit, idi-dispatch ng host sa VM ang katumbas na event. Kung naka-define ang `OnPlayerTriggerEnter(Player)` sa isang behaviour na walang kinalaman sa mga trigger, may gastos pa rin sa pag-dispatch sa tuwing may manlalarong tatawid sa alinmang trigger sa root ng content. Kahit walang kailangang isulat sa loob ng isang event method o naiwan lamang ito sa code, may gastos pa rin sa runtime, kaya alisin ang mga method na hindi ginagamit.

## Pagkuha ng sample ayon sa phase [#sample-at-the-right-phase]

| Phase | Gamit |
|-------|---------|
| `PostLateUpdate` | Pagkuha ng pinal na pose ng manlalaro pagkatapos ng Avatar IK at Network IK. Huwag itong gawin sa `Update` o `LateUpdate`. |
| `FixedUpdate` | Mga operasyong nakabatay sa physics. Sa CVR, umaayon ang `Time.fixedDeltaTime` sa refresh rate ng display (30 Hz hanggang 144 Hz), kaya huwag ituring na palaging 50 Hz ang takbo ng phase. |
| `Update` | Mga visual, input at pagtugon sa mga pagbabagong walang kinalaman sa physics. |

Halimbawa, maliit pa ang gastos kung 20 simpleng `Update` behaviour ang tumatakbo sa 60 Hz at tumatawag sa host nang tigdalawang beses, na katumbas ng 2400 tawag bawat segundo. Kung 200 ang `Update` behaviour at tig-20 ang tawag sa host, aabot sa 240 000 tawag bawat segundo at masusukat na ang epekto.

## Profiling [#profiling]

Wala pang profiler sa guest, kaya maaaring sukatin ang lumipas na oras sa ibang paraan. Kapag binasa ang `Time.realtimeSinceStartup` sa simula at dulo ng isang block, isang tawag sa host lamang ang kailangan sa bawat pagbasa, na halos walang gastos kung ihahambing sa sinusukat. Maaari ring gamitin sa guest ang `System.Diagnostics.Stopwatch` para sukatin ang lumipas na oras sa loob ng iisang tawag, dahil binabasa nito ang WASI clock (`clock_time_get`, na naka-define sa `WasmStubs`). Limitahan ang paggamit ng `Debug.Log` habang nagpo-profile, dahil nangangailangan din ng tawag sa host ang pag-log.

## Halimbawa mula sa gabay ng CVR [#worked-example-official-pattern]

Mula mismo sa gabay ng CVR team ang paraang makikita sa halimbawang ito.

```csharp
private void OnWillRenderObject()
{
    // 1 host call to resolve once
    Transform camTransform = Camera.current.transform;

    // 2 host calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 1 host call to write both
    transform.SetPositionAndRotation(pos, rot);
}
```

Apat na tawag lamang sa host ang kailangan sa paraang ito at mas madaling basahin ang logic. Kung paisa-isa ang pagkuha ng data, aabot sa anim o higit pa ang tawag.

## Mga kaugnay na pahina [#related]

Nasa [Mga limitasyon](limits.md) ang detalye ng compute budget at kung ano ang maaaring magpaabot sa limitasyon nito. Makikita sa [Lifecycle ng runtime](runtime-lifecycle.md) kung saan nagaganap ang pag-dispatch, samantalang nasa [Mga Event](events.md) ang mga event na tumatakbo pagkatapos ng isang phase at ang pagkakasunod-sunod ng pagpapatakbo.
