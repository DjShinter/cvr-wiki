---
title: BufferReader und BufferWriter
description: "BufferWriter und BufferReader schreiben und lesen Bytefolgen für Netzwerknachrichten und Speicherdateien: genaues Byteformat und mögliche Fehler."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "43a646d50921"
---

Beim Senden von Netzwerknachrichten und Speichern von Dateien werden die Daten als Bytefolge benötigt. `WasmScripting.BufferWriter` schreibt Zahlen, Vektoren, Arrays und Zeichenketten in einen erweiterbaren Bytepuffer, aus dem `WasmScripting.BufferReader` die Werte in derselben Reihenfolge wieder einliest. Beide Typen arbeiten innerhalb des Skripts ohne Aufrufe an das Spiel und funktionieren daher in Welt-, Prop- und Avatarskripten. Eine Überladung von `Networking.SendMessage` nimmt einen `BufferWriter` direkt entgegen.

## API-Elemente [#members]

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

`T` muss ein nicht verwalteter Typ sein. Dazu gehören Zahlen, `bool`, `char`, Enums und einfache Structs wie `Vector3`, `Quaternion` und `Color`. Objektverweise wie `Player` oder `GameObject` lassen sich nicht schreiben und wären auf einem anderen Client ohnehin bedeutungslos. Stattdessen lässt sich ein Wert zur Identifikation des Objekts schreiben, etwa `Player.GetNetworkId()`.

Für die Weitergabe der Bytes ist ausschließlich `writer.Span` vorgesehen. `writer.Buffer` und `writer.Length` sind ungeeignet, da der Puffer aus einem gemeinsamen Pool stammt und meist größer als die geschriebenen Daten ist.

## Byteformat [#byte-layout]

Die Typen und ihre Reihenfolge müssen beim Schreiben und Lesen genau übereinstimmen, da die Bytefolge keine Typinformationen enthält.

| Geschriebener Wert | Bytefolge |
| --- | --- |
| `T` (nicht verwaltet) | `sizeof(T)` Byte in Little-Endian-Bytereihenfolge. Ein `bool` belegt 1 Byte |
| `T?` | `bool`-Flag für das Vorhandensein eines Werts, gegebenenfalls gefolgt von `T` |
| `ReadOnlySpan<T>` | Anzahl der Bytes als `int`, gefolgt von den Bytes |
| `T[]?` | `bool`-Flag für das Vorhandensein eines Werts, gefolgt von den Daten im Span-Format |
| `string?` | `bool`-Flag für das Vorhandensein eines Werts, Anzahl der Bytes als `int`, gefolgt von den kodierten Bytes (UTF-8, sofern keine andere Kodierung angegeben ist) |
| `string[]?` | `bool`-Flag für das Vorhandensein eines Werts, Anzahl der Elemente als `int`, gefolgt von den einzelnen Elementen im Format von `string?` |
| `WriteRaw` | Nur die Bytes, ohne Flag oder Längenangabe |

Spans und Arrays sind in diesem Format nicht austauschbar, da nur Arrays ein Flag für das Vorhandensein eines Werts enthalten. Daten, die als `ReadOnlySpan<T>` geschrieben wurden, müssen daher als `ReadOnlySpan<T>` eingelesen werden. Beim Einlesen als `T[]` würde das zusätzliche Flag erwartet.

Ein Lesezugriff über das Pufferende hinaus löst eine `IndexOutOfRangeException` mit der Meldung `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` aus, wobei die Zahlen dem konkreten Aufruf entsprechen. Eine Nachricht eines anderen Clients kann kürzer als erwartet sein, etwa nach einer Änderung des Formats. Deshalb sollte das Skript vor dem Lesen `Remaining` prüfen oder die Lesezugriffe in einen `try`-Block einschließen und `Exception` abfangen (in einem Debug-Build greift `catch (IndexOutOfRangeException)` nie, siehe [Abfangbare Fehler](index.md#errors-you-can-catch)).

## Senden und Empfangen [#sending-and-receiving]

Dieses in Welten, Props und Avataren nutzbare Skript sendet eine Zustandsnachricht mit Nachrichtentag und liest sie auf den anderen Clients wieder ein.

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

`SendMessage(BufferWriter, ...)` sendet `writer.Span`. Da das Spiel die Bytes während des Aufrufs kopiert, lässt sich der Writer unmittelbar danach freigeben. `Dispose` gibt das Array an den gemeinsamen Pool zurück und entfernt den Verweis des Writers darauf. Anschließend darf der Writer nicht mehr verwendet werden.

`BufferReader` ist ein `ref struct` und lässt sich daher weder in einem Feld speichern noch per Boxing in ein Objekt umwandeln. Auch über ein `await` hinweg darf er nicht erhalten bleiben. Der Reader wird im Ereignishandler angelegt, die Lesevorgänge dort abgeschlossen und die benötigten Daten in gewöhnliche Felder kopiert. Auch der Span mit den Nachrichtendaten ist nur während des Ereignishandlers gültig.

## Puffer vergrößern, Schreibposition zurücksetzen und Bytes reservieren [#growing-rewinding-and-reserving]

Der Writer beginnt mit einem Array von mindestens `initialSize` Byte. Würde ein Schreibvorgang dessen Ende erreichen, bezieht er ein Array mit der doppelten benötigten Größe aus dem Pool, kopiert den bisherigen Inhalt und gibt das alte Array zurück. Durch Festlegen von `initialSize` auf die Größe einer typischen Nachricht lassen sich diese Kopiervorgänge vermeiden.

Durch Setzen von `Position` wird die Position des nächsten Schreibvorgangs verschoben. Da `Span` stets an `Position` endet, verkürzt das Zurücksetzen der Position die zu sendenden Daten. `Advance(int byteCount)` überspringt Bytes, ohne sie zu löschen. Da ein Array aus dem Pool noch alte Daten enthalten kann, müssen übersprungene Bytes explizit beschrieben werden, etwa mit einer Längenangabe, sobald die Länge feststeht.

Netzwerknachrichten sollten klein bleiben. Das Spiel verwirft einzelne Nachrichten von mehr als 8113 Byte sowie Nachrichten, durch die die Sendewarteschlange 262144 Byte überschreiten würde, ohne Fehlermeldung (siehe [Netzwerk](../networking.md)).

## Dateien speichern [#saving-files]

Da `FileStorage.WriteFile(string, Span<byte>)` denselben Span entgegennimmt, eignet sich der Writer auch für Speicherdateien einer Welt.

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

Eine wie im Beispiel zuerst geschriebene Versionsnummer ermöglicht es späteren Versionen der Welt, auch alte Speicherdateien zu lesen. Voraussetzung ist die Freigabe des Dateispeichers durch den Spieler. Im aktuellen Spiel-Build erfordert der erste Aufruf von `WriteFile` mit einem neuen Dateinamen außerdem `FileStorageReadRawFiles`. Die Berechtigungen und Speicherkontingente sind unter [Dateispeicher](../file-storage.md) beschrieben.

## Verwandte Themen [#related]

Weitere Informationen stehen unter [Netzwerk](../networking.md) und [Dateispeicher](../file-storage.md). Unter [Serialisierung](../serialization.md) ist die davon unabhängige Serialisierung von Feldern im Inspector beschrieben.
