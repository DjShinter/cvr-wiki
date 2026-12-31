---
title: BufferReader и BufferWriter
description: "BufferWriter и BufferReader упаковывают значения в байты и читают их для сетевых сообщений и файлов сохранения. Точный формат байтов и ошибки."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "43a646d50921"
---

Для отправки сетевого сообщения или сохранения файла данные нужно представить в виде байтов. `WasmScripting.BufferWriter` записывает числа, векторы, массивы и строки в расширяемый буфер байтов, а `WasmScripting.BufferReader` считывает их в том же порядке. Оба работают внутри скрипта без вызовов игры, поэтому доступны в скриптах миров, предметов и аватаров. Одна из перегрузок `Networking.SendMessage` принимает `BufferWriter` напрямую.

## Члены типов [#members]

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

`T` должен быть неуправляемым типом. Подходят числа, `bool`, `char`, перечисления и простые структуры, такие как `Vector3`, `Quaternion` и `Color`. Ссылки на объекты вроде `Player` или `GameObject` записать нельзя, да и на другом клиенте они не имели бы смысла. Запишите значение, по которому можно идентифицировать объект, например `Player.GetNetworkId()`.

Для передачи байтов используйте `writer.Span`. Свойства `writer.Buffer` и `writer.Length` для этого не подходят, поскольку буфер берётся из общего пула и обычно длиннее записанных данных.

## Формат байтов [#byte-layout]

Код записи и чтения должен использовать одни и те же типы в одном порядке, поскольку сами байты не содержат сведений о типах.

| Записываемое значение | Байты |
| --- | --- |
| `T` (неуправляемый тип) | `sizeof(T)` байт, от младшего к старшему. Тип `bool` занимает 1 байт |
| `T?` | Флаг наличия значения типа `bool`, затем `T`, если значение есть |
| `ReadOnlySpan<T>` | Число байтов типа `int`, затем сами байты |
| `T[]?` | Флаг наличия значения типа `bool`, затем данные в формате диапазона |
| `string?` | Флаг наличия значения типа `bool`, число байтов типа `int`, затем байты строки (в UTF-8, если не указана другая кодировка) |
| `string[]?` | Флаг наличия значения типа `bool`, число элементов типа `int`, затем каждый элемент в формате `string?` |
| `WriteRaw` | Только байты, без флага и длины |

Диапазоны и массивы невзаимозаменяемы: только массив содержит флаг наличия значения. Если данные записаны как `ReadOnlySpan<T>`, считывайте их как `ReadOnlySpan<T>`. Тип `T[]` здесь не подходит.

При чтении за пределами буфера возникает исключение `IndexOutOfRangeException` с сообщением `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` (с соответствующими числами). Сообщение от другого клиента может оказаться короче ожидаемого, например после изменения формата. Проверяйте `Remaining` перед чтением или поместите операции чтения в блок `try` и перехватывайте `Exception` (в отладочной сборке обработчик `catch (IndexOutOfRangeException)` никогда не срабатывает, см. [Перехватываемые ошибки](index.md#errors-you-can-catch)).

## Отправка и приём [#sending-and-receiving]

Этот скрипт работает в мирах, предметах и аватарах. Он отправляет сообщение о состоянии с меткой и считывает его на других клиентах.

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

Вызов `SendMessage(BufferWriter, ...)` отправляет данные из `writer.Span`, а игра копирует байты в ходе вызова, поэтому объект записи можно освободить сразу после отправки. Метод `Dispose` возвращает массив в общий пул и убирает ссылку на него из объекта записи. После этого пользоваться объектом записи нельзя.

Тип `BufferReader` объявлен как `ref struct`, поэтому его нельзя хранить в поле, упаковывать в объект или сохранять между приостановкой и продолжением выполнения через `await`. Создайте его внутри обработчика, завершите чтение там же и скопируйте нужные данные в обычные поля. Сам диапазон байтов сообщения также действителен только во время работы обработчика.

## Расширение буфера, возврат к предыдущей позиции и резервирование места [#growing-rewinding-and-reserving]

Объект записи начинает работу с массивом размером не менее `initialSize` байт. Когда при записи не хватает места, он берёт из пула массив вдвое больше необходимого размера, копирует прежнее содержимое и возвращает старый массив. Если задать для `initialSize` обычный размер сообщения, этих копирований можно избежать.

Свойство `Position` задаёт позицию следующей записи, а `Span` всегда заканчивается на `Position`, поэтому при уменьшении позиции сокращается объём отправляемых данных. Метод `Advance(int byteCount)` пропускает байты без очистки. В массиве из пула могут остаться прежние данные, поэтому заполните пропущенные байты самостоятельно, например запишите туда длину после её вычисления.

Старайтесь делать сетевые сообщения небольшими. Игра без ошибки отбрасывает любое сообщение размером более 8113 байт и любое сообщение, из-за которого очередь отправки превысила бы 262144 байта (см. [Сетевой обмен](../networking.md)).

## Сохранение файлов [#saving-files]

Метод `FileStorage.WriteFile(string, Span<byte>)` принимает тот же диапазон, поэтому объект записи подходит и для файлов сохранения в мире.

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

Сначала запишите номер версии, как в примере выше. Тогда более поздняя версия мира сможет прочитать старые сохранения. Для всего этого игрок должен предоставить разрешение на файловое хранилище. В текущей сборке игры для первого вызова `WriteFile` с новым именем также требуется `FileStorageReadRawFiles`. Разрешения и квоты описаны на странице [Файловое хранилище](../file-storage.md).

## См. также [#related]

См. [Сетевой обмен](../networking.md) и [Файловое хранилище](../file-storage.md). Сериализация полей Inspector относится к отдельной системе, описанной на странице [Сериализация](../serialization.md).
