---
title: BufferReader og BufferWriter
description: "WasmScripting.BufferWriter skriver verdier til en bytebuffer for nettverksmeldinger og lagringsfiler, mens BufferReader leser verdiene ut igjen."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Når et skript skal sende en nettverksmelding eller skrive en lagringsfil, trenger det dataene som byte. Klassen `WasmScripting.BufferWriter` pakker uadministrerte verdier, tabeller og strenger i en bytebuffer som den låner fra en tabellpool og utvider ved behov. Leseren `WasmScripting.BufferReader` er en `ref struct` som henter ut verdiene i samme rekkefølge som de ble skrevet. Begge typene kjører i sin helhet i skriptmodulen uten vertskall, og en overlastet variant av `Networking.SendMessage` tar imot en `BufferWriter` direkte. Den tidligere typen `BufferReaderWriter`, som både leste og skrev, er fjernet.

## Offentlige medlemmer [#shape]

Deklarasjonene viser de offentlige medlemmene i `WasmScripting.BufferWriter` og `WasmScripting.BufferReader`.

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

Bruk `writer.Span` når du ene skal videre, siden denne egenskapen bare dekker dataene som faktisk er skrevet. `writer.Buffer` gir hele tabellen, og `writer.Length` oppgir kapasiteten. Tabellen i `Buffer` kommer fra en tabellpool og har som regel plass til mer enn det som er skrevet.

## Overføringsformat [#wire-format]

Skriveren legger dataene i bufferen slik tabellen viser, og leseren tolker dem etter samme format. Derfor må koden på begge sider bruke nøyaktig de samme typene i samme rekkefølge.

| Verdi som skrives | Byte |
| --- | --- |
| `T` (uadministrert type) | `sizeof(T)` byte i råformat, med vertens byterekkefølge (minst signifikante byte først i WASM) |
| `T?` | Et `bool`-flagg som angir om verdien finnes. Bare hvis den finnes, følger `T` |
| `ReadOnlySpan<T>` | Bytelengden som `int`, deretter bytene i råformat |
| `T[]?` | Et `bool`-flagg som angir om tabellen finnes. Hvis den finnes, følger dataene i samme format som på raden over |
| `string?` | Et `bool`-flagg som angir om strengen finnes. Hvis den finnes, følger bytelengden som `int` og deretter de kodede bytene (UTF-8 som standard) |
| `string[]?` | Et `bool`-flagg som angir om tabellen finnes. Hvis den finnes, følger antallet elementer som `int` og deretter strengene én for én |
| `WriteRaw` | Bytene direkte, uten prefiks |

Bare tabellformatet har et flagg som angir om verdien finnes. Har du skrevet en `ReadOnlySpan<T>`, må du derfor bruke `ReadOnlySpan<T>` også ved lesing, siden `T[]` forventer flagget først.

Ved forsøk på å lese forbi slutten kaster leseren `IndexOutOfRangeException`, som oppgir posisjonen og hvor mange byte som gjenstår.

## Skriving og sending [#writing-and-sending]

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

`SendMessage(BufferWriter, ...)` sender `writer.Span` videre, og siden verten kopierer bytene ut av gjesteminnet i løpet av kallet, kan skriveren frigjøres så snart kallet er ferdig. `Dispose` gir tabellen tilbake til `ArrayPool<byte>.Shared`, så skriveren må ikke brukes etterpå.

## Lesing [#reading]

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

Fordi `BufferReader` er en `ref struct`, kan den verken lagres i et felt, bokses eller brukes både før og etter `await` eller `yield`. Opprett leseren i meldingsbehandleren og fullfør lesingen der. Trenger du verdiene senere, kopierer du dem til vanlige felt.

## Utvidelse og kapasitet [#growth-and-capacity]

Skriveren starter med å låne en buffer på `initialSize` byte. Hvis dataene som skal skrives, vil nå slutten av bufferen, låner skriveren en tabell som er dobbelt så stor som nødvendig, kopierer innholdet over og leverer tilbake den gamle tabellen. Sett `initialSize` til størrelsen på en typisk melding for å slippe denne kopieringen.

Hold nettverksmeldingene små, for verten forkaster enkeltmeldinger på mer enn 8113 byte og begrenser meldingskøen til 262144 byte per virtuell maskin. Grensene er beskrevet i [Nettverk](../networking.md).

## Fillagring [#file-storage]

`FileStorage.WriteFile(string, Span<byte>)` tar imot det samme utsnittet av bufferen, slik at du også kan bruke skriveren til lagringsfiler.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Tillatelsene og kvotene er beskrevet i [Fillagring](../file-storage.md).

## Relaterte sider [#related]

Du finner mer om de to bruksområdene i [Nettverk](../networking.md) og [Fillagring](../file-storage.md). Siden om [serialisering](../serialization.md) dekker det separate systemet for serialisering av felt i Inspector.
