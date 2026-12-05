---
title: BufferReader e BufferWriter
description: "WasmScripting.BufferWriter e BufferReader gravam valores como bytes e leem esses dados de volta para uso em mensagens de rede e arquivos."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Para enviar uma mensagem pela rede ou gravar um arquivo de salvamento, você precisa converter os dados em bytes. A classe `WasmScripting.BufferWriter` grava valores não gerenciados, arrays e strings em um buffer de bytes que pode crescer e que vem de um pool de arrays. `WasmScripting.BufferReader` é uma `ref struct` que lê os valores na mesma ordem. Ambos funcionam inteiramente dentro do seu módulo, sem chamadas ao host. `Networking.SendMessage` tem uma sobrecarga que aceita um `BufferWriter` diretamente. O tipo antigo `BufferReaderWriter`, que reunia as duas funções, foi removido.

## Membros públicos

Estes são os membros públicos de `WasmScripting.BufferWriter` e `WasmScripting.BufferReader`.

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

Use `writer.Span` para repassar somente os bytes gravados. Ao consultar `writer.Buffer` ou `writer.Length`, lembre que `Buffer` é o array do pool e costuma ter capacidade maior que a quantidade de bytes que você gravou.

## Formato binário

O leitor e o gravador usam os formatos abaixo. Use os mesmos tipos e a mesma ordem ao gravar e ler.

| Valor gravado | Bytes |
| --- | --- |
| `T` (não gerenciado) | `sizeof(T)` bytes brutos na ordem de bytes do host (little-endian em WASM) |
| `T?` | Sinalizador `bool` que indica se há um valor, seguido de `T` quando presente |
| `ReadOnlySpan<T>` | Contagem de bytes em um `int`, seguida dos bytes brutos |
| `T[]?` | Sinalizador `bool` que indica se há um valor, seguido do formato do span |
| `string?` | Sinalizador `bool` que indica se há um valor, contagem de bytes em um `int` e bytes codificados (UTF-8 por padrão) |
| `string[]?` | Sinalizador `bool` que indica se há um valor, contagem de elementos em um `int` e cada string em seguida |
| `WriteRaw` | Somente os bytes, sem prefixo |

O formato do array inclui um sinalizador de presença que o formato do span dispensa. Se você gravar um `ReadOnlySpan<T>`, leia os dados como `ReadOnlySpan<T>`. Reserve `T[]` para dados gravados como array.

Uma tentativa de ler além do fim do buffer lança `IndexOutOfRangeException` com a posição e a quantidade de bytes restantes.

## Gravação e envio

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

`SendMessage(BufferWriter, ...)` repassa `writer.Span`. O host copia os bytes da memória do módulo durante a chamada, então você pode descartar o gravador assim que ela terminar. `Dispose` devolve o array a `ArrayPool<byte>.Shared` e encerra o uso do gravador.

## Leitura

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

`BufferReader` é uma `ref struct`, então não pode ser armazenado em um campo, passar por boxing ou continuar em uso após uma suspensão por `await` ou `yield`. Crie o leitor dentro da função que trata a mensagem e termine a leitura ali. Se você precisar dos dados depois, copie os valores lidos para campos comuns.

## Crescimento e capacidade

O gravador começa solicitando ao pool um array de `initialSize` bytes. Quando uma gravação chegaria ao fim do array, o gravador solicita outro com o dobro do tamanho necessário, copia os dados já gravados e devolve o array antigo. Defina `initialSize` com o tamanho típico das suas mensagens para evitar essas cópias.

Mantenha as mensagens de rede pequenas. O host descarta mensagens individuais com mais de 8113 bytes e limita a fila a 262144 bytes por máquina virtual. Veja [Rede](../networking.md).

## Armazenamento de arquivos

`FileStorage.WriteFile(string, Span<byte>)` aceita o mesmo span, então você também pode usar o gravador para arquivos de salvamento.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Veja as permissões e cotas em [Armazenamento de arquivos](../file-storage.md).

## Veja também

Consulte [Rede](../networking.md) e [Armazenamento de arquivos](../file-storage.md). A página [Serialização](../serialization.md) explica a serialização dos campos do Inspector, que usa outro sistema.
