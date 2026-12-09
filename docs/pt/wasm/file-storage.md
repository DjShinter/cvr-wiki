---
title: Armazenamento de arquivos
description: Persistência de arquivos em scripts de mundo no CVR, com o formato em disco, a cota aprovada pelo usuário e os problemas conhecidos da build atual do jogo.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

Scripts de mundo podem salvar dados entre sessões, um recurso indisponível para props e avatares. O jogo mantém uma pasta por mundo, `ChilloutVR/WorldData/{worldId}/LocalStorage/`, dentro da pasta de dados locais do aplicativo, e mascara o conteúdo de cada arquivo com XOR usando uma chave aleatória de 128 bytes. O script acessa cada arquivo pelo nome, que o jogo converte em hash para gravá-lo no disco. Na prática, a API funciona como um armazenamento de chave e valor. A cota é definida nas permissões do mundo e tem valor padrão de 4 MB, salvo quando a solicitação pede um limite maior.

## Pré-requisitos [#prerequisites]

Como as funções de `FileStorage` só existem no linker de mundos, é preciso usar um script de mundo para gravar dados. Em props e avatares, essas chamadas têm uma implementação vazia e retornam um valor padrão.

Enquanto o usuário não conceder a permissão de mundo `FileStorageApiAllowed`, qualquer chamada lança `WasmAccessDeniedException` com a mensagem "File Storage API is currently not permitted." (consulte [Permissões de mundo](world-permissions.md)). O volume de dados gravados precisa respeitar a cota aprovada em `FileStorageStorageLimit`.

