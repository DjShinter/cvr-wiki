---
title: "05: Bloco de notas com gravação em disco"
description: Um bloco de notas para mundos que usa FileStorage para gravar texto em disco, solicita permissões de mundo e recebe texto por eventos da interface.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

Este bloco de notas para mundos mantém o texto no computador do jogador entre visitas. O jogador digita em um `TMP_InputField` e usa os botões Save, Load e Clear para gravar o texto em um arquivo com `FileStorage`, ler o conteúdo e excluir o arquivo, respectivamente. Na primeira vez que carrega, o script solicita ao jogador permissão para armazenar arquivos com uma cota de 64 KB. Mesmo que o jogador negue a permissão, o script continua funcionando e exibe uma mensagem de status. O armazenamento de arquivos só está disponível em mundos.

## Configuração da cena [#scene-setup]

1. Crie um `Canvas` no modo World Space no mundo.
2. Adicione um objeto filho com `TMP_InputField` para digitação. O modo de várias linhas é opcional.
3. Adicione um objeto filho com `TextMeshProUGUI` para mensagens de status e, opcionalmente, outro para exibir o texto carregado.
4. Adicione três objetos filhos com `Button`: `SaveBtn`, `LoadBtn` e `ClearBtn`.
5. Crie um GameObject com o componente `Notepad`. Associe `Input Field` ao campo de texto, `Status Label` ao rótulo de status e `Display Label` ao rótulo que exibe o texto carregado (ou deixe esse último campo vazio). O valor padrão de `File Name` é `notepad.txt`.
6. Na lista On Value Changed (String) do campo de texto, adicione uma entrada que aponte para `Notepad` e selecione `OnTextChanged` na seção de chamadas dinâmicas, na parte superior. Assim, o método recebe o texto atual a cada tecla digitada.
7. Na lista On Click () de cada botão, selecione `OnSaveClicked`, `OnLoadClicked` ou `OnClearClicked`, conforme o botão.

## Código [#code]

Este script é destinado a mundos.

```csharp
using System;
using System.Text;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Notepad : WasmBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI displayLabel;
    public TextMeshProUGUI statusLabel;
    public string fileName = "notepad.txt";

    [WasmSerialized] private string pendingText = string.Empty;
    [WasmSerialized] private bool permissionsRequested;

    void Start()
    {
        if (!permissionsRequested)
        {
            WorldPermissions.Request(new WorldPermissions
            {
                FileStorageApiAllowed = true,
                // The current game build cannot create a file without this.
                FileStorageReadRawFiles = true,
                FileStorageStorageLimit = 64 * 1024,
            });
            permissionsRequested = true;
        }
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnTextChanged(string text)
    {
        pendingText = text ?? string.Empty;
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("FileStorage permission not granted.");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(pendingText);
            FileStorage.WriteFile(fileName, bytes.AsSpan());
            SetStatus($"Saved {bytes.Length} bytes.");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
        }
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnClearClicked()
    {
        try
        {
            if (FileStorage.FileExists(fileName))
                FileStorage.DeleteFile(fileName);
            pendingText = string.Empty;
            if (inputField != null) inputField.SetTextWithoutNotify(string.Empty);
            if (displayLabel != null) displayLabel.text = string.Empty;
            SetStatus("Cleared.");
        }
        catch (Exception ex)
        {
            SetStatus($"Clear failed: {ex.Message}");
        }
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Permission granted.");
            LoadFromDisk();
        }
        else
        {
            SetStatus("Permission denied.");
        }
    }

    private void LoadFromDisk()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Waiting for storage permission...");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            if (!FileStorage.FileExists(fileName))
            {
                SetStatus("No saved note.");
                return;
            }

            CVRFile file = FileStorage.ReadFile(fileName);
            string text = (file != null && file.Length > 0)
                ? Encoding.UTF8.GetString(file.Bytes)
                : string.Empty;

            pendingText = text;
            if (inputField != null) inputField.SetTextWithoutNotify(text);
            if (displayLabel != null) displayLabel.text = text;
            SetStatus($"Loaded {text.Length} chars.");
        }
        catch (Exception ex)
        {
            SetStatus($"Load failed: {ex.Message}");
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }
}
```

