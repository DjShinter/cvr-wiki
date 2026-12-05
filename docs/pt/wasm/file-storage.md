---
title: Armazenamento de arquivos
description: Como scripts de mundo salvam arquivos entre sessões no CVR, como os dados ficam no disco, como funciona a cota aprovada pelo usuário e quais problemas afetam a build atual do jogo.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

Com um script de mundo, você pode salvar dados que persistem entre sessões. Esse recurso é exclusivo de mundos. Os arquivos ficam em uma pasta por mundo, `ChilloutVR/WorldData/{worldId}/LocalStorage/`, dentro da pasta de dados locais do aplicativo. Cada arquivo é mascarado com XOR usando uma chave aleatória de 128 bytes. Você usa o nome para acessar o arquivo, e o jogo o armazena pelo hash desse nome. Na prática, funciona como um armazenamento de chave e valor. A cota vem das permissões do mundo e é de 4 MB por padrão, a menos que a solicitação peça mais.

## Pré-requisitos

O script precisa ser de mundo. As funções de `FileStorage` só existem no linker de mundos. Em um prop ou avatar, cada chamada é uma implementação vazia que retorna um valor padrão.

O usuário também precisa aprovar a permissão de mundo `FileStorageApiAllowed`. Até lá, qualquer chamada lança `WasmAccessDeniedException` com a mensagem "File Storage API is currently not permitted." (consulte [Permissões do mundo](world-permissions.md)). Tudo o que você gravar precisa caber no limite aprovado em `FileStorageStorageLimit`.

