---
title: BufferReader og BufferWriter
description: "WasmScripting.BufferWriter og BufferReader pakker værdier som byte og læser dem tilbage til brug i netværksbeskeder og gemmefiler, med det nøjagtige byteformat og de fejl, de kan udløse."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "e1973bff8162"
---

Når et script sender en netværksbesked eller gemmer en fil, skal dataene være kodet som byte. `WasmScripting.BufferWriter` pakker tal, vektorer, arrays og strenge i en bytebuffer, der kan vokse efter behov, og `WasmScripting.BufferReader` læser dem tilbage i samme rækkefølge. Begge arbejder i selve scriptet uden at kalde spillet, så de virker i verdensscripts, propscripts og avatarscripts. En overbelastning af `Networking.SendMessage` tager desuden en `BufferWriter` direkte som argument.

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

`T` skal være en ikke-administreret type: tal, `bool`, `char`, enumtyper og simple structs som `Vector3`, `Quaternion` og `Color`. Objektreferencer som `Player` eller `GameObject` kan ikke skrives og ville under alle omstændigheder være meningsløse på en anden klient. Skriv i stedet en værdi, der identificerer objektet, f.eks. `Player.GetNetworkId()`.

Send dataene videre med `writer.Span`. Undgå `writer.Buffer` og `writer.Length`, fordi bufferen er lånt fra en fælles pulje og normalt rummer mere end de skrevne data.

## Byteformat [#byte-layout]

Afsender- og modtagerkoden skal bruge samme typer i samme rækkefølge, da selve dataene ikke indeholder oplysninger om typerne.

| Skrevet værdi | Byte |
| --- | --- |
| `T` (ikke-administreret type) | `sizeof(T)` byte i little-endian-byteorden. En `bool` fylder 1 byte |
| `T?` | Et `bool`-flag, der angiver, om der er en værdi, efterfulgt af `T`, hvis der er en |
| `ReadOnlySpan<T>` | Antallet af byte som `int` efterfulgt af de enkelte byte |
| `T[]?` | Et `bool`-flag for, om der er en værdi, efterfulgt af data i spanformat |
| `string?` | Et `bool`-flag for, om der er en værdi, antallet af byte som `int` og derefter de kodede byte (UTF-8, medmindre du angiver en anden kodning) |
| `string[]?` | Et `bool`-flag for, om der er en værdi, antallet af elementer som `int` og derefter hvert element i formatet for `string?` |
| `WriteRaw` | Selve dataene uden flag eller længde |

Et span og et array kan ikke bruges i flæng, fordi kun arrayformatet har et flag for, om der er en værdi. Hvis du skriver et `ReadOnlySpan<T>`, skal du også læse værdien som `ReadOnlySpan<T>`, ikke som `T[]`.

Ved læsning ud over slutningen kaster læseren `IndexOutOfRangeException` med meddelelsen `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` (med de aktuelle tal). En besked fra en anden klient kan være kortere end forventet, f.eks. efter en ændring af formatet. Kontrollér derfor `Remaining`, før du læser, eller anbring læsningerne i en `try`-blok, og fang `Exception` (i et debugbuild matches en `catch (IndexOutOfRangeException)` aldrig, se [Fejl, som scriptet kan fange](index.md#errors-you-can-catch)).

## Afsendelse og modtagelse [#sending-and-receiving]

Dette script virker i verdener, på props og på avatarer. Det sender en tilstandsbesked med en mærkeværdi og læser den på de andre klienter:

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

`SendMessage(BufferWriter, ...)` sender `writer.Span`, og spillet kopierer dataene under kaldet, så skriveren kan frigives umiddelbart efter. `Dispose` leverer arrayet tilbage til den fælles pulje og fjerner skriverens reference til det. Brug derfor ikke skriveren efterfølgende.

`BufferReader` er en `ref struct`, så den kan hverken gemmes i et felt, bokses eller bevares hen over `await`. Opret læseren i hændelsesmetoden, læs hele beskeden dér, og kopiér de nødvendige værdier til almindelige felter. Selve beskedens span er også kun gyldigt under hændelsesmetoden.

## Udvidelse, tilbagespoling og pladsreservation [#growing-rewinding-and-reserving]

Skriveren begynder med et array på mindst `initialSize` byte. Hvis en skrivning vil nå til enden, låner skriveren et array, der er dobbelt så stort som nødvendigt, kopierer indholdet over og leverer det gamle array tilbage. Sæt `initialSize` til størrelsen på en typisk besked for at undgå den ekstra kopiering.

Med `Position` kan du ændre, hvor den næste skrivning sker. `Span` slutter altid ved `Position`, så hvis du flytter positionen tilbage, bliver de sendte data kortere. `Advance(int byteCount)` springer byte over uden at nulstille dem. Puljen kan levere et array med gamle data, så udfyld selv de oversprungne byte, f.eks. ved at skrive en længde dér, når du kender den.

Hold netværksbeskederne små. Spillet kasserer uden fejlmeddelelse enhver besked på over 8113 byte samt enhver besked, der ville få afsendelseskøen til at overstige 262144 byte (se [Netværk](../networking.md)).

## Lagring af filer [#saving-files]

`FileStorage.WriteFile(string, Span<byte>)` tager det samme span som argument, så en skriver kan også bruges til gemmefiler i en verden:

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

Skriv et versionsnummer først som i eksemplet, så en senere version af din verden stadig kan læse gamle gemmefiler. Spilleren skal give tilladelsen File Storage, før noget af dette virker. I det aktuelle spilbuild kræver det første kald til `WriteFile` med et nyt filnavn også `FileStorageReadRawFiles`. Se [Fillager](../file-storage.md) for tilladelser og kvoter.

## Relaterede sider [#related]

Se [Netværk](../networking.md) og [Fillager](../file-storage.md). [Serialisering](../serialization.md) beskriver det særskilte system til felter i Inspector.
