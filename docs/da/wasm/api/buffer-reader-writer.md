---
title: BufferReader og BufferWriter
description: "WasmScripting.BufferWriter og BufferReader skriver værdier til en bytebuffer og læser dem tilbage til brug i netværksbeskeder og fillageret."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Når et script sender en netværksbesked eller skriver en gemmefil, skal dataene være kodet som byte. Klassen `WasmScripting.BufferWriter` låner et array fra en pulje og bruger det som en bytebuffer, der kan vokse efter behov. Den pakker ikke-administrerede værdier, arrays og strenge i bufferen, og `WasmScripting.BufferReader` er en `ref struct`, der læser værdierne tilbage i samme rækkefølge. Begge typer arbejder udelukkende i WASM-modulet uden værtskald, og en overbelastning af `Networking.SendMessage` tager en `BufferWriter` direkte som argument. Den tidligere kombinerede type `BufferReaderWriter` er fjernet.

## Offentlige medlemmer [#shape]

Deklarationerne viser de offentlige medlemmer af `WasmScripting.BufferWriter` og `WasmScripting.BufferReader`.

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

Send dataene videre med `writer.Span`, der kun omfatter de byte, scriptet har skrevet. `writer.Buffer` og `writer.Length` giver henholdsvis hele arrayet og dets kapacitet. `Buffer` er lånt fra en pulje og rummer normalt mere end de skrevne data.

## Dataformat [#wire-format]

Læseren og skriveren bruger formaterne i tabellen, så modtagerkoden skal læse nøjagtig de samme typer i den rækkefølge, afsenderkoden har skrevet dem.

| Værdi | Byteformat |
| --- | --- |
| `T` (ikke-administreret type) | `sizeof(T)` rå byte i værtens byteorden (little-endian i WASM) |
| `T?` | Et `bool`-flag, som viser, om `T` følger efter |
| `ReadOnlySpan<T>` | Antallet af byte som `int` efterfulgt af de rå byte |
| `T[]?` | Et `bool`-flag for, om der er en værdi, efterfulgt af data i spanformat |
| `string?` | Et `bool`-flag for, om der er en værdi, efterfulgt af antallet af byte som `int` og de kodede byte (som standard i UTF-8) |
| `string[]?` | Et `bool`-flag for, om der er en værdi, efterfulgt af antallet af elementer som `int` og de enkelte strenge |
| `WriteRaw` | Selve dataene, uden præfiks |

Et array og et span har forskellige formater, fordi kun arrayformatet har et flag for, om der er en værdi. Skriver du et `ReadOnlySpan<T>`, skal værdien derfor også læses som `ReadOnlySpan<T>`. Typen `T[]` læses efter arrayformatet.

Ved læsning ud over bufferens slutning udløser læseren `IndexOutOfRangeException` med den aktuelle position og antallet af byte tilbage i bufferen.

## Skrivning og afsendelse [#writing-and-sending]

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

`SendMessage(BufferWriter, ...)` videresender `writer.Span`, og fordi værten kopierer de skrevne byte fra gæstens hukommelse under kaldet, kan skriveren frigives umiddelbart efter. `Dispose` leverer arrayet tilbage til `ArrayPool<byte>.Shared`, så skriveren må derefter ikke bruges igen.

## Læsning af data [#reading]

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

Da `BufferReader` er en `ref struct`, kan læseren hverken gemmes i et felt, bokses eller bevares hen over `await` eller `yield`. Opret derfor læseren i hændelsesmetoden for den modtagne besked, og læs hele beskeden dér. Kopiér værdierne til almindelige felter, hvis du skal bruge dem senere.

## Udvidelse og kapacitet [#growth-and-capacity]

Skriveren låner først `initialSize` byte. Hvis en skrivning vil nå til enden af arrayet, låner skriveren et nyt array med dobbelt så meget plads som nødvendigt, kopierer indholdet over og leverer det gamle array tilbage til puljen. Sæt `initialSize` til størrelsen på en typisk besked for at undgå den ekstra kopiering.

Hold netværksbeskederne små, da værten kasserer beskeder på over 8113 byte og begrænser køen for hver virtuel maskine til 262144 byte. Størrelsesgrænserne er beskrevet under [Netværk](../networking.md).

## Fillager [#file-storage]

Skriveren kan også bruges til gemmefiler, fordi `FileStorage.WriteFile(string, Span<byte>)` tager det samme span som argument.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Tilladelser og kvoter er beskrevet under [Fillager](../file-storage.md).

## Relaterede sider [#related]

Se også [Netværk](../networking.md) og [Fillager](../file-storage.md). Felter i Inspector serialiseres af et særskilt system, som er beskrevet under [Serialisering](../serialization.md).