O script também está disponível para download em [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs).

Os scripts podem acessar `TMP_InputField`, inclusive `text` e `SetTextWithoutNotify`. Ao carregar ou limpar o texto, o script usa `SetTextWithoutNotify` para que a alteração do campo não dispare On Value Changed e acione `OnTextChanged` novamente. Como em qualquer operação de escrita, só é possível alterar um campo de texto que faça parte do próprio mundo.

## Interface para o jogador [#what-the-player-sees]

A chamada a `WorldPermissions.Request(...)` em `Start` abre o Quick Menu com a solicitação "World Requesting Permissions", que pergunta se o jogador deseja conferir as permissões e apresenta os botões Review e Ignore. Review abre a página Configure World Permissions com as opções solicitadas já configuradas: File Storage, Read User Files e um controle deslizante de limite de armazenamento com o texto "File Storage Limit: 64 KB". O jogador pode alterar qualquer uma delas e confirmar com Apply.

O jogo exibe a solicitação no máximo uma vez a cada carregamento do mundo, e somente quando as permissões solicitadas diferem das que o jogador salvou anteriormente para esse mundo. Todos os campos contam, inclusive o limite de armazenamento. Se o jogador ajustar o controle deslizante para outro valor, a próxima solicitação do script após uma nova entrada no mundo será considerada diferente e o aviso aparecerá novamente.

## Fluxo de permissões [#permission-flow]

