---
title: Permissões de mundo
description: Permissões adicionais que um script de mundo do ChilloutVR pode solicitar ao usuário, como acesso à identidade, armazenamento de arquivos, cota de armazenamento e domínios HTTP.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Um script de mundo só pode usar determinados recursos com autorização do usuário. O pedido feito com `WorldPermissions.Request(...)` pode incluir acesso ao ID real do usuário, armazenamento de arquivos com a cota correspondente, leitura de arquivos brutos ou uma lista de domínios HTTPS. O usuário analisa o pedido na página de permissões, e o jogo guarda as decisões de cada mundo em `ChilloutVR/WorldData/{worldId}/WasmPermissions.json`, na pasta local de dados de aplicativos. Como a API só existe no linker de mundos, props e avatares não podem usá-la.

## Conjunto de permissões [#the-permission-set]

O script consulta as permissões em `WasmScripting.WorldPermissions` e monta o pedido com uma instância de `WasmScripting.WorldPermissions`. No host, `WasmWorldPermissions` representa o conjunto de permissões.

| Campo | Valor padrão no módulo | Efeito |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Sem essa permissão, `Player.GetUserId()` retorna `Guid.Empty` como string. A chamada a `GetUsername()` funciona sem a permissão. |
| `FileStorageApiAllowed` | `false` | Sem essa permissão, toda chamada a `FileStorage` lança uma exceção. |
| `FileStorageReadRawFiles` | `false` | Permite que, durante a leitura, o jogo recorra aos arquivos brutos que o usuário colocou na pasta `LocalStorage` do mundo. Na build atual do jogo, essa permissão também é necessária para criar um arquivo. Veja [Armazenamento de arquivos](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Cota em bytes. |
| `HttpApiAllowed` | `false` | O jogo salva e distribui esse valor. Esta build ainda não tem um binding HTTP no host. |
| `HttpAllowedDomains` | nenhum | Cada entrada precisa começar com `https://`. Caso contrário, o pedido lança uma exceção com a mensagem "only https protocol is allowed in http api". |

Os valores padrão da tabela se aplicam ao módulo. Se o mundo ainda não tiver um arquivo de permissões salvo, o host parte de um novo `WasmWorldPermissions`, com todos os sinalizadores desativados e cota zero até que o usuário aplique o pedido.

## Fluxo da solicitação de permissões [#request-flow]

1. Quando `CVRGameEventSystem.World.OnWorldLoad` sinaliza o carregamento de um mundo criado por um usuário, `WorldPermissionsManager` carrega `WasmPermissions.json` ou usa o conjunto padrão vazio, dispara `OnPermissionsChanged` e redefine o sinalizador que indica se um pedido já foi exibido na sessão. As máquinas virtuais do mundo que definem `OnWorldPermissionsChanged` recebem o estado atual.
2. A chamada do script a `WorldPermissions.Request(permissions)` aciona a função do host `WorldPermissions_fn_Request_1(structPtr)`, no módulo `CVR`. Com binding exclusivo do linker de mundos, a função lê da memória do módulo uma estrutura `WorldPermissionsMarshalStruct` e a converte.
3. `RequestNewPermissions` só abre a página de permissões se o jogo ainda não tiver exibido um pedido na sessão e se as permissões solicitadas diferirem do conjunto atual, conforme a comparação de `IsContentsSame`. Assim, a página pode aparecer no máximo uma vez a cada carregamento do mundo.
4. A página `WasmPermissionsPage` exibe um controle para ativar ou desativar cada sinalizador, um controle deslizante para ajustar a cota de armazenamento, a lista de domínios solicitados em texto de somente leitura, um botão para abrir a pasta de armazenamento e o botão Apply.
5. Quando o usuário seleciona Apply, `AcceptPermissions` grava `WasmPermissions.json`. Se as permissões gravadas forem do mundo atual, o método dispara `OnPermissionsChanged` e substitui `CurrentPermissions`.
6. A máquina virtual chama a função `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`, exportada pelo módulo, e o módulo encaminha o evento a todos os comportamentos que definem `OnWorldPermissionsChanged`. A inscrição no evento é exclusiva das máquinas virtuais de mundos.

## Controle deslizante da cota de armazenamento [#storage-slider]

Em `WasmPermissionsPage`, o controle deslizante oferece 46 valores predefinidos, de 1 KB a 16 GB (`17179869184` bytes).

## Arquivos no disco [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

No caminho, `{worldId}` corresponde ao ID do mundo publicado. A página [Armazenamento de arquivos](file-storage.md) explica como o jogo organiza esses arquivos.

## Relação com as verificações de acesso [#relation-to-access-checks]

As permissões de mundo complementam a separação entre linkers e as verificações de proprietário e de escopo descritas em [Permissões e controle de acesso](permissions.md). Como o linker de props não oferece nenhuma função de `FileStorage`, essas permissões não podem conceder a props ou avatares acesso ao armazenamento de arquivos.

## Consulta das permissões atuais [#reading-the-current-state]

A API do módulo disponibiliza o conjunto atual em `WorldPermissions.CurrentPermissions`. Em geral, o script solicita as permissões uma única vez e trata as alterações em `OnWorldPermissionsChanged`, evento que também é disparado uma vez no carregamento, com o estado salvo.

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 1024 * 1024,
        });
    }

    void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadGame();
    }

    void LoadGame() { }
}
```

## Código de referência [#source]

| Tipo | Função |
|------|------|
| `WasmWorldPermissions` | Conjunto de permissões no host. |
| `WorldPermissionsManager` | Carrega e salva permissões e limita a exibição do pedido a uma vez por sessão. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Estrutura trocada entre o módulo e o host. Verifica o prefixo `https://`. |
| `WasmPermissionsPage` | Interface e valores do controle deslizante. |
| `WasmScripting.WorldPermissions` | API do módulo. |

## Tópicos relacionados [#related]

A página [Permissões e controle de acesso](permissions.md) descreve as verificações que se aplicam em todos os casos, e [Armazenamento de arquivos](file-storage.md) apresenta a API à qual essas permissões dão acesso. A comunicação em [rede](networking.md) dentro da instância dispensa permissões de mundo.
