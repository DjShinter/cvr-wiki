---
title: BufferReader och BufferWriter
description: "BufferWriter och BufferReader packar och läser värden som byte för nätverksmeddelanden och sparfiler. Exakt byteformat och fel."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "43a646d50921"
---

För att skicka nätverksmeddelanden eller spara filer behöver data först omvandlas till byte. `WasmScripting.BufferWriter` packar tal, vektorer, arrayer och strängar i en bytebuffert som kan växa, och `WasmScripting.BufferReader` läser tillbaka dem i samma ordning. Båda körs inuti skriptet utan anrop till spelet och fungerar därför i världs-, prop- och avatarskript. `Networking.SendMessage` har en överlagring som tar emot en `BufferWriter` direkt.

## Medlemmar [#members]

```csharp
public class BufferWriter : IDisposable
{
    public BufferWriter(int initialSize = 64);
    public byte[] Buffer { get; }      // the rented array, usually longer than what you wrote
    public Span<byte> Span { get; }    // bytes 0..Position, what you send or save
    public int Length { get; }         // size of Buffer, not the bytes written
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

`T` måste vara en ohanterad typ, exempelvis tal, `bool`, `char`, uppräkningstyper och enkla strukturer som `Vector3`, `Quaternion` och `Color`. Objektreferenser som `Player` eller `GameObject` går inte att skriva och skulle ändå sakna betydelse på en annan klient. Skriv i stället något som identifierar objektet, till exempel `Player.GetNetworkId()`.

Använd `writer.Span` när byte ska skickas vidare, aldrig `writer.Buffer` eller `writer.Length`. Bufferten lånas ur en gemensam pool och är vanligtvis större än datamängden.

## Byteformat [#byte-layout]

Koden som skriver och koden som läser måste använda samma typer i samma ordning. Datainnehållet anger inte vilka typer det innehåller.

| Skrivet värde | Byte |
| --- | --- |
| `T` (ohanterad typ) | `sizeof(T)` byte i little-endian-byteordning. En `bool` upptar 1 byte |
| `T?` | En flagga av typen `bool` som anger om värdet finns, därefter värdet som `T` om det finns |
| `ReadOnlySpan<T>` | Antalet byte som `int`, sedan dessa byte |
| `T[]?` | En flagga av typen `bool` som anger om värdet finns, följd av formatet för ett span |
| `string?` | En flagga av typen `bool` som anger om värdet finns, antalet byte som `int` och sedan kodade byte (UTF-8 om ingen annan kodning anges) |
| `string[]?` | En flagga av typen `bool` som anger om värdet finns, antalet element som `int` och sedan varje element i formatet för `string?` |
| `WriteRaw` | Enbart dessa byte, utan flagga eller längd |

Span och arrayer kan inte användas som utbytbara format. Arrayformatet har en flagga som anger om värdet finns, medan spanformatet saknar den. Data som skrivs som `ReadOnlySpan<T>` måste läsas som `ReadOnlySpan<T>` och kan inte läsas som `T[]`.

Läsning förbi slutet kastar `IndexOutOfRangeException` med meddelandet `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` (med de aktuella talen). Ett meddelande från en annan klient kan vara kortare än förväntat, exempelvis efter en formatändring. Kontrollera därför `Remaining` före läsning eller omslut läsanropen med `try` och fånga `Exception` (i en felsökningsbuild matchar `catch (IndexOutOfRangeException)` aldrig, se [Fel som kan fångas](index.md#errors-you-can-catch)).

## Sändning och mottagning [#sending-and-receiving]

Följande skript fungerar i världar, props och avatarer. Det skickar ett tillståndsmeddelande med en typmarkering och läser tillbaka det på de andra klienterna.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PositionSync : WasmBehaviour
{
    const byte StateTag = 1;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void SendState(Vector3 position, string status)
    {
        using var w = new BufferWriter(64);
        w.Write(StateTag);            // message tag
        w.Write(position);            // Vector3 is unmanaged
        w.Write(status);              // bool + length + UTF-8
        Networking.SendMessage(w, null, SendType.Unreliable);
    }

    void OnMessage(Player sender, Span<byte> bytes)
    {
        var r = new BufferReader(bytes);
        r.Read(out byte tag);
        if (tag != StateTag) return;
        r.Read(out Vector3 position);
        r.Read(out string status);
        // Copy what you need into fields here: the bytes are only valid during this call.
    }
}
```

`SendMessage(BufferWriter, ...)` skickar `writer.Span` och spelet kopierar dessa byte under anropet, så skrivaren kan frigöras direkt efteråt. `Dispose` lämnar tillbaka arrayen till den gemensamma poolen och tar bort skrivarens referens till den. Skrivaren får därför inte användas igen.

Eftersom `BufferReader` är en `ref struct` går det inte att lagra läsaren i ett fält, boxa den eller behålla den över `await`. Skapa läsaren i händelsehanteraren, slutför läsningen där och kopiera de värden som behövs till vanliga fält. Även meddelandets span är giltigt enbart medan händelsehanteraren körs.

## Utökning, tillbakaflyttning och reservering av utrymme [#growing-rewinding-and-reserving]

Skrivaren börjar med en array på minst `initialSize` byte. Om en skrivning skulle nå slutet lånar den en array som är dubbelt så stor som det utrymme som behövs, kopierar över innehållet och lämnar tillbaka den gamla arrayen. Dessa kopieringar kan undvikas genom att ange den vanliga meddelandestorleken som `initialSize`.

Genom att ändra `Position` flyttas platsen för nästa skrivning. `Span` slutar alltid vid `Position`, så en förflyttning bakåt gör att färre byte skickas. `Advance(int byteCount)` hoppar över byte utan att nollställa dem. Poolen kan lämna ut en array som innehåller gamla data, så fyll i de byte som hoppats över, exempelvis med en längd när den är känd.

Håll nätverksmeddelandena små. Spelet kasserar varje enskilt meddelande över 8113 byte och varje meddelande som skulle göra sändningskön större än 262144 byte utan att något fel uppstår (se [Nätverk](../networking.md)).

## Sparfiler [#saving-files]

`FileStorage.WriteFile(string, Span<byte>)` tar emot samma span, så skrivaren fungerar lika bra för att spara filer i en värld.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SaveGame : WasmBehaviour
{
    const int SaveVersion = 1;
    public int[] highScores = new int[10];

    void Save()
    {
        using var w = new BufferWriter(256);
        w.Write(SaveVersion);
        w.Write(highScores);                      // int[]: has-value flag, byte count, bytes
        FileStorage.WriteFile("save.bin", w.Span);
    }

    void Load()
    {
        if (!FileStorage.FileExists("save.bin")) return;
        CVRFile file = FileStorage.ReadFile("save.bin");
        var r = new BufferReader(file.Bytes);
        r.Read(out int version);
        if (version != SaveVersion) return;
        r.Read(out int[] scores);
        if (scores != null) highScores = scores;
    }
}
```

Skriv ett versionsnummer först, som i exemplet, så att senare versioner av världen fortfarande kan läsa äldre sparfiler. Spelaren måste ge tillstånd till fillagring för att detta ska fungera. I den aktuella spelbuilden kräver det första anropet till `WriteFile` med ett nytt filnamn även `FileStorageReadRawFiles`. Se [Fillagring](../file-storage.md) för behörigheter och kvoter.

## Vidare läsning [#related]

Se [Nätverk](../networking.md) och [Fillagring](../file-storage.md). [Serialisering](../serialization.md) beskriver det separata systemet för fält i Inspector.
