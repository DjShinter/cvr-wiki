---
title: Permissões de mundo
description: Os acessos adicionais que um script de mundo pode solicitar ao usuário, como identidade, armazenamento de arquivos, cota de armazenamento e domínios HTTP.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Um script de mundo precisa da autorização do usuário para usar alguns recursos. Com `WorldPermissions.Request(...)`, o script pode pedir acesso ao ID real do usuário, ao armazenamento de arquivos com uma cota, à leitura de arquivos brutos ou a uma lista de domínios HTTPS. O usuário revisa o pedido na página de permissões. O jogo salva as decisões de cada mundo em `ChilloutVR/WorldData/{worldId}/WasmPermissions.json`, na pasta local de dados de aplicativos. A API só existe no linker de mundos, então scripts de props e avatares ficam sem acesso a ela.

## Conjunto de permissões

No módulo, o conjunto é `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`). No host, é `WasmWorldPermissions`.

| Campo | Valor padrão no módulo | Efeito |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Sem essa permissão, `Player.GetUserId()` retorna `Guid.Empty` como string. A chamada a `GetUsername()` funciona sem a permissão. |
| `FileStorageApiAllowed` | `false` | Sem essa permissão, toda chamada a `FileStorage` lança uma exceção. |
| `FileStorageReadRawFiles` | `false` | Permite que, durante a leitura, o jogo recorra aos arquivos brutos que o usuário colocou na pasta `LocalStorage` do mundo. Na build atual do jogo, essa permissão também é necessária para criar um arquivo. Veja [Armazenamento de arquivos](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Cota em bytes. |
| `HttpApiAllowed` | `false` | O jogo salva e distribui esse valor. Esta build ainda não tem um binding HTTP no host. |
| `HttpAllowedDomains` | nenhum | Cada entrada precisa começar com `https://`. Caso contrário, o pedido lança uma exceção com a mensagem "only https protocol is allowed in http api". |

Se o mundo ainda não tiver um arquivo salvo, o host começa com um novo `WasmWorldPermissions`. Todos os sinalizadores ficam desativados e a cota fica em 0 até que o usuário aplique um pedido de permissões.

## Fluxo do pedido

1. No carregamento de um mundo criado por um usuário, o evento `CVRGameEventSystem.World.OnWorldLoad` faz o `WorldPermissionsManager` carregar `WasmPermissions.json` (ou o conjunto padrão vazio), disparar `OnPermissionsChanged` e zerar o sinalizador que limita a exibição do pedido a uma vez por sessão. As máquinas virtuais do mundo que definem `OnWorldPermissionsChanged` recebem o estado atual.
2. O script chama `WorldPermissions.Request(permissions)`, que corresponde à função do host `WorldPermissions_fn_Request_1(structPtr)` no módulo `CVR`, com binding apenas no linker de mundos. A função lê uma estrutura `WorldPermissionsMarshalStruct` da memória do módulo e a converte.
3. `RequestNewPermissions` só abre a página se nenhum pedido tiver sido exibido na sessão e se o pedido for diferente do conjunto atual (`IsContentsSame`). Assim, um mundo pode exibir no máximo um pedido por carregamento.
4. `WasmPermissionsPage` mostra um controle para ativar ou desativar cada sinalizador, um controle deslizante para a cota, os domínios solicitados como texto de somente leitura, um botão para abrir a pasta de armazenamento e o botão Apply.
5. Ao clicar em Apply, `AcceptPermissions` grava `WasmPermissions.json`. Se o arquivo for do mundo atual, o método dispara `OnPermissionsChanged` e substitui `CurrentPermissions`.
6. A máquina virtual chama a função exportada pelo módulo `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`. O módulo encaminha o evento a todos os comportamentos que definem `OnWorldPermissionsChanged`. Só as máquinas virtuais de mundos se inscrevem nesse evento.

## Controle deslizante de armazenamento

O controle deslizante de `WasmPermissionsPage` tem 46 posições fixas, de 1 KB a 16 GB (`17179869184` bytes).

## Arquivos no disco

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` é o ID do mundo publicado. Veja como os arquivos ficam organizados em [Armazenamento de arquivos](file-storage.md).

## Relação com as verificações de acesso

As permissões de mundo se somam à divisão entre linkers e às verificações de proprietário e de escopo descritas em [Permissões e controle de acesso](permissions.md). Elas não liberam armazenamento de arquivos para props ou avatares, pois o linker de props não tem funções de `FileStorage`.

## Como ler o estado atual

A API do módulo expõe o conjunto atual em `WorldPermissions.CurrentPermissions`. Em geral, você faz o pedido uma vez e trata a mudança em `OnWorldPermissionsChanged`. Esse evento também dispara uma vez durante o carregamento, com o estado salvo.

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

## Código de referência

| Tipo | Função |
|------|------|
| `WasmWorldPermissions` | Conjunto de permissões no host. |
| `WorldPermissionsManager` | Carrega e salva permissões e limita a exibição do pedido a uma vez por sessão. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Estrutura trocada entre o módulo e o host. Verifica o prefixo `https://`. |
| `WasmPermissionsPage` | Interface e valores do controle deslizante. |
| `WasmScripting.WorldPermissions` | API do módulo. |

## Veja também

[Permissões e controle de acesso](permissions.md) explica as verificações que sempre se aplicam. [Armazenamento de arquivos](file-storage.md) descreve a API que essas permissões liberam. A comunicação em [rede](networking.md) dentro da instância dispensa permissões de mundo.
