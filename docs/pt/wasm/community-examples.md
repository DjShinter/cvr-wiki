---
title: Exemplos da comunidade
description: Projetos WASM compartilhados por criadores do CVR, com notas sobre o que cada um demonstra e como compilá-lo com o CCK atual.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Criadores da comunidade de testes do CVR compartilharam os projetos WASM reunidos nesta página. As notas de cada projeto explicam o que ele demonstra e quais chamadas precisam ser atualizadas para funcionar com o CCK atual, a versão 4.0.3-Preview.2-WASM. A maioria dos scripts antigos é afetada pelas mesmas mudanças de API. Propriedades deram lugar a métodos (`Player.Username` agora é `GetUsername()`), `BufferReaderWriter` deu lugar a dois tipos, `BufferWriter` e `BufferReader`, e os métodos de movimento do jogador local passaram para `LocalPlayer.CharacterController`.

## Mudanças na API [#api-moves-to-check]

| Antes | Agora |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` ou `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Métodos de mesmo nome em `LocalPlayer.CharacterController` (`SetPosition` recebe o sinalizador `updateGround`). |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` e `Respawn()` permanecem disponíveis em `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Campo | Valor |
| --- | --- |
| ID do mundo | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Código-fonte | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Pasta de ROMs | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Uso | Coloque os arquivos `.gb` na pasta indicada acima e, no jogo, pressione `Insert` para alternar entre as ROMs detectadas. |

Este emulador completo de Game Boy mostra o que o ambiente de execução WASM comporta. O projeto emula a CPU, renderiza pela PPU, dá suporte ao mapeador MBC3 e mapeia os controles.

O emulador localiza as ROMs com `FileStorage.GetFiles()` e lê o conteúdo bruto dos arquivos, operação disponível apenas em mundos com a permissão `FileStorageReadRawFiles`. A cada quadro, o emulador simula a CPU em `Update` dentro do limite de processamento por chamada imposto pela interrupção por épocas (50 ms nas VMs de mundos na build atual do jogo) e desenha a imagem do LCD em uma `Texture2D`.

O emulador mede o tempo com `System.Diagnostics.Stopwatch`. O validador classifica `System.Diagnostics` como um namespace proibido por causa de `Process`, mas o aviso pode ser considerado um falso positivo quando o código usa apenas `Stopwatch`, que serve para medir o tempo.

Antes de compilar, confira se o código já incorpora as mudanças da tabela acima e certifique-se de que o mundo solicite as permissões `FileStorageApiAllowed` e `FileStorageReadRawFiles` e as receba. O nome da pasta `Assets/test_UdonProgramSources/` no repositório vem de uma adaptação anterior para Udon (VRChat), que serviu de base para os scripts.

## Optime GBA [#optime-gba]

Código-fonte em https://github.com/Exterrata/CVROptimeGBA

Esta adaptação do emulador Optime GBA inclui uma pasta `Proxies/` com uma implementação manual de `WasmBehaviour`, um `ExternallyVisibleAttribute` e adaptadores de tipos (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). O projeto foi estruturado dessa forma antes de o CCK oferecer as próprias implementações vazias.

Como `Proxies/WasmBehaviour.cs` usa reflexão para encaminhar `TriggerScriptEvent` em tempo de execução, o projeto exige `CCKWasmProjectDescriptor.enableReflection = true`, configuração que aumenta consideravelmente o tamanho do arquivo `.wasm` compilado.

Para adaptar o projeto ao CCK atual, remova `Proxies/` e use o gerador de código-fonte e as implementações vazias do CCK para encaminhar as chamadas. Com isso, o módulo fica menor e a reflexão pode permanecer desativada. Substitua também o adaptador `BufferReadWriter` por `BufferWriter` e `BufferReader` e troque os acessos a propriedades, como `player.Username`, por chamadas aos métodos `Get*()`.

Como o projeto ainda usa uma versão antiga da API, esses ajustes são necessários para compilá-lo sem erros com o CCK atual.

## Example Gimmicks World [#example-gimmicks-world]

