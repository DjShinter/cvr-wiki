---
title: "05: Bloco de notas com gravação em disco"
description: Um bloco de notas para mundos que recebe texto por eventos da interface, solicita permissões de mundo e usa FileStorage para gravar o texto em disco.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Este bloco de notas funciona apenas em mundos e mantém o texto entre sessões ao gravá-lo em disco. Por meio de uma chamada persistente redirecionada, um `TMP_InputField` encaminha o evento `onValueChanged(string)` ao método `OnTextChanged(string)`. A interface tem botões para salvar, carregar e limpar o texto. O script guarda o conteúdo em um arquivo do `FileStorage` e, ao carregá-lo, preenche o campo com o texto gravado. Na primeira execução, o script solicita `FileStorageApiAllowed` com uma cota de 64 KB. Caso o jogador negue a permissão, o script continua funcionando e exibe uma mensagem de status.

## Configuração da cena (contexto de mundo) [#scene-setup-world-context]

1. Configure um `Canvas` no modo World Space.
2. No Canvas, adicione um objeto filho com `TMP_InputField` para a entrada de texto. A configuração de várias linhas é opcional.
3. Para exibir uma cópia do texto carregado, adicione um objeto filho com `TextMeshProUGUI`. Esse rótulo é opcional.
4. Crie um objeto filho com `TextMeshProUGUI` para exibir as mensagens de status.
5. Crie três objetos filhos com o componente `Button` e dê a eles os nomes `SaveBtn`, `LoadBtn` e `ClearBtn`.
6. Crie um GameObject com o script `Notepad` e associe `Input Field` ao `TMP_InputField`, `Display Label` ao rótulo que exibe a cópia do texto e `Status Label` ao rótulo das mensagens de status. Se a interface não tiver um rótulo para a cópia, deixe o campo correspondente vazio. Por padrão, `File Name` tem o valor `"notepad.txt"`.
7. Na lista `On Value Changed (String)` do `TMP_InputField`, adicione uma chamada que tenha `Notepad` como alvo e selecione a entrada dinâmica `OnTextChanged` para que o método receba o conteúdo atual do campo a cada tecla pressionada.
8. Na entrada `Button.OnClick ()` dos botões para salvar, carregar e limpar, selecione, respectivamente, `OnSaveClicked`, `OnLoadClicked` e `OnClearClicked`.
9. Na raiz do mundo, adicione um `CCKWasmProjectDescriptor`.

## Código [#code]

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

O código está em `examples/05_Notepad.cs`.

Os bindings do TextMeshPro expõem o componente `TMP_InputField`, incluindo a propriedade `text` e o método `SetTextWithoutNotify`. Ao carregar ou limpar o texto, o script chama `SetTextWithoutNotify` para atualizar o campo sem disparar `onValueChanged`, o que chamaria `OnTextChanged` novamente. Tanto a escrita na propriedade quanto a chamada ao método exigem que o campo pertença ao mesmo conteúdo que o script (escopo `Self`).

## Solicitação de permissões [#permission-flow]

1. Na primeira execução, `Start` chama `WorldPermissions.Request(...)` e o jogo abre a tela de permissões, onde o jogador pode aprovar a solicitação, ajustar a cota ou negar o acesso. A solicitação inclui `FileStorageReadRawFiles` porque, na build atual do jogo, a primeira gravação de um arquivo novo lança uma exceção sem essa permissão, conforme descrito em [Armazenamento de arquivos](../file-storage.md#differences-in-the-current-game-build). O bloco `try`/`catch` que envolve a gravação exibe esse erro na linha de status.
2. O host dispara o evento de jogo `OnWorldPermissionsChanged`. Como a busca encontra o método pelo nome, a declaração dispensa atributos. O script volta a consultar `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` e atualiza a linha de status.
3. Nas sessões seguintes, o jogo carrega as permissões de `WasmPermissions.json` antes de executar o script. Assim, quando a permissão foi concedida, `FileStorageApiAllowed` já fica com valor verdadeiro. O campo `permissionsRequested` serve apenas para evitar uma segunda solicitação na mesma sessão.

As permissões podem ser alteradas a qualquer momento pela interface do CVR. Sempre que o jogador faz uma alteração, o script recebe `OnWorldPermissionsChanged` novamente. A página [Permissões de mundo](../world-permissions.md) mostra como a solicitação aparece para o jogador.

## Estrutura dos arquivos em disco [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

No início de cada arquivo de dados, o cabeçalho `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]` precede o conteúdo cifrado com XOR. O jogo grava primeiro em um arquivo `.part.wasmdata` e só substitui o arquivo anterior quando a gravação termina. A página [Armazenamento de arquivos](../file-storage.md) descreve a API e o formato em detalhes.

## Modelo de permissões [#permission-model]

O linker de mundos é o único que oferece bindings para `FileStorage.*`, `WorldPermissions.Request` e `WorldSettings.*`. Nos módulos de props e avatares, o host fornece implementações vazias para essas importações, de modo que as chamadas retornam valores padrão sem produzir efeito. Em um mundo, toda chamada a `FileStorage` também verifica `FileStorageApiAllowed` e a cota. O módulo manipula o texto e executa `Encoding.UTF8.GetBytes` e `GetString` diretamente em C#, sem recorrer a bindings.

## Comportamento sem permissão [#when-permission-is-denied]

Antes de acessar a API de arquivos, cada manipulador consulta novamente `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` e protege a chamada com um bloco `try`/`catch`. Se o jogador negar ou revogar a permissão, a interface permanece em funcionamento. Ao tentar salvar, carregar ou limpar o texto, o jogador recebe na linha de status a indicação do que impediu a operação.

## Extensões do exemplo [#extending-it]

| Recurso | Como implementar |
| --- | --- |
| Várias notas | Adicione um método `public` com `[ExternallyVisible]` e assinatura `void SetFileName(string)`. Acione-o por um `TMP_Dropdown`. |
| Salvamento automático | Marque um sinalizador de alterações pendentes em `OnTextChanged` e salve a partir de `Update` quando passar um segundo sem digitação. |
| Exibição da cota | Leia `FileStorage.GetTotalSize()` e `FileStorage.GetTotalCapacity()` a cada poucos segundos e mostre `"Used: 12.3 KB of 64.0 KB"`. |
| Formatos binários | Monte os dados a salvar com `WasmScripting.BufferWriter` e passe `writer.Span` para `FileStorage.WriteFile`. Para ler os dados de volta, use `new BufferReader(file.Bytes)`. O [Jogo incremental](world/idle.md) usa essa técnica. |

A página [Redirecionamento de eventos do Unity](../unity-events-rewiring.md) explica como a string do campo de texto chega a `OnTextChanged`.
