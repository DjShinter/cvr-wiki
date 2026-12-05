---
title: Exemplos da comunidade
description: Projetos WASM compartilhados por criadores do CVR, o que cada um demonstra e o que você precisa ajustar para compilá-los com o CCK atual.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Estes projetos WASM foram compartilhados por criadores na comunidade de testes do CVR. Veja o que cada um demonstra e quais chamadas você precisa atualizar para usar o CCK 4.0.3-Preview.2-WASM. A maioria dos scripts antigos quebra nos mesmos pontos. Membros que eram propriedades viraram métodos (`Player.Username` agora é `GetUsername()`), `BufferReaderWriter` foi dividido em `BufferWriter` e `BufferReader`, e o controle de movimento do jogador local passou para `LocalPlayer.CharacterController`.

## Mudanças na API que você precisa conferir

| Antes | Agora |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` ou `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Os mesmos métodos em `LocalPlayer.CharacterController` (`SetPosition` recebe o sinalizador `updateGround`). |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` e `Respawn()` continuam em `LocalPlayer`.

## GB Emulator

| Campo | Valor |
| --- | --- |
| ID do mundo | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Código-fonte | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Pasta de ROMs | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Como usar | Coloque os arquivos `.gb` na pasta acima. No jogo, pressione `Insert` para passar à próxima ROM detectada. |

É um emulador completo de Game Boy que roda em WASM, com emulação da CPU, renderização pela PPU, o mapeador MBC3 e mapeamento dos controles. O projeto mostra até onde dá para chegar com o ambiente de execução.

O emulador encontra as ROMs com `FileStorage.GetFiles()` e faz a leitura de arquivos brutos, uma operação exclusiva de mundos que exige a permissão `FileStorageReadRawFiles`. A CPU é emulada a cada quadro em `Update`, dentro do limite de tempo por chamada da interrupção por épocas (50 ms nas VMs de mundos na build atual do jogo). A imagem do LCD é desenhada em uma `Texture2D`.

Para medir o tempo, o emulador usa `System.Diagnostics.Stopwatch`. O validador marca `System.Diagnostics` como namespace proibido por causa de `Process`. Como `Stopwatch` só mede o tempo, você pode tratar o aviso como um falso positivo se Stopwatch for o único tipo do namespace que você usa.

Antes de compilar, confira o código com a tabela de mudanças da API acima. Solicite as permissões `FileStorageApiAllowed` e `FileStorageReadRawFiles` no mundo e confirme que foram concedidas. O nome da pasta `Assets/test_UdonProgramSources/` no repositório é da época em que os scripts foram adaptados de uma versão anterior para Udon (VRChat).

## Optime GBA

Código-fonte em https://github.com/Exterrata/CVROptimeGBA

Uma adaptação do emulador Optime GBA. O projeto vem com sua própria pasta `Proxies/`, que inclui um `WasmBehaviour` escrito à mão, um `ExternallyVisibleAttribute` e adaptadores de tipos (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Tudo isso foi escrito antes de o CCK oferecer suas próprias implementações vazias.

O arquivo `Proxies/WasmBehaviour.cs` do projeto encaminha `TriggerScriptEvent` por reflexão em tempo de execução. Para isso, exige `CCKWasmProjectDescriptor.enableReflection = true`, o que aumenta bastante o tamanho do arquivo `.wasm` compilado.

Ao adaptar o projeto ao CCK atual, remova `Proxies/` e deixe o gerador de código-fonte e as implementações vazias do CCK cuidarem do encaminhamento. Assim, o módulo fica menor e a reflexão pode ficar desativada. Troque o adaptador `BufferReadWriter` por `BufferWriter` e `BufferReader` e substitua os acessos a propriedades no emulador (`player.Username`, por exemplo) pelos métodos `Get*()`.

O projeto retrata uma versão antiga da API. Para compilá-lo com o CCK atual, você precisa fazer essa adaptação.

## Example Gimmicks World

| Campo | Valor |
| --- | --- |
| ID do mundo | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Pacote com os arquivos do projeto | `WasmExamplesWorld.unitypackage` (requer ProBuilder, TextMeshPro e o CCK WASM mais recente) |

O mundo registra no log os eventos `join`, `leave` e `respawn` dos jogadores e tem um chat de texto pela rede. Também inclui uma zona de destruição que levanta, gira e encolhe o prop antes de chamar `Prop.Destroy()`, um clone que renderiza o jogador local como um espelho, um minimundo (uma versão em outra escala dentro do próprio mundo, com uma câmera que compensa a escala) e alguns truques simples de log.

Dos sete scripts do pacote, quatro precisam de pequenos ajustes para funcionar com o CCK atual.

### Scripts no pacote

| Script | Situação | Observações |
| --- | --- | --- |
| `CameraDepthHelper.cs` | OK | Comportamento vazio que só serve de marcador e continua funcionando. |
| `NetworkManager.cs` | Precisa de ajuste | Troque `sender.Username` por `sender.GetUsername()`, que funciona sem permissão. Só `GetUserId()` exige `AccessUserIdentity`. |
| `PlayerClone.cs` | Precisa de ajuste | `LocalPlayer.GetPosition()` e `GetRotation()` passaram para `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` continua como antes. |
| `PropDestroyer.cs` | Precisa de ajuste | Troque `prop.RootTransform` por `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Funciona com ressalva | `System.IO.Path.GetFileNameWithoutExtension(filePath)` apenas manipula uma string, sem acessar o sistema de arquivos. Mesmo assim, o validador marca `System.IO.Path` como proibido. Você pode eliminar o aviso com uma função auxiliar simples que use `LastIndexOf`. |
| `SmallWorld.cs` | OK | Já usa `GetPlaySpaceScale()`. |
| `TextWall.cs` | Precisa de ajuste | `player.Username` aparece em quatro pontos (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Troque cada ocorrência por `player.GetUsername()`. |

### Ajustes necessários para o CCK atual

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

As linhas de `PlayerClone.cs` mostram como fazer a chamada. Os nomes das variáveis no pacote podem ser diferentes. Se um script também montar mensagens de rede com `BufferReaderWriter`, siga as linhas sobre buffers na tabela no início desta página.

### Verificação com o validador da sandbox

Ao colar o `TextWall.cs` original no [Validador de scripts](validator.mdx), você verá `` `Player.Username` not found `` (4 hits) with the closest-match hint `GetUsername`, plus the informational line `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. A versão corrigida exibe apenas a mensagem sobre os eventos.

## Lista de permissões simples

Use este exemplo para limitar o acesso a um GameObject ou callback aos usuários cujos IDs estão na lista. Isso serve para itens de recompensa, sobreposições de administração ou painéis de depuração que só os desenvolvedores devem ver.

### Trecho original (desatualizado)

O trecho publicado usava a propriedade antiga `Player.UserId`, que causa erro de compilação no CCK atual.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

A propriedade deu lugar ao método `GetUserId()`, que ainda exige a permissão de mundo `AccessUserIdentity`. Sem essa permissão, o jogo retorna um GUID composto só de zeros (`00000000-0000-0000-0000-000000000000`). Para receber o ID real, o mundo precisa solicitar a permissão primeiro.

### Versão corrigida (CCK atual)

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

`UserId` deu lugar ao método `GetUserId()`. Basta chamar `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` uma vez para pedir a permissão e, quando ela for concedida, fazer com que `GetUserId()` retorne o ID real. `OnWorldPermissionsChanged()` refaz a verificação quando o usuário aceita a solicitação. Se ele recusar, fica fora da lista de permissões sem receber aviso. As verificações de valores nulos, vazios ou compostos só de zeros encerram a verificação antes de gerar mensagens repetidas no log.

### Uso em outro script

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

`Whitelist.IsWhitelisted` guarda o resultado da primeira verificação para que outros scripts possam consultá-lo sem chamar bindings a cada quadro.

## Permissões necessárias

A lista de permissões é o único exemplo que precisa da permissão de identidade do usuário. Os scripts `NetworkManager` e `TextWall` do Example Gimmicks World chamam `GetUsername()`, que funciona sem permissão. A lista chama `GetUserId()`, que exige `AccessUserIdentity`. Sem ela, a chamada retorna o GUID composto só de zeros, por isso o mundo deve solicitar essa permissão. Consulte [Permissões de mundo](world-permissions.md) para ver como funciona a solicitação e a aprovação.

## Páginas relacionadas

Cole qualquer um dos scripts acima no [Validador de scripts](validator.mdx) para ver quais erros ele gera com o CCK atual. [Convenções da API](api-conventions.md) explica por que as propriedades viraram métodos `Get*()`, o [Histórico de alterações do CCK](changelog/index.md) mostra quando cada API mudou e [Eventos](events.md) descreve os eventos de jogador, prop e rede usados nos exemplos.
