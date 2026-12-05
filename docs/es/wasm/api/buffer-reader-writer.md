---
title: BufferReader y BufferWriter
description: "WasmScripting.BufferWriter y BufferReader permiten empaquetar valores en bytes y volver a leerlos en mensajes de red y bloques de datos para el almacenamiento de archivos."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Para enviar un mensaje de red o escribir un archivo de guardado, necesitas convertir tus datos en bytes. `WasmScripting.BufferWriter` es una clase que empaqueta valores no administrados, arreglos y cadenas de texto en un búfer de bytes reutilizable que puede crecer. `WasmScripting.BufferReader` es una estructura `ref struct` que lee esos valores en el mismo orden. Ambos funcionan íntegramente en tu módulo, sin llamadas al anfitrión. `Networking.SendMessage` tiene una sobrecarga que acepta un `BufferWriter` directamente. El antiguo tipo combinado `BufferReaderWriter` ya no existe.

## Miembros públicos

Estos son los miembros públicos de `WasmScripting.BufferWriter` y `WasmScripting.BufferReader`.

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

Para pasar los bytes a otra función, usa `writer.Span`. Tanto `writer.Buffer` como `writer.Length` corresponden a la capacidad del búfer. `Buffer` es un arreglo reutilizable que suele tener más espacio del que ocupan los datos que escribiste.

## Formato de transmisión

El lector y el escritor usan los formatos de la tabla. El código que envía los datos y el que los recibe deben usar exactamente los mismos tipos en el mismo orden.

| Valor escrito | Bytes |
| --- | --- |
| `T` (no administrado) | `sizeof(T)` bytes sin procesar, en el orden de bytes del anfitrión (little-endian en WASM) |
| `T?` | Indicador `bool` de presencia seguido de `T` si hay un valor |
| `ReadOnlySpan<T>` | Cantidad de bytes como `int`, seguida de los bytes sin procesar |
| `T[]?` | Indicador `bool` de presencia seguido de los datos en formato de span si hay un valor |
| `string?` | Indicador `bool` de presencia, cantidad de bytes como `int` y bytes codificados (UTF-8 por defecto) |
| `string[]?` | Indicador `bool` de presencia, cantidad de elementos como `int` y cada cadena |
| `WriteRaw` | Solo los bytes, sin prefijo |

El formato de arreglo incluye un indicador de presencia que el span omite. Si escribes un `ReadOnlySpan<T>`, léelo también como `ReadOnlySpan<T>`. Una lectura como `T[]` espera ese indicador adicional.

Si intentas leer más allá del final, se lanza `IndexOutOfRangeException` con la posición y la cantidad de bytes restantes.

## Escritura y envío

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

`SendMessage(BufferWriter, ...)` pasa `writer.Span` al anfitrión, que copia los bytes de la memoria del módulo durante la llamada. Puedes liberar el escritor en cuanto termine la llamada. `Dispose` devuelve el arreglo a `ArrayPool<byte>.Shared`, así que deja de usar el escritor a partir de ese momento.

## Lectura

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

Como `BufferReader` es una estructura `ref struct`, no puedes guardarlo en un campo, aplicarle boxing ni mantenerlo activo al pasar por `await` o `yield`. Créalo dentro de la función que recibe el mensaje y termina de leer allí. Si necesitas los datos más adelante, copia lo que leíste a campos normales.

## Crecimiento y capacidad

El escritor empieza por tomar prestado un arreglo de `initialSize` bytes. Si una escritura va a alcanzar el final del búfer, toma prestado otro arreglo con el doble del tamaño necesario, copia el contenido anterior y devuelve el arreglo antiguo. Para evitar esas copias, ajusta `initialSize` al tamaño habitual de tus mensajes.

Mantén pequeños tus mensajes de red. El anfitrión descarta los mensajes individuales de más de 8113 bytes y limita la cola de cada máquina virtual a 262144 bytes. Consulta [Red](../networking.md).

## Almacenamiento de archivos

`FileStorage.WriteFile(string, Span<byte>)` acepta el mismo span, así que también puedes usar el escritor para los archivos de guardado.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Consulta [Almacenamiento de archivos](../file-storage.md) para conocer los permisos y las cuotas.

## Temas relacionados

Consulta [Red](../networking.md) y [Almacenamiento de archivos](../file-storage.md). En [Serialización](../serialization.md) se explica cómo se serializan los campos del inspector, un sistema independiente.
