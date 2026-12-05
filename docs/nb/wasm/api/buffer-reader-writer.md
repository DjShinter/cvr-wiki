---
title: BufferReader og BufferWriter
description: "WasmScripting.BufferWriter og BufferReader pakker verdier som byte og leser dem tilbake, slik at du kan sende nettverksmeldinger og lagre binærdata i filer."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Når du sender en nettverksmelding eller skriver en lagringsfil, trenger du dataene som byte. Klassen `WasmScripting.BufferWriter` pakker uadministrerte verdier, tabeller og strenger i en bytebuffer. Den låner bufferen fra et felles lager og utvider den ved behov. `WasmScripting.BufferReader` er en `ref struct` som leser verdiene tilbake i samme rekkefølge. Begge kjører i modulen din uten vertskall, og `Networking.SendMessage` har en overlasting som tar en `BufferWriter` direkte. Den gamle kombinerte typen `BufferReaderWriter` finnes ikke lenger.

## Offentlige medlemmer

Her ser du de offentlige medlemmene i `WasmScripting.BufferWriter` og `WasmScripting.BufferReader`.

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

Bruk `writer.Span` når du sender bytene videre. `writer.Buffer` viser hele tabellen og `writer.Length` angir kapasiteten. `Buffer` er en lånt tabell og er vanligvis større enn datamengden du skrev.

## Overføringsformat

Leseren og skriveren bruker formatene nedenfor. Koden som skriver og koden som leser, må bruke nøyaktig samme typer i samme rekkefølge.

| Verdi som skrives | Byte |
| --- | --- |
| `T` (uadministrert) | `sizeof(T)` rå byte i vertens byterekkefølge (minste signifikante byte først i WASM) |
| `T?` | Et `bool`-flagg som angir om verdien finnes, etterfulgt av `T` hvis den finnes |
| `ReadOnlySpan<T>` | Antall byte som `int`, etterfulgt av de rå bytene |
| `T[]?` | Et `bool`-flagg som angir om verdien finnes, etterfulgt av data i span-format hvis den finnes |
| `string?` | Et `bool`-flagg som angir om verdien finnes. Hvis den finnes, følger antall byte som `int` og de kodede bytene (UTF-8 som standard) |
| `string[]?` | Et `bool`-flagg som angir om verdien finnes. Hvis den finnes, følger antall elementer som `int` og deretter hver streng |
| `WriteRaw` | Bare bytene, uten prefiks |

En span og en tabell har ulike formater. Bare tabellen har et flagg som angir om verdien finnes. Hvis du skriver en `ReadOnlySpan<T>`, må du lese den tilbake som `ReadOnlySpan<T>`. Leser du den som `T[]`, blir formatet feil.

Hvis du leser forbi slutten, får du `IndexOutOfRangeException` med posisjonen og antallet byte som gjenstår.

## Skrive og sende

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

`SendMessage(BufferWriter, ...)` sender `writer.Span` videre, og verten kopierer bytene ut av gjesteminnet under kallet. Dermed kan du frigjøre skriveren straks kallet er ferdig. `Dispose` leverer tabellen tilbake til `ArrayPool<byte>.Shared`, så du kan ikke bruke skriveren etterpå.

## Lese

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

Siden `BufferReader` er en `ref struct`, kan den verken lagres i et felt, bokses eller leve på tvers av `await` eller `yield`. Opprett den i meldingsbehandleren og les ferdig der. Hvis du trenger dataene senere, kopierer du verdiene til vanlige felt.

## Utvidelse og kapasitet

Skriveren låner først `initialSize` byte. Hvis en skriving vil nå slutten av bufferen, låner den en tabell på det dobbelte av nødvendig størrelse, kopierer innholdet over og leverer den gamle tabellen tilbake. Sett `initialSize` til størrelsen på en typisk melding for å slippe slike kopieringer.

Hold nettverksmeldingene små. Verten forkaster enkeltmeldinger over 8113 byte og begrenser køen til 262144 byte per virtuell maskin. Se [Nettverk](../networking.md).

## Fillagring

`FileStorage.WriteFile(string, Span<byte>)` tar imot den samme span-verdien, så du kan bruke skriveren til lagringsfiler også.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Se [Fillagring](../file-storage.md) for tillatelser og kvoter.

## Se også

Se [Nettverk](../networking.md) og [Fillagring](../file-storage.md). [Serialisering](../serialization.md) beskriver det separate systemet som serialiserer felt fra Inspector.
