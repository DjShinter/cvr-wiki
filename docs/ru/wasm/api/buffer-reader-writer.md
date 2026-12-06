---
title: BufferReader и BufferWriter
description: "WasmScripting.BufferWriter записывает значения в буфер байтов для сетевых сообщений и файлового хранилища, а BufferReader считывает их из буфера."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Для сетевых сообщений и файлов сохранения данные нужно представить в виде байтов. Класс `WasmScripting.BufferWriter` записывает значения неуправляемых типов, массивы и строки в буфер, который берёт из пула и расширяет по мере необходимости. `WasmScripting.BufferReader` объявлен как `ref struct` и считывает эти значения в порядке записи. Оба типа работают целиком внутри модуля WASM без вызовов хоста, а одна из перегрузок `Networking.SendMessage` принимает `BufferWriter` напрямую. Прежний тип `BufferReaderWriter`, объединявший чтение и запись, удалён.

## Публичные члены [#shape]

Ниже приведены объявления публичных конструкторов, свойств и методов `WasmScripting.BufferWriter` и `WasmScripting.BufferReader`.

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

Для передачи данных используйте `writer.Span`, который охватывает только записанные байты. Свойство `writer.Buffer` возвращает весь массив, а `writer.Length` показывает его ёмкость. Поскольку массив `Buffer` берётся из пула, в нём обычно больше места, чем занимают записанные данные.

## Формат данных [#wire-format]

Код отправителя и получателя должен использовать одни и те же типы в одном и том же порядке, поскольку двоичный формат зависит от типа записываемого значения.

| Записываемое значение | Байты |
| --- | --- |
| `T` (неуправляемый тип) | `sizeof(T)` байт без преобразования, в порядке байтов хоста (в WASM от младшего к старшему) |
| `T?` | Флаг наличия значения `bool`, затем `T`, если значение есть |
| `ReadOnlySpan<T>` | Число байтов `int`, затем сами байты |
| `T[]?` | Флаг наличия значения `bool`, затем данные в формате диапазона |
| `string?` | Флаг наличия значения `bool`, число байтов `int`, затем байты строки (по умолчанию в UTF-8) |
| `string[]?` | Флаг наличия значения `bool`, число элементов `int`, затем каждая строка по очереди |
| `WriteRaw` | Только сами байты, без префикса |

Массив и диапазон в этом формате невзаимозаменяемы, поскольку флаг наличия значения записывается только для массива. Если данные записаны как `ReadOnlySpan<T>`, укажите при чтении тот же тип `ReadOnlySpan<T>`. Формат `T[]` в этом случае не подойдёт.

Если чтение выходит за пределы буфера, возникает `IndexOutOfRangeException` с указанием текущей позиции и числа оставшихся байтов.

## Запись и отправка [#writing-and-sending]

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

`SendMessage(BufferWriter, ...)` передаёт `writer.Span`, а хост копирует байты из памяти модуля WASM в ходе самого вызова, поэтому буфер можно освободить сразу после отправки. После вызова `Dispose` экземпляром пользоваться нельзя, поскольку метод возвращает массив в `ArrayPool<byte>.Shared`.

## Чтение [#reading]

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

Поскольку `BufferReader` объявлен как `ref struct`, экземпляр нельзя хранить в поле, упаковывать в объект или использовать после точки приостановки `await` или `yield`, если он создан до неё. Создайте экземпляр в обработчике, завершите чтение там же и, если данные понадобятся позже, скопируйте прочитанные значения в обычные поля.

## Ёмкость и расширение буфера [#growth-and-capacity]

При создании экземпляр берёт из пула массив на `initialSize` байт. Если предстоящая запись достигнет конца массива, экземпляр берёт из пула массив удвоенного требуемого размера, переносит в него данные и возвращает прежний массив. Чтобы избежать такого копирования, задайте в `initialSize` типичный размер сообщения.

Отправляйте небольшие сообщения, поскольку хост отбрасывает каждое сообщение размером свыше 8113 байт, а очередь каждой виртуальной машины ограничена 262144 байтами. Подробнее об этих ограничениях см. в разделе [Сетевой обмен](../networking.md).

## Файловое хранилище [#file-storage]

Тот же диапазон байтов принимает `FileStorage.WriteFile(string, Span<byte>)`, поэтому буфер можно использовать и для записи файлов сохранения, как в примере ниже.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Сведения о разрешениях и квотах приведены в разделе [Файловое хранилище](../file-storage.md).

## См. также [#related]

О передаче и хранении данных см. [Сетевой обмен](../networking.md) и [Файловое хранилище](../file-storage.md). В разделе [Сериализация](../serialization.md) описана отдельная система, которая сохраняет значения полей окна Inspector.
