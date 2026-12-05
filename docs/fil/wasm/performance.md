---
title: Performance
description: "Panatilihing mabilis ang mga CVR WASM script sa pagbawas ng mga tawag sa kabila ng hangganan ng VM, pag-cache ng binabasa mong data, at pag-iwas sa mga allocation sa bawat frame."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Karaniwang bumabagal ang CVR WASM script sa pagtawid sa pagitan ng guest at host, dahil dumadaan sa marshalling sa binder layer ang bawat tawag sa Unity o CVR. Mas magaan ang mga kalkulasyon sa loob ng guest (`Mathf`, `Vector3`, at LINQ sa mga collection sa guest). I-cache ang nakuha mong data, gumamit ng mga API na tumatanggap ng batch kung mayroon, at iwasang mag-allocate sa code na tumatakbo bawat frame.

## Gastos ng interop

Ganito ang karaniwang dinadaanan ng bawat Unity o CVR API na ginagamit ng script mo.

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

May ganitong gastos ang bawat tawag na kailangang bumalik mula sa host, at kasama lahat iyon sa compute budget ng VM. Hanggang 50 ms bawat tawag at 50 ms bawat segundo ang budget para sa mga prop at avatar. Para sa mga world, hanggang 200 ms bawat tawag at 200 ms bawat segundo. Kapag mas mabilis gumastos ang script kaysa sa pagpuno ulit ng bucket, mauubos ang laman nito at malilimitahan ang script sa minimum na budget bawat tawag (2 ms o 10 ms). Nasa [Mga Limitasyon](limits.md#compute-budget) ang mga detalye.

## I-cache ang nakuha mong data

Kapag binabasa mo ang isang property mula sa host sa bawat paggamit, nauulit ang gastos ng pagtawag sa host. Basahin ito nang isang beses, ilagay sa lokal na variable at gamitin ulit ang variable na iyon.

### Iwasan ito

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Gawin ito

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Panatilihin ang naka-cache na data sa pinakamahabang saklaw kung saan magagamit pa ito.

| Saklaw | Ano ang i-cache |
|-------|---------------|
| Isang beses sa Start | Mga reference sa component na pag-aari ng script (`Rigidbody`, `Animator`, `TextMeshProUGUI`), ang `transform` ng sarili nitong root, at ang panimulang posisyon. |
| Isang beses bawat event | Mga pansamantalang reference na kailangan lang ng event handler na iyon (ang `gameObject` ng collider o ang handle ng avatar ng manlalaro). |
| Huwag sa Update | Mga lookup gaya ng `GameObject.Find` na mauulit bawat frame. |

## Gumamit ng API na tumatanggap ng batch

Mas magaan ang isang tawag na dala na ang lahat ng data kaysa sa ilang tawag para sa mga paisa-isang value na kailangan pang tumawid sa host.

| Iwasan | Gamitin |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Paulit-ulit na `Material.SetFloat` / `SetColor` / `SetVector` | Gumawa ng `MaterialPropertyBlock` nang isang beses at i-apply ito sa isang tawag sa `Renderer.SetPropertyBlock`. |
| Paisa-isang pagbasa o pagsulat sa malaking array | Isang tawag sa `ReadBlock` / `WriteBlock` na may `Span<T>` |
| `a.position.x`, `a.position.y`, `a.position.z` | Basahin ang `a.position` nang isang beses at ilagay ito sa lokal na `Vector3`. |

Bago gumamit ng mga property na paisa-isang value ang kinukuha, tingnan sa [Reperensiya ng API](/wasm/api/) kung may bersiyon na tumatanggap ng batch.

## Magkalkula sa loob ng guest

Sa loob mismo ng WASM module tumatakbo ang mga operasyong purong C#, gaya ng pagkalkula, pagbabago ng string, pag-sort, pag-parse, at LINQ sa mga collection sa guest. Wala itong tawag sa host at kasingbilis ito ng .NET na na-compile gamit ang AOT. Basahin nang isang beses ang mga value na kailangan mo, gawin ang operasyon sa guest, at isulat pabalik ang resulta nang isang beses.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Ihambing ito sa bersiyong tumatawag ulit sa host para sa bawat bahagi ng vector.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Bantayan ang mga allocation bawat frame

Nag-a-allocate ng memory ang bawat `new T[]`, interpolation ng `string`, o `.ToArray()` ng LINQ. Sa nag-iisang thread ng guest tumatakbo ang garbage collector. Kapag maraming kailangang linisin sa isang pasada, puwedeng umabot ang tawag sa epoch deadline.

### Mga allocation na dapat iwasan sa `Update` / `FixedUpdate`

| Code | Gastos |
|------|------|
| `$"{a} / {b}"` | Nag-a-allocate ng memory ang string interpolation. Limitahan ang mga update ng HUD sa humigit-kumulang 10 Hz (tingnan ang [04. Sistema ng Karera](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Nag-a-allocate ng memory. |
| `new` sa isang reference type | Nag-a-allocate ng memory. Gumamit ng mga struct na value type kung puwede. |
| Mga closure na gumagamit ng lokal na variable (`() => localVar`) | Nag-a-allocate ng instance ng closure. |

Kung kailangan mo ng pansamantalang storage sa bawat frame, i-allocate nang isang beses ang buffer at itago ito sa behaviour.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Mag-subscribe lang sa mga event na kailangan mo

Nagtatakda ang build scanner ng bit flag para sa bawat pangalan ng event method na makita nito. Para sa bawat naka-enable na bit, idi-dispatch ng host ang event na iyon sa VM mo. Kung ide-define mo ang `OnPlayerTriggerEnter(Player)` sa behaviour na walang kinalaman sa mga trigger, may gastos pa rin sa pag-dispatch tuwing may manlalarong tumatawid sa alinmang trigger sa root ng content mo. May gastos sa runtime kahit walang laman o tira lang ang event method, kaya burahin ang mga hindi mo ginagamit.

## Kumuha ng sample sa tamang phase

| Phase | Kailan gamitin |
|-------|---------|
| `PostLateUpdate` | Para kunin ang huling pose ng manlalaro (pagkatapos ng Avatar IK at Network IK). Iwasang gawin ito sa `Update` o `LateUpdate`. |
| `FixedUpdate` | Para sa mga operasyong nakabatay sa physics. Sa CVR, nagbabago ang `Time.fixedDeltaTime` ayon sa refresh rate ng display (30 Hz hanggang 144 Hz), kaya huwag ipagpalagay na 50 Hz ito. |
| `Update` | Para sa mga visual, input, at pagtugon sa mga pagbabagong walang kinalaman sa physics. |

Halimbawa, ang 20 simpleng `Update` behaviour na tumatakbo sa 60 Hz at may tigdalawang tawag sa host ay gumagawa ng 2400 tawag bawat segundo. Magaan pa iyon. Kung 200 ang `Update` behaviour at may tig-20 tawag sa host, aabot sa 240 000 tawag bawat segundo at masusukat na ang epekto.

## Profiling

Wala pang profiler sa guest, kaya gumamit ng ibang paraan para sukatin ang oras. Basahin ang `Time.realtimeSinceStartup` sa simula at dulo ng isang block. Isang tawag sa host ang gastos sa bawat pagbasa, na napakaliit kumpara sa sinusukat nito. Gumagana rin sa guest ang `System.Diagnostics.Stopwatch` para sukatin ang lumipas na oras sa loob ng iisang tawag. Binabasa nito ang WASI clock (`clock_time_get`, na naka-define sa `WasmStubs`). Bawasan ang paggamit ng `Debug.Log` habang nagpo-profile ka, dahil tawag din sa host ang pag-log.

## Halimbawa ng opisyal na pattern

Ito ang pattern na itinuturo mismo ng CVR team.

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

Apat na tawag lang sa host ang kailangan dito. Aabot sa anim o higit pa ang tawag kung paisa-isa mong kukunin ang data. Mas madaling basahin ang logic sa halimbawang ito.

## Kaugnay na mga page

Nasa [Mga Limitasyon](limits.md) ang compute budget at kung kailan ito nalalampasan. Ipinapakita sa [Lifecycle sa Runtime](runtime-lifecycle.md) kung saan nangyayari ang pag-dispatch. Nasa [Mga Event](events.md) ang mga event na tumatakbo pagkatapos ng isang phase at ang pagkakasunod ng pagpapatakbo.
