---
title: "Armazenamento"
description: "A variável global Storage oferece um compartimento público em JSON e um privado criptografado por conteúdo no computador do jogador local, além de acesso de somente leitura aos compartimentos públicos de outros conteúdos."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Com `Storage`, um script pode guardar dados entre sessões. `Storage.Public` e `Storage.Private` são compartimentos de armazenamento de pares de chave e valor. O jogo guarda os dois no computador do jogador local para o avatar, prop ou mundo em que o script roda. Só o proprietário do conteúdo pode gravar neles. O jogo salva as alterações no disco automaticamente, por isso a API não tem um método `Save()`.

## Como o armazenamento funciona

Cada cliente mantém seus próprios arquivos. Um compartimento pertence ao usuário local e está associado ao ID de um recurso. Por isso, cada jogador tem sua própria cópia dos dados. Em avatares, isso significa que o script do avatar de outra pessoa lê o arquivo do jogador local para aquele avatar.

Os arquivos ficam na pasta de dados persistentes do jogo, em `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. O compartimento público fica em `public.json`, e o privado, em `private.dat`.

| Conteúdo | Limite de tamanho por compartimento |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Prop | 100 KiB (102400 bytes) |
| Mundo | 4 MiB (4194304 bytes) |

Só os dados que você guarda contam para o limite. Cabeçalhos e bytes extras da criptografia ficam fora da conta.

### Gravação no disco

As alterações ficam na memória até o jogo gravá-las no disco. O jogo verifica se há gravações pendentes a cada 5 segundos e grava cada compartimento alterado no máximo uma vez a cada 30 segundos. Também salva quando o último script que usa o compartimento deixa de rodar e quando o jogo é fechado.

### Permissões de acesso

| Operação | Quando é permitida |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Sempre. |
| `Set*`, `Clear()` | Quando o proprietário do conteúdo do script é local (qualquer script de mundo, seu próprio avatar ou seu próprio prop). |
| `Storage.Private` | Vale a mesma regra da gravação. Tentar ler o compartimento privado no script do avatar ou prop de outra pessoa lança uma exceção. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Quando o objeto de armazenamento pertence ao mesmo conteúdo que o script. |

## Variável global Storage

| Membro | Descrição |
| --- | --- |
| `Storage.Public` | O [compartimento público](#public-bin). |
| `Storage.Private` | O [compartimento privado](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Um [compartimento público de somente leitura](#read-only-public-bin) de outro conteúdo. |

## Membros dos compartimentos

Os dois compartimentos têm os mesmos membros.

### Propriedades

| Nome | Tipo | Descrição |
| --- | --- | --- |
| `HasData` | `bool` | Indica se o jogo encontrou e carregou um arquivo. |
| `SizeAllowed` | `int` | Limite de bytes do compartimento (veja a tabela acima). |
| `CurrentSize` | `int` | Total de bytes em uso. |
| `Path` | `string` | Caminho completo do arquivo. |
| `IsEncrypted` | `bool` | `true` para o compartimento privado e `false` para o público. |

### Métodos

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
`SetTable` só guarda valores `nil`, números, booleanos, strings e tabelas. A função descarta sem aviso valores de outros tipos, como funções, corrotinas e userdata, inclusive em tabelas aninhadas.
:::

## Compartimento público

O jogo guarda `Storage.Public` em JSON sem criptografia. Use esse compartimento para configurações que o usuário talvez queira editar à mão e para dados que você quer disponibilizar para leitura por outros conteúdos.

## Compartimento privado

O jogo guarda `Storage.Private` em formato binário criptografado. Use esse compartimento para dados de estado que você quer proteger contra edições casuais, como pontuações ou progresso. Como o arquivo fica no computador do usuário, ele ainda pode ser adulterado. Veja [Segurança](../security#persistence).

## Compartimento público de somente leitura

`Storage.GetPublicStorage(contentType, assetGuid)` abre o compartimento público de outro recurso para leitura. O compartimento retornado só tem `HasData`, `HasValue` e os métodos `Get*`. Se o arquivo não existir, `HasData` fica em `false`. Se a string do GUID for inválida, a chamada gera um erro.

Como `contentType` é um valor de `CVR.CVRContentType`, carregue primeiro o módulo `CVR`:

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Os valores são `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` e `CVR.CVRContentType.World`.

Para ver um script completo, consulte o [exemplo de persistência de dados](../examples/persistence).
