---
title: Permissões de mundo
description: "Permissões opcionais para scripts de mundos: IDs reais de usuários, armazenamento de arquivos e arquivos do jogador. O que ele vê e como tratar a resposta."
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

Um script de mundo pode solicitar ao jogador acesso a alguns recursos opcionais: os IDs reais dos usuários, armazenamento de arquivos com cota e leitura de arquivos que o jogador colocou na pasta de armazenamento do mundo. O script faz o pedido com `WorldPermissions.Request`, o jogador decide em uma página do Quick Menu e o script recebe a resposta em `OnWorldPermissionsChanged`. Apenas scripts de mundos podem fazer esse pedido, e o mundo deve continuar funcionando mesmo quando o jogador não concede as permissões.

## Recursos liberados por cada permissão [#what-each-permission-unlocks]

As permissões são campos da classe `WasmScripting.WorldPermissions`. Os valores padrão são os que uma instância criada com `new WorldPermissions()` contém antes de qualquer configuração.

| Campo | Tipo | Padrão | O que permite | Sem a permissão |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` retorna o ID de usuário real de cada jogador. | `GetUserId()` retorna `00000000-0000-0000-0000-000000000000` para todos os jogadores. `GetUsername()` funciona em ambos os casos. |
| `FileStorageApiAllowed` | `bool` | `false` | A API de [armazenamento de arquivos](file-storage.md). | Toda chamada a `FileStorage`, exceto `GetTotalCapacity()`, lança uma exceção com uma mensagem que começa com `File Storage API is currently not permitted.` |
| `FileStorageReadRawFiles` | `bool` | `false` | Leitura dos arquivos que o jogador copiou para a pasta de armazenamento do mundo. Na build atual do jogo, também permite que `WriteFile` crie um arquivo que ainda não existe. | Ler ou excluir um arquivo com um nome para o qual não há arquivo salvo lança `ArgumentNullException`, assim como a primeira gravação de um novo arquivo. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 MB) | A cota em bytes para tudo o que o mundo grava. | Um mundo para o qual o jogador nunca respondeu à solicitação tem cota 0. |
| `HttpApiAllowed` | `bool` | `false` | Nenhum recurso por enquanto. A build atual do jogo não oferece uma API HTTP para scripts, apenas salva a escolha. | |
| `HttpAllowedDomains` | `string[]` | `null` | Nenhum recurso por enquanto. Os domínios são exibidos ao jogador e salvos junto com a escolha. Cada entrada precisa começar com `https://`. | |

A escolha sobre os IDs de usuário vale além dos scripts do próprio mundo. `Player.GetUserId()` responde de acordo com a escolha feita para o mundo atual, portanto um prop executado no mesmo cliente também obtém os IDs reais quando o mundo recebe essa permissão.

## Solicitação de permissões [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

Preencha uma instância de `WorldPermissions` com as permissões de que o mundo precisa e passe-a para `Request`. Os campos que não forem preenchidos mantêm os valores padrão, portanto um pedido de armazenamento de arquivos também solicita uma cota de 4 MB.

```csharp
using UnityEngine;
using WasmScripting;

public partial class AskForIdentity : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
    }

    void OnWorldPermissionsChanged()
    {
        Debug.Log("[Ask] user IDs allowed: " + WorldPermissions.CurrentPermissions.AccessUserIdentity);
    }
}
```

`Request` retorna imediatamente. A resposta chega mais tarde em `OnWorldPermissionsChanged`, ou nunca chega se o jogador ignorar a solicitação. As regras a seguir determinam se algo será exibido ao jogador.

