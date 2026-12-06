---
title: BufferReader och BufferWriter
description: "WasmScripting.BufferWriter och BufferReader omvandlar värden till byte och läser tillbaka dem, exempelvis i nätverksmeddelanden och datablock för fillagring."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

När ett nätverksmeddelande ska skickas eller en sparfil skrivas behöver data först omvandlas till byte. Klassen `WasmScripting.BufferWriter` packar ohanterade värden, arrayer och strängar i en bytebuffert som lånas ur en pool och växer vid behov. `WasmScripting.BufferReader` är en `ref struct` som läser tillbaka värdena i den ordning de skrevs. Båda typerna används helt inom WASM-modulen utan värdanrop, och `Networking.SendMessage` har en överlagring som tar emot en `BufferWriter` direkt. Den tidigare typen `BufferReaderWriter`, som kombinerade läsning och skrivning, har tagits bort.

## Publika medlemmar [#shape]

Signaturerna nedan visar det publika gränssnittet för `WasmScripting.BufferWriter` och `WasmScripting.BufferReader`.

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

När data skickas vidare används `writer.Span`, som omfattar precis de byte som skrivits. `writer.Buffer` och `writer.Length` ger hela den lånade arrayen `Buffer` respektive dess kapacitet, som vanligtvis är större än datamängden.

## Överföringsformat [#wire-format]

Läsaren och skrivaren använder formaten i tabellen, så den mottagande koden måste läsa exakt samma typer i samma ordning som den sändande koden skrev dem.

| Skrivet värde | Byte |
| --- | --- |
| `T` (ohanterad typ) | `sizeof(T)` byte direkt i värdens byteordning (little-endian i WASM) |
| `T?` | En `bool` som anger om värdet finns. I så fall följer värdet som `T` |
| `ReadOnlySpan<T>` | Antalet byte anges som `int` och följs av rådata |
| `T[]?` | En `bool` anger om arrayen finns. I så fall följer innehållet i samma format som för ett span |
| `string?` | En `bool` anger om strängen finns. I så fall följer antalet byte som `int` och strängen i kodad form (UTF-8 som standard) |
| `string[]?` | En `bool` anger om arrayen finns. I så fall följer antalet element som `int` och därefter varje sträng |
| `WriteRaw` | Rådata utan prefix |

Arrayformatet inleds med en flagga som anger om arrayen finns. Ett span saknar den flaggan, så data som skrivs som `ReadOnlySpan<T>` måste också läsas som `ReadOnlySpan<T>`. Vid läsning som `T[]` förväntas flaggan finnas.

Om läsningen går förbi buffertens slut kastas `IndexOutOfRangeException`, som anger läspositionen och antalet återstående byte.

## Skrivning och sändning [#writing-and-sending]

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

`SendMessage(BufferWriter, ...)` skickar vidare `writer.Span`, och värden kopierar dessa data från modulens minne redan under anropet. Skrivaren kan därför frigöras så snart anropet är klart. Eftersom `Dispose` lämnar tillbaka arrayen till `ArrayPool<byte>.Shared` får skrivaren sedan inte användas igen.

## Läsning [#reading]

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

Eftersom `BufferReader` är en `ref struct` går det inte att lagra läsaren i ett fält, boxa den eller behålla den över `await` eller `yield`. Läsaren skapas i händelsehanteraren, där också läsningen slutförs. Värden som behövs senare kopieras till vanliga fält.

## Tillväxt och kapacitet [#growth-and-capacity]

Skrivaren lånar först `initialSize` byte ur poolen. Om en skrivning skulle nå buffertens slut lånar skrivaren en array som är dubbelt så stor som det utrymme som krävs och kopierar över innehållet innan den lämnar tillbaka den gamla arrayen. Kopieringen kan undvikas genom att sätta `initialSize` till storleken på ett typiskt meddelande.

Nätverksmeddelanden behöver hållas små eftersom värden kasserar enskilda meddelanden som överstiger 8113 byte och kön rymmer högst 262144 byte per virtuell maskin. Se [Nätverk](../networking.md).

## Fillagring [#file-storage]

Eftersom `FileStorage.WriteFile(string, Span<byte>)` tar emot samma span fungerar skrivaren även för sparfiler.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Behörigheter och kvoter beskrivs i [Fillagring](../file-storage.md).

## Vidare läsning [#related]

[Nätverk](../networking.md) och [Fillagring](../file-storage.md) beskriver användningen av nätverksmeddelanden och sparfiler. Fält i Inspector serialiseras med ett separat system, som beskrivs i [Serialisering](../serialization.md).
