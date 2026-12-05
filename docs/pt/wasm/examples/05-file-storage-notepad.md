---
title: "05: Bloco de notas com armazenamento de arquivos"
description: Um bloco de notas para mundos que grava texto em disco com FileStorage, solicita permissões de mundo e recebe texto por eventos da interface.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Este bloco de notas exclusivo de mundos guarda texto em disco entre sessões. Um `TMP_InputField` envia `onValueChanged(string)` para `OnTextChanged(string)` por meio do redirecionamento de chamadas persistentes. Os botões Save, Load e Clear salvam, carregam e limpam o texto usando um arquivo do `FileStorage`. Ao carregar, o texto volta para o campo de texto. Na primeira execução, o script solicita `FileStorageApiAllowed` com uma cota de 64 KB. Se o usuário negar a permissão, o script continua rodando e exibe uma mensagem de status.

## Configuração da cena (contexto de mundo)

1. Crie um `Canvas` no modo World Space.
2. Adicione um filho `TMP_InputField` para digitar o texto. Se quiser, configure o campo para aceitar várias linhas.
3. Se quiser exibir uma cópia do texto carregado, adicione um filho `TextMeshProUGUI`.
4. Adicione um filho `TextMeshProUGUI` para as mensagens de status.
5. Adicione três filhos `Button` chamados `SaveBtn`, `LoadBtn` e `ClearBtn`.
6. Crie um GameObject com o script `Notepad`. Associe `Input Field` ao `TMP_InputField`, `Display Label` ao componente que exibe a cópia do texto (ou deixe o campo vazio) e `Status Label` ao componente de status. O valor padrão de `File Name` é `"notepad.txt"`.
7. Na lista `On Value Changed (String)` do `TMP_InputField`, adicione uma chamada com `Notepad` como alvo e escolha a entrada dinâmica `OnTextChanged`. Assim, o campo passa o texto atual a cada tecla pressionada.
8. Configure cada `Button.OnClick ()` para chamar `OnSaveClicked`, `OnLoadClicked` ou `OnClearClicked`, conforme o botão.
9. Adicione um `CCKWasmProjectDescriptor` à raiz do mundo.

## Código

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

Arquivo de origem `examples/05_Notepad.cs`.

Os bindings do TMPro incluem `TMP_InputField`, inclusive `text` e `SetTextWithoutNotify`. Ao carregar ou limpar o texto, o script usa `SetTextWithoutNotify` para preencher o campo sem disparar `onValueChanged` e chamar `OnTextChanged` de novo. As duas formas de alterar o texto exigem que o campo esteja no seu próprio conteúdo (escopo `Self`).

## Como a permissão é solicitada

1. Na primeira execução, `Start` chama `WorldPermissions.Request(...)`. A tela de permissões abre, e o usuário pode aprovar a solicitação, ajustar a cota ou negar. A solicitação inclui `FileStorageReadRawFiles` porque, na build atual do jogo, a primeira gravação de um arquivo novo lança uma exceção sem essa permissão (veja [Armazenamento de arquivos](../file-storage.md#differences-in-the-current-game-build)). O `try`/`catch` em torno da gravação informa esse erro na linha de status.
2. O host dispara o evento de jogo `OnWorldPermissionsChanged`. A busca encontra o método pelo nome, então você pode declará-lo sem atributo. O script consulta `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` de novo e atualiza a linha de status.
3. Nas sessões seguintes, o jogo carrega as permissões salvas de `WasmPermissions.json` antes de rodar o script, então `FileStorageApiAllowed` já é verdadeiro. `permissionsRequested` só evita que a solicitação apareça duas vezes na mesma sessão.

O usuário pode alterar as permissões a qualquer momento pela interface do CVR. Quando isso acontece, o script recebe `OnWorldPermissionsChanged` de novo. [Permissões de mundo](../world-permissions.md) mostra o que o usuário vê ao receber a solicitação.

## Estrutura dos arquivos em disco

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Cada arquivo de dados começa com `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, seguido do conteúdo cifrado com XOR. A gravação começa em um arquivo `.part.wasmdata`, que substitui o arquivo anterior assim que a escrita termina. [Armazenamento de arquivos](../file-storage.md) descreve toda a API e o formato.

## Modelo de permissões

Os bindings de `FileStorage.*`, `WorldPermissions.Request` e `WorldSettings.*` só estão disponíveis no linker de mundos. Em um módulo de prop ou avatar, o host preenche essas importações com implementações vazias. Essas chamadas retornam valores padrão e não têm efeito. Em um mundo, toda chamada a `FileStorage` também verifica `FileStorageApiAllowed` e a cota. A manipulação de texto e as chamadas a `Encoding.UTF8.GetBytes` e `GetString` são operações em C# executadas no módulo, sem passar por bindings.

## Quando o usuário nega a permissão

Cada método confere `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` antes de acessar a API de arquivos e envolve a chamada em `try`/`catch`. Se o usuário negar ou revogar a permissão, a interface continua funcionando e as ações de salvar, carregar e limpar mostram na linha de status o que impediu a operação.

## Como ampliar o exemplo

| Recurso | Como implementar |
| --- | --- |
| Várias notas | Adicione um método `public` com `[ExternallyVisible]` e assinatura `void SetFileName(string)`. Acione-o por um `TMP_Dropdown`. |
| Salvamento automático | Marque um sinalizador de alterações pendentes em `OnTextChanged` e salve a partir de `Update` quando passar um segundo sem digitação. |
| Exibição da cota | Leia `FileStorage.GetTotalSize()` e `FileStorage.GetTotalCapacity()` a cada poucos segundos e mostre `"Used: 12.3 KB of 64.0 KB"`. |
| Formatos binários | Monte os dados a salvar com `WasmScripting.BufferWriter` e passe `writer.Span` para `FileStorage.WriteFile`. Para ler os dados de volta, use `new BufferReader(file.Bytes)`. O [Jogo incremental](world/idle.md) usa essa técnica. |

Para entender como a string do campo de texto chega a `OnTextChanged`, consulte [Redirecionamento de eventos do Unity](../unity-events-rewiring.md).
