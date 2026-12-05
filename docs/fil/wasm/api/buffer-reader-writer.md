---
title: BufferReader at BufferWriter
description: "Ginagawang bytes ng WasmScripting.BufferWriter ang mga value para sa mga mensahe sa network at mga blob sa storage ng file. Binabasa ulit ang mga value gamit ang BufferReader."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Kapag nagpapadala ka ng mensahe sa network o nagsusulat ng save file, kailangan mong gawing bytes ang data. Ang `WasmScripting.BufferWriter` ay isang class na gumagamit ng array mula sa pool at kayang palakihin ang buffer. Inilalagay nito ang mga unmanaged na value, array at string sa byte buffer. Binabasa ulit ng `WasmScripting.BufferReader`, isang `ref struct`, ang mga value sa parehong pagkakasunod-sunod. Pareho silang tumatakbo sa loob mismo ng module mo nang walang tawag sa host. May overload ang `Networking.SendMessage` na direktang tumatanggap ng `BufferWriter`. Wala na ang lumang pinagsamang type na `BufferReaderWriter`.

## Mga public na miyembro

Ito ang mga public na miyembro ng `WasmScripting.BufferWriter` at `WasmScripting.BufferReader`.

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

Gamitin ang `writer.Span` kapag ipapasa mo ang bytes. Ang `writer.Buffer` at `writer.Length` ay tumutukoy sa buong array at sa kapasidad nito. Galing sa pool ang `Buffer` at karaniwan itong mas mahaba kaysa sa data na isinulat mo.

## Format ng bytes

Ganito inaayos ng reader at writer ang bytes. Dapat eksaktong magtugma ang mga type at pagkakasunod-sunod sa code na nagpapadala at tumatanggap.

| Isinulat na value | Mga byte |
| --- | --- |
| `T` (unmanaged) | `sizeof(T)` na raw bytes sa byte order ng host (little-endian sa WASM) |
| `T?` | `bool` na flag kung may value, kasunod ang `T` kung meron |
| `ReadOnlySpan<T>` | `int` na bilang ng byte, kasunod ang raw bytes |
| `T[]?` | `bool` na flag kung may value, kasunod ang format ng span |
| `string?` | `bool` na flag kung may value, `int` na bilang ng byte, at mga byte na na-encode (UTF-8 ang default) |
| `string[]?` | `bool` na flag kung may value, `int` na bilang ng element, kasunod ang bawat string |
| `WriteRaw` | Mga byte lang, walang prefix |

May flag ang array na nagsasabi kung may value ito. Walang ganoong flag ang span. Kapag nagsulat ka ng `ReadOnlySpan<T>`, basahin mo rin ito bilang `ReadOnlySpan<T>`. Para sa array ang `T[]`.

Kapag nagbasa ka lampas sa dulo, magti-throw ito ng `IndexOutOfRangeException` na may posisyon at bilang ng natitirang byte.

## Pagsulat at pagpapadala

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

Ipinapasa ng `SendMessage(BufferWriter, ...)` ang `writer.Span`. Kinokopya ng host ang bytes mula sa guest memory habang tumatakbo ang tawag, kaya puwede mo nang i-dispose ang writer pagkatapos. Ibinabalik ng `Dispose` ang array sa `ArrayPool<byte>.Shared`, kaya hanggang doon lang puwedeng gamitin ang writer.

## Pagbasa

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

Dahil `ref struct` ang `BufferReader`, bawal itong gawing field, i-box o panatilihing buhay lampas sa `await` o `yield`. Gumawa nito sa loob ng handler at doon mo tapusin ang pagbabasa. Kung kailangan mo pa ang data mamaya, kopyahin ang nabasa mo sa mga regular na field.

## Paglaki at kapasidad ng buffer

Humihiram muna ang writer ng `initialSize` na byte mula sa pool. Kapag aabot sa dulo ang isusulat, humihiram ito ng array na doble ang laki ng kailangan, kinokopya roon ang laman at ibinabalik ang lumang array. Itakda ang `initialSize` sa karaniwang laki ng mensahe mo para maiwasan ang pagkopyang iyon.

Panatilihing maliit ang mga mensahe sa network. Dina-drop ng host ang bawat mensaheng lampas sa 8113 byte at nililimitahan nito sa 262144 byte ang queue ng bawat VM. Tingnan ang [Networking](../networking.md).

## Storage ng file

Tumatanggap din ng parehong span ang `FileStorage.WriteFile(string, Span<byte>)`, kaya puwede mo ring gamitin ang writer para sa mga save file gaya ng nasa ibaba.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Tingnan ang [Storage ng File](../file-storage.md) para sa mga pahintulot at quota.

## Kaugnay na mga page

Tingnan ang [Networking](../networking.md) at [Storage ng File](../file-storage.md). Nasa [Serialization](../serialization.md) ang hiwalay na sistema para sa serialization ng mga field sa Inspector.
