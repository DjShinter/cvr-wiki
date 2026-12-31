---
title: Jogo idle
description: Jogo idle para mundos em que os recursos continuam se acumulando na ausência do jogador e o estado é salvo com FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

Neste jogo idle, os recursos se acumulam à taxa de `perSecond` por segundo, mesmo quando o jogador está fora do mundo. Ao retornar, o jogador recebe o progresso offline calculado a partir de uma marca de tempo Unix em milissegundos salva anteriormente. O script usa `BufferWriter` e `BufferReader` para representar o estado em um arquivo de salvamento binário compacto e o armazena com `FileStorage`. Por isso, o mundo precisa da permissão `FileStorageApiAllowed` e, na build atual do jogo, também de `FileStorageReadRawFiles`. O exemplo só funciona em mundos, pois `FileStorage` e `WorldPermissions` são exclusivos desse contexto. Em um prop, as chamadas não têm efeito.

## Configuração da cena [#scene-setup]

1. Crie um Canvas no modo World Space com dois rótulos `TextMeshProUGUI`, um para os recursos e outro para as mensagens de status.
2. Adicione três botões, Save, Load e Reset, e associe o evento On Click () de cada um a `OnSaveClicked`, `OnLoadClicked` e `OnResetClicked`, respectivamente.
3. Adicione um componente `Idle` a um GameObject do mundo, arraste os rótulos para `Resource Label` e `Status Label`, defina a taxa desejada em `Per Second` e mantenha `Save File Name` fixo (padrão `idle-save.bin`). Alterar o nome depois inicia outro arquivo de salvamento.

## Formato do arquivo de salvamento [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Cada arquivo de salvamento ocupa 17 bytes. O próprio script empacota os dados, por isso basta uma operação `FileStorage.WriteFile(saveFileName, w.Span)` ao salvar e uma `FileStorage.ReadFile` ao carregar.

## Progresso offline [#offline-progress]

Salve `(resources, lastTickUnixMs)` em conjunto para registrar a quantidade de recursos e o horário da última atualização. Ao carregar o arquivo, o script segue esta sequência.