| Campo | Valor |
| --- | --- |
| ID do mundo | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Pacote do projeto | `WasmExamplesWorld.unitypackage` (requer ProBuilder, TextMeshPro e a versão mais recente do CCK WASM) |

O mundo registra no log os eventos `join`, `leave` e `respawn` dos jogadores e oferece um chat de texto pela rede. O projeto inclui ainda uma zona de destruição que ergue, gira e encolhe o prop antes de chamar `Prop.Destroy()` e um clone que exibe o jogador local como se fosse um reflexo. Dentro do próprio mundo há um minimundo em outra escala, com uma câmera que compensa essa diferença. O projeto também demonstra algumas técnicas simples de registro no log.

Quatro dos sete scripts do pacote precisam de pequenos ajustes para funcionar com o CCK atual.

### Scripts do pacote [#scripts-in-the-package]

| Script | Situação | Observações |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Compatível | O comportamento serve apenas de marcador e, como não tem lógica própria, continua funcionando. |
| `NetworkManager.cs` | Ajuste necessário | Substitua `sender.Username` por `sender.GetUsername()`. A consulta ao nome dispensa permissões, pois só `GetUserId()` exige `AccessUserIdentity`. |
| `PlayerClone.cs` | Ajuste necessário | `LocalPlayer.GetPosition()` e `GetRotation()` passaram para `LocalPlayer.CharacterController`, enquanto `GetPlaySpaceScale()` permanece como antes. |
| `PropDestroyer.cs` | Ajuste necessário | Substitua o acesso à propriedade `prop.RootTransform` pela chamada a `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Compatível com ressalva | A chamada a `System.IO.Path.GetFileNameWithoutExtension(filePath)` só manipula uma string, mas o validador sinaliza `System.IO.Path` como proibido mesmo sem acesso ao sistema de arquivos. Para eliminar o aviso, use uma função auxiliar simples com `LastIndexOf`. |
| `SmallWorld.cs` | Compatível | O script já usa `GetPlaySpaceScale()`. |
| `TextWall.cs` | Ajuste necessário | Nas quatro ocorrências de `player.Username` (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage` e `AddPlayerRespawnedMessage`), substitua a propriedade por `player.GetUsername()`. |

### Ajustes necessários para o CCK atual [#required-edits-for-current-cck]

```csharp
// NetworkManager.cs
-  SimpleLogger.Info($"Received message from {sender.Username}: {message.Length} bytes");
+  SimpleLogger.Info($"Received message from {sender.GetUsername()}: {message.Length} bytes");
```

```csharp
// PropDestroyer.cs
-  Transform rootTransform = prop.RootTransform;
+  Transform rootTransform = prop.GetRootTransform();
```

```csharp
// TextWall.cs — apply to every Username reference
-  InternalAddMessage($"\n<color=#4ECDC4><b>{player.Username}</b></color> {text}");
+  InternalAddMessage($"\n<color=#4ECDC4><b>{player.GetUsername()}</b></color> {text}");
```

```csharp
// PlayerClone.cs
-  Vector3 position = LocalPlayer.GetPosition();
-  Quaternion rotation = LocalPlayer.GetRotation();
+  Vector3 position = LocalPlayer.CharacterController.GetPosition();
+  Quaternion rotation = LocalPlayer.CharacterController.GetRotation();
```

O trecho de `PlayerClone.cs` mostra como ficam as chamadas, embora os nomes das variáveis no pacote possam ser diferentes. Se algum script também usar `BufferReaderWriter` para empacotar mensagens de rede, aplique os ajustes de leitura e escrita indicados na tabela no início da página.

### Verificação no validador da sandbox [#cross-reference-against-the-sandbox-validator]

Ao receber o `TextWall.cs` sem alterações, o [Validador de scripts](validator.mdx) aponta quatro ocorrências de `` `Player.Username` not found `` e sugere `GetUsername` como a correspondência mais próxima. Também exibe a mensagem informativa `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`, que é a única exibida para a versão corrigida.

## Lista simples de permissões [#simple-whitelist]

