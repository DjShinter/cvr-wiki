---
title: BufferReader och BufferWriter
description: "Med WasmScripting.BufferWriter och BufferReader kan du packa värden som byte och läsa tillbaka dem, till exempel för nätverksmeddelanden och datablock i fillagringen."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

När du skickar ett nätverksmeddelande eller skriver en sparfil behöver du göra om dina data till byte. `WasmScripting.BufferWriter` packar ohanterade värden, arrayer och strängar i en bytebuffert. Bufferten hämtas från en pool och växer vid behov. `WasmScripting.BufferReader` är en `ref struct` som läser tillbaka värdena i samma ordning. Båda körs helt i din modul utan värdanrop, och `Networking.SendMessage` har en överlagring som tar en `BufferWriter` direkt. Den gamla kombinerade typen `BufferReaderWriter` har tagits bort.

## Publikt gränssnitt

Här är de publika medlemmarna i `WasmScripting.BufferWriter` och `WasmScripting.BufferReader`.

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

Skicka vidare `writer.Span`, som omfattar precis de byte du har skrivit. `writer.Buffer` och `writer.Length` avser hela den lånade arrayen `Buffer`, som oftast är större än datamängden du skrev.

## Överföringsformat

Läsaren och skrivaren använder formaten nedan. När du läser måste typerna och ordningen vara exakt desamma som när du skrev.

| Skrivet värde | Byte |
| --- | --- |
| `T` (ohanterad typ) | `sizeof(T)` råa byte i värdens byteordning (little-endian i WASM) |
| `T?` | `bool` som anger om värdet finns, följt av `T` om det finns |
| `ReadOnlySpan<T>` | Antal byte som `int`, följt av de råa byten |
| `T[]?` | `bool` som anger om ett värde finns, följt av samma format som för ett span |
| `string?` | `bool` som anger om ett värde finns, antal byte som `int` och de kodade byten (UTF-8 som standard) |
| `string[]?` | `bool` som anger om ett värde finns, antal element som `int` och sedan varje sträng |
| `WriteRaw` | Bara de råa byten, utan prefix |

En array har en flagga som anger om värdet finns, medan ett span saknar den flaggan. Om du skriver ett `ReadOnlySpan<T>` måste du läsa tillbaka det som `ReadOnlySpan<T>`. Läser du det som `T[]` blir formatet fel.

Om du läser förbi slutet kastas `IndexOutOfRangeException` med positionen och antalet återstående byte.

## Skriv och skicka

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

`SendMessage(BufferWriter, ...)` skickar vidare `writer.Span`. Värden kopierar byten från modulens minne under anropet, så du kan frigöra skrivaren direkt efteråt. `Dispose` lämnar tillbaka arrayen till `ArrayPool<byte>.Shared`. Efter det får du inte använda skrivaren igen.

## Läs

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

Eftersom `BufferReader` är en `ref struct` kan den inte lagras i ett vanligt fält, boxas eller finnas kvar över `await` eller `yield`. Skapa läsaren i hanteraren och läs klart där. Om du behöver uppgifterna senare kopierar du dem till vanliga fält.

## Tillväxt och kapacitet

Skrivaren börjar med att låna `initialSize` byte. Om en skrivning skulle nå buffertens slut lånar skrivaren en array som är dubbelt så stor som det utrymme som behövs. Den kopierar innehållet dit och lämnar tillbaka den gamla arrayen. Om du sätter `initialSize` till storleken på ett typiskt meddelande slipper du de kopieringarna.

Håll nätverksmeddelandena små. Värden slänger enskilda meddelanden som är större än 8113 byte och begränsar kön till 262144 byte per virtuell maskin. Se [Nätverk](../networking.md).

## Fillagring

`FileStorage.WriteFile(string, Span<byte>)` tar samma span, så du kan också använda skrivaren för sparfiler.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Se [Fillagring](../file-storage.md) för behörigheter och kvoter.

## Relaterat

Se [Nätverk](../networking.md) och [Fillagring](../file-storage.md). [Serialisering](../serialization.md) beskriver det separata systemet för att serialisera fält i Inspector.