| Regra | Efeito no script |
| --- | --- |
| No máximo uma solicitação por carregamento do mundo | A primeira chamada que exibe a solicitação esgota o limite daquele carregamento. Qualquer chamada posterior a `Request` durante a mesma visita fica sem efeito, mesmo que peça algo diferente. Entrar novamente no mundo inicia outro carregamento. |
| Solicitação exibida apenas quando há diferenças | Se o pedido corresponder exatamente às escolhas salvas pelo jogador para esse mundo (todos os sinalizadores, a cota e a lista de domínios), nenhuma página será aberta. Qualquer diferença abre a solicitação, inclusive um pedido de menos permissões. |
| Escolhas salvas por mundo | A resposta é salva para aquele mundo e lida novamente a cada visita posterior, mesmo após reiniciar o jogo. |
| Solicitação a partir de `Start` | O jogo só redefine o limite de uma solicitação por carregamento e lê as escolhas salvas depois de concluir o carregamento do mundo. Um pedido feito em `Awake` ou durante a chamada a `OnWorldPermissionsChanged` que o mundo recebe durante o carregamento pode ser descartado caso o mundo anterior já tenha exibido uma solicitação. |
| Cota compatível com o controle deslizante | O controle deslizante da solicitação oferece apenas valores fixos, e a resposta do jogador salva o valor mais próximo da cota solicitada. Se a cota solicitada não corresponder a um desses valores, a escolha salva nunca coincidirá com o pedido, e o jogador verá a solicitação novamente a cada visita. |
| Domínios precisam começar com `https://` | Uma entrada vazia ou com qualquer outro esquema faz `Request` lançar uma exceção com a mensagem `only https protocol is allowed in http api`, sem exibir nada. Como nenhuma solicitação apareceu, é possível corrigir a lista e fazer outro pedido na mesma visita. |

Os valores disponíveis para a cota são 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512 e 768 KB, os mesmos valores em MB e, por fim, 1, 2, 3, 4, 6, 8, 12 e 16 GB, considerando que 1 KB corresponde a 1024 bytes. O valor padrão de 4 MB é um deles, assim como `64 * 1024`.

Como uma resposta parcial é salva tal como foi escolhida, se o jogador desativar alguma opção, na próxima visita a escolha será diferente do pedido e o jogador receberá outra solicitação, uma vez por visita. Em geral, esse é o comportamento desejado. Para solicitar permissões uma única vez, pule o pedido quando o jogador já tiver respondido.

```csharp
using WasmScripting;

public partial class AskOnce : WasmBehaviour
{
    bool heardSavedChoices;

    void OnWorldPermissionsChanged()
    {
        heardSavedChoices = true;
    }

    void Start()
    {
        // Every saved answer has a quota of at least 1 KB (the slider's lowest step).
        // A world this player has never answered reports 0.
        bool answeredBefore = heardSavedChoices
            && WorldPermissions.CurrentPermissions.FileStorageStorageLimit > 0;
        if (answeredBefore) return;

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }
}
```

## O que o jogador vê [#what-the-player-sees]

A solicitação abre o Quick Menu com uma caixa de diálogo intitulada "World Requesting Permissions" que exibe a mensagem "This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?" Há dois botões, Review e Ignore.

Ignore fecha o menu. Nenhuma escolha é salva e o script não recebe aviso, portanto trate a ausência de resposta como uma recusa durante aquela visita. Review abre a página "Configure World Permissions", com o ID do mundo abaixo do título e uma explicação de que as opções já vêm selecionadas conforme as configurações recomendadas pelo mundo.

| Controle | Função |
| --- | --- |
| User Identity | Define `AccessUserIdentity`. A dica indica que também abrange o nome de usuário, mas apenas o ID depende dessa permissão. |
| File Storage | Define `FileStorageApiAllowed`. |
| Read User Files | Define `FileStorageReadRawFiles`. Fica indisponível enquanto File Storage estiver desativado. |
| Open Storage Folder | Abre a pasta `LocalStorage` do mundo no Explorador de Arquivos (com Proton, no gerenciador de arquivos do próprio Wine). |
| File Storage Limit | Controle deslizante com os valores disponíveis para a cota, exibindo o valor em texto como "4 MB". Fica indisponível enquanto File Storage estiver desativado. |
| HTTPS Requests | Define `HttpApiAllowed` e exibe abaixo os domínios informados no pedido. |
| Apply | Salva as escolhas para aquele mundo e as envia ao script. |

Todas as opções começam com os valores solicitados, mas o jogador pode ativá-las ou desativá-las e aumentar ou reduzir a cota no controle deslizante antes de pressionar Apply. A resposta pode conceder todas as permissões, apenas parte delas (armazenamento sem Read User Files ou uma cota menor que a solicitada), ou nenhuma. O script precisa lidar com todos esses casos.

## Recebimento da resposta pelo script [#when-your-script-learns-the-answer]

Defina uma das formas do evento em qualquer `WasmBehaviour` no mundo.

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

O evento é disparado uma vez durante o carregamento do mundo com as escolhas que o jogador salvou para aquele mundo (todas as opções desativadas e cota 0 se nunca tiver respondido). É disparado novamente sempre que o jogador pressiona Apply para esse mundo, seja na solicitação ou mais tarde pelo menu. O evento chega a todos os comportamentos que o definem, inclusive aos que estão em objetos inativos. O jogo atualiza `WorldPermissions.CurrentPermissions` antes de disparar o evento. Quando o parâmetro é usado, ele contém esse mesmo objeto. Até a primeira chamada, `CurrentPermissions` contém os valores padrão da classe apresentados na primeira tabela.

