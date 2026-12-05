---
title: Jogo idle
description: Um jogo idle para mundos que acumula recursos enquanto o jogador está ausente e salva o estado com FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

Neste jogo idle, você acumula recursos à taxa de `perSecond` por segundo, mesmo quando está fora do mundo. Quando você volta, o script calcula o progresso offline a partir do horário salvo em milissegundos desde a época Unix. O script grava e lê o estado em formato binário compacto com `BufferWriter` e `BufferReader` e usa `FileStorage` para guardar o arquivo. Para isso, o mundo precisa da permissão `FileStorageApiAllowed` e, na build atual do jogo, também de `FileStorageReadRawFiles`. O script só roda em mundos, pois `FileStorage` e `WorldPermissions` só têm bindings nesse contexto.

## Configuração da cena

Você precisa de um Canvas no mundo com `resourceLabel` (TMP), `statusLabel` (TMP) e três botões (Save, Load e Reset) ligados aos métodos com `[ExternallyVisible]` na mesma ordem, `OnSaveClicked`, `OnLoadClicked` e `OnResetClicked`.

Adicione um componente `Idle` à raiz do mundo, atribua os campos de TMP, defina a taxa desejada em `perSecond` e use um caminho fixo em `saveFileName` (o padrão é `idle-save.bin`).

## Formato do arquivo de salvamento

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Cada arquivo de salvamento ocupa 17 bytes. O próprio módulo monta os dados, então só há uma chamada ao host para salvar, `FileStorage.WriteFile(saveFileName, w.Span)`, e outra para carregar, `FileStorage.ReadFile`.

## Progresso offline

Salve o par `(resources, lastTickUnixMs)` para ter tanto a quantidade de recursos quanto o horário em que foi registrada. Ao carregar o arquivo, o script segue estes passos.

1. Leia o par `(resources, lastTickUnixMs)` salvo.
2. Calcule `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Some os recursos acumulados com `resources += offlineSeconds * perSecond`.
4. Defina `lastTickUnixMs = now`.

Depois disso, o ciclo de `Update` só precisa cuidar do progresso enquanto você está no mundo. Os recursos voltam a se acumular em tempo real a partir da última atualização.

## Dicas e erros comuns

Para medir o tempo real, use `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. O módulo lê o relógio pelo WASI, então a hora UTC está disponível dentro da sandbox. `Time.time` zera quando a cena é carregada e não avança quando você está fora do mundo.

Salve em eventos pontuais, como apertar um botão, adquirir uma melhoria ou sair do jogo. Evite salvar a cada quadro. `FileStorage.WriteFile` é uma chamada ao host que regrava o arquivo inteiro e está sujeita a uma cota.

Coloque um byte de versão no início do arquivo de salvamento. Esse único byte permite migrar arquivos antigos sem intervenção do jogador quando o formato mudar. Prefira o formato binário. Serializadores de JSON que usam reflexão precisam de um recurso que o módulo desativa por padrão, e processar 17 bytes em binário custa bem menos do que interpretar texto. Guarde a quantidade de recursos como `double` ou como um tipo inteiro, pois `float` perde precisão acima de cerca de 16 milhões.

Antes de qualquer acesso a arquivos, chame `StorageReady()` para verificar `FileStorageApiAllowed` e `FileStorageReadRawFiles`. Assim, o jogo continua funcionando em um mundo recém-criado ou quando o usuário recusa a permissão. Trate também a ausência do arquivo. Quem joga pela primeira vez ainda não tem um arquivo de salvamento, então use `FileExists` para verificar se deve começar do zero. Na build atual do jogo, `ReadFile` lança uma exceção se o arquivo não existe, sem retornar um `CVRFile` vazio. O script solicita a permissão se faltar qualquer um dos dois sinalizadores, pois a build atual exige os dois para criar o arquivo (veja [Armazenamento de arquivos](../../file-storage.md#differences-in-the-current-game-build)).

## Validador

Cole `Idle.cs` no [validador](../../validator.mdx) com o contexto **World**. Em **Avatar** ou **Prop**, o validador indica que `FileStorage` e `WorldPermissions` são exclusivos de mundos.

## Como ampliar o exemplo

| Extensão | Como fazer |
| --- | --- |
| Vários tipos de recurso | Grave um byte com a quantidade de tipos, seguido de um par `(tag, value)` para cada tipo. |
| Recursos por clique | Combine com o [Jogo de cliques](clicker.md). `OnClicked` acrescenta uma quantidade fixa de uma vez e `Update` mantém o acúmulo passivo. |
| Melhorias que multiplicam `perSecond` | Guarde os níveis comprados em um `int[]` e recalcule a taxa ao carregar. |
| Classificação de jogadores | Envie `resources` a todos de vez em quando com `Networking.SendMessage` e identifique cada entrada com o nome retornado por `GetUsername()` do remetente. |

## Código-fonte completo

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

## Veja também

[Armazenamento de arquivos](../../file-storage.md) explica a API de salvamento. Consulte [Permissões de mundo](../../world-permissions.md) para entender como a solicitação aparece para o usuário e [Leitura e escrita de buffers](../../api/buffer-reader-writer.md) para ver como empacotar os dados em binário.
