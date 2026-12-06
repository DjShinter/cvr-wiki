---
title: BufferReader at BufferWriter
description: "Isinusulat ng WasmScripting.BufferWriter ang mga value bilang mga byte para sa mga mensahe sa network at mga blob sa storage ng file, at binabasa naman ng BufferReader ang mga value mula sa mga byte na iyon."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Kailangang nasa anyong byte ang data para maipadala bilang mensahe sa network o maisulat sa save file. Isinusulat ng class na `WasmScripting.BufferWriter` ang mga unmanaged na value, pati ang mga array at string, sa byte buffer na puwedeng palakihin gamit ang mga array mula sa pool. Binabasa naman ng `WasmScripting.BufferReader`, isang `ref struct`, ang data ayon sa pagkakasunod-sunod ng pagsulat. Sa loob mismo ng module tumatakbo ang dalawang type nang walang tawag sa host, at may overload ang `Networking.SendMessage` na direktang tumatanggap ng `BufferWriter`. Inalis na ang lumang pinagsamang type na `BufferReaderWriter`.

## Mga public na member [#shape]

Nakalista rito ang mga public na member ng `WasmScripting.BufferWriter` at `WasmScripting.BufferReader`.

```csharp
public class BufferWriter : IDisposable
{
    public BufferWriter(int initialSize = 64);
    public byte[] Buffer { get; }      // the rented array, larger than what you wrote
    public Span<byte> Span { get; }    // bytes 0..Position, what you send
    public int Length { get; }         // capacity of Buffer, not bytes written
    public int Position { get; set; }

    public void Write<T>(T value) where T : unmanaged;
    public void Write<T>(T? value) where T : unmanaged;
    public void Write<T>(ReadOnlySpan<T> value) where T : unmanaged;
    public void Write<T>(T[]? value) where T : unmanaged;
    public void Write(string? value, Encoding? encoding = null);
    public void Write(string[]? value, Encoding? encoding = null);
    public void WriteRaw(ReadOnlySpan<byte> value);
    public void Advance(int byteCount);
    public void Dispose();
}

public ref struct BufferReader
{
    public BufferReader(byte[] data);
    public BufferReader(ReadOnlySpan<byte> data);
    public BufferReader(ReadOnlyMemory<byte> data);
    public ReadOnlySpan<byte> Span { get; }
    public int Length { get; }
    public int Position { get; }
    public int Remaining { get; }
    public bool EndOfMessage { get; }

    public void Read<T>(out T value) where T : unmanaged;
    public void Read<T>(out T? value) where T : unmanaged;
    public void Read<T>(out ReadOnlySpan<T> value) where T : unmanaged;
    public void Read<T>(out T[]? value) where T : unmanaged;
    public void Read(out string? value, Encoding? encoding = null);
    public void Read(out string[]? value, Encoding? encoding = null);
    public void Advance(int byteCount);
}
```

Sa pagpasa ng data, gamitin ang `writer.Span`, na sumasaklaw lamang sa mga byte na naisulat. Tumutukoy ang `writer.Buffer` at `writer.Length` sa buong array at sa kapasidad nito. Dahil mula sa pool ang `Buffer`, karaniwang mas malaki ito kaysa sa dami ng data na naisulat.

## Wire format [#wire-format]

Pareho ang inaasahang ayos ng mga byte sa reader at writer, kaya kailangang eksaktong magtugma ang mga type at ang pagkakasunod-sunod ng mga ito sa code na nagpapadala at sa code na tumatanggap.

| Isinulat na value | Mga byte |
| --- | --- |
| `T` (unmanaged) | `sizeof(T)` na raw byte na nakaayos ayon sa byte order ng host (little-endian sa WASM) |
| `T?` | `bool` na flag na nagsasaad kung may value. Kasunod ang `T` kung may value |
| `ReadOnlySpan<T>` | `int` para sa bilang ng mga byte, kasunod ang mismong mga raw byte |
| `T[]?` | `bool` na flag na nagsasaad kung may value, kasunod ang ayos ng mga byte para sa span |
| `string?` | `bool` na flag na nagsasaad kung may value, kasunod ang `int` para sa bilang ng mga byte at ang mga na-encode na byte (UTF-8 bilang default) |
| `string[]?` | `bool` na flag na nagsasaad kung may value, kasunod ang `int` para sa bilang ng mga elemento at ang bawat string |
| `WriteRaw` | Mga byte lamang, walang prefix |

