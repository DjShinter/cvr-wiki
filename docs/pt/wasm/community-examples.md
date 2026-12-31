---
title: Exemplos da comunidade
description: Projetos WASM compartilhados por criadores do CVR, o que cada um demonstra e quais ajustes são necessários para compilá-los com o CCK atual.
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

Esta página reúne projetos WASM que criadores compartilharam na comunidade de testes do CVR, com explicações sobre cada exemplo e as chamadas que precisam ser atualizadas para o CCK atual, na versão 4.0.3-Preview.2-WASM. A maioria dos scripts antigos apresenta problemas nos mesmos pontos. Os membros que eram propriedades passaram a ser métodos (`Player.Username` agora é `GetUsername()`), `BufferReaderWriter` foi dividido em `BufferWriter` e `BufferReader`, e o controle do movimento do jogador local passou para `LocalPlayer.CharacterController`.

## Mudanças na API [#api-moves-to-check]

| Antes | Agora |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` ou `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Os mesmos métodos em `LocalPlayer.CharacterController` (`SetPosition` recebe o sinalizador `updateGround`). |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` e `Respawn()` continuam em `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Campo | Valor |
| --- | --- |
| ID do mundo | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Código-fonte | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Pasta de ROMs | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` na build atual do jogo. O botão Open Storage Folder na página de permissões do mundo abre essa pasta. |
| Uso | Coloque os arquivos `.gb` na pasta indicada. No jogo, pressione `Insert` para passar à próxima ROM detectada. |

Este emulador completo de Game Boy funciona com scripts WASM e inclui emulação da CPU, renderização pela PPU, o mapeador MBC3 e mapeamento dos controles. O projeto demonstra a capacidade do ambiente de execução em uma aplicação complexa.

O emulador encontra as ROMs com `FileStorage.GetFiles()` e as lê como arquivos do próprio jogador. Essa operação só funciona em mundos e exige a permissão Read User Files (`FileStorageReadRawFiles`). A CPU é emulada a cada quadro em `Update`, respeitando o limite de tempo do mundo, de até 200 ms por chamada e cerca de 200 ms por segundo (consulte [Limites](limits.md#compute-budget)). A imagem do LCD é desenhada em uma `Texture2D`.

O emulador usa `System.Diagnostics.Stopwatch` para medir o tempo. Esse tipo compila e funciona em scripts, mas o validador ainda aponta `using System.Diagnostics;` como erro `CVR0002`, e a validação falha. Escreva o nome completo `System.Diagnostics.Stopwatch` e omita o `using`. Dessa forma, o validador não aponta nenhum problema com esse uso.

Confira as mudanças na API da tabela anterior antes de compilar. O mundo precisa solicitar e obter as permissões `FileStorageApiAllowed` e `FileStorageReadRawFiles`. O nome da pasta `Assets/test_UdonProgramSources/` no repositório remonta a uma adaptação anterior para Udon (VRChat), da qual vieram os scripts.

## Optime GBA [#optime-gba]

Código-fonte em https://github.com/Exterrata/CVROptimeGBA

Esta adaptação do emulador Optime GBA inclui um diretório próprio, `Proxies/`, com uma implementação de `WasmBehaviour` escrita à mão, um `ExternallyVisibleAttribute` e adaptadores de tipos (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Todo esse código precede as implementações vazias que o CCK oferece hoje.

O arquivo `Proxies/WasmBehaviour.cs` encaminha as chamadas de `TriggerScriptEvent` por reflexão em tempo de execução. Por isso, exige `CCKWasmProjectDescriptor.enableReflection = true`, o que aumenta bastante o tamanho do arquivo `.wasm` compilado.

Para migrar o projeto para o CCK atual, remova `Proxies/` e deixe o encaminhamento das chamadas a cargo do gerador de código-fonte e das implementações vazias do CCK. O módulo fica menor, e a reflexão pode permanecer desativada. Substitua o adaptador `BufferReadWriter` por `BufferWriter` e `BufferReader` e converta os acessos a propriedades no código do emulador (`player.Username`, por exemplo) em chamadas aos métodos `Get*()`.

O projeto corresponde a uma versão antiga da API e precisa dessas alterações para compilar sem erros com o CCK atual.

## Example Gimmicks World [#example-gimmicks-world]

| Campo | Valor |
| --- | --- |
| ID do mundo | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Pacote do projeto | `WasmExamplesWorld.unitypackage` (requer ProBuilder, TextMeshPro e a versão mais recente do CCK WASM) |

O mundo registra no log os eventos de jogador `join`, `leave` e `respawn` e oferece um chat de texto pela rede. Há também uma zona de destruição de props, que levanta, gira e encolhe o prop antes de chamar `Prop.Destroy()`, um clone que renderiza o jogador local como em um espelho, um minimundo (uma versão em escala do mundo, dentro dele, com uma câmera que compensa a diferença de escala) e algumas técnicas simples para registrar mensagens no log.

Dos sete scripts do pacote, quatro precisam de pequenos ajustes para funcionar com o CCK atual.

### Scripts do pacote [#scripts-in-the-package]

| Script | Situação | Observações |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Compatível | Comportamento vazio que serve apenas como marcador, sem nenhuma lógica sujeita a incompatibilidades. |
| `NetworkManager.cs` | Ajuste necessário | Troque `sender.Username` por `sender.GetUsername()`, que dispensa permissão. Apenas `GetUserId()` exige `AccessUserIdentity`. |
| `PlayerClone.cs` | Ajuste necessário | `LocalPlayer.GetPosition()` e `GetRotation()` passaram para `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` continua igual. |
| `PropDestroyer.cs` | Ajuste necessário | Troque `prop.RootTransform` por `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Compatível com ressalva | `System.IO.Path.GetFileNameWithoutExtension(filePath)` opera apenas sobre a string e compila normalmente, mas o validador aponta `System.IO.Path` como erro `CVR0003`. Uma pequena função auxiliar com `LastIndexOf` elimina o erro. |
| `SmallWorld.cs` | Compatível | Já usa `GetPlaySpaceScale()`. |
| `TextWall.cs` | Ajuste necessário | Há quatro ocorrências de `player.Username` (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Substitua todas por `player.GetUsername()`. |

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

As linhas de `PlayerClone.cs` ilustram a forma das chamadas. Os nomes das variáveis no pacote podem ser diferentes. Se algum script também empacotar mensagens de rede com `BufferReaderWriter`, siga as linhas sobre os buffers na tabela do início da página.

### Conferência no validador da sandbox [#cross-reference-against-the-sandbox-validator]

Ao colar o arquivo `TextWall.cs` original no [Validador de scripts](validator.mdx), a compilação falha com o erro `CS1061` ('Player' does not contain a definition for 'Username') nas quatro ocorrências. O validador também exibe a mensagem informativa `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. A versão corrigida exibe apenas essa mensagem sobre os eventos.

## Lista simples de permissões [#simple-whitelist]

Este exemplo mostra como restringir o acesso a um GameObject ou a execução de um callback a uma lista de IDs de usuários. O padrão serve, por exemplo, para itens de recompensa, sobreposições da interface de administração ou painéis de depuração que só os desenvolvedores devem ver.

### Trecho original (desatualizado) [#original-snippet-outdated]

O trecho publicado usa a antiga propriedade `Player.UserId`, que não compila com o CCK atual.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

A propriedade deu lugar ao método `GetUserId()`, que continua sujeito à permissão de mundo `AccessUserIdentity`. Sem essa permissão, o jogo retorna um GUID zerado (`00000000-0000-0000-0000-000000000000`) em vez do ID real, por isso o mundo precisa solicitá-la primeiro.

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
    private bool _checkNextFrame;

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
        // Right after the player presses Apply, GetUserId() still answers with the
        // previous choice, so run the check on the next frame.
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) _checkNextFrame = true;
    }

    private void Update()
    {
        if (!_checkNextFrame) return;
        _checkNextFrame = false;
        WhitelistCheck();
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

Em relação ao original, `UserId` passou a ser o método `GetUserId()`, e uma única solicitação com `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` permite que `GetUserId()` retorne o ID real em vez do GUID zerado. Quando o jogador aceita a solicitação, `OnWorldPermissionsChanged()` agenda a verificação para o próximo quadro, pois durante essa chamada `GetUserId()` ainda retorna o resultado da escolha anterior. Em caso de recusa, o script simplesmente considera o jogador fora da lista de permissões. As verificações de valores nulos, vazios e zerados encerram a rotina antecipadamente, sem inundar o log de mensagens.

### Uso em outro script [#consuming-from-another-script]

```csharp
using UnityEngine;
using WasmScripting;

// World script. Shows the admin UI once the Whitelist has confirmed the local player.
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;
    public GameObject adminUi;

    private bool _shown;

    private void Update()
    {
        // The answer can arrive well after Start (the player may still be looking at
        // the permission prompt), so keep checking the cached flag until it is true.
        if (_shown || whitelist == null || !whitelist.IsWhitelisted) return;
        _shown = true;
        if (adminUi != null) adminUi.SetActive(true);
    }
}
```

`Whitelist.IsWhitelisted` mantém o resultado em cache, de modo que outros scripts podem consultá-lo a cada quadro com baixo custo até receber a resposta.

## Permissões necessárias [#permissions-reminder]

Apenas o exemplo da lista de permissões depende de uma autorização. No mundo Gimmicks, `NetworkManager` e `TextWall` chamam `GetUsername()`, que funciona sem permissão. A lista consulta `GetUserId()`, que exige `AccessUserIdentity`. Sem ela, o jogo retorna um GUID zerado, por isso o mundo precisa solicitar essa permissão. A página [Permissões de mundo](world-permissions.md) explica o que o jogador vê, como funcionam as respostas parciais e como testar novamente a solicitação.

## Tópicos relacionados [#related]

Cole os scripts acima no [Validador de scripts](validator.mdx) para identificar os erros de compatibilidade com o CCK atual. A página [Convenções da API](api-conventions.md) explica por que as propriedades deram lugar aos métodos `Get*()`, o [Histórico de alterações do CCK](changelog/index.md) mostra quando cada API mudou, e [Eventos](events.md) aborda os eventos de jogador, prop e rede usados nos exemplos.
