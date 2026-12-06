---
title: BufferReader e BufferWriter
description: "WasmScripting.BufferWriter converte valores em bytes para mensagens de rede e dados armazenados em arquivos, e BufferReader recupera os valores gravados."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

O envio de mensagens pela rede e a gravação de arquivos de salvamento exigem dados em bytes. A classe `WasmScripting.BufferWriter` grava valores não gerenciados, arrays e strings em um buffer que usa arrays de um pool e cresce conforme necessário. A `WasmScripting.BufferReader` é uma `ref struct` que recupera os valores na ordem em que foram gravados. Os dois tipos operam inteiramente dentro do módulo, sem chamadas ao host, e uma das sobrecargas de `Networking.SendMessage` aceita um `BufferWriter` diretamente. O antigo `BufferReaderWriter`, que reunia as operações de leitura e gravação, foi removido.

## Membros públicos [#shape]

As declarações a seguir reúnem os membros públicos de `WasmScripting.BufferWriter` e `WasmScripting.BufferReader`.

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

Para repassar exatamente os bytes gravados, use `writer.Span` e evite usar `writer.Buffer` ou `writer.Length` para esse fim. O array do pool exposto por `Buffer` costuma ter espaço além dos dados gravados.

## Formato binário [#wire-format]

O leitor e o gravador seguem os formatos da tabela, por isso o código de envio e o de recepção precisam usar exatamente os mesmos tipos na mesma ordem.

| Valor gravado | Bytes |
| --- | --- |
| `T` (não gerenciado) | `sizeof(T)` bytes brutos na ordem de bytes do host (little-endian em WASM) |
| `T?` | Sinalizador `bool` que indica se há um valor, seguido de `T` quando presente |
| `ReadOnlySpan<T>` | Contagem de bytes em um `int`, seguida dos bytes brutos |
| `T[]?` | Sinalizador `bool` que indica se há um valor, seguido do formato do span |
| `string?` | Sinalizador `bool` que indica se há um valor, contagem de bytes em um `int` e bytes codificados (UTF-8 por padrão) |
| `string[]?` | Sinalizador `bool` que indica se há um valor, contagem de elementos em um `int` e cada string em seguida |
| `WriteRaw` | Somente os bytes, sem prefixo |

Os dois formatos são incompatíveis, pois só o array inclui um sinalizador de presença. Ao gravar um `ReadOnlySpan<T>`, use também `ReadOnlySpan<T>` na leitura e reserve `T[]` para os dados gravados como array.

Se a leitura ultrapassar o fim do buffer, o leitor lança `IndexOutOfRangeException` e informa a posição e quantos bytes ainda restam.

## Gravação e envio [#writing-and-sending]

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

`SendMessage(BufferWriter, ...)` repassa `writer.Span`, e o host copia os bytes da memória do módulo durante a chamada, o que permite descartar o gravador assim que ela termina. Como `Dispose` devolve o array a `ArrayPool<byte>.Shared`, não use o gravador após descartá-lo.

## Leitura [#reading]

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

`BufferReader` é uma `ref struct` e, por isso, não pode ser armazenado em um campo, passar por boxing nem permanecer em uso após uma suspensão por `await` ou `yield`. Crie o leitor e conclua a leitura no próprio manipulador de eventos. Para usar os dados mais tarde, copie os valores lidos para campos comuns.

## Expansão do buffer e capacidade inicial [#growth-and-capacity]

De início, o gravador solicita ao pool espaço para `initialSize` bytes. Se a próxima gravação for atingir o fim do array, o gravador solicita um novo array com o dobro do tamanho necessário, copia para ele os dados já gravados e devolve o anterior ao pool. Para evitar essas cópias, defina `initialSize` de acordo com o tamanho típico das mensagens.

Mantenha as mensagens de rede pequenas, pois o host descarta qualquer mensagem que passe de 8113 bytes e limita a fila de cada máquina virtual a 262144 bytes. Consulte [Rede](../networking.md).

## Armazenamento de arquivos [#file-storage]

Como `FileStorage.WriteFile(string, Span<byte>)` aceita o mesmo span, o gravador também serve para gravar arquivos de salvamento.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

As permissões e as cotas estão descritas em [Armazenamento de arquivos](../file-storage.md).

## Tópicos relacionados [#related]

Consulte [Rede](../networking.md) e [Armazenamento de arquivos](../file-storage.md). A serialização de campos do Inspector usa um sistema próprio, descrito em [Serialização](../serialization.md).