Na build atual do jogo, a criação de arquivos também exige `FileStorageReadRawFiles`. Sem essa permissão, a busca por um nome ainda sem arquivo retorna um resultado vazio, e a primeira chamada a `WriteFile` com esse nome lança `ArgumentNullException`. O comportamento de cada chamada está descrito em [Diferenças na build atual do jogo](#differences-in-the-current-game-build).

## Solicitação de permissão [#permission-request]

Na implementação que acompanha o CCK atual, `WasmScripting.FileStorage` apenas encaminha as chamadas a `FileStorageManager`. Como essa implementação não oferece as funções auxiliares `CanUseFileStorage` e `RequestUseFileStorage`, chame `WorldPermissions.Request` diretamente. Inclua na solicitação a permissão de leitura de arquivos brutos, necessária para criar arquivos na build atual do jogo.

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

Use o evento `OnWorldPermissionsChanged` para retomar a operação assim que o usuário conceder as permissões. Verifique os dois sinalizadores, pois o usuário pode permitir o armazenamento e recusar a leitura de arquivos brutos.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API exposta [#api-surface]

`FileStorageBindings` (no CCK, `WasmScripting.FileStorageBindings`) define 11 funções do host no módulo de importação `CVR`, vinculadas apenas ao linker de mundos. Cada função verifica o acesso com `(Any, Any, Any)` antes de chamar `FileStorageManager.CheckAPIAccess`.

| API do módulo (`WasmScripting.FileStorage`) | Importação do host | Observações |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Lê o arquivo inteiro, e o host aloca o resultado na memória do módulo. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Lê um intervalo de bytes e retorna um resultado vazio se o intervalo ultrapassar o fim do arquivo. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Substitui o arquivo e aplica a cota à gravação. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Prevista para gravar a partir do deslocamento indicado, a chamada acrescenta os dados ao fim do arquivo na build atual do jogo (veja abaixo). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Renomeia o arquivo dentro do mesmo mundo e lança `IOException` se já houver um arquivo com o nome de destino. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Retorna os nomes de todos os arquivos. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Na build atual do jogo, retorna o tamanho em bytes no disco com o cabeçalho incluído. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Retorna o total de bytes que o mundo ocupa no armazenamento. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Retorna a cota em vigor. |

O host recebe do módulo os nomes de arquivo em UTF-8 (`WasmBindingUtils.ReadString`).

## Estrutura no disco [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` usa o seguinte formato para gravar cada arquivo `.wasmdata`.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

O jogo grava primeiro em `{hash}.part.wasmdata` e, ao concluir a operação, apaga o `{hash}.wasmdata` anterior e move o arquivo temporário para o lugar do original. Como o jogo faz a substituição mesmo quando ocorre uma exceção durante a gravação, uma falha pode deixar um arquivo truncado.

O jogo inclui `index.wasmdata` no cálculo da cota e no limite de 1000 arquivos, como qualquer outro `.wasmdata`. Na build atual, a busca no índice sempre termina sem localizar o arquivo, mesmo quando encontra um registro correspondente, e o jogo acaba percorrendo a pasta. Se encontrar o arquivo na pasta, o jogo grava outro registro de (32 + comprimento do nome) × 2 + 2 bytes no ponto em que parou de ler o índice. Em um índice pequeno, essa posição fica no fim do arquivo, de modo que o novo registro aumenta o tamanho do índice. Se o índice exceder o tamanho do buffer de leitura ou se a busca encontrar uma correspondência antes do fim do arquivo, a gravação pode sobrescrever bytes existentes. Por isso, o índice não é um mapa confiável dos arquivos, e todo o espaço que ele ocupa continua sujeito à cota.

## Nomes dos arquivos [#addressing]

Passe nomes lógicos como `"player_stats.bin"` ou `"session/last-run.json"`. Como o jogo identifica cada arquivo no disco por um único hash do nome, a barra no nome não cria uma subpasta. Trate o conjunto como um espaço de nomes sem hierarquia e use os próprios nomes para indicar os agrupamentos.

## Cota [#quota]

A solicitação usa 4 MB por padrão (`FileStorageStorageLimit = 4194304` em `WorldPermissions` e na implementação do CCK), mas a cota do mundo permanece em zero enquanto nenhuma solicitação tiver sido aplicada. O usuário pode ajustar a cota ao receber o primeiro pedido de permissão ou mais tarde, na interface do CVR, que oferece 46 valores de 1 KB a 16 GB.

Se `sum(file sizes) + bufferSize` ultrapassar `_maxSizeLimit`, `FileStorageManager.CheckCanWrite` detecta o excesso ao percorrer a pasta e lança uma exceção que impede a gravação. A tentativa de criar um novo `.wasmdata` quando já existem 1000 arquivos desse tipo também lança uma exceção (limite `MaxFileLimit = 1000`). Use `GetTotalCapacity()` para consultar a cota atual e `GetTotalSize()` para consultar o espaço ocupado, incluindo os cabeçalhos e o índice.

## Arquivos brutos [#raw-files]

Com o segundo sinalizador, `FileStorageReadRawFiles`, o mundo pode ler fora da cota os arquivos brutos que o usuário colocou na pasta e que o script não gravou. O recurso foi pensado para que o usuário possa colocar na pasta, de forma deliberada, pacotes grandes de conteúdo de somente leitura. As gravações continuam sujeitas à cota.

Na build atual do jogo, `GetFiles` lista todos os arquivos em `LocalStorage/` que não terminam em `.wasmdata`, mesmo que o usuário não tenha concedido a permissão. A leitura pelo nome continua a exigir essa permissão. O jogo classifica esses arquivos como `IsUserFile`, sem aplicar XOR nem incluí-los na cota. Nesse caso, `DeleteFile` apaga o arquivo do usuário e `RenameFile` o move.

## Diferenças na build atual do jogo [#differences-in-the-current-game-build]

O `FileStorageManager` da build do jogo (public-scripting de 2026-12-08, build 27217775, versão estável 2026.4.0 com suporte a scripts) ainda é anterior ao do CCK 4.0.3-Preview.2-WASM. Como o modo de teste no editor usa a versão do CCK, um script que salva normalmente no Play Mode ainda pode falhar no jogo. Ao escrever o script, siga o comportamento descrito na coluna da build do jogo.

| Chamada | Build atual do jogo | CCK 4.0.3-Preview.2-WASM no editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` ou `RenameFile` com um nome de destino que ainda não existe | Lança `ArgumentNullException` se o usuário não tiver concedido `FileStorageReadRawFiles` | Cria o arquivo |
| `WriteFile(name, bytes, offset)` quando o arquivo ainda não existe | Lança uma exceção independentemente da permissão de leitura de arquivos brutos (`ArgumentNullException` ou `FileNotFoundException`) | Cria o arquivo |
| `ReadFile(name)` ou `GetFileSize(name)` quando o arquivo não existe | Lança `ArgumentNullException` se o usuário não tiver permitido a leitura de arquivos brutos ou `FileNotFoundException` se tiver | Retorna um arquivo vazio ou `0` |
| `DeleteFile(name)` quando o arquivo não existe | Lança `ArgumentNullException` se o usuário não tiver permitido a leitura de arquivos brutos | Não faz nada |
| `WriteFile(name, bytes, offset)` com `offset` maior que 0 | Preserva todo o conteúdo anterior e acrescenta `bytes` ao fim do arquivo, independentemente do deslocamento | Copia os primeiros `offset` bytes (com zeros se o deslocamento ultrapassar o fim do arquivo), grava `bytes` e preserva o restante do conteúdo anterior |
| `ReadFile(name, offset, 0)` com `offset` maior que 0 | Retorna um arquivo vazio | Lê a partir de `offset` até o fim do arquivo |
| `GetFileSize(name)` | Retorna o tamanho em disco, incluindo os 129 bytes do cabeçalho e o nome do arquivo | Retorna apenas o tamanho dos dados |
| `GetFiles()` | Também lista todos os arquivos que não terminam em `.wasmdata`, mesmo sem permissão de leitura de arquivos brutos | Lista os arquivos do usuário apenas se houver permissão de leitura de arquivos brutos |
| `GetTotalSize()` antes de outra chamada criar `LocalStorage/` | Lança `DirectoryNotFoundException` | Retorna `0` |
| `DeleteFile` ou `RenameFile` aplicado a um arquivo bruto do usuário | Apaga ou move o arquivo | Lança `UnauthorizedAccessException` |
| Valor negativo em `offset` ou `length` | O jogo não verifica o valor | Lança `ArgumentOutOfRangeException` |
| Nomes com caracteres fora do conjunto ASCII | O jogo grava os arquivos, mas a busca não os encontra, pois compara a contagem de caracteres do cabeçalho com a contagem de bytes em UTF-8 | A gravação e a busca funcionam |
| `index.wasmdata` | A busca pelo índice nunca localiza o arquivo. As chamadas que encontram um arquivo existente gravam no índice, que pode crescer ou ter registros sobrescritos | O CCK não usa o índice |

Até que o jogo incorpore o código mais recente, solicite `FileStorageReadRawFiles` junto com `FileStorageApiAllowed` e use apenas caracteres ASCII nos nomes dos arquivos. Chame `FileExists` antes de `ReadFile`, `GetFileSize` ou `DeleteFile`. Basta uma chamada a `FileExists` para criar também a pasta de que `GetTotalSize` precisa. Antes de criar um arquivo, verifique os dois sinalizadores. Para alterar um trecho, regrave o arquivo inteiro com `WriteFile(name, bytes)`, sem usar deslocamento. Para acrescentar dados, crie o arquivo com `WriteFile(name, bytes)` e use `WriteFile(name, bytes, GetFileSize(name))` somente depois que ele existir. Na build do jogo, qualquer deslocamento maior que 0 faz a chamada gravar no fim do arquivo.

## Atomicidade [#atomicity]

Nas gravações completas, a build atual do jogo usa um arquivo temporário e apaga o arquivo antigo antes de colocar o temporário no lugar, mesmo se a gravação falhar. Se for importante preservar o arquivo de salvamento, guarde uma segunda cópia ou inclua um byte de versão nos dados. A falta de atomicidade também afeta as gravações parciais.

## Segurança [#security]

O armazenamento não oferece proteção criptográfica, pois aplicar XOR com uma chave guardada em uma posição conhecida do próprio arquivo apenas ofusca os dados. Qualquer pessoa com acesso ao sistema de arquivos consegue ler o conteúdo. Use o armazenamento para salvar dados comuns de estado e mantenha credenciais, tokens e outros segredos fora dele.

Os arquivos ficam na pasta `{worldId}`, de modo que cada mundo tem cota e espaço de nomes próprios.

## Dados binários [#working-with-binary-data]

Como os arquivos armazenam sequências de bytes sem tipo, o script pode usar o formato de serialização mais adequado aos dados.

| Dados | Formato |
|------|--------|
| Pequeno volume de dados de estado estruturados | JSON (disponível no .NET por meio de `System.Text.Json`). |
| Dados binários de estrutura fixa | `BinaryWriter` / `BinaryReader` ou `MemoryMarshal.AsBytes`. |
| Arrays de tipos primitivos | `MemoryMarshal.AsBytes` basta para reaproveitar os dados rapidamente. |

## Código de referência [#source]

| Tipo | Função |
|------|------|
| `FileStorageManager` | Formato em disco com XOR, aplicação da cota e limites de 1000 arquivos e 100 caracteres por nome. |
| `FileStorageBindings` | Bindings das 11 funções do host. |
| `CVRFile` | Tipo que encapsula o valor retornado ao módulo (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Adaptador que o módulo usa para acessar a API. |

## Tópicos relacionados [#related]

[Permissões de mundo](world-permissions.md) descreve o sinalizador de permissão e o controle deslizante que ajusta a cota, enquanto [Permissões](permissions.md) explica por que a API é exclusiva de mundos. O [exemplo de bloco de notas com armazenamento de arquivos](examples/05-file-storage-notepad.md) reúne esses recursos em um script.
