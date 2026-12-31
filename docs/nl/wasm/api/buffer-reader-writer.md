---
title: BufferReader en BufferWriter
description: "BufferWriter en BufferReader zetten waarden om in bytes en lezen ze uit voor netwerkberichten en opslagbestanden: exacte byte-indeling en fouten."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "43a646d50921"
---

Voor het verzenden van netwerkberichten of het opslaan van bestanden zijn gegevens in de vorm van bytes nodig. `WasmScripting.BufferWriter` schrijft getallen, vectoren, arrays en tekenreeksen naar een bytebuffer die zo nodig groeit. `WasmScripting.BufferReader` leest ze in dezelfde volgorde weer uit. Beide werken binnen het script zonder aanroepen naar het spel, zodat ze in wereldscripts, propscripts en avatarscripts werken. Een overload van `Networking.SendMessage` accepteert rechtstreeks een `BufferWriter`.

## API-elementen [#members]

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

Het type `T` moet unmanaged zijn. Dat geldt voor getallen, `bool`, `char`, enums en eenvoudige structs zoals `Vector3`, `Quaternion` en `Color`. Objectreferenties zoals `Player` of `GameObject` zijn niet te schrijven en hebben bovendien geen betekenis op een andere client. Schrijf in plaats daarvan een waarde die het object identificeert, zoals `Player.GetNetworkId()`.

Gebruik bij het doorgeven van de bytes altijd `writer.Span` en vermijd `writer.Buffer` en `writer.Length`. De buffer komt uit een gedeelde pool en is meestal groter dan de hoeveelheid geschreven gegevens.

## Byte-indeling [#byte-layout]

De verzendende en lezende code moeten dezelfde typen in dezelfde volgorde gebruiken, omdat de bytes zelf geen type-informatie bevatten.

| Geschreven waarde | Bytes |
| --- | --- |
| `T` (unmanaged) | `sizeof(T)` bytes, little-endian. Een `bool` is 1 byte |
| `T?` | Een `bool` die aangeeft of er een waarde is, gevolgd door `T` als die waarde aanwezig is |
| `ReadOnlySpan<T>` | Het aantal bytes als `int`, gevolgd door de bytes |
| `T[]?` | Een `bool` die aangeeft of er een waarde is, gevolgd door de indeling van een span |
| `string?` | Een `bool` die aangeeft of er een waarde is, het aantal bytes als `int` en vervolgens de gecodeerde bytes (UTF-8 tenzij een andere codering is opgegeven) |
| `string[]?` | Een `bool` die aangeeft of er een waarde is, het aantal elementen als `int` en vervolgens elk element volgens de indeling van `string?` |
| `WriteRaw` | Alleen de bytes, zonder vlag of lengte |

Spans en arrays zijn niet uitwisselbaar, omdat alleen een array een vlag bevat die aangeeft of er een waarde is. Lees gegevens die als `ReadOnlySpan<T>` zijn geschreven weer uit als `ReadOnlySpan<T>` en gebruik daarvoor geen `T[]`.

Lezen voorbij het einde leidt tot een `IndexOutOfRangeException` met de melding `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` (met de betreffende getallen). Een bericht van een andere client kan korter zijn dan verwacht, bijvoorbeeld na een wijziging in de indeling. Controleer daarom vóór het lezen `Remaining` of plaats de leesbewerkingen in een `try` en vang `Exception` op (in een debugbuild wordt een `catch (IndexOutOfRangeException)` nooit uitgevoerd, zie [Uitzonderingen die kunnen worden opgevangen](index.md#errors-you-can-catch)).

## Verzenden en ontvangen [#sending-and-receiving]

Dit script werkt in werelden, props en avatars. Het verzendt een toestandsbericht met een tag en leest het op de andere clients weer uit.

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

`SendMessage(BufferWriter, ...)` verzendt `writer.Span`. Het spel kopieert de bytes tijdens de aanroep, zodat de writer direct daarna kan worden vrijgegeven. `Dispose` geeft de array terug aan de gedeelde pool en verwijdert de referentie uit de writer. Gebruik de writer daarna niet meer.

Omdat `BufferReader` een `ref struct` is, kan die niet in een veld worden opgeslagen, worden geboxed of over een `await` heen blijven bestaan. Maak de reader aan in de afhandelingsfunctie, lees de gegevens daar uit en kopieer de benodigde waarden naar gewone velden. Ook de span met de berichtgegevens is alleen geldig zolang de afhandelingsfunctie wordt uitgevoerd.

## Buffergroei, terugzetten en reserveren [#growing-rewinding-and-reserving]

De writer begint met een array van minstens `initialSize` bytes. Zodra een schrijfbewerking het einde zou bereiken, vraagt de writer een array met tweemaal de benodigde grootte op uit de pool, kopieert de bestaande gegevens en geeft de oude array terug. Stem `initialSize` af op de gebruikelijke berichtgrootte om die kopieerbewerkingen te besparen.

Met `Position` is de positie voor de volgende schrijfbewerking in te stellen. Omdat `Span` altijd eindigt bij `Position`, verkort het terugzetten van die positie de te verzenden gegevens. `Advance(int byteCount)` slaat bytes over zonder ze te wissen. De pool kan een array met oude gegevens leveren. Vul daarom de overgeslagen bytes zelf in, bijvoorbeeld door er achteraf een lengte in te schrijven zodra die bekend is.

Houd netwerkberichten klein. Het spel verwerpt zonder foutmelding elk afzonderlijk bericht van meer dan 8113 bytes en elk bericht waardoor de verzendwachtrij groter dan 262144 bytes zou worden (zie [Netwerkcommunicatie](../networking.md)).

## Bestandsopslag [#saving-files]

`FileStorage.WriteFile(string, Span<byte>)` accepteert dezelfde span, waardoor de writer ook geschikt is voor opslagbestanden in een wereld.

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

Schrijf eerst een versienummer, zoals in het voorbeeld, zodat latere versies van de wereld oudere opslagbestanden nog kunnen lezen. De speler moet eerst toestemming geven voor bestandsopslag. In de huidige spelbuild is bij de eerste aanroep van `WriteFile` met een nieuwe bestandsnaam ook `FileStorageReadRawFiles` vereist. Zie [Bestandsopslag](../file-storage.md) voor de rechten en quota.

## Verwante onderwerpen [#related]

Zie [Netwerkcommunicatie](../networking.md) en [Bestandsopslag](../file-storage.md). [Serialisatie](../serialization.md) behandelt het afzonderlijke systeem voor velden in de Inspector.