Dentro do evento, a nova escolha já se aplica a `FileStorage`, portanto é possível carregar um arquivo de salvamento ali mesmo. `Player.GetUserId()` é a exceção. Quando a chamada ao evento resulta de o jogador pressionar Apply, `GetUserId()` continua respondendo de acordo com a escolha anterior até o retorno do evento. Leia os IDs de usuário no próximo quadro, por exemplo, definindo um sinalizador que `Update` consulta.

Trate as exceções dentro desse evento. A maioria dos eventos captura e registra uma exceção que escapa do código, mas este evento não faz isso. A chamada para naquele script, os scripts que ainda não receberam o evento deixam de recebê-lo (`WorldPermissions.CurrentPermissions` já contém a nova escolha) e o log registra uma `TrapException` sem a exceção original nem sua mensagem. Os scripts continuam em execução e recebem eventos posteriores, mas, se isso ocorrer após o jogador pressionar Apply, `Player.GetUserId()` continua respondendo de acordo com a escolha anterior até o mundo ser carregado novamente.

## Alteração ou revogação posterior de permissões [#changing-or-revoking-a-choice-later]

O jogador pode alterar a resposta a qualquer momento. No menu principal, abra a página de detalhes do mundo e pressione Permissions. A mesma página abre com as escolhas salvas, e Apply fica disponível assim que alguma opção é alterada. Se for o mundo atual do jogador, o script recebe `OnWorldPermissionsChanged` imediatamente.

Isso inclui a revogação de permissões. Quando File Storage é desativado, toda chamada a `FileStorage` volta a lançar exceção a partir daquele momento. Interrompa as gravações no próprio evento, sem esperar pela falha da próxima tentativa de salvar.

## Props e avatares [#props-and-avatars]

A API existe em props e avatares, mas não oferece funcionalidade útil nesses contextos. `Request` compila e retorna sem exibir a solicitação nem lançar exceção. Um prop nunca recebe `OnWorldPermissionsChanged`, de modo que `CurrentPermissions` mantém os valores padrão da classe. O mesmo vale para as cópias remotas de um avatar. No cliente de quem usa o avatar, a build atual do jogo envia ao avatar o evento `OnWorldPermissionsChanged` do mundo, portanto `CurrentPermissions` reflete as escolhas do mundo nesse contexto. O avatar continua sem poder solicitar permissões ou usar `FileStorage`. Se o código for compartilhado entre tipos de conteúdo, delimite o trecho de permissões com `#if CVR_SCRIPTING_CONTEXT_WORLD`.

## Testes [#testing]

O jogo salva a resposta em `WasmPermissions.json` dentro da pasta do mundo, ao lado da pasta `LocalStorage` usada pelo armazenamento de arquivos.