1. Lê o par `(resources, lastTickUnixMs)` salvo.
2. Calcula o tempo offline com `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Acrescenta os recursos do período com `resources += offlineSeconds * perSecond`.
4. Atualiza o horário com `lastTickUnixMs = now`.

A partir daí, o ciclo de `Update` só precisa acumular recursos em tempo real desde a última atualização, enquanto o jogador está online.

## Dicas e erros comuns [#tips-and-common-mistakes]

Para medir o tempo decorrido, use `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`, que fornece a hora UTC real dentro dos scripts. O relógio `Time.time` não serve para esse cálculo, pois conta o tempo desde o início do jogo e ignora o período de ausência do jogador.

Salve em eventos pontuais, como o acionamento de um botão ou a aquisição de uma melhoria, nunca a cada quadro. `FileStorage.WriteFile` regrava o arquivo inteiro e está sujeito à cota. Os scripts nunca recebem `OnApplicationQuit`, por isso o mais seguro é usar um botão de salvamento ou salvar a cada poucos minutos.

Reserve um byte no início do arquivo de salvamento para a versão do formato. Esse byte permite migrar arquivos antigos sem intervenção do jogador nem perda de dados quando a estrutura mudar. Evite JSON. Os serializadores que dependem de reflexão exigem que a opção Enable Reflection esteja marcada em um `CCK Wasm Project Descriptor`, e processar um bloco binário de 17 bytes custa bem menos do que interpretar texto. Armazene os recursos em um `double` ou em um tipo inteiro, pois `float` perde precisão acima de cerca de 16 milhões.

Condicione todo acesso a arquivos a `StorageReady()`, que verifica `FileStorageApiAllowed` e `FileStorageReadRawFiles`, para que o jogo continue funcionando em um mundo recém-criado ou quando o jogador recusar a permissão. Trate também o caso de um arquivo ausente. O jogador que entra pela primeira vez ainda não tem um arquivo de salvamento. Verifique `FileExists` e inicie o jogo do zero, pois na build atual do jogo `ReadFile` lança uma exceção se o arquivo não existir, em vez de retornar um `CVRFile` vazio. O script envia a solicitação de permissão se qualquer um dos sinalizadores estiver ausente, já que a build atual do jogo exige ambos para criar o arquivo de salvamento (consulte [Armazenamento de arquivos](../../file-storage.md#differences-in-the-current-game-build)).

## Teste do exemplo [#test-it]

1. Use Build & Test no ferramenta de build do CCK. Aceite a solicitação de permissão com File Storage e Read User Files ativados e observe o acúmulo dos recursos.
2. Pressione Save, saia do mundo, aguarde um minuto e retorne. A quantidade de recursos inclui o que se acumulou durante a ausência.
3. Pressione Reset para excluir o arquivo de salvamento. Para exibir novamente a solicitação de permissão, exclua o arquivo `WasmPermissions.json` do mundo conforme descrito em [05: Bloco de notas com gravação em disco](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validador [#validator]

Cole `Idle.cs` no [validador](../../validator.mdx) com o contexto **World** selecionado. Nos contextos **Avatar** ou **Prop**, o validador sinaliza que `FileStorage` e `WorldPermissions` são exclusivos de mundos.

## Extensões do exemplo [#extending-it]

| Extensão | Como fazer |
| --- | --- |
| Vários tipos de recurso | Grave a quantidade de tipos em um byte, seguida de pares `(tag, value)`, um por tipo. |
| Recursos por clique | Combine com o [Jogo de cliques](clicker.md). `OnClicked` acrescenta uma quantidade de uma só vez, enquanto `Update` mantém a geração passiva. |
| Melhorias que multiplicam `perSecond` | Armazene os níveis comprados em um `int[]` e recalcule a taxa ao carregar. |
| Classificação de jogadores | Envie `resources` a todos de vez em quando com `Networking.SendMessage` e identifique cada entrada com o nome retornado por `GetUsername()` do remetente. |

## Código-fonte completo [#full-source]

Também é possível baixar o código em [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Idle : WasmBehaviour
{
    public TextMeshProUGUI resourceLabel;
    public TextMeshProUGUI statusLabel;
    public float perSecond = 1.0f;
    public string saveFileName = "idle-save.bin";

    [WasmSerialized] private double resources;
    [WasmSerialized] private long  lastTickUnixMs;
    [WasmSerialized] private bool  permissionRequested;

    private const byte SAVE_VERSION = 1;

    // The current game build needs both flags before it can create the save file.
    static bool StorageReady() => WorldPermissions.CurrentPermissions.FileStorageApiAllowed
        && WorldPermissions.CurrentPermissions.FileStorageReadRawFiles;

    void Start()
    {
        if (!StorageReady())
        {
            if (!permissionRequested)
            {
                WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, FileStorageReadRawFiles = true });
                permissionRequested = true;
            }
            SetStatus("waiting for storage permission...");
            return;
        }

        Load();
        ApplyOfflineProgress();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady())
        {
            Load();
            ApplyOfflineProgress();
            Refresh();
        }
    }

    void Update()
    {
        if (!StorageReady()) return;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double delta = (now - lastTickUnixMs) / 1000.0;
        if (delta <= 0.0) return;
        lastTickUnixMs = now;
        resources += delta * perSecond;
        Refresh();
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        Save();
        SetStatus("saved");
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        Load();
        ApplyOfflineProgress();
        Refresh();
        SetStatus("loaded");
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        resources = 0.0;
        lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); return; }
        Refresh();
        SetStatus("reset");
    }

    private void ApplyOfflineProgress()
    {
        if (lastTickUnixMs <= 0L) { lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); return; }
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double offlineSeconds = (now - lastTickUnixMs) / 1000.0;
        if (offlineSeconds < 0.0) offlineSeconds = 0.0;
        resources += offlineSeconds * perSecond;
        lastTickUnixMs = now;
    }

    private void Save()
    {
        try
        {
            using var w = new BufferWriter(32);
            w.Write(SAVE_VERSION);
            w.Write(resources);
            w.Write(lastTickUnixMs);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName))
            {
                resources = 0.0;
                lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                return;
            }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 17) return;
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) return;
            r.Read(out double loadedResources);
            r.Read(out long loadedTick);
            resources = loadedResources;
            lastTickUnixMs = loadedTick;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); }
    }

    private void Refresh()
    {
        if (resourceLabel != null) resourceLabel.text = $"{resources:N0}";
    }
    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Tópicos relacionados [#related]

A página [Armazenamento de arquivos](../../file-storage.md) apresenta a API de salvamento, [Permissões de mundo](../../world-permissions.md) explica o processo de solicitação de permissões e [BufferReader e BufferWriter](../../api/buffer-reader-writer.md) trata do empacotamento de dados binários.