Este exemplo restringe o acesso a um GameObject ou a execução de um callback aos usuários com ID na lista. O mesmo padrão serve para itens de recompensa, sobreposições da interface de administração ou painéis de depuração visíveis apenas para desenvolvedores.

### Trecho original (desatualizado) [#original-snippet-outdated]

O trecho publicado ainda usa a propriedade `Player.UserId`, por isso não compila com o CCK atual.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

O método `GetUserId()` substitui a propriedade e continua sujeito à permissão de mundo `AccessUserIdentity`. O mundo precisa solicitar essa permissão antes da consulta, pois, sem ela, o jogo retorna um GUID zerado (`00000000-0000-0000-0000-000000000000`) no lugar do ID real.

### Versão corrigida (CCK atual) [#fixed-version-current-cck]

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Whitelist : WasmBehaviour
{
    [SerializeField] private string[] _whitelist;
    [SerializeField] private GameObject _rewardObject;

    public bool IsWhitelisted { get; private set; }

    private Player _localPlayer;
    private bool _permissionRequested;

    private void Start()
    {
        _localPlayer = LocalPlayer.PlayerObject;

        // GetUserId() requires AccessUserIdentity. Request it once, then re-check on change.
        if (!WorldPermissions.CurrentPermissions.AccessUserIdentity && !_permissionRequested)
        {
            WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
            _permissionRequested = true;
            return;
        }

        WhitelistCheck();
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) WhitelistCheck();
    }

    private void WhitelistCheck()
    {
        if (_localPlayer == null) { Debug.LogError("Whitelist: _localPlayer null"); return; }
        if (_whitelist == null || _whitelist.Length == 0) return;

        // Without AccessUserIdentity the game returns an all-zero GUID.
        string userId = _localPlayer.GetUserId();
        if (string.IsNullOrEmpty(userId) || userId == "00000000-0000-0000-0000-000000000000") return;

        foreach (string entry in _whitelist)
        {
            if (entry == userId)
            {
                IsWhitelisted = true;
                RewardPlayer();
                return;
            }
        }
        IsWhitelisted = false;
    }

    private void RewardPlayer()
    {
        if (_rewardObject != null) _rewardObject.SetActive(true);
    }
}
```

Nesta versão, `UserId` dá lugar ao método `GetUserId()`, e o script solicita a permissão uma única vez com `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })`. Com a permissão concedida, `GetUserId()` retorna o ID real em vez do GUID zerado. Quando o usuário aceita a solicitação, `OnWorldPermissionsChanged()` executa a verificação novamente. Se a solicitação for recusada, o script trata o usuário como fora da lista de permissões sem emitir aviso. As verificações de valores nulos, vazios ou zerados encerram a rotina de imediato, o que evita mensagens repetidas no log.

### Uso em outro script [#consuming-from-another-script]

```csharp
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;

    private void Start()
    {
        if (whitelist != null && whitelist.IsWhitelisted)
            ShowAdminUi();
    }
}
```

Como `Whitelist.IsWhitelisted` guarda o resultado da primeira verificação em cache, outros scripts podem consultá-lo sem recorrer aos bindings a cada quadro.

## Permissões necessárias [#permissions-reminder]

Apenas o exemplo da lista de permissões exige uma permissão. No Example Gimmicks World, `NetworkManager` e `TextWall` chamam `GetUsername()`, que dispensa autorização. Já a lista consulta `GetUserId()`, que retorna um GUID zerado enquanto o mundo não tiver `AccessUserIdentity`. Por isso, o mundo precisa solicitar essa permissão. A página [Permissões de mundo](world-permissions.md) descreve todo o fluxo de solicitação e aprovação.

## Tópicos relacionados [#related]

Para identificar os erros de compatibilidade com o CCK atual, cole qualquer um dos scripts acima no [Validador de scripts](validator.mdx). A página [Convenções da API](api-conventions.md) explica por que as propriedades deram lugar a métodos `Get*()`. O [Histórico de alterações do CCK](changelog/index.md) registra quando cada API mudou, e a página [Eventos](events.md) descreve os eventos de jogadores, props e rede usados nos exemplos.
