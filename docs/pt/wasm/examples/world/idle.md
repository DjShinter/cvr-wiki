---
title: Jogo idle
description: Exemplo de jogo idle para mundos em que os recursos se acumulam mesmo na ausência do jogador e o estado é salvo com FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

Neste jogo idle, os recursos se acumulam à taxa de `perSecond` por segundo, mesmo enquanto o jogador está fora do mundo. Quando ele volta, o script calcula o progresso offline a partir do horário salvo em milissegundos desde a época Unix. O estado fica em um arquivo de salvamento binário compacto, que o script monta com `BufferWriter`, lê com `BufferReader` e armazena por meio de `FileStorage`. Para acessar o armazenamento, o mundo precisa da permissão `FileStorageApiAllowed` e, na build atual do jogo, também de `FileStorageReadRawFiles`. O script só pode ser executado em mundos, pois os bindings de `FileStorage` e `WorldPermissions` só estão disponíveis nesse contexto.

## Configuração da cena [#scene-setup]

Crie um Canvas no mundo com os rótulos `resourceLabel` e `statusLabel`, ambos em TMP, e os botões “Salvar”, “Carregar” e “Reiniciar”. Vincule os botões aos métodos marcados com `[ExternallyVisible]`, na ordem `OnSaveClicked`, `OnLoadClicked` e `OnResetClicked`.

Adicione o componente `Idle` à raiz do mundo e vincule os campos de TMP aos rótulos. Informe em `perSecond` a taxa de geração de recursos e defina um caminho fixo em `saveFileName`, cujo valor padrão é `idle-save.bin`.

## Formato do arquivo de salvamento [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

O arquivo de salvamento ocupa 17 bytes. Como o próprio módulo empacota os dados, basta uma chamada ao host ao salvar, `FileStorage.WriteFile(saveFileName, w.Span)`, e uma ao carregar, `FileStorage.ReadFile`.

## Progresso offline [#offline-progress]

Salve os valores de `(resources, lastTickUnixMs)` juntos para registrar tanto a quantidade de recursos quanto o horário da última atualização. Ao carregar o arquivo, o script segue a sequência abaixo.

1. O script lê o par `(resources, lastTickUnixMs)` salvo no arquivo.
2. Calcula o tempo de ausência em segundos com `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Acrescenta os recursos acumulados nesse período com `resources += offlineSeconds * perSecond`.
4. Atualiza a referência de tempo com `lastTickUnixMs = now`.

Depois de aplicar o progresso offline, o ciclo de `Update` só precisa acumular recursos em tempo real a partir da última atualização, enquanto o jogador está no mundo.

## Dicas e erros comuns [#tips-and-common-mistakes]

Para medir o tempo decorrido, use `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. O módulo lê o relógio por meio do WASI, o que garante a hora UTC correta na sandbox. Já `Time.time` zera quando a cena é carregada e só avança enquanto o jogador está no mundo.

Salve em eventos pontuais, como clicar em um botão, adquirir uma melhoria ou sair do jogo, e nunca a cada quadro. A chamada de `FileStorage.WriteFile` ao host regrava o arquivo inteiro e está sujeita a uma cota.

Reserve o primeiro byte do arquivo de salvamento para a versão do formato. Assim, quando a estrutura dos dados mudar, será possível migrar os arquivos antigos sem intervenção do jogador e sem perda dos dados. Use o formato binário, pois a reflexão de que dependem certos serializadores de JSON vem desativada no módulo, e processar 17 bytes em binário custa bem menos do que interpretar texto. Guarde a quantidade de recursos em um `double` ou em um tipo inteiro, pois `float` perde precisão acima de cerca de 16 milhões.

Condicione qualquer acesso a arquivos ao resultado de `StorageReady()`, que verifica `FileStorageApiAllowed` e `FileStorageReadRawFiles`, para que o jogo funcione mesmo em um mundo recém-criado ou quando o jogador recusar a permissão. Use também `FileExists` para detectar a ausência de um arquivo de salvamento e iniciar o jogo do zero na primeira sessão. Na build atual do jogo, `ReadFile` lança uma exceção se o arquivo não existir, sem retornar um `CVRFile` vazio. O script solicita permissão se pelo menos um dos sinalizadores estiver ausente, pois a build atual exige ambos para criar o arquivo, conforme explica [Armazenamento de arquivos](../../file-storage.md#differences-in-the-current-game-build).

## Validador [#validator]

Para validar `Idle.cs`, cole o código no [validador](../../validator.mdx) e selecione o contexto **World**. Nos contextos **Avatar** e **Prop**, o validador sinaliza que `FileStorage` e `WorldPermissions` são exclusivos de mundos.

## Extensões do exemplo [#extending-it]

| Extensão | Como fazer |
| --- | --- |
| Vários tipos de recurso | Grave um byte com a quantidade de tipos, seguido de um par `(tag, value)` para cada tipo. |
| Recursos por clique | Combine com o [Jogo de cliques](clicker.md). `OnClicked` acrescenta uma quantidade fixa de uma vez e `Update` mantém o acúmulo passivo. |
| Melhorias que multiplicam `perSecond` | Guarde os níveis comprados em um `int[]` e recalcule a taxa ao carregar. |
| Classificação de jogadores | Envie `resources` a todos de vez em quando com `Networking.SendMessage` e identifique cada entrada com o nome retornado por `GetUsername()` do remetente. |

## Código-fonte completo [#full-source]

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

A página [Armazenamento de arquivos](../../file-storage.md) descreve a API usada para salvar o estado, e [Permissões de mundo](../../world-permissions.md) explica como o jogo solicita acesso ao usuário. Para o empacotamento dos dados em formato binário, consulte [Leitura e escrita de buffers](../../api/buffer-reader-writer.md).
