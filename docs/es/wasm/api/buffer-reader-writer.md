---
title: BufferReader y BufferWriter
description: "WasmScripting.BufferWriter y BufferReader convierten valores en bytes y los recuperan al leer mensajes de red o bloques de datos almacenados en archivos."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Los mensajes de red y los archivos de guardado requieren datos en bytes. La clase `WasmScripting.BufferWriter` empaqueta valores no administrados, arreglos y cadenas en un búfer de bytes que toma de una reserva de arreglos reutilizables y amplía según sea necesario. `WasmScripting.BufferReader` es un `ref struct` que recupera los valores en el orden en que se escribieron. Ambos funcionan dentro del módulo, sin llamar al anfitrión, y `Networking.SendMessage` ofrece una sobrecarga que admite directamente un `BufferWriter`. El tipo `BufferReaderWriter`, que reunía ambas funciones, ya no existe.

## Miembros públicos [#shape]

Las siguientes declaraciones recogen los miembros públicos de `WasmScripting.BufferWriter` y `WasmScripting.BufferReader`.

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

Para pasar a otra función solo los bytes escritos, se usa `writer.Span` en lugar de `writer.Buffer` o `writer.Length`. El arreglo reutilizable que devuelve `Buffer` suele tener más capacidad de la que ocupan los datos.

## Formato de transmisión [#wire-format]

El lector y el escritor interpretan los bytes según los formatos de la tabla, por lo que el código de envío y el de recepción deben procesar exactamente los mismos tipos en el mismo orden.

| Valor escrito | Bytes |
| --- | --- |
| `T` (no administrado) | `sizeof(T)` bytes sin procesar, en el orden del anfitrión (del byte menos significativo al más significativo en WASM) |
| `T?` | Indicador de presencia de tipo `bool`, seguido del valor `T` si existe |
| `ReadOnlySpan<T>` | Número de bytes en un `int`, seguido de los bytes sin procesar |
| `T[]?` | Indicador de presencia de tipo `bool`, seguido del contenido en formato de span si hay un valor |
| `string?` | Indicador de presencia de tipo `bool`, número de bytes en un `int` y bytes codificados (UTF-8 de forma predeterminada) |
| `string[]?` | Indicador de presencia de tipo `bool`, número de elementos en un `int` y, a continuación, cada cadena |
| `WriteRaw` | Solo los bytes, sin prefijo |

El formato de arreglo incluye un indicador de presencia que el formato de span omite. Por eso, un valor escrito como `ReadOnlySpan<T>` se lee también como `ReadOnlySpan<T>`, ya que una lectura como `T[]` esperaría ese indicador adicional.

Si una lectura excede los datos disponibles, el lector lanza `IndexOutOfRangeException` e indica la posición y cuántos bytes quedan.

## Escritura y envío [#writing-and-sending]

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

`SendMessage(BufferWriter, ...)` pasa `writer.Span` al anfitrión, que copia los bytes de la memoria del módulo durante la llamada, por lo que el escritor se puede liberar en cuanto esta termina. Al liberar el escritor, `Dispose` devuelve el arreglo a `ArrayPool<byte>.Shared` y el escritor ya no se puede utilizar.

## Lectura [#reading]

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

Como `BufferReader` es un `ref struct`, no se puede guardar en un campo, someter a una conversión boxing ni conservar más allá de un `await` o un `yield`. El lector se crea dentro del manejador del mensaje y la lectura se completa allí mismo. Si los datos se necesitan más adelante, se copian los valores leídos a campos normales.

## Capacidad y ampliación del búfer [#growth-and-capacity]

El escritor toma de la reserva un arreglo de `initialSize` bytes. Si una escritura va a alcanzar el final del búfer, toma otro arreglo del doble del tamaño necesario, copia en él el contenido y devuelve el anterior a la reserva. Ajustar `initialSize` al tamaño habitual de los mensajes evita esas copias.

Conviene que los mensajes de red sean pequeños, ya que el anfitrión descarta los que superan los 8113 bytes y limita la cola de cada máquina virtual a 262144 bytes. Estos límites se detallan en [Red](../networking.md).

## Almacenamiento de archivos [#file-storage]

`FileStorage.WriteFile(string, Span<byte>)` admite el mismo span, por lo que el escritor también sirve para crear archivos de guardado.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Los permisos y las cuotas se detallan en [Almacenamiento de archivos](../file-storage.md).

## Temas relacionados [#related]

El envío de mensajes se describe en [Red](../networking.md) y el guardado de datos, en [Almacenamiento de archivos](../file-storage.md). El sistema independiente que serializa los campos del Inspector se describe en [Serialización](../serialization.md).
