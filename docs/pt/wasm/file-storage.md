---
title: Armazenamento de arquivos
description: "Dados salvos por scripts de mundos do ChilloutVR entre visitas: API, cota e efeitos de esgotá-la, regras de nomes e localização dos arquivos de teste."
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "3670f716b4bc"
---

A API `FileStorage` permite que um script de mundo salve arquivos no computador do jogador e os leia em uma visita posterior, por exemplo, para recuperar partidas salvas, configurações ou recordes. Funciona apenas em scripts de mundo, com a permissão do jogador e dentro da cota que ele escolheu. Cada jogador tem uma cópia dos arquivos no próprio computador. Como os dados não são compartilhados nem sincronizados, use [Rede](networking.md) para enviar aos demais jogadores as informações de que precisam.

## Requisitos de uso [#before-you-can-use-it]

O script precisa ser de um mundo. Em props e avatares, as chamadas a `FileStorage` compilam mas não têm efeito: `FileExists` retorna `false`, `ReadFile` retorna um arquivo vazio, `GetFiles` retorna um array vazio, as consultas de tamanho retornam 0 e as gravações são descartadas, tudo sem lançar exceções.

O jogador também precisa autorizar o armazenamento de arquivos. Até que isso aconteça, todas as chamadas, exceto `GetTotalCapacity()`, lançam uma exceção cuja mensagem começa com `File Storage API is currently not permitted.` Solicite a permissão com `WorldPermissions.Request` e comece a usar o armazenamento quando `OnWorldPermissionsChanged` indicar `FileStorageApiAllowed`. A página [Permissões de mundo](world-permissions.md) explica a solicitação, as respostas parciais e como testá-las.

