---
title: BufferReader und BufferWriter
description: "WasmScripting.BufferWriter schreibt Werte für Netzwerknachrichten und den Dateispeicher als Bytefolgen, die BufferReader wieder einliest."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Zum Senden von Netzwerknachrichten und zum Schreiben von Speicherdateien müssen die Daten als Bytefolge vorliegen. Die Klasse `WasmScripting.BufferWriter` schreibt nicht verwaltete Werte, Arrays und Zeichenketten in einen Bytepuffer, den sie aus einem Pool bezieht und bei Bedarf vergrößert. Mit `WasmScripting.BufferReader`, einem `ref struct`, lassen sich die Werte in derselben Reihenfolge wieder einlesen.

Beide Typen arbeiten ausschließlich im WASM-Modul und kommen ohne Hostaufrufe aus. Eine Überladung von `Networking.SendMessage` nimmt einen `BufferWriter` direkt entgegen. Der frühere Typ `BufferReaderWriter`, der beide Funktionen vereinte, ist entfallen.

## Öffentliche API [#shape]

Die folgenden Deklarationen zeigen die öffentliche Schnittstelle von `WasmScripting.BufferWriter` und `WasmScripting.BufferReader`.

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

Für die Übergabe der geschriebenen Bytes ist `writer.Span` vorgesehen, weil die Eigenschaft genau den beschriebenen Bereich abdeckt. `writer.Buffer` und `writer.Length` sind dafür ungeeignet. Das Array `Buffer` stammt aus einem Pool und reicht meist über den beschriebenen Bereich hinaus.

## Übertragungsformat [#wire-format]

Da Writer und Reader dieselbe Bytefolge verarbeiten, müssen die Typen und ihre Reihenfolge beim Senden und Empfangen genau übereinstimmen. Die Tabelle zeigt das Format je nach geschriebenem Wert.

| Geschriebener Wert | Bytefolge |
| --- | --- |
| `T` (nicht verwaltet) | `sizeof(T)` unveränderte Bytes in der Bytereihenfolge des Hosts (Little Endian in WASM) |
| `T?` | `bool`-Flag für das Vorhandensein eines Werts, gefolgt von `T`, sofern der Wert vorliegt |
| `ReadOnlySpan<T>` | Anzahl der Bytes als `int`, gefolgt von den unveränderten Bytes |
| `T[]?` | `bool`-Flag für das Vorhandensein eines Werts, bei vorhandenem Array gefolgt von den Daten im Span-Format |
| `string?` | `bool`-Flag für das Vorhandensein eines Werts, bei vorhandener Zeichenkette gefolgt von der Anzahl der Bytes als `int` und den kodierten Bytes (standardmäßig UTF-8) |
| `string[]?` | `bool`-Flag für das Vorhandensein eines Werts, bei vorhandenem Array gefolgt von der Anzahl der Elemente als `int` und den einzelnen Zeichenketten |
| `WriteRaw` | Unveränderte Bytes ohne Präfix |

Spans und Arrays sind in diesem Format nicht austauschbar, weil nur bei Arrays ein Flag für das Vorhandensein eines Werts vorangestellt wird. Daten, die als `ReadOnlySpan<T>` geschrieben wurden, müssen daher auch als `ReadOnlySpan<T>` eingelesen werden. Beim Einlesen als `T[]` würde das zusätzliche Flag erwartet.

Ein Lesezugriff über das Ende des Puffers hinaus löst eine `IndexOutOfRangeException` aus, die die Leseposition und die Anzahl der verbleibenden Bytes angibt.

## Schreiben und Senden [#writing-and-sending]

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

`SendMessage(BufferWriter, ...)` reicht `writer.Span` weiter. Da der Host die Bytes noch während des Aufrufs aus dem Gastspeicher kopiert, lässt sich der Writer unmittelbar danach freigeben. Sobald `Dispose` das Array an `ArrayPool<byte>.Shared` zurückgegeben hat, darf der Writer nicht mehr verwendet werden.

## Lesen [#reading]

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

Da `BufferReader` ein `ref struct` ist, lässt sich der Reader weder in einem Feld ablegen noch per Boxing in ein Objekt umwandeln. Er darf auch über ein `await` oder `yield` hinweg nicht erhalten bleiben. Der Ereignishandler legt den Reader deshalb selbst an und schließt das Einlesen noch vor seiner Rückkehr ab. Für spätere Zugriffe werden die eingelesenen Werte in gewöhnliche Felder kopiert.

## Puffergröße und Kapazität [#growth-and-capacity]

Der Writer bezieht zunächst einen Puffer von `initialSize` Byte aus dem Pool. Würde ein Schreibvorgang das Pufferende erreichen, bezieht der Writer ein Array mit der doppelten benötigten Kapazität, kopiert den bisherigen Inhalt und gibt das alte Array an den Pool zurück. Diese Kopiervorgänge lassen sich vermeiden, wenn `initialSize` auf die Größe einer typischen Nachricht eingestellt wird.

Netzwerknachrichten sollten klein bleiben, da der Host einzelne Nachrichten mit mehr als 8113 Byte verwirft und die Warteschlange je VM auf 262144 Byte begrenzt. Einzelheiten stehen unter [Netzwerk](../networking.md).

## Dateispeicher [#file-storage]

Da `FileStorage.WriteFile(string, Span<byte>)` denselben Span entgegennimmt, eignet sich der Writer auch für Speicherdateien.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Die geltenden Berechtigungen und Speicherkontingente sind unter [Dateispeicher](../file-storage.md) beschrieben.

## Verwandte Themen [#related]

Weitere Informationen stehen unter [Netzwerk](../networking.md) und [Dateispeicher](../file-storage.md). Das eigenständige System für die Serialisierung von Feldern im Inspector ist unter [Serialisierung](../serialization.md) beschrieben.
