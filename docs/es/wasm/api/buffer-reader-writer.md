---
title: BufferReader y BufferWriter
description: "BufferWriter y BufferReader empaquetan y recuperan datos en bytes para mensajes de red y archivos de guardado: formato exacto de los bytes y errores."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "43a646d50921"
---

Para enviar un mensaje de red o guardar un archivo, los datos deben estar en forma de bytes. `WasmScripting.BufferWriter` empaqueta números, vectores, arreglos y cadenas en un búfer de bytes de capacidad ampliable, y `WasmScripting.BufferReader` recupera los valores en el mismo orden. Ambos se ejecutan dentro del script sin llamar al juego, por lo que funcionan en scripts de mundo, prop y avatar. Además, `Networking.SendMessage` tiene una sobrecarga que admite directamente un `BufferWriter`.

## Miembros [#members]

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

`T` debe ser un tipo no administrado, como los tipos numéricos, `bool`, `char`, las enumeraciones y las estructuras simples como `Vector3`, `Quaternion` y `Color`. Las referencias a objetos como `Player` o `GameObject` no se pueden escribir y tampoco tendrían sentido en otro cliente. En su lugar, se escribe un dato que identifique al objeto, como `Player.GetNetworkId()`.

Para pasar los bytes a otra función se debe usar `writer.Span`, nunca `writer.Buffer` ni `writer.Length`, ya que el búfer se toma de una reserva compartida de arreglos reutilizables y suele tener más capacidad de la que ocupan los datos.

## Formato de los bytes [#byte-layout]

El código de envío y el de lectura deben usar los mismos tipos en el mismo orden, ya que los bytes no contienen información sobre el tipo de dato.

| Valor escrito | Bytes |
| --- | --- |
| `T` (no administrado) | `sizeof(T)` bytes en orden del menos significativo al más significativo (little-endian). Un `bool` ocupa 1 byte |
| `T?` | Indicador de presencia de tipo `bool`, seguido de `T` si hay un valor |
| `ReadOnlySpan<T>` | Número de bytes en un `int`, seguido de los bytes |
| `T[]?` | Indicador de presencia de tipo `bool`, seguido del contenido en formato de span |
| `string?` | Indicador de presencia de tipo `bool`, número de bytes en un `int` y bytes codificados (UTF-8 salvo que se indique otra codificación) |
| `string[]?` | Indicador de presencia de tipo `bool`, número de elementos en un `int` y, a continuación, cada elemento en formato `string?` |
| `WriteRaw` | Solo los bytes, sin indicador ni longitud |

Los spans y los arreglos tienen formatos distintos, ya que solo el arreglo incluye un indicador de presencia. Un valor escrito como `ReadOnlySpan<T>` se debe leer como `ReadOnlySpan<T>` y no como `T[]`.

Una lectura que excede los datos disponibles lanza `IndexOutOfRangeException` con el mensaje `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` (con las cifras correspondientes). Un mensaje de otro cliente puede ser más corto de lo previsto, por ejemplo, después de un cambio de formato. Por eso, conviene comprobar `Remaining` antes de leer o incluir las lecturas en un bloque `try` y capturar `Exception` (en una build de depuración, un `catch (IndexOutOfRangeException)` nunca captura la excepción, véase [Errores que se pueden capturar](index.md#errors-you-can-catch)).

## Envío y recepción [#sending-and-receiving]

Este script funciona en mundos, props y avatares. Envía un mensaje de estado con una etiqueta y lo lee en los demás clientes.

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

`SendMessage(BufferWriter, ...)` envía `writer.Span` y el juego copia los bytes durante la llamada, de modo que el escritor se puede liberar en cuanto termina. `Dispose` devuelve el arreglo a la reserva compartida y elimina la referencia que tenía el escritor, que ya no se puede utilizar.

Como `BufferReader` es un `ref struct`, no se puede guardar en un campo, someter a una conversión boxing ni conservar más allá de un `await`. El lector se crea dentro del manejador del mensaje y la lectura se completa allí mismo. Los datos que se necesiten después se copian a campos normales. El span del mensaje también es válido únicamente durante la ejecución del manejador.

## Ampliación, retroceso y reserva de espacio [#growing-rewinding-and-reserving]

El escritor empieza con un arreglo de al menos `initialSize` bytes. Si una escritura va a alcanzar el final del búfer, toma de la reserva un arreglo del doble del tamaño necesario, copia en él el contenido anterior y devuelve el arreglo antiguo. Ajustar `initialSize` al tamaño habitual de los mensajes evita esas copias.

Al modificar `Position` se cambia la posición de la siguiente escritura. Como `Span` siempre termina en `Position`, retroceder acorta los datos que se envían. `Advance(int byteCount)` salta bytes sin borrarlos. La reserva puede entregar un arreglo con datos antiguos, por lo que el script debe rellenar los bytes omitidos, por ejemplo, escribiendo allí una longitud cuando ya se conoce.

Conviene que los mensajes de red sean pequeños. El juego descarta sin error cualquier mensaje individual que supere los 8113 bytes y cualquier mensaje que haga que la cola de envío supere los 262144 bytes (véase [Red](../networking.md)).

## Guardado de archivos [#saving-files]

`FileStorage.WriteFile(string, Span<byte>)` admite el mismo span, por lo que el escritor también sirve para crear archivos de guardado en un mundo.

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

Si se escribe primero un número de versión, como en el ejemplo, una versión posterior del mundo aún puede leer los archivos de guardado antiguos. Para que funcione, el jugador debe conceder el permiso de almacenamiento de archivos. En la versión actual del juego, la primera llamada a `WriteFile` con un nombre nuevo también requiere `FileStorageReadRawFiles`. Los permisos y las cuotas se detallan en [Almacenamiento de archivos](../file-storage.md).

## Temas relacionados [#related]

Véanse [Red](../networking.md) y [Almacenamiento de archivos](../file-storage.md). En [Serialización](../serialization.md) se describe el sistema independiente de serialización de los campos del Inspector.
