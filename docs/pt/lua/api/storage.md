---
title: "Armazenamento"
description: "A variável global Storage oferece um compartimento público em JSON e um privado criptografado por conteúdo no computador do jogador local, além de acesso de somente leitura aos compartimentos públicos de outros conteúdos."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

Com `Storage`, um script pode manter dados entre sessões, como configurações, recordes de pontuação ou o progresso em um mundo. `Storage.Public` e `Storage.Private` são compartimentos de pares de chave e valor armazenados no computador do jogador local para o avatar, prop ou mundo em questão. Somente o proprietário do conteúdo tem permissão de escrita. O jogo grava as alterações em disco automaticamente, por isso a API não oferece um método `Save()`.

## Funcionamento do armazenamento [#how-storage-works]

Cada computador mantém arquivos próprios, sem compartilhamento pela rede. Como cada compartimento pertence ao usuário local e está associado a um único ID de recurso, cada jogador tem uma cópia independente dos dados. Considere essa distinção em avatares e props com a opção de execução desativada. O script de um avatar usado por outra pessoa lê o arquivo do jogador local para aquele avatar, em vez do arquivo de quem usa o avatar.

Os arquivos ficam na pasta de dados do jogo, `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` no Windows, em `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\`. O compartimento público corresponde a `public.json` e o privado a `private.dat`. O script pode consultar o caminho completo por meio de `Storage.Public.Path`.

| Conteúdo | Limite de tamanho por compartimento |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Prop | 100 KiB (102400 bytes) |
| Mundo | 4 MiB (4194304 bytes) |

O limite considera somente os dados do script. Cabeçalhos e bytes adicionais da criptografia ficam fora da contagem.

### Gravação em disco [#saving]

As alterações ficam na memória até que o jogo as grave em disco. O jogo verifica se houve alterações a cada 5 segundos e grava cada compartimento alterado no máximo uma vez a cada 30 segundos. Também grava os dados quando o último script que usa o compartimento é descarregado (quando o prop é removido, o avatar ou o mundo é descarregado) e ao encerrar o jogo. Se o jogo fechar inesperadamente, as alterações posteriores à última gravação serão perdidas.

### Permissões de acesso [#who-can-do-what]

| Operação | Condição de acesso |
| --- | --- |
| `Get*`, `HasValue`, `HasData`, `CurrentSize`, `SizeAllowed`, `Path`, `IsEncrypted` em `Storage.Public` | Sempre permitido. |
| `Set*` e `Clear()` em qualquer compartimento | O jogador local é proprietário do conteúdo (qualquer script de mundo, do próprio avatar ou do próprio prop). |
| Qualquer operação em `Storage.Private`, inclusive leitura | Exclusivo do proprietário, como na regra anterior. Em avatares ou props de outros jogadores, até a leitura de `Storage.Private` gera erro. |
| `Storage.GetPublicStorage(...)` | Sempre permitido. |

Quando a opção de execução está ativada, somente o proprietário executa o script do avatar ou prop. Por isso, as restrições só passam a ter efeito prático quando a opção é desativada. Consulte [Contexto e permissões](./context-and-permissions) para entender a opção.

## Variável global Storage [#storage-global]

| Membro | Descrição |
| --- | --- |
| `Storage.Public` | [Compartimento público](#public-bin). |
| `Storage.Private` | [Compartimento privado](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | [Compartimento público de somente leitura](#read-only-public-bin) de outro conteúdo. |

## Membros dos compartimentos [#bin-members]

Ambos os compartimentos oferecem os mesmos membros.

### Propriedades [#properties]

| Nome | Tipo | Descrição |
| --- | --- | --- |
| `HasData` | `bool` | Indica se o jogo encontrou e carregou um arquivo. |
| `SizeAllowed` | `int` | Quantidade de bytes permitida para o compartimento (consulte a tabela anterior). |
| `CurrentSize` | `int` | Tamanho dos dados do compartimento na última gravação feita pelo jogo. No compartimento público, o valor também é definido durante o carregamento do arquivo. No privado, o valor é `0` até a primeira gravação. As chamadas a `Set*` não alteram esse valor. |
| `Path` | `string` | Caminho completo do arquivo. |
| `IsEncrypted` | `bool` | `true` no compartimento privado e `false` no público. |

### Métodos [#methods]

| Nome | Descrição |
| --- | --- |
| `GetBoolean(string key) : bool?` | Valor booleano, ou `nil` se não existir. |
| `GetNumber(string key) : number?` | Valor numérico, ou `nil` se não existir. |
| `GetString(string key) : string?` | Valor como string, ou `nil` se não existir. |
| `GetTable(string key) : table?` | Valor como tabela, ou `nil` se não existir. |
| `HasValue(string key) : bool` | Indica se a chave está presente. |
| `SetBoolean(string key, bool? value) : void` | Atribui um booleano ou remove a chave com `nil`. |
| `SetNumber(string key, number? value) : void` | Atribui um número ou remove a chave com `nil`. |
| `SetString(string key, string? value) : void` | Atribui uma string ou remove a chave com `nil`. |
| `SetTable(string key, table? value) : void` | Armazena uma cópia da tabela ou remove a chave com `nil`. |
| `Clear() : void` | Exclui todas as chaves. |

:::caution
`SetTable` descarta sem aviso qualquer valor da tabela (ou de tabelas aninhadas) que não seja `nil`, número, booleano, string ou tabela. O método não grava funções, corrotinas nem userdata, como vetores ou GameObjects. Por isso, armazene `x`, `y` e `z` como números em vez de um `Vector3`.

Se a tabela tiver um elemento no índice `1`, `SetTable` conserva apenas a parte que forma uma lista (`[1]`, `[2]` e assim por diante, até a primeira lacuna) e descarta todas as outras chaves, inclusive as nomeadas. A regra também se aplica às tabelas aninhadas. Mantenha listas e campos nomeados em tabelas distintas, por exemplo, `{ items = {1, 2, 3}, count = 3 }`.
:::

Como `SetTable` armazena uma cópia, as alterações posteriores na tabela original não afetam os dados armazenados. Chame `SetTable` novamente depois de alterar a tabela.

## Compartimento público [#public-bin]

O jogo armazena `Storage.Public` em JSON sem criptografia. Use esse compartimento para configurações que o usuário possa querer editar manualmente e para dados que outros conteúdos precisem consultar.

## Compartimento privado [#private-bin]

`Storage.Private` usa um formato binário criptografado, destinado a estados que o usuário não deve editar facilmente, como pontuações ou progresso. Como o arquivo permanece no computador do usuário, ainda é possível adulterá-lo (consulte [Segurança](../security#persistence)).

## Compartimento público de somente leitura [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` abre o compartimento público de outro recurso para leitura. Com isso, um prop pode, por exemplo, consultar configurações que um mundo salvou para o mesmo jogador. O compartimento retornado oferece apenas `HasData`, `HasValue` e os métodos `Get*`. Quando o arquivo não existe, `HasData` vale `false`. Uma string que não corresponda a um GUID válido gera um erro e interrompe o script. Por isso, valide a entrada do usuário antes de passá-la ao método.

