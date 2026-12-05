---
title: BufferReader og BufferWriter
description: "WasmScripting.BufferWriter og BufferReader pakker værdier som bytes og læser dem igen, så du kan sende netværksbeskeder og gemme data i fillageret."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Når du sender en netværksbesked eller skriver en gemmefil, skal du bruge dine data som bytes. Klassen `WasmScripting.BufferWriter` låner et array fra en pulje og udvider bufferen efter behov. Den pakker ikke-administrerede værdier, arrays og strenge i bufferen. Med `WasmScripting.BufferReader`, som er en `ref struct`, læser du værdierne tilbage i samme rækkefølge. Begge kører helt inde i dit modul uden værtskald, og `Networking.SendMessage` har en overbelastning, der tager en `BufferWriter` direkte. Den gamle type `BufferReaderWriter`, som gjorde begge dele, er fjernet.

## Offentlige medlemmer

Her er de offentlige medlemmer i `WasmScripting.BufferWriter` og `WasmScripting.BufferReader`.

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

Brug `writer.Span`, når du sender de skrevne bytes videre. `writer.Buffer` og `writer.Length` beskriver hele kapaciteten. `Buffer` er et array fra en pulje og er normalt længere end de data, du har skrevet.

## Byteformat

Læseren og skriveren bruger formaterne nedenfor. Koden, der læser, skal derfor bruge præcis de samme typer og den samme rækkefølge som koden, der skriver.

| Skrevet værdi | Bytes |
| --- | --- |
| `T` (ikke-administreret) | `sizeof(T)` rå bytes i værtens byteorden (little-endian i WASM) |
| `T?` | Et `bool`-flag, der angiver, om der er en værdi, fulgt af `T`, hvis værdien findes |
| `ReadOnlySpan<T>` | Antal bytes som `int`, fulgt af de rå bytes |
| `T[]?` | Et `bool`-flag, der angiver, om der er en værdi, fulgt af span-formatet |
| `string?` | Et `bool`-flag, der angiver, om der er en værdi, antal bytes som `int` og de kodede bytes (UTF-8 som standard) |
| `string[]?` | Et `bool`-flag, der angiver, om der er en værdi, antal elementer som `int` og derefter hver streng |
| `WriteRaw` | Kun de rå bytes uden præfiks |

Et array har et flag, der angiver, om der er en værdi. Et span har intet flag. Hvis du skriver et `ReadOnlySpan<T>`, skal du også læse det som `ReadOnlySpan<T>`. Typen `T[]` bruger arrayformatet.

Hvis du forsøger at læse forbi slutningen, kaster læseren `IndexOutOfRangeException` med den aktuelle position og antallet af resterende bytes.

## Skriv og send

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

`SendMessage(BufferWriter, ...)` sender `writer.Span` videre, og værten kopierer de skrevne bytes fra gæstens hukommelse under kaldet. Du kan derfor frigive skriveren lige bagefter. `Dispose` afleverer arrayet til `ArrayPool<byte>.Shared`. Derefter må du ikke bruge skriveren igen.

## Læs data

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

Da `BufferReader` er en `ref struct`, kan du hverken gemme den i et felt, bokse den eller bevare den på tværs af `await` eller `yield`. Opret læseren i den metode, der håndterer beskeden, og læs færdig dér. Hvis du skal bruge dataene senere, så kopiér dem til almindelige felter.

## Udvidelse og kapacitet

Skriveren låner først `initialSize` bytes. Hvis en skrivning vil nå slutningen af arrayet, låner den et array med dobbelt så stor kapacitet som nødvendigt, kopierer de gamle data og afleverer det gamle array til puljen. Sæt `initialSize` til størrelsen på en typisk besked, hvis du vil undgå de kopieringer.

Hold netværksbeskederne små. Værten kasserer enkeltbeskeder på over 8113 bytes, og køen kan højst rumme 262144 bytes pr. virtuel maskine. Se [Netværk](../networking.md).

## Fillager

`FileStorage.WriteFile(string, Span<byte>)` tager det samme span, så du kan også bruge skriveren til gemmefiler.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Se [Fillager](../file-storage.md) for tilladelser og kvoter.

## Relaterede sider

Se [Netværk](../networking.md) og [Fillager](../file-storage.md). Siden om [Serialisering](../serialization.md) beskriver det særskilte system til serialisering af felter i Inspector.
