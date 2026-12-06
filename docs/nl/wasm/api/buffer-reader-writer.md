---
title: BufferReader en BufferWriter
description: "WasmScripting.BufferWriter zet waarden om in bytes voor netwerkberichten en binaire bestandsgegevens, waarna BufferReader ze weer kan uitlezen."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Voor netwerkberichten en opslagbestanden moeten gegevens eerst worden omgezet in bytes. `WasmScripting.BufferWriter` schrijft unmanaged waarden, arrays en tekenreeksen naar een bytebuffer die uit een pool komt en zo nodig groeit. `WasmScripting.BufferReader` is een `ref struct` die de waarden in dezelfde volgorde weer uitleest. Beide typen werken volledig binnen de WASM-module, zonder hostaanroepen. Een van de overloads van `Networking.SendMessage` accepteert rechtstreeks een `BufferWriter`. Het vroegere type `BufferReaderWriter`, dat lezen en schrijven combineerde, is vervallen.

## Publieke API [#shape]

De onderstaande declaraties tonen de publieke API van `WasmScripting.BufferWriter` en `WasmScripting.BufferReader`.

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

Geef alleen de geschreven bytes door via `writer.Span`. `writer.Buffer` verwijst naar de volledige array en `writer.Length` geeft de capaciteit daarvan aan. De array achter `Buffer` komt uit een pool en is doorgaans groter dan het geschreven deel.

## Byte-indeling [#wire-format]

De reader hanteert dezelfde byte-indeling als de writer. Daarom moeten de typen en hun volgorde bij het schrijven en lezen exact overeenkomen.

| Waardetype | Indeling in bytes |
| --- | --- |
| `T` (unmanaged) | `sizeof(T)` bytes zonder omzetting, in de bytevolgorde van de host (little-endian in WASM) |
| `T?` | Een `bool` die aangeeft of er een waarde is. Zo ja, dan volgt `T` |
| `ReadOnlySpan<T>` | Eerst het aantal bytes als `int`, daarna de ruwe bytes |
| `T[]?` | Een `bool` die aangeeft of er een array is. Zo ja, dan volgen de gegevens in de indeling van een span |
| `string?` | Een `bool` die aangeeft of er een tekenreeks is. Zo ja, dan volgen het aantal bytes als `int` en de gecodeerde bytes (standaard UTF-8) |
| `string[]?` | Een `bool` die aangeeft of er een array is. Zo ja, dan volgen het aantal elementen als `int` en de afzonderlijke tekenreeksen |
| `WriteRaw` | Ruwe bytes zonder voorvoegsel |

De twee indelingen zijn niet uitwisselbaar, omdat alleen een array een vlag bevat die aangeeft of er een waarde is. Lees gegevens die als `ReadOnlySpan<T>` zijn geschreven ook weer uit als `ReadOnlySpan<T>`, want `T[]` verwacht die vlag.

Als een leesbewerking voorbij het einde van de gegevens komt, volgt een `IndexOutOfRangeException` met de leespositie en het aantal resterende bytes.

## Schrijf- en verzendvoorbeeld [#writing-and-sending]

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

`SendMessage(BufferWriter, ...)` geeft `writer.Span` door aan de host, die de bytes tijdens de aanroep uit het gastgeheugen kopieert. De writer kan dus direct na de aanroep worden vrijgegeven. Gebruik de writer na `Dispose` niet meer, omdat de array dan is teruggegeven aan `ArrayPool<byte>.Shared`.

## Leesvoorbeeld [#reading]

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

Omdat `BufferReader` een `ref struct` is, kan een script de reader niet in een veld bewaren, boxen of over een `await` of `yield` heen gebruiken. Maak de reader aan in de afhandelingsfunctie, rond het lezen daar af en kopieer waarden die later nodig zijn naar gewone velden.

## Groei en capaciteit [#growth-and-capacity]

De writer vraagt bij het aanmaken een buffer van `initialSize` bytes op uit de pool. Zodra een schrijfbewerking het einde van de buffer zou bereiken, haalt de writer een array met tweemaal de benodigde capaciteit uit de pool, zet de bestaande gegevens over en geeft de oude array terug. Stem `initialSize` af op de gebruikelijke berichtgrootte om dit kopiëren te voorkomen.

Houd netwerkberichten klein, want de host laat afzonderlijke berichten van meer dan 8113 bytes vallen en hanteert een wachtrijlimiet van 262144 bytes per VM. Zie [Netwerkcommunicatie](../networking.md).

## Bestandsopslag [#file-storage]

Omdat `FileStorage.WriteFile(string, Span<byte>)` dezelfde span accepteert, is de writer ook geschikt voor opslagbestanden.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

De geldende toegangsrechten en quota staan bij [Bestandsopslag](../file-storage.md).

## Verwante onderwerpen [#related]

Aanvullende informatie staat bij [Netwerkcommunicatie](../networking.md) en [Bestandsopslag](../file-storage.md). Onder [Serialisatie](../serialization.md) staat hoe het afzonderlijke systeem voor de serialisatie van velden in de Inspector werkt.
