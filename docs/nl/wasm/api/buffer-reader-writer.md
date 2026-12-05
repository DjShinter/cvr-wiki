---
title: BufferReader en BufferWriter
description: "Met WasmScripting.BufferWriter en BufferReader zet je waarden om in bytes en lees je ze terug, bijvoorbeeld voor netwerkberichten of gegevens die je in een bestand opslaat."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Om een netwerkbericht te versturen of een opslagbestand te schrijven, heb je je gegevens als bytes nodig. `WasmScripting.BufferWriter` zet unmanaged waarden, arrays en tekenreeksen in een bytebuffer die uit een pool komt en kan meegroeien. `WasmScripting.BufferReader` is een `ref struct` die ze in dezelfde volgorde terugleest. Beide draaien volledig binnen je module, zonder hostfuncties aan te roepen. `Networking.SendMessage` heeft een overload waaraan je rechtstreeks een `BufferWriter` kunt doorgeven. Het oude gecombineerde type `BufferReaderWriter` bestaat niet meer.

## Publieke leden

Dit zijn de publieke leden van `WasmScripting.BufferWriter` en `WasmScripting.BufferReader`.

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

Geef de bytes door via `writer.Span`. Met `writer.Buffer` krijg je de hele array en met `writer.Length` de capaciteit daarvan. De array in `Buffer` komt uit een pool en is meestal langer dan de gegevens die je hebt geschreven.

## Byte-indeling

De reader en writer gebruiken de indelingen hieronder. Lees de waarden aan de ontvangende kant terug met precies dezelfde typen en in dezelfde volgorde.

| Geschreven waarde | Bytes |
| --- | --- |
| `T` (unmanaged) | `sizeof(T)` ruwe bytes in de bytevolgorde van de host (little-endian in WASM) |
| `T?` | Een `bool` die aangeeft of er een waarde is, gevolgd door `T` als die aanwezig is |
| `ReadOnlySpan<T>` | Het aantal bytes als `int`, gevolgd door de ruwe bytes |
| `T[]?` | Een `bool` die aangeeft of er een waarde is, gevolgd door de indeling van een span als die aanwezig is |
| `string?` | Een `bool` die aangeeft of er een waarde is, het aantal bytes als `int` en de gecodeerde bytes (standaard UTF-8) |
| `string[]?` | Een `bool` die aangeeft of er een waarde is, het aantal elementen als `int` en daarna elke tekenreeks |
| `WriteRaw` | Alleen de bytes, zonder voorvoegsel |

Bij een array geeft een vlag aan of er een waarde is. Bij een span ontbreekt die vlag. Schrijf je een `ReadOnlySpan<T>`, lees die dan ook terug als `ReadOnlySpan<T>`. Een `T[]` gebruikt een andere byte-indeling.

Als je voorbij het einde leest, krijg je een `IndexOutOfRangeException` met de positie en het aantal resterende bytes.

## Schrijven en versturen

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

`SendMessage(BufferWriter, ...)` geeft `writer.Span` door. De host kopieert de bytes tijdens de aanroep uit het gastgeheugen, dus je kunt de writer meteen daarna vrijgeven. `Dispose` geeft de array terug aan `ArrayPool<byte>.Shared`. Vanaf dat moment mag je de writer niet meer gebruiken.

## Lezen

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

Omdat `BufferReader` een `ref struct` is, kun je die niet in een veld opslaan, boxen of over een `await` of `yield` heen gebruiken. Maak de reader aan in de handler en lees daar alle gegevens die je nodig hebt. Kopieer de gelezen waarden naar gewone velden als je ze later nog nodig hebt.

## Groei en capaciteit

De writer leent eerst `initialSize` bytes uit de pool. Als een schrijfbewerking het einde van de buffer zou bereiken, leent de writer een array die twee keer zo groot is als nodig, kopieert de bestaande gegevens en geeft de oude array terug. Stel `initialSize` in op de grootte van een doorsnee bericht om die kopieerbewerkingen te voorkomen.

Houd netwerkberichten klein. De host laat berichten van meer dan 8113 bytes vallen en beperkt de wachtrij per VM tot 262144 bytes. Zie [Netwerkcommunicatie](../networking.md).

## Bestandsopslag

`FileStorage.WriteFile(string, Span<byte>)` neemt dezelfde span aan. Je kunt de writer dus ook gebruiken voor opslagbestanden.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Zie [Bestandsopslag](../file-storage.md) voor toegangsrechten en quota.

## Zie ook

Zie [Netwerkcommunicatie](../networking.md) en [Bestandsopslag](../file-storage.md). [Serialisatie](../serialization.md) gaat over het afzonderlijke systeem voor serialisatie van Inspector-velden.
