---
title: BufferReader и BufferWriter
description: "WasmScripting.BufferWriter и BufferReader упаковывают данные в байты и читают их обратно. Используйте их для сетевых сообщений и файлового хранилища."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Чтобы отправить сетевое сообщение или записать файл сохранения, сначала представьте данные в виде байтов. Класс `WasmScripting.BufferWriter` берёт массив из пула и при необходимости расширяет буфер. В него можно записать значения неуправляемых типов, массивы и строки. Структура `WasmScripting.BufferReader` имеет тип `ref struct` и читает их в том же порядке. Оба типа работают целиком внутри вашего модуля, без вызовов хоста. У `Networking.SendMessage` есть перегрузка, которая принимает `BufferWriter` напрямую. Старого типа `BufferReaderWriter`, который объединял обе операции, больше нет.

## Публичные члены

Ниже перечислены публичные члены `WasmScripting.BufferWriter` и `WasmScripting.BufferReader`.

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

Для передачи записанных байтов используйте `writer.Span`. Через `writer.Buffer` доступен весь массив, а `writer.Length` сообщает его ёмкость. Массив `Buffer` берётся из пула и обычно длиннее записанных данных.

## Формат данных

При чтении используйте те же типы и тот же порядок, что и при записи. Ниже показано, как каждое значение представлено в байтах.

| Записываемое значение | Байты |
| --- | --- |
| `T` (неуправляемый тип) | `sizeof(T)` байт без преобразования, в порядке байтов хоста (в WASM от младшего к старшему) |
| `T?` | Флаг наличия значения `bool`, затем `T`, если значение есть |
| `ReadOnlySpan<T>` | Число байтов `int`, затем сами байты |
| `T[]?` | Флаг наличия значения `bool`, затем данные в формате диапазона |
| `string?` | Флаг наличия значения `bool`, число байтов `int`, затем байты строки (по умолчанию в UTF-8) |
| `string[]?` | Флаг наличия значения `bool`, число элементов `int`, затем каждая строка по очереди |
| `WriteRaw` | Только сами байты, без префикса |

У массива есть флаг наличия значения, у диапазона его нет. Если вы записали `ReadOnlySpan<T>`, прочитайте данные как `ReadOnlySpan<T>`. При чтении как `T[]` формат не совпадёт.

Попытка прочитать данные за концом буфера вызывает `IndexOutOfRangeException`. В исключении указаны текущая позиция и число оставшихся байтов.

## Запись и отправка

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

`SendMessage(BufferWriter, ...)` передаёт `writer.Span`. Хост копирует байты из памяти модуля WASM прямо во время вызова, поэтому сразу после него буфер можно освободить. `Dispose` возвращает массив в `ArrayPool<byte>.Shared`. После этого пользоваться буфером записи нельзя.

## Чтение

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

`BufferReader` является `ref struct`, поэтому его нельзя хранить в поле класса, упаковывать в объект или сохранять через `await` или `yield`. Создайте его внутри обработчика и там же закончите чтение. Если данные понадобятся позже, скопируйте прочитанные значения в обычные поля.

## Расширение буфера и его ёмкость

Сначала буфер записи берёт из пула массив на `initialSize` байт. Когда очередная запись дошла бы до конца массива, буфер берёт массив вдвое больше требуемого размера, копирует в него данные и возвращает старый массив в пул. Укажите в `initialSize` типичный размер вашего сообщения, чтобы избежать лишнего копирования.

Старайтесь отправлять небольшие сообщения. Хост отбрасывает сообщения размером больше 8113 байт и ограничивает очередь каждой виртуальной машины 262144 байтами. См. [Сетевой обмен](../networking.md).

## Файловое хранилище

`FileStorage.WriteFile(string, Span<byte>)` принимает такой же диапазон байтов, поэтому буфер записи подходит и для файлов сохранения.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Разрешения и квоты описаны на странице [Файловое хранилище](../file-storage.md).

## Связанные страницы

См. [Сетевой обмен](../networking.md) и [Файловое хранилище](../file-storage.md). На странице [Сериализация](../serialization.md) описана отдельная система, которая сохраняет значения полей Inspector.