Na build atual do jogo, solicite também `FileStorageReadRawFiles`. Sem essa permissão, não é possível criar um arquivo: a primeira chamada a `WriteFile` com um nome novo lança `ArgumentNullException`. Para ler e sobrescrever arquivos existentes, basta `FileStorageApiAllowed`. Consulte os detalhes em [Diferenças na build atual do jogo](#differences-in-the-current-game-build).

## API [#api]

Todos os membros de `WasmScripting.FileStorage` são estáticos. Os nomes dos arquivos são strings e o conteúdo é uma sequência de bytes, com formato à escolha do criador do script.

| Membro | Comportamento na build atual do jogo |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | Lê o arquivo inteiro. Lança uma exceção quando não existe arquivo com o nome informado, então chame `FileExists` antes. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | Lê `length` bytes a partir de `offset`. Retorna um arquivo vazio quando o intervalo ultrapassa o fim do arquivo e também quando `length` é 0 e `offset` é maior que 0. |
| `void WriteFile(string fileName, Span<byte> bytes)` | Substitui o conteúdo do arquivo por `bytes` ou cria o arquivo. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | Destina-se a gravar a partir de um deslocamento. Com `offset` igual a 0, sobrescreve o início do arquivo e preserva o restante. Com qualquer `offset` maior que 0, acrescenta `bytes` ao fim do arquivo. Lança uma exceção quando o arquivo ainda não existe. |
| `void DeleteFile(string fileName)` | Destina-se a apagar o arquivo. Para um arquivo salvo pelo script, a build atual do jogo lança `IOException` ("The process cannot access the file ... because it is being used by another process", pois o jogo ainda mantém o arquivo aberto após a busca pelo nome) e o arquivo permanece. Com a permissão Read User Files, apaga um arquivo que o jogador colocou na pasta. |
| `void RenameFile(string oldFileName, string newFileName)` | Não faz nada quando o arquivo de origem não existe. Lança `IOException` com a mensagem "Target file already exists." quando o novo nome já está em uso. Para um arquivo salvo, grava uma cópia com o novo nome (o que exige Read User Files nesta build) e depois lança `IOException` ao remover o arquivo antigo, deixando os dois nomes disponíveis. |
| `bool FileExists(string fileName)` | Retorna `false` sem lançar exceção quando não existe arquivo com o nome informado. Chame o método antes de `ReadFile`, `GetFileSize` ou `DeleteFile`. Nomes recusados pelas [regras de nomenclatura](#file-names) (terminados em `.wasmdata` ou vazios após a remoção de caracteres) ainda provocam uma exceção. |
| `string[] GetFiles()` | Os nomes de todos os arquivos salvos e de todos os arquivos que o jogador colocou na pasta. |
| `int GetFileSize(string fileName)` | O tamanho em disco, incluindo os dados, um cabeçalho de 129 bytes e o nome. |
| `long GetTotalSize()` | O total de bytes que o mundo usa, calculado da mesma forma que a cota. Lança `DirectoryNotFoundException` até que outra chamada crie a pasta do mundo. Qualquer chamada a `FileExists` cria essa pasta. |
| `long GetTotalCapacity()` | A cota em bytes. Funciona sem a permissão e retorna 0 para um mundo cuja solicitação o jogador nunca respondeu. |

O tipo `CVRFile` tem dois membros, `Bytes` e `int Length`. No jogo, `Bytes` é um `Span<byte>` que aponta para uma região de memória pertencente ao `CVRFile`. Essa memória é liberada quando o objeto é recolhido pelo coletor de lixo, então copie os dados com `file.Bytes.ToArray()` quando precisar mantê-los além de uma leitura imediata. A versão do CCK usada para compilar os scripts no Unity declara `Bytes` como `byte[]`. Adicione `using System.Linq;` para que a linha compile nas duas versões.

Os tipos de exceção citados nesta página são os que o jogo identifica no log. O script os captura como `Exception`, e `e.GetBaseException().Message` fornece a mensagem do jogo (consulte [Erros de compilação e depuração de scripts WASM](errors-and-debugging.md#exceptions-in-your-script) para entender o motivo). Envolva o código de armazenamento em `try`/`catch`.

## Cota de armazenamento [#the-quota]

A cota corresponde ao valor de `FileStorageStorageLimit` que o jogador salvou para o mundo, ou seja, o valor selecionado no controle deslizante ao responder à solicitação. É de 4 MB se o jogador manteve o padrão da solicitação e de 0 se nunca respondeu. `GetTotalCapacity()` retorna a cota e `GetTotalSize()` retorna o total em uso.

Cada arquivo salvo ocupa na cota o seu tamanho em disco, que corresponde aos dados mais 129 bytes e o comprimento do nome. A pasta também contém `index.wasmdata`, um arquivo no qual o jogo grava automaticamente sempre que uma chamada encontra um arquivo existente. Embora nunca seja usado para localizar os arquivos salvos pelo script, ele também ocupa espaço na cota. Arquivos que o próprio jogador colocou na pasta não entram na contagem.

| Limite | Comportamento |
| --- | --- |
| Cota | Se uma gravação ultrapassaria a cota, a chamada lança uma exceção antes de gravar qualquer dado, preservando o arquivo antigo. A mensagem é "The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more". Ao sobrescrever um arquivo, conta apenas a diferença de tamanho. A verificação considera os bytes a gravar, mas não o cabeçalho do novo arquivo, por isso o tamanho da pasta pode ultrapassar a cota pelo tamanho de um cabeçalho. |
| 1.000 arquivos | Criar um arquivo quando a pasta já contém 1.000 arquivos salvos provoca a exceção "The max file limit was reached. Creating more files are not allowed. Delete other files to create more". O arquivo de índice do jogo está incluído nos 1.000. Como `DeleteFile` não consegue remover um arquivo salvo na build atual do jogo, reutilize os nomes existentes. |
| Redução da cota | Se o jogador reduzir a cota para um valor abaixo do total em uso, os arquivos permanecem e ainda podem ser lidos, mas uma gravação só é concluída se o total resultante couber na cota. Como `DeleteFile` não consegue remover um arquivo salvo na build atual do jogo, a única forma de o script voltar a respeitar a cota é sobrescrever um arquivo com menos dados, e essa gravação precisa por si só reduzir o total ao limite permitido (ao sobrescrever, conta apenas a diferença). |

Para obter mais espaço, solicite novamente a permissão com um valor maior de `FileStorageStorageLimit` (um dos valores do controle deslizante) ou indique ao jogador a página Permissions do mundo no menu principal, onde ele mesmo pode aumentar a cota.

## Nomes de arquivos [#file-names]

O script identifica cada arquivo pelo nome, que o jogo transforma em um hash usado como nome do arquivo em disco. O armazenamento reúne todos os nomes em um único nível, sem subpastas. Para agrupar arquivos, use o próprio nome, como em `slot1-progress.bin`.

| Regra | Efeito |
| --- | --- |
| Caracteres que o Windows não permite em nomes de arquivo (`\ / : * ? " < > \|` e caracteres de controle) são removidos, assim como os espaços no início e no fim | `saves/slot1.bin` e `savesslot1.bin` correspondem ao mesmo arquivo. Se o nome ficar vazio, a chamada lança `ArgumentException` com a mensagem "Given file name is not valid". |
| Nomes terminados em `.wasmdata` são recusados | Provocam `UnauthorizedAccessException` com a mensagem "Accessing raw contents of internal files is not allowed." |
| Use apenas ASCII | Um nome com outros caracteres é salvo, mas o jogo não consegue localizá-lo novamente na build atual: `FileExists` retorna `false`, o arquivo continua ocupando espaço na cota e `GetFiles` retorna um nome corrompido. |
| Use nomes de até 100 caracteres | Nomes maiores são truncados em 101 caracteres. A partir do momento em que existe um arquivo com nome de 101 caracteres, `GetFiles` lança uma exceção. |
| Os nomes diferenciam maiúsculas de minúsculas | `Save.bin` e `save.bin` são dois arquivos distintos. |

## Leitura dos arquivos do jogador [#reading-the-players-own-files]

Com `FileStorageReadRawFiles` (Read User Files na solicitação de permissão), `ReadFile` também localiza pelo nome os arquivos que o jogador copiou para a pasta `LocalStorage` do mundo e retorna o conteúdo tal como está no disco. Esses arquivos não ocupam espaço na cota. Dessa forma, um mundo pode carregar conteúdo fornecido pelo jogador, como as ROMs de um emulador. Um arquivo salvo pelo script com o mesmo nome tem prioridade sobre o arquivo do jogador.

`GetFiles` lista os arquivos do jogador independentemente de ele ter autorizado Read User Files. A permissão é necessária apenas para a leitura. A solicitação informa ao jogador que os mundos não podem modificar esses arquivos, mas, na build atual do jogo, uma chamada a `DeleteFile` com esse nome apaga o arquivo do jogador se Read User Files estiver autorizada. Evite alterar esses arquivos. Uma chamada a `RenameFile` salva uma cópia com o novo nome, depois lança uma exceção e mantém o arquivo do jogador. Uma chamada a `WriteFile` com o mesmo nome cria um arquivo salvo que passa a ocultar o arquivo do jogador.

## Diferenças na build atual do jogo [#differences-in-the-current-game-build]

O código de armazenamento do jogo na build 27823568 da branch public-scripting é mais antigo que a versão do CCK 4.0.3-Preview.2-WASM, e o modo de teste no editor do Unity usa a versão do CCK. Um script que salva arquivos normalmente no editor ainda pode falhar no jogo, então escreva o código de acordo com a coluna da build do jogo.

| Chamada | Build atual do jogo | CCK 4.0.3-Preview.2-WASM no editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` ou `RenameFile` com um nome de destino que ainda não existe | Lança `ArgumentNullException` sem a permissão `FileStorageReadRawFiles` | Cria o arquivo |
| `WriteFile(name, bytes, offset)` quando o arquivo ainda não existe | Lança uma exceção com ou sem permissão de leitura de arquivos brutos (`ArgumentNullException` ou `FileNotFoundException`) | Cria o arquivo |
| `ReadFile(name)` ou `GetFileSize(name)` quando o arquivo não existe | Lança uma exceção (`ArgumentNullException` sem permissão de leitura de arquivos brutos, `FileNotFoundException` com a permissão) | Retorna um arquivo vazio ou `0` |
| `DeleteFile(name)` quando o arquivo não existe | Lança `ArgumentNullException` sem permissão de leitura de arquivos brutos | Não faz nada |
| `DeleteFile` em um arquivo salvo | Lança `IOException` e o arquivo permanece | Apaga o arquivo |
| `RenameFile` em um arquivo salvo | Grava com o novo nome, depois lança `IOException`, deixando os dois nomes disponíveis | Renomeia o arquivo |
| `WriteFile(name, bytes, offset)` com `offset` maior que 0 | Preserva todo o conteúdo antigo e acrescenta `bytes` ao fim, qualquer que seja o deslocamento | Copia os primeiros `offset` bytes (preenchendo com zeros além do fim), grava `bytes` e preserva o restante do conteúdo antigo |
| `ReadFile(name, offset, 0)` com `offset` maior que 0 | Retorna um arquivo vazio | Lê a partir de `offset` até o fim |
| `GetFileSize(name)` | Tamanho em disco, incluindo o cabeçalho de 129 bytes e o nome | Apenas o comprimento dos dados |
| `GetFiles()` | Também lista todos os arquivos que o jogador colocou na pasta, com ou sem permissão de leitura de arquivos brutos | Lista os arquivos do jogador apenas com permissão de leitura de arquivos brutos |
| `GetTotalSize()` antes de outra chamada criar a pasta | Lança `DirectoryNotFoundException` | Retorna `0` |
| `DeleteFile` em um arquivo do jogador | Apaga o arquivo | Lança `UnauthorizedAccessException` |
| `RenameFile` em um arquivo do jogador | Salva uma cópia com o novo nome, depois lança `IOException`. O arquivo do jogador permanece | Lança `UnauthorizedAccessException` |
| Valor negativo em `offset` ou `length` | O valor não é verificado | Lança `ArgumentOutOfRangeException` |
| Nomes com caracteres fora do conjunto ASCII | São salvos, mas não são localizados novamente | Funcionam |
| `index.wasmdata` | Nunca é usado para localizar um arquivo, mas as chamadas que encontram um arquivo existente gravam no índice, e seu tamanho entra na cota | Não é usado |

Até que uma build do jogo incorpore o código mais recente, solicite `FileStorageReadRawFiles` junto com `FileStorageApiAllowed`, use nomes curtos com caracteres ASCII, chame `FileExists` antes de `ReadFile`, `GetFileSize` ou `DeleteFile` (uma única chamada a `FileExists` também cria a pasta necessária para `GetTotalSize`) e verifique os dois sinalizadores antes de criar um arquivo. Para alterar um trecho do arquivo, regrave o arquivo inteiro com `WriteFile(name, bytes)` em vez de gravar a partir de um deslocamento. Para acrescentar dados, crie o arquivo com `WriteFile(name, bytes)` e use `WriteFile(name, bytes, GetFileSize(name))` somente quando ele já existir. Isso funciona na build do jogo porque qualquer deslocamento maior que 0 acrescenta os dados ao fim.

## Gravação segura [#saving-safely]

Uma gravação completa usa um arquivo temporário que depois substitui o arquivo anterior. Na build atual do jogo, o arquivo antigo é apagado primeiro e a substituição ocorre mesmo quando a gravação falha antes de terminar (por exemplo, quando o disco está cheio). Assim, uma falha de gravação pode deixar um arquivo incompleto. Se a verificação da cota falhar, a chamada lança uma exceção antes de modificar qualquer arquivo. Se for importante preservar os dados salvos, mantenha duas cópias e alterne as gravações entre elas, como no exemplo abaixo, e inclua um número de versão nos dados para identificar arquivos danificados ou desatualizados.

O jogo mascara cada arquivo com uma chave aleatória armazenada no próprio arquivo. A solicitação de permissão informa que os dados são criptografados, mas essa técnica apenas dificulta uma leitura casual. Qualquer jogador pode ler ou editar os próprios arquivos salvos. Mantenha informações sigilosas fora do armazenamento e valide todos os valores carregados, pois o jogador pode alterá-los.

## Exemplo [#example]

Este script de mundo mantém dois slots de salvamento, alterna as gravações entre eles e carrega o mais recente que contém dados válidos. Chame `Save` a partir de um botão ou de outro trecho do script após uma alteração.

```csharp
using System;
using System.Linq;
using UnityEngine;
using WasmScripting;

// World script. Keeps two save slots and writes them in turn, so a write that fails
// partway can only damage the older copy. Loads the newest slot that reads back cleanly.
public partial class TwoSlotSave : WasmBehaviour
{
    const uint Magic = 0x31564153; // "SAV1"
    static readonly string[] Slots = { "save-a.bin", "save-b.bin" };

    public int coins;
    public int level = 1;

    uint sequence;  // goes up by one with every save
    bool canRead;   // FileStorageApiAllowed
    bool canCreate; // FileStorageReadRawFiles as well, needed to create files in this game build
    bool loaded;

    void Start()
    {
        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions p)
    {
        try
        {
            canRead = p.FileStorageApiAllowed;
            canCreate = canRead && p.FileStorageReadRawFiles;
            if (canRead && !loaded)
            {
                loaded = true;
                LoadNewest();
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] " + e.GetBaseException().Message);
        }
    }

    [ExternallyVisible]
    public void Save()
    {
        if (!canRead) return;
        string slot = Slots[(int)((sequence + 1) % 2)];
        try
        {
            if (!canCreate && !FileStorage.FileExists(slot)) return;
            using var w = new BufferWriter(16);
            w.Write(Magic);
            w.Write(sequence + 1);
            w.Write(coins);
            w.Write(level);
            FileStorage.WriteFile(slot, w.Span);
            sequence++;
        }
        catch (Exception e)
        {
            // The quota or the file limit was reached, or storage was just turned off.
            Debug.LogWarning("[Save] could not save " + slot + ": " + e.GetBaseException().Message);
        }
    }

    void LoadNewest()
    {
        bool found = false;
        foreach (string slot in Slots)
        {
            if (!TryRead(slot, out uint seq, out int savedCoins, out int savedLevel)) continue;
            if (found && seq <= sequence) continue;
            found = true;
            sequence = seq;
            coins = savedCoins;
            level = savedLevel;
        }
    }

    static bool TryRead(string slot, out uint seq, out int coins, out int level)
    {
        seq = 0;
        coins = 0;
        level = 1;
        try
        {
            if (!FileStorage.FileExists(slot)) return false;
            // Copy the bytes out: in the game, CVRFile.Bytes points at memory the
            // CVRFile frees later. (System.Linq makes this line compile in Unity too.)
            byte[] data = FileStorage.ReadFile(slot).Bytes.ToArray();
            var r = new BufferReader(data);
            if (r.Remaining != 16) return false;
            r.Read(out uint magic);
            r.Read(out seq);
            r.Read(out coins);
            r.Read(out level);
            // Players can edit or damage their files, so check every value.
            return magic == Magic && coins >= 0 && level >= 1 && level <= 100;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] could not read " + slot + ": " + e.GetBaseException().Message);
            return false;
        }
    }
}
```

[BufferWriter e BufferReader](api/buffer-reader-writer.md) facilitam o empacotamento dos bytes, como neste exemplo. O [exemplo de bloco de notas com armazenamento de arquivos](examples/05-file-storage-notepad.md) salva texto, e [Permissões de mundo](world-permissions.md#complete-example) apresenta um exemplo de salvamento de configurações que continua funcionando quando o jogador recusa a permissão de armazenamento.

## Localização dos arquivos [#where-the-files-are]

Cada mundo recebe uma pasta própria, com sua própria cota e seu próprio conjunto de nomes de arquivos.

| Sistema | Pasta |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux com Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` dentro da biblioteca do Steam onde o jogo está instalado |

O botão Open Storage Folder na página de permissões do mundo abre a pasta. Os arquivos salvos recebem o nome `<hash>.wasmdata`, o que impede identificá-los pelo nome. Os arquivos que o jogador coloca na pasta mantêm o nome original. Uma sessão de Build & Test usa um ID de mundo próprio, diferente do ID do mundo publicado. Para reiniciar o armazenamento durante um teste, saia do mundo, apague a pasta `LocalStorage` e carregue o mundo novamente. Apague também o arquivo `WasmPermissions.json` que fica ao lado da pasta para que a solicitação de permissão volte a aparecer.

## Tópicos relacionados [#related]

[Permissões de mundo](world-permissions.md) explica como solicitar armazenamento e definir a cota, [Limites](limits.md) reúne todos os limites e [Permissões](permissions.md) explica o que um script pode acessar fora do armazenamento.