Como `contentType` recebe um valor de `CVR.CVRContentType`, carregue primeiro o módulo `CVR`.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Os valores disponíveis são `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` e `CVR.CVRContentType.World`.

## Solução de problemas de gravação [#when-saving-goes-wrong]

Quando ocorre um problema de gravação, o jogo registra o erro em `Player.log` sem gerar erro no script. Se um compartimento exceder o limite de tamanho no momento da gravação, o jogo cancela a operação, mantém o conteúdo anterior do arquivo em disco e registra uma linha que começa com `Failed to save the persistence file`. Como `CurrentSize` só muda quando o jogo grava o compartimento, o valor não acompanha as alterações imediatamente e, após uma falha de gravação, continua indicando o último tamanho válido. O jogo só tenta gravar novamente depois de uma alteração no compartimento. Limite o crescimento das listas no próprio script, por exemplo, definindo uma quantidade máxima de elementos.

Se o jogo não conseguir ler um arquivo ao carregar o conteúdo, inicializa o compartimento vazio, mantém o arquivo danificado no mesmo local com `.broken.load` acrescentado ao nome e registra `Failed to load the persistence file ... The file has been Reset...`. Para o script, `HasData` vale `false`, assim como na primeira execução.

## Testes [#testing]

Para simular novamente a primeira execução, exclua a pasta do recurso em `Persistence` enquanto o conteúdo estiver descarregado, por exemplo, com o jogo fechado. Caso contrário, o jogo voltará a gravar as alterações pendentes quando descarregar o conteúdo. A maneira mais rápida de conferir os dados salvos pelo script é abrir `public.json` em um editor de texto.

Consulte o [exemplo de persistência de dados](../examples/persistence) para ver um script completo.
