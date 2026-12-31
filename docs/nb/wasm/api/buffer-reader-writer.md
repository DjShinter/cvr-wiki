---
title: BufferReader og BufferWriter
description: "BufferWriter og BufferReader pakker verdier i byte og leser dem tilbake for nettverksmeldinger og lagringsfiler, med nøyaktig byteformat og feil."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "43a646d50921"
---

Når et skript sender en nettverksmelding eller lagrer en fil, trenger det dataene som byte. `WasmScripting.BufferWriter` pakker tall, vektorer, tabeller og strenger i en bytebuffer som utvides ved behov, mens `WasmScripting.BufferReader` leser verdiene i samme rekkefølge. Begge kjører i selve skriptet uten å kalle spillet og virker derfor i verdensskript, propskript og avatarskript. En overlastet variant av `Networking.SendMessage` tar imot en `BufferWriter` direkte.

## Medlemmer [#members]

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

`T` må være en uadministrert type, som tall, `bool`, `char`, enum-typer og enkle strukturer som `Vector3`, `Quaternion` og `Color`. Objektreferanser som `Player` og `GameObject` kan ikke skrives, og ville uansett ikke gitt mening på en annen klient. Skriv heller en verdi som identifiserer objektet, for eksempel `Player.GetNetworkId()`.

Bruk `writer.Span` når bytene skal videre, aldri `writer.Buffer` eller `writer.Length`. Skriveren låner bufferen fra en felles pool, og bufferen er vanligvis større enn datamengden.

## Byteformat [#byte-layout]

Koden som sender og leser dataene, må bruke de samme typene i samme rekkefølge, fordi bytene i seg selv ikke angir hvilke typer de representerer.

| Verdi som skrives | Byte |
| --- | --- |
| `T` (uadministrert type) | `sizeof(T)` byte, med minst signifikante byte først (little-endian). En `bool` opptar 1 byte |
| `T?` | Et `bool`-flagg som angir om verdien finnes, deretter `T` hvis den finnes |
| `ReadOnlySpan<T>` | Antallet byte som `int`, deretter bytene |
| `T[]?` | Et `bool`-flagg som angir om verdien finnes, deretter utsnittsformatet |
| `string?` | Et `bool`-flagg som angir om verdien finnes, antallet byte som `int`, deretter de kodede bytene (UTF-8 med mindre du angir en annen tegnkoding) |
| `string[]?` | Et `bool`-flagg som angir om verdien finnes, antallet elementer som `int`, deretter hvert element i `string?`-format |
| `WriteRaw` | Bare bytene, uten flagg eller lengde |

Tabeller og utsnitt av bufferen bruker ulike formater. Tabellformatet har et flagg som angir om verdien finnes, mens utsnittsformatet ikke har det. Har du skrevet en `ReadOnlySpan<T>`, må du lese den som `ReadOnlySpan<T>` og aldri som `T[]`.

Ved forsøk på å lese forbi slutten kaster leseren `IndexOutOfRangeException` med meldingen `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` (med de aktuelle tallene). En melding fra en annen klient kan være kortere enn forventet, for eksempel hvis du har endret formatet. Kontroller derfor `Remaining` før lesing, eller legg lesingen i en `try`-blokk og fang opp `Exception` (i en debugbuild fanger `catch (IndexOutOfRangeException)` aldri opp unntaket, se [Feil som kan fanges opp](index.md#errors-you-can-catch)).

## Sending og mottak [#sending-and-receiving]

Dette skriptet virker i verdener, propper og avatarer. Det sender en tilstandsmelding med et meldingsmerke og leser den på de andre klientene.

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

`SendMessage(BufferWriter, ...)` sender `writer.Span`, og spillet kopierer bytene i løpet av kallet, slik at skriveren kan frigjøres umiddelbart etterpå. `Dispose` gir tabellen tilbake til den felles poolen og fjerner skriverens referanse til den. Skriveren må derfor ikke brukes etterpå.

`BufferReader` er en `ref struct` og kan dermed verken lagres i et felt, bokses eller brukes både før og etter `await`. Opprett leseren i hendelsesbehandleren, fullfør lesingen der og kopier verdiene du trenger, til vanlige felt. Meldingsutsnittet er også bare gyldig mens hendelsesbehandleren kjører.

## Utvidelse, tilbakespoling og reservering [#growing-rewinding-and-reserving]

Skriveren starter med en tabell på minst `initialSize` byte. Hvis en skriveoperasjon når slutten av tabellen, låner skriveren en tabell som er dobbelt så stor som nødvendig, kopierer innholdet og leverer tilbake den gamle tabellen. Sett `initialSize` til størrelsen på en typisk melding for å spare disse kopieringene.

Når du setter `Position`, flytter du stedet der neste skriveoperasjon begynner. `Span` slutter alltid ved `Position`, så hvis du flytter posisjonen bakover, sendes mindre data. `Advance(int byteCount)` hopper over byte uten å nullstille dem. Tabellen fra poolen kan inneholde gamle data, så fyll inn bytene du hopper over, for eksempel ved å skrive en lengde der når den er kjent.

Hold nettverksmeldingene små. Spillet forkaster uten feilmelding enkeltmeldinger på mer enn 8113 byte og meldinger som ville gjort sendekøen større enn 262144 byte (se [Nettverk](../networking.md)).

## Fillagring [#saving-files]

`FileStorage.WriteFile(string, Span<byte>)` tar imot det samme utsnittet, slik at skriveren også kan brukes til lagringsfiler i en verden.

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

Skriv et versjonsnummer først, som i eksemplet, slik at en senere versjon av verdenen fortsatt kan lese gamle lagringsfiler. Spilleren må gi tillatelse til fillagring før dette virker. I gjeldende spillbuild krever det første kallet til `WriteFile` med et nytt filnavn også `FileStorageReadRawFiles`. Se [Fillagring](../file-storage.md) for tillatelser og kvoter.

## Relaterte sider [#related]

Se [Nettverk](../networking.md) og [Fillagring](../file-storage.md). [Serialisering](../serialization.md) beskriver det separate systemet for felt i Inspector.
