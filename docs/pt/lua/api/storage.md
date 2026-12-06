---
title: "Armazenamento"
description: "A variável global Storage oferece um compartimento público em JSON e um privado criptografado para cada conteúdo, ambos no computador do jogador local. Também dá acesso de somente leitura aos compartimentos públicos de outros conteúdos."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Um script usa `Storage` para guardar dados entre sessões. O jogo mantém dois compartimentos de pares de chave e valor, `Storage.Public` e `Storage.Private`, no computador do jogador local para o avatar, prop ou mundo do script. Só o proprietário do conteúdo pode gravar nesses compartimentos. Como o jogo salva as alterações em disco automaticamente, a API não oferece um método `Save()`.

## Funcionamento do armazenamento [#how-storage-works]

Cada cliente mantém os próprios arquivos. Como cada compartimento está associado ao usuário local e ao ID de um recurso, cada jogador tem uma cópia dos dados. Mesmo que outra pessoa esteja usando o avatar, o script lê o arquivo que o cliente local mantém para esse avatar.

Na pasta de dados persistentes do jogo, o diretório `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/` contém o arquivo `public.json` do compartimento público e o arquivo `private.dat` do compartimento privado.

| Conteúdo | Limite de tamanho por compartimento |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Prop | 100 KiB (102400 bytes) |
| Mundo | 4 MiB (4194304 bytes) |

O limite se aplica apenas aos dados gravados pelo script, sem contar os cabeçalhos nem os bytes extras da criptografia.

### Gravação no disco [#saving]

As alterações permanecem na memória até o jogo gravá-las em disco. A cada 5 segundos, o jogo verifica se há gravações pendentes, mas grava cada compartimento alterado no máximo uma vez a cada 30 segundos. Também salva os dados quando o último script que usa o compartimento é descarregado e quando o jogo é encerrado.

### Permissões de acesso [#who-can-do-what]

| Operação | Quando é permitida |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Sempre. |
| `Set*`, `Clear()` | Quando o proprietário do conteúdo do script é local (qualquer script de mundo, seu próprio avatar ou seu próprio prop). |
| `Storage.Private` | Vale a mesma regra da gravação. Tentar ler o compartimento privado no script do avatar ou prop de outra pessoa lança uma exceção. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Quando o objeto de armazenamento pertence ao mesmo conteúdo que o script. |

## Variável global Storage [#storage-global]

| Membro | Descrição |
| --- | --- |
| `Storage.Public` | O [compartimento público](#public-bin). |
| `Storage.Private` | O [compartimento privado](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Um [compartimento público de somente leitura](#read-only-public-bin) de outro conteúdo. |

## Membros dos compartimentos [#bin-members]

Os mesmos membros estão disponíveis nos dois compartimentos.

### Propriedades [#properties]

| Nome | Tipo | Descrição |
| --- | --- | --- |
| `HasData` | `bool` | Indica se o jogo encontrou e carregou um arquivo. |
| `SizeAllowed` | `int` | Limite de bytes do compartimento (veja a tabela acima). |
| `CurrentSize` | `int` | Total de bytes em uso. |
| `Path` | `string` | Caminho completo do arquivo. |
| `IsEncrypted` | `bool` | `true` para o compartimento privado e `false` para o público. |

### Métodos [#methods]

| Nome | Descrição |
| --- | --- |
| `GetBoolean(string key) : bool?` | Valor como booleano, ou `nil` se estiver ausente. |
| `GetNumber(string key) : number?` | Valor como número, ou `nil` se estiver ausente. |
| `GetString(string key) : string?` | Valor como string, ou `nil` se estiver ausente. |
| `GetTable(string key) : table?` | Valor como tabela, ou `nil` se estiver ausente. |
| `HasValue(string key) : bool` | Indica se a chave existe. |
| `SetBoolean(string key, bool? value) : void` | Define um booleano. Passe `nil` para remover a chave. |
| `SetNumber(string key, number? value) : void` | Define um número. Passe `nil` para remover a chave. |
| `SetString(string key, string? value) : void` | Define uma string. Passe `nil` para remover a chave. |
| `SetTable(string key, table? value) : void` | Define uma tabela. Passe `nil` para remover a chave. |
| `Clear() : void` | Remove todas as chaves. |

:::caution
Ao gravar uma tabela, `SetTable` descarta sem aviso qualquer valor que não seja `nil`, número, booleano, string ou tabela, inclusive em tabelas aninhadas. Funções, corrotinas e userdata ficam de fora da gravação.
:::

## Compartimento público [#public-bin]

O jogo grava `Storage.Public` em JSON sem criptografia. Esse compartimento é indicado para configurações que o usuário pode querer editar manualmente e para dados que precisam ficar disponíveis para leitura por outros conteúdos.

## Compartimento privado [#private-bin]

O jogo grava `Storage.Private` em formato binário criptografado para dificultar alterações em dados como pontuações e progresso. Como o arquivo fica no computador do usuário, ainda é possível adulterá-lo. Consulte [Segurança](../security#persistence).

## Compartimento público de somente leitura [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` abre o compartimento público de outro recurso para leitura e retorna um objeto que oferece apenas `HasData`, `HasValue` e os métodos `Get*`. Se o arquivo não existir, `HasData` retorna `false`. Já uma string de GUID inválida faz a chamada gerar um erro.

Como o argumento `contentType` recebe um valor de `CVR.CVRContentType`, carregue o módulo `CVR` antes da chamada.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Os valores possíveis são `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` e `CVR.CVRContentType.World`.

O [exemplo de persistência de dados](../examples/persistence) mostra um script completo.