Na build atual do jogo, você também precisa de `FileStorageReadRawFiles` para criar um arquivo. Sem essa permissão, a busca por um nome que ainda não tem arquivo volta vazia, e a primeira chamada a `WriteFile` com esse nome lança `ArgumentNullException`. Consulte [Diferenças na build atual do jogo](#differences-in-the-current-game-build) para ver os detalhes.

## Solicitação de permissão

Na implementação do CCK atual, `WasmScripting.FileStorage` é um wrapper que encaminha todas as chamadas direto para `FileStorageManager`. Como não há funções auxiliares `CanUseFileStorage` nem `RequestUseFileStorage`, chame `WorldPermissions.Request` diretamente. Solicite também a leitura de arquivos brutos para poder criar arquivos na build atual do jogo.

```csharp
var granted = WorldPermissions.CurrentPermissions;
if (!granted.FileStorageApiAllowed || !granted.FileStorageReadRawFiles)
{
    WorldPermissions.Request(new WorldPermissions
    {
        FileStorageApiAllowed = true,
        FileStorageReadRawFiles = true,
        FileStorageStorageLimit = 4_194_304,
    });
    return;
}

byte[] save = FileStorage.FileExists("save.dat")
    ? FileStorage.ReadFile("save.dat").Bytes
    : null; // no save yet, start from the initial state
```

Trate o evento `OnWorldPermissionsChanged` para retomar a operação quando o usuário aceitar. O usuário pode permitir o armazenamento e recusar a leitura de arquivos brutos, então verifique os dois sinalizadores.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API exposta

`FileStorageBindings` (no CCK, `WasmScripting.FileStorageBindings`) define 11 funções do host no módulo de importação `CVR`, com bindings apenas no linker de mundos. Cada função verifica o acesso com `(Any, Any, Any)` e depois chama `FileStorageManager.CheckAPIAccess`.

| API do módulo (`WasmScripting.FileStorage`) | Importação do host | Observações |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Lê o arquivo inteiro. O host aloca o resultado na memória do módulo. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Lê um intervalo de bytes. Retorna vazio se o intervalo passar do fim do arquivo. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Substitui o arquivo dentro da cota. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Deveria gravar a partir do deslocamento indicado. Na build atual, acrescenta os dados ao fim do arquivo (veja abaixo). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Renomeia no mesmo mundo. Lança `IOException` se o destino já existir. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Retorna todos os nomes. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Retorna o tamanho em bytes no disco, incluindo o cabeçalho na build atual do jogo. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Retorna os bytes usados pelo mundo. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Retorna a cota atual. |

Os nomes passam do módulo para o host em UTF-8 (`WasmBindingUtils.ReadString`).

## Estrutura no disco

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` grava cada arquivo `.wasmdata` no formato abaixo.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

A gravação começa em `{hash}.part.wasmdata`. Ao concluir, o jogo apaga o `{hash}.wasmdata` anterior e move o arquivo temporário para o lugar dele. Isso também acontece se a gravação lançar uma exceção no meio da operação, o que pode deixar um arquivo truncado.

`index.wasmdata` conta para a cota e para o limite de 1000 arquivos, como qualquer outro `.wasmdata`. Na build atual do jogo, a busca pelo índice sempre falha. Quando encontra um registro correspondente, a busca termina sem localizar o arquivo, e o jogo passa a varrer a pasta. Quando a varredura encontra o arquivo, o jogo grava no índice outro registro de (32 + comprimento do nome) × 2 + 2 bytes na posição em que a leitura parou. Em um índice pequeno, essa posição fica no fim do arquivo, então o índice cresce. Se o índice já for maior que o buffer de leitura, ou se a busca tiver parado numa correspondência antes do fim, o registro pode sobrescrever bytes existentes. Em qualquer caso, o índice deixa de ser um mapa confiável dos arquivos, e seu tamanho entra no cálculo da cota.

## Nomes dos arquivos

Passe nomes lógicos como `"player_stats.bin"` ou `"session/last-run.json"`. Como o jogo usa o hash do nome, uma barra não cria uma subpasta. No disco, cada arquivo é identificado por um único hash. Trate todos os nomes como parte de um espaço de nomes sem hierarquia e indique os grupos no próprio nome.

## Cota

O valor padrão da solicitação é de 4 MB (`FileStorageStorageLimit = 4194304` em `WorldPermissions` e na implementação do CCK). Um mundo que ainda não teve nenhuma solicitação aplicada tem limite 0. O usuário pode alterar o limite na primeira solicitação de permissão ou depois na interface do CVR, que oferece 46 valores entre 1 KB e 16 GB.

Se uma gravação fizer `sum(file sizes) + bufferSize` passar de `_maxSizeLimit`, `FileStorageManager.CheckCanWrite` percorre a pasta, recusa a operação e lança uma exceção. Criar um arquivo `.wasmdata` quando já existem 1000 também lança uma exceção (limite `MaxFileLimit = 1000`). `GetTotalCapacity()` retorna a cota atual, e `GetTotalSize()` retorna o espaço usado, incluindo os cabeçalhos e o índice.

## Arquivos brutos

Um segundo sinalizador, `FileStorageReadRawFiles`, permite que o mundo leia, fora da cota, arquivos brutos que o usuário colocou na pasta e que o script não gravou. Esse recurso serve para pacotes grandes de conteúdo de somente leitura que o usuário adiciona de propósito. As gravações continuam sujeitas à cota.

Na build atual do jogo, `GetFiles` lista todos os arquivos em `LocalStorage/` que não terminam em `.wasmdata`, mesmo sem a permissão. Para ler um deles pelo nome, você precisa da permissão. Esses arquivos são tratados como `IsUserFile`, sem XOR e fora da cota. Chamar `DeleteFile` ou `RenameFile` em um deles apaga ou move o arquivo do usuário.

## Diferenças na build atual do jogo

O `FileStorageManager` da build do jogo (public-scripting, build 27001621) é anterior ao do CCK 4.0.3-Preview.2-WASM. O modo de teste no editor usa a versão do CCK, então um script que salva normalmente no Play Mode ainda pode falhar no jogo. Ao escrever seu script, siga a coluna da build do jogo.

| Chamada | Build atual do jogo | CCK 4.0.3-Preview.2-WASM no editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` ou `RenameFile` com um nome de destino sem arquivo | Lança `ArgumentNullException` se `FileStorageReadRawFiles` não estiver concedida | Cria o arquivo |
| `WriteFile(name, bytes, offset)` com um nome sem arquivo | Lança uma exceção com ou sem permissão para arquivos brutos (`ArgumentNullException` ou `FileNotFoundException`) | Cria o arquivo |
| `ReadFile(name)` ou `GetFileSize(name)` com um nome sem arquivo | Lança `ArgumentNullException` sem a permissão para arquivos brutos e `FileNotFoundException` com ela | Retorna um arquivo vazio ou `0` |
| `DeleteFile(name)` com um nome sem arquivo | Lança `ArgumentNullException` sem a permissão para arquivos brutos | Não faz nada |
| `WriteFile(name, bytes, offset)` com `offset` acima de 0 | Mantém todo o conteúdo anterior e acrescenta `bytes` ao final, qualquer que seja o deslocamento | Copia os primeiros `offset` bytes (preenchendo com zeros se passar do fim), grava `bytes` e mantém o restante do conteúdo anterior |
| `ReadFile(name, offset, 0)` com `offset` acima de 0 | Retorna um arquivo vazio | Lê de `offset` até o fim |
| `GetFileSize(name)` | Tamanho no disco, incluindo os 129 bytes do cabeçalho mais o nome | Só o tamanho dos dados |
| `GetFiles()` | Também lista todos os arquivos que não terminam em `.wasmdata`, com ou sem permissão para arquivos brutos | Só lista os arquivos do usuário se houver permissão para arquivos brutos |
| `GetTotalSize()` antes que outra chamada crie `LocalStorage/` | Lança `DirectoryNotFoundException` | Retorna `0` |
| `DeleteFile` ou `RenameFile` em um arquivo bruto do usuário | Apaga ou move o arquivo | Lança `UnauthorizedAccessException` |
| `offset` ou `length` negativo | Não é verificado | Lança `ArgumentOutOfRangeException` |
| Nomes com caracteres fora de ASCII | São salvos, mas a busca não os encontra, pois compara a contagem de caracteres do cabeçalho com a contagem de bytes em UTF-8 | Funcionam |
| `index.wasmdata` | Nunca localiza arquivos, mas é gravado pelas chamadas que encontram um arquivo existente. Pode crescer ou ter registros sobrescritos | Não é usado |

Até que uma build do jogo incorpore o código mais recente, solicite `FileStorageReadRawFiles` junto com `FileStorageApiAllowed` e use somente caracteres ASCII nos nomes. Chame `FileExists` antes de `ReadFile`, `GetFileSize` ou `DeleteFile`. Uma chamada a `FileExists` também cria a pasta de que `GetTotalSize` precisa. Verifique os dois sinalizadores antes de criar o arquivo e regrave o arquivo inteiro com `WriteFile(name, bytes)` em vez de alterar um trecho a partir de um deslocamento. Para acrescentar dados, crie o arquivo com `WriteFile(name, bytes)` e só use `WriteFile(name, bytes, GetFileSize(name))` quando ele já existir. Isso funciona na build do jogo porque qualquer deslocamento acima de 0 faz a gravação no fim.

## Atomicidade

As gravações completas passam por um arquivo temporário. Na build atual do jogo, o arquivo antigo é apagado antes de o temporário ocupar seu lugar, e a substituição acontece mesmo se a gravação falhar. Se perder o salvamento for um problema, guarde uma segunda cópia ou use um byte de versão nos dados. As gravações parciais também não são atômicas.

## Segurança

O armazenamento não oferece proteção criptográfica. O XOR com uma chave guardada em uma posição conhecida do próprio arquivo apenas ofusca os dados. Qualquer pessoa com acesso ao sistema de arquivos pode lê-los. Use esse armazenamento para dados comuns de estado e mantenha credenciais, tokens e outros segredos fora dele.

Os arquivos ficam na pasta `{worldId}`. Cada mundo tem sua própria cota e seu próprio espaço de nomes.

## Como trabalhar com dados binários

Os arquivos são sequências de bytes sem tipo, então você escolhe o formato de serialização.

| Dados | Formato |
|------|--------|
| Estado estruturado pequeno | JSON (disponível no .NET por meio de `System.Text.Json`). |
| Dados binários de estrutura fixa | `BinaryWriter` / `BinaryReader` ou `MemoryMarshal.AsBytes`. |
| Arrays de tipos primitivos | Apenas `MemoryMarshal.AsBytes`, para reaproveitar os dados rapidamente. |

## Código de referência

| Tipo | Função |
|------|------|
| `FileStorageManager` | Formato XOR no disco, aplicação da cota e limites de 1000 arquivos e 100 caracteres por nome. |
| `FileStorageBindings` | Bindings do host (11 funções). |
| `CVRFile` | Wrapper do valor retornado ao módulo (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Adaptador usado pelo módulo. |

## Veja também

[Permissões do mundo](world-permissions.md) explica o sinalizador de permissão e o controle deslizante da cota. [Permissões](permissions.md) explica por que essa API é exclusiva de mundos. O [exemplo de bloco de notas com armazenamento de arquivos](examples/05-file-storage-notepad.md) mostra como usar esses recursos juntos.