1. Quando o mundo carrega, o jogo lê as escolhas que o jogador salvou para esse mundo e executa `OnWorldPermissionsChanged` do script com essas informações. O jogo localiza o método pelo nome, por isso ele dispensa atributos. Na primeira visita, nenhuma permissão foi concedida ainda.
2. `Start` envia a solicitação. Ela inclui `FileStorageReadRawFiles` porque, na build atual do jogo, a primeira gravação de um arquivo novo lança uma exceção sem essa permissão (consulte [Armazenamento de arquivos](../file-storage.md#differences-in-the-current-game-build)). O bloco `try`/`catch` em torno da gravação informa esse problema na linha de status.
3. Quando o jogador pressiona Apply, o jogo salva as escolhas e executa `OnWorldPermissionsChanged` novamente. O script consulta mais uma vez `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` e carrega a nota.
4. Nas visitas seguintes, as escolhas salvas chegam da mesma forma, então a nota carrega sem uma solicitação de permissão. `permissionsRequested` só impede que o script faça duas solicitações na mesma sessão.

O jogador pode reabrir a página de permissões do mundo mais tarde pelo menu do jogo. Quando ele aplica uma alteração, o script recebe `OnWorldPermissionsChanged` novamente. A página [Permissões de mundo](../world-permissions.md) explica a solicitação em detalhes.

## Comportamento quando a permissão é negada [#when-permission-is-denied]

Com File Storage desativado, todas as chamadas de `FileStorage`, exceto `GetTotalCapacity()`, lançam uma exceção. A mensagem é `File Storage API is currently not permitted.`, seguida, na segunda linha, por `You must request permissions from the user and the user must accept.`. Por isso, Save e Load verificam primeiro `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`, e todos os manipuladores envolvem as chamadas de arquivo em `try`/`catch` (Clear depende apenas do tratamento da exceção). Se o jogador negar ou desativar a permissão mais tarde, a interface continua funcionando e Save, Load e Clear informam na linha de status o que deu errado.

Outros problemas possíveis envolvem a cota (uma gravação que ultrapassaria o limite lança `The directory size limit was reach...`), o limite de 1000 arquivos e os nomes de arquivo. Caracteres proibidos nos nomes são removidos, os nomes são truncados para cerca de 100 caracteres e nomes terminados em `.wasmdata` são recusados. Na build atual do jogo, `ReadFile` lança uma exceção se o arquivo não existir, por isso o script verifica `FileExists` primeiro.

## Local de armazenamento da nota [#where-the-note-is-saved]

O jogo mantém os dados de cada mundo em `%LOCALAPPDATA%\ChilloutVR\WorldData\`, dentro de uma pasta cujo nome corresponde ao ID do mundo. Os arquivos gravados pelo script ficam criptografados na pasta `LocalStorage` do mundo, e as escolhas de permissões do jogador ficam em `WasmPermissions.json`, ao lado dessa pasta. O botão Open Storage Folder da página de permissões abre a pasta `LocalStorage`.

Build & Test atribui ao mundo um ID próprio, diferente do ID do mundo enviado. Por isso, a sessão de Build & Test tem pasta, nota e escolhas de permissões próprias, e o mundo enviado exibe a solicitação novamente. A página de permissões (pressione Review na solicitação) exibe o ID do mundo abaixo do título, e o botão Open Storage Folder abre a pasta `LocalStorage` daquele mundo.

Para recomeçar durante os testes, exclua `WasmPermissions.json` para ver a solicitação novamente ou exclua toda a pasta para remover também a nota salva.

## Tipos de conteúdo compatíveis [#where-it-works]

`FileStorage`, `WorldPermissions` e `OnWorldPermissionsChanged` são destinados a mundos. Em um prop, as chamadas compilam, mas não têm efeito. `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` permanece `false`, então o script fica exibindo "Waiting for storage permission..." indefinidamente. Em um avatar, até a alteração do rótulo de status lança uma exceção na build atual do jogo, por isso nada aparece. A cópia local do avatar de quem o usa recebe `OnWorldPermissionsChanged` do mundo, mas as chamadas de `FileStorage` continuam sem efeito ([Permissões de mundo](../world-permissions.md#props-and-avatars)). O tratamento de texto e `Encoding.UTF8` funcionam em todos os tipos de conteúdo.

O armazenamento de `FileStorage` é individual por jogador e por mundo. Cada jogador tem um arquivo `notepad.txt` no próprio computador, que ninguém mais pode ler.

## Teste do exemplo [#test-it]

1. Use Build & Test na ferramenta de build do CCK. Quando o mundo carrega, aparece a solicitação de permissões. Pressione Review, verifique se File Storage e Read User Files estão ativados e pressione Apply. A linha de status exibe "No saved note." (o script primeiro define "Permission granted.", mas o carregamento substitui a mensagem no mesmo quadro).
2. Digite algo e pressione Save. A linha de status mostra quantos bytes foram gravados.
3. Entre no mundo novamente e pressione Load (ou aguarde, pois o script carrega a nota ao iniciar). O texto reaparece.
4. Exclua `WasmPermissions.json` conforme descrito acima, entre no mundo novamente e, desta vez, pressione Ignore. Save, Load e Clear passam a informar que falta a permissão, evitando uma falha silenciosa.

## Extensões do exemplo [#extending-it]

| Recurso | Como implementar |
| --- | --- |
| Várias notas | Adicione um método `public` com `[ExternallyVisible]` e assinatura `void SetFileName(string)` e acione-o a partir de um `TMP_Dropdown`. |
| Salvamento automático | Defina um sinalizador de alteração em `OnTextChanged` e salve a partir de `Update` após um segundo sem digitação. |
| Exibição da cota | Consulte `FileStorage.GetTotalSize()` e `FileStorage.GetTotalCapacity()` a cada poucos segundos e exiba `"Used: 12.3 KB of 64.0 KB"`. |
| Formatos binários | Monte os dados do arquivo de salvamento com `WasmScripting.BufferWriter` e passe `writer.Span` para `FileStorage.WriteFile`. Depois, leia os dados com `new BufferReader(file.Bytes)`. O exemplo [Jogo idle](world/idle.md) faz isso. |

Para entender como o texto do campo de texto chega a `OnTextChanged`, consulte [Redirecionamento de eventos do Unity](../unity-events-rewiring.md).