Magkaiba ang format ng span at array dahil sa array lamang kasama ang flag na nagsasaad kung may value. Basahin bilang `ReadOnlySpan<T>` ang data na naisulat bilang `ReadOnlySpan<T>`. Para sa format ng array ang `T[]`, kaya hindi ito puwedeng ipalit sa pagbasa ng span.

Kapag lumampas sa dulo ng buffer ang pagbasa, naglalabas ang reader ng `IndexOutOfRangeException` na may kasamang posisyon at bilang ng mga natitirang byte.

## Pagsulat at pagpapadala [#writing-and-sending]

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PositionSync : WasmBehaviour
{
    void SendState(Vector3 position, string status)
    {
        using var w = new BufferWriter(64);
        w.Write((byte)1);                 // message tag
        w.Write(position);                // Vector3 is unmanaged
        w.Write(status);                  // bool + length + UTF-8
        Networking.SendMessage(w, null, SendType.Unreliable);
    }
}
```

Ipinapasa ng `SendMessage(BufferWriter, ...)` ang `writer.Span`, at kinokopya ng host ang mga byte mula sa guest memory habang isinasagawa ang tawag, kaya puwedeng i-dispose agad ang writer pagkabalik ng tawag. Pagkatapos ng `Dispose`, hindi na dapat gamitin ang writer dahil naibalik na sa `ArrayPool<byte>.Shared` ang array.

## Pagbasa [#reading]

```csharp
void Start()
{
    Networking.OnReceiveMessage += OnMessage;
}

void OnMessage(Player sender, Span<byte> bytes)
{
    var r = new BufferReader(bytes);
    r.Read(out byte tag);
    if (tag != 1) return;
    r.Read(out Vector3 position);
    r.Read(out string? status);
    // apply ...
}
```

Dahil ang `BufferReader` ay isang `ref struct`, hindi ito puwedeng gawing field, i-box o panatilihing magagamit sa magkabilang panig ng `await` o `yield`. Gumawa ng reader sa loob ng handler at tapusin doon ang pagbasa. Kung kailangan pa ang data pagkatapos, kopyahin ang mga nabasang value sa mga regular na field.

## Paglaki at kapasidad ng buffer [#growth-and-capacity]

Nagsisimula ang writer sa paghiram ng array na may `initialSize` na byte. Kung aabot sa dulo ng buffer ang susunod na pagsulat, humihiram ang writer ng array na doble sa kailangang laki, kinokopya roon ang laman ng dating array at ibinabalik sa pool ang dating array. Maiiwasan ang dagdag na pagkopya kung itatakda ang `initialSize` sa karaniwang laki ng mensahe.

Panatilihing maliit ang mga mensahe sa network, dahil itinatapon ng host ang bawat mensaheng lampas sa 8113 byte at hanggang 262144 byte lamang ang queue ng bawat VM. Nasa [Networking](../networking.md) ang mga detalye.

## Storage ng file [#file-storage]

Tinatanggap din ng `FileStorage.WriteFile(string, Span<byte>)` ang span na iyon, kaya magagamit din ang writer sa pagsulat ng save file, gaya sa halimbawang ito.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Nasa [Storage ng File](../file-storage.md) ang mga detalye tungkol sa mga pahintulot at quota.

## Mga kaugnay na pahina [#related]

Tingnan din ang [Networking](../networking.md) at [Storage ng File](../file-storage.md). Tinatalakay sa [Serialization](../serialization.md) ang hiwalay na sistema ng pag-serialize ng mga field sa Inspector.