| Sistema | Pasta |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux com Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` dentro da biblioteca do Steam que contém o jogo |

O ID do mundo é aquele exibido abaixo do título da página de permissões. Uma sessão de Build & Test tem um ID próprio atribuído pelo CCK à build de teste. Assim, as sessões de teste mantêm escolhas e arquivos próprios, separados do mundo publicado.

1. Execute Build & Test para o mundo e responda à solicitação.
2. Saia do mundo, exclua `WasmPermissions.json` (ou a pasta inteira do mundo para limpar também os arquivos de salvamento) e carregue o mundo novamente. O jogo lê o arquivo durante o carregamento do mundo, então excluí-lo durante uma visita não altera nada até o próximo carregamento.
3. Repita com cada resposta: Apply com tudo ativado, Apply com File Storage ativado e Read User Files desativado, Apply com tudo desativado, uma cota abaixo da solicitada e Ignore.
4. Em um mundo publicado, altere a resposta pela página de detalhes do mundo durante uma visita e verifique se o script acompanha a mudança.

Registre no log os valores recebidos pelo evento, por exemplo, `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`, pois o próprio jogo não registra nada sobre a solicitação no log. A página [Erros de compilação e depuração](errors-and-debugging.md#where-the-log-is) explica onde encontrar o log.

## Exemplo completo [#complete-example]

Este script de mundo conserva o volume da música entre visitas. Sem armazenamento, ele continua funcionando, mas o volume volta ao valor inicial na próxima visita, e um rótulo informa o motivo ao jogador. Com armazenamento, mas sem Read User Files, o script consegue atualizar um arquivo de salvamento que já existe, porém não consegue criar um na build atual do jogo, e informa isso ao jogador. O valor escolhido antes da autorização de armazenamento é mantido e salvo assim que a permissão é concedida. Se uma gravação falhar (por uma cota pequena demais ou porque o armazenamento acabou de ser desativado), o script registra a falha no log sem interromper o funcionamento do controle deslizante.

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

// World script. Remembers the music volume between visits when the player allows
// file storage, and keeps it for the current visit only when they don't.
public partial class MusicVolumeSave : WasmBehaviour
{
    public AudioSource music;
    public TMP_Text status;

    const string FileName = "settings.bin";
    const byte FormatVersion = 1;

    float volume = 0.5f;
    bool changedThisVisit; // the player moved the slider before storage was allowed
    bool storage;          // FileStorage calls are allowed
    bool canCreate;        // the save file may be created (see UsePermissions)
    bool hasFile;          // the save file exists
    bool loaded;

    void Start()
    {
        ApplyVolume();
        UsePermissions(WorldPermissions.CurrentPermissions);

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 64 * 1024, // a step on the quota slider
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions granted)
    {
        try
        {
            UsePermissions(granted);
        }
        catch (Exception e)
        {
            Debug.LogError("[MusicVolumeSave] " + e.GetBaseException().Message);
        }
    }

    // Wired to a UI Slider's On Value Changed (dynamic float).
    [ExternallyVisible]
    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        changedThisVisit = true;
        ApplyVolume();
        Save();
    }

    void UsePermissions(WorldPermissions p)
    {
        storage = p.FileStorageApiAllowed;
        // In the current game build, creating a file that does not exist yet
        // also needs FileStorageReadRawFiles. An existing file can be read and
        // overwritten with FileStorageApiAllowed alone.
        canCreate = storage && p.FileStorageReadRawFiles;

        if (storage && !loaded)
        {
            loaded = true;
            Load(apply: !changedThisVisit);
            if (changedThisVisit) Save(); // keep what the player chose this visit
        }
        ShowStatus();
    }

    void Load(bool apply)
    {
        try
        {
            hasFile = FileStorage.FileExists(FileName);
            if (!hasFile || !apply) return;
            CVRFile file = FileStorage.ReadFile(FileName);
            var reader = new BufferReader(file.Bytes);
            if (reader.Remaining < 5) return;
            reader.Read(out byte version);
            reader.Read(out float saved);
            if (version != FormatVersion || float.IsNaN(saved)) return;
            volume = Mathf.Clamp01(saved);
            ApplyVolume();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[MusicVolumeSave] could not read the save: " + e.GetBaseException().Message);
        }
    }

    void Save()
    {
        if (!storage || (!canCreate && !hasFile)) return;
        try
        {
            using var writer = new BufferWriter(8);
            writer.Write(FormatVersion);
            writer.Write(volume);
            FileStorage.WriteFile(FileName, writer.Span);
            hasFile = true;
        }
        catch (Exception e)
        {
            // Quota reached, or storage was turned off a moment ago.
            Debug.LogWarning("[MusicVolumeSave] could not save: " + e.GetBaseException().Message);
        }
        ShowStatus();
    }

    void ApplyVolume()
    {
        if (music != null) music.volume = volume;
    }

    void ShowStatus()
    {
        if (status == null) return;
        if (!storage)
            status.text = "Your volume is kept for this visit only. Allow File Storage in this world's permissions to keep it.";
        else if (canCreate || hasFile)
            status.text = "Your volume is saved for your next visit.";
        else
            status.text = "Saving also needs Read User Files in this game build.";
    }
}
```

Vincule o evento On Value Changed de um Slider da interface a `SetVolume` e atribua a fonte da música e um rótulo de texto no Inspector. Depois, siga os passos de teste acima. O controle deslizante deve continuar funcionando com qualquer resposta, e apenas a concessão de todas as permissões deve restaurar o volume na próxima visita.

## Tópicos relacionados [#related]

A página [Armazenamento de arquivos](file-storage.md) aborda a API liberada por essas permissões, sua cota e as particularidades da build atual do jogo. A página [Permissões e controle de acesso](permissions.md) explica as verificações pelas quais todo script passa, independentemente do que o jogador autorizar. A comunicação em [rede](networking.md) dispensa permissões.
