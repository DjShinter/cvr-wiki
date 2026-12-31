---
title: BufferReader e BufferWriter
description: "WasmScripting.BufferWriter e BufferReader convertem valores em bytes e recuperam os valores gravados, para mensagens de rede e arquivos de salvamento, com a disposição exata dos bytes e os erros que lançam."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "e1973bff8162"
---

O envio de mensagens de rede e a gravação de arquivos exigem dados em bytes. `WasmScripting.BufferWriter` grava números, vetores, arrays e strings em um buffer de bytes que cresce conforme necessário, e `WasmScripting.BufferReader` recupera esses valores na mesma ordem. Os dois operam dentro do próprio script, sem chamar o jogo, por isso funcionam em scripts de mundos, props e avatares. Uma das sobrecargas de `Networking.SendMessage` aceita um `BufferWriter` diretamente.

## Membros [#members]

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

`T` precisa ser um tipo não gerenciado, como números, `bool`, `char`, enums e estruturas simples como `Vector3`, `Quaternion` e `Color`. Não é possível gravar referências a objetos como `Player` ou `GameObject`, e elas não teriam significado em outro cliente. Grave um valor que identifique o objeto, como `Player.GetNetworkId()`.

Para repassar os bytes, use `writer.Span` e nunca `writer.Buffer` ou `writer.Length`. O buffer é obtido de um pool compartilhado e costuma ter espaço além dos dados gravados.

## Formato binário [#byte-layout]

O código de envio e o de leitura precisam usar os mesmos tipos na mesma ordem, pois os próprios bytes não indicam quais são os tipos.

| Valor gravado | Bytes |
| --- | --- |
| `T` (não gerenciado) | `sizeof(T)` bytes, em little-endian. Um `bool` ocupa 1 byte |
| `T?` | Sinalizador `bool` que indica se há um valor, seguido de `T` quando presente |
| `ReadOnlySpan<T>` | Contagem de bytes em um `int`, seguida dos bytes |
| `T[]?` | Sinalizador `bool` que indica se há um valor, seguido do formato do span |
| `string?` | Sinalizador `bool` que indica se há um valor, contagem de bytes em um `int` e os bytes codificados (UTF-8, a menos que seja passada outra codificação) |
| `string[]?` | Sinalizador `bool` que indica se há um valor, contagem de elementos em um `int` e cada elemento no formato de `string?` |
| `WriteRaw` | Apenas os bytes, sem sinalizador nem comprimento |

Spans e arrays têm formatos incompatíveis, pois só o array inclui um sinalizador de presença. Ao gravar um `ReadOnlySpan<T>`, use `ReadOnlySpan<T>` também na leitura, em vez de `T[]`.

Ao tentar ler além do fim do buffer, o leitor lança `IndexOutOfRangeException` com a mensagem `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` (com os números correspondentes à leitura). Uma mensagem de outro cliente pode ser mais curta que o esperado, por exemplo, após uma alteração no formato. Por isso, consulte `Remaining` antes da leitura ou envolva as operações de leitura em um bloco `try` e capture `Exception` (em uma build de depuração, um `catch (IndexOutOfRangeException)` nunca captura a exceção, consulte [Erros que podem ser capturados](index.md#errors-you-can-catch)).

## Envio e recepção [#sending-and-receiving]

Este script funciona em mundos, props e avatares. Ele envia uma mensagem de estado com um marcador e recupera os dados nos outros clientes:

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

`SendMessage(BufferWriter, ...)` envia `writer.Span`, e o jogo copia os bytes durante a chamada, o que permite descartar o gravador assim que ela termina. `Dispose` devolve o array ao pool compartilhado e descarta a referência do gravador ao array, portanto não use o gravador depois disso.

`BufferReader` é uma `ref struct` e, por isso, não pode ser armazenado em um campo, passar por boxing ou permanecer em uso após um `await`. Crie o leitor dentro do manipulador de eventos, conclua a leitura ali mesmo e copie os dados necessários para campos comuns. O próprio span da mensagem também é válido apenas durante a execução do manipulador.

## Expansão, reposicionamento e reserva de espaço [#growing-rewinding-and-reserving]

O gravador começa com um array de pelo menos `initialSize` bytes. Quando uma gravação atingiria o fim do array, o gravador solicita ao pool um array com o dobro do tamanho necessário, copia os dados anteriores e devolve o array antigo. Definir `initialSize` de acordo com o tamanho habitual das mensagens evita essas cópias.

Alterar `Position` move o ponto da próxima gravação, e `Span` sempre termina em `Position`. Assim, mover a posição para trás reduz a quantidade de dados enviados. `Advance(int byteCount)` pula bytes sem zerá-los. Como o pool pode fornecer um array com dados antigos, preencha os bytes ignorados no próprio script, por exemplo, gravando o comprimento nesse espaço assim que ele for conhecido.

Mantenha as mensagens de rede pequenas, pois o jogo descarta, sem gerar erro, qualquer mensagem individual com mais de 8113 bytes ou qualquer mensagem que faça a fila de envio ultrapassar 262144 bytes (consulte [Rede](../networking.md)).

## Gravação de arquivos [#saving-files]

`FileStorage.WriteFile(string, Span<byte>)` aceita o mesmo span, então o gravador também serve para criar arquivos de salvamento em um mundo:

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

Grave primeiro um número de versão, como no exemplo, para que uma versão posterior do mundo ainda consiga ler arquivos de salvamento antigos. Para que essas operações funcionem, o jogador precisa conceder a permissão de armazenamento de arquivos. Na build atual do jogo, a primeira chamada a `WriteFile` com um novo nome também precisa de `FileStorageReadRawFiles`. Consulte [Armazenamento de arquivos](../file-storage.md) para conhecer as permissões e cotas.

## Tópicos relacionados [#related]

Consulte [Rede](../networking.md) e [Armazenamento de arquivos](../file-storage.md). [Serialização](../serialization.md) aborda o sistema de serialização de campos do Inspector, que é independente.
