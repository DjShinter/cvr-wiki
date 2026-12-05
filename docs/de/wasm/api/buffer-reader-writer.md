---
title: BufferReader und BufferWriter
description: "WasmScripting.BufferWriter und BufferReader schreiben Werte als Bytes und lesen sie wieder ein, etwa für Netzwerknachrichten und Daten im Dateispeicher."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Wenn du eine Netzwerknachricht sendest oder eine Speicherdatei schreibst, brauchst du die Daten als Bytes. `WasmScripting.BufferWriter` schreibt nicht verwaltete Werte, Arrays und Zeichenketten in einen Bytepuffer. Die Klasse leiht sich den Puffer aus einem Pool und vergrößert ihn bei Bedarf. `WasmScripting.BufferReader` ist ein `ref struct`, mit dem du dieselben Werte in derselben Reihenfolge wieder einliest. Beide arbeiten vollständig in deinem Modul und kommen ohne Hostaufrufe aus. `Networking.SendMessage` hat eine Überladung, die einen `BufferWriter` direkt entgegennimmt. Der frühere kombinierte Typ `BufferReaderWriter` ist entfallen.

## Öffentliche Member

Hier siehst du die öffentlichen Member von `WasmScripting.BufferWriter` und `WasmScripting.BufferReader`.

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

Gib die geschriebenen Bytes über `writer.Span` weiter. `writer.Buffer` und `writer.Length` beziehen sich auf das gesamte Array. `Buffer` stammt aus einem Pool und ist meist größer als der Bereich, den du beschrieben hast.

## Datenformat

Beim Lesen und Schreiben gelten die folgenden Formate. Achte darauf, dass Typen und Reihenfolge beim Senden und Empfangen genau übereinstimmen.

| Geschriebener Wert | Bytes |
| --- | --- |
| `T` (nicht verwaltet) | `sizeof(T)` unveränderte Bytes in der Bytereihenfolge des Hosts (Little Endian in WASM) |
| `T?` | `bool`-Flag für das Vorhandensein eines Werts, danach `T`, falls vorhanden |
| `ReadOnlySpan<T>` | Byteanzahl als `int`, danach die unveränderten Bytes |
| `T[]?` | `bool`-Flag für das Vorhandensein eines Werts, danach bei vorhandenem Wert das Format für Spans |
| `string?` | `bool`-Flag für das Vorhandensein eines Werts, bei vorhandenem Wert die Byteanzahl als `int` und die kodierten Bytes (standardmäßig UTF-8) |
| `string[]?` | `bool`-Flag für das Vorhandensein eines Werts, bei vorhandenem Wert die Elementanzahl als `int` und danach die einzelnen Zeichenketten |
| `WriteRaw` | Nur die Bytes, ohne Präfix |

Bei Arrays steht vor den Daten ein Flag, das angibt, ob ein Wert vorhanden ist. Bei Spans fehlt dieses Flag. Wenn du einen `ReadOnlySpan<T>` schreibst, lies ihn auch als `ReadOnlySpan<T>` ein. `T[]` setzt das zusätzliche Flag voraus.

Wenn du über das Ende hinaus liest, löst der Reader eine `IndexOutOfRangeException` aus. Sie enthält die Position und die Anzahl der noch verfügbaren Bytes.

## Schreiben und senden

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

`SendMessage(BufferWriter, ...)` reicht `writer.Span` weiter. Der Host kopiert die Bytes während des Aufrufs aus dem Gastspeicher. Du kannst den Writer also direkt danach freigeben. `Dispose` gibt das Array an `ArrayPool<byte>.Shared` zurück. Danach darfst du den Writer nicht mehr verwenden.

## Lesen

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

Weil `BufferReader` ein `ref struct` ist, kannst du ihn weder in einem Feld ablegen noch per Boxing verpacken. Er darf auch nicht über ein `await` oder `yield` hinweg bestehen bleiben. Erzeuge ihn im Handler und lies dort alle Daten ein. Wenn du später noch auf die Werte zugreifen willst, kopiere sie in normale Felder.

## Wachstum und Kapazität

Der Writer leiht sich zuerst `initialSize` Bytes aus dem Pool. Wenn ein Schreibvorgang das Ende erreichen würde, leiht er sich ein Array mit der doppelten benötigten Größe, kopiert den bisherigen Inhalt und gibt das alte Array zurück. Setze `initialSize` auf die Größe einer typischen Nachricht, um diese Kopiervorgänge zu vermeiden.

Halte Netzwerknachrichten klein. Der Host verwirft einzelne Nachrichten über 8113 Bytes und begrenzt die Warteschlange pro VM auf 262144 Bytes. Siehe [Netzwerk](../networking.md).

## Dateispeicher

`FileStorage.WriteFile(string, Span<byte>)` nimmt denselben Span entgegen. So kannst du den Writer auch für Speicherdateien verwenden.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Unter [Dateispeicher](../file-storage.md) findest du die Berechtigungen und Limits.

## Siehe auch

Siehe [Netzwerk](../networking.md) und [Dateispeicher](../file-storage.md). Unter [Serialisierung](../serialization.md) geht es um das separate System für Inspector-Felder.
