---
title: Funções do host do CVR
description: Todas as importações do módulo WASM do CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage), com os linkers que as disponibilizam e as verificações de acesso.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

As chamadas a recursos específicos do CVR, como jogadores, props, rede e armazenamento de arquivos, passam pelo módulo de importação `CVR`. Ele contém 226 funções do host escritas à mão, com nomes como `Player_fn_GetUserId_1`. World, WorldSettings, WorldPermissions e FileStorage só estão disponíveis em scripts de mundos. As demais funções estão disponíveis em mundos, props e avatares. A maioria dos métodos de consulta dispensa `CheckAccess`. Os métodos que alteram o estado verificam o proprietário e o escopo.

As tabelas abaixo correspondem ao CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86) e à build public-scripting de 2026-11-28 (build 27001621) do jogo. O módulo do CCK importa as 226 funções com os mesmos nomes usados no jogo. Também declara 12 importações `CVRClone_*` ausentes no jogo. Por isso, `CVR.CVRClone` compila e fica com uma implementação vazia em todos os contextos (veja [APIs não expostas](not-exposed.md#in-the-module-but-not-callable)).

## Convenções

Todas as importações ficam no módulo `CVR` e seguem os padrões `<Type>_fn_<Method>_<n>` e `<Type>_get_<Property>_<n>` (veja a [Referência da API](index.md#import-naming)).

A coluna API C# mostra o membro que você usa no script, definido nas implementações vazias do CCK nos namespaces `CVR` e `WasmScripting` (`Assembly-CSharp.dll`). Proprietário e Escopo são as máscaras passadas a `CheckAccess(owner, scope, targetScope)`. O valor `none` indica que a função dispensa `CheckAccess`. Quando a verificação de escopo usa o identificador interno passado como argumento, a célula indica esse argumento, como em `Self (target)`. A linha de linkers de cada seção indica “todos” para o linker de mundos e o linker de props (props e avatares), ou “mundos” para scripts de mundos apenas. Em um script de prop ou de avatar, uma importação exclusiva de mundos recebe uma implementação vazia que retorna um valor padrão.

Todas as funções também lançam `InvalidOperationException` se você as chamar fora da thread principal do Unity.

Leve em conta a limitação dos scripts de avatar descrita na [Referência da API](index.md#world-linker-versus-prop-linker). Nesta build do jogo, o contexto de proprietário de um script de avatar é `None`. Qualquer chamada com máscara de proprietário lança `WasmAccessDeniedException` em um avatar, até mesmo com `Any`. Só as chamadas marcadas com `none` funcionam em scripts de avatar.

## Player

Disponível em todos os linkers. Tipo C# `CVR.Player`.

| Importação | API C# | Proprietário | Escopo | Observações |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Inclui o jogador local |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Retorna `Guid.Empty` se o mundo não tiver concedido `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Independe das permissões do mundo |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | ID do tipo `short` usado para endereçar mensagens de rede |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Retorna um `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Retorna um `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Lança `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Lança `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Retorna um `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Retorna `CVR.Prop[]` |

Para mover o jogador local, use [LocalPlayer.CharacterController](character-controller.md), com métodos como `TeleportTo` e `SetPosition`. As funções `SetOrigin*` da tabela lançam uma exceção.

## LocalPlayer

Disponível em todos os linkers. Tipo C# `CVR.LocalPlayer`. O movimento e a física do jogador local ficam na classe aninhada `LocalPlayer.CharacterController`, descrita em [LocalPlayer.CharacterController](character-controller.md).

| Importação | API C# | Proprietário | Escopo | Observações |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | Identificador interno `Player` do jogador local |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Oculta a cabeça do avatar local nessa câmera. A câmera precisa fazer parte do seu conteúdo |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Se você estiver adaptando um script antigo, substitua as chamadas do tipo `LocalPlayer.SetPosition` / `SetVelocity` / `SetRotation` / `SetImmobilized` / `IgnoreCollision`. Esses métodos foram removidos de `LocalPlayer` e têm equivalentes em `LocalPlayer.CharacterController`.

## Avatar

Disponível em todos os linkers. Tipo C# `CVR.Avatar`.

| Importação | API C# | Proprietário | Escopo | Observações |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | O avatar em que o script roda. Retorna `null` fora de um avatar |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Um script de mundo ou de prop pode definir o valor em qualquer avatar, sem restrição de escopo |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

Disponível em todos os linkers. Tipo C# `CVR.AvatarPoint`, retornado por `Player.GetViewPoint()` e `GetVoicePoint()`. Todas essas funções dispensam `CheckAccess`.

| Importação | API C# |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (espaço do mundo) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (espaço do mundo) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

O módulo do CCK declara as assinaturas abaixo.

| API C# | Retorno | O que o jogo retorna |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | O transform de referência, ou `null` se o avatar não tiver um (veja abaixo) |
| `Vector3 GetPointPosition()` | posição no espaço do mundo | Posição do transform de referência ou, na falta dele, do ponto alternativo |
| `Vector3 GetLocalPointPosition()` | posição local | Em relação ao osso da cabeça (ponto de vista) ou ao osso pai do ponto de voz |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Posição do ponto menos a posição da raiz do avatar |
| `Quaternion GetPointRotation()` | rotação no espaço do mundo | |
| `Quaternion GetLocalPointRotation()` | rotação local | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Rotação do ponto em relação à rotação da raiz do avatar |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | direções no espaço do mundo | Eixos do transform de referência ou, na falta dele, do ponto alternativo |

`ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` e `AvatarHeadPoint`, em `Assembly-CSharp.dll`, criam esses pontos. Ao carregar um avatar, o jogo cria um transform de referência para o ponto de vista como filho do osso da cabeça. O ponto de voz usa o osso que o avatar define como pai na configuração de voz. O jogo coloca cada transform na posição do ponto correspondente e o gira para que seu eixo para a frente coincida com o do avatar em repouso. Assim, o ponto de vista se move e gira com o osso da cabeça, acompanhando também a inclinação desse osso para cima ou para baixo. Se a mira precisar coincidir com a retícula, use `Camera.main` (veja [Câmeras do CVR](cvr-camera.md#the-players-view-cameramain)).

Quando o avatar não é humanoide ou o ponto está marcado como oculto, todos os métodos de consulta usam um ponto alternativo 1,6 m acima do objeto do jogador. Nada na build atual do jogo ativa esse sinalizador. O ponto alternativo usa a rotação do objeto do jogador, então o vetor para a frente fica sem inclinação vertical. Os transforms de referência e os alternativos são objetos do jogo com a tag `ABI_INTERNAL_OBJECT`. Os identificadores internos deles recebem o escopo `ExternalContent`, que permite a leitura, mas impede que você os mova.

## Prop

Disponível em todos os linkers. O tipo C# `CVR.Prop` é um wrapper de `CVRSpawnable`.

| Importação | API C# | Proprietário | Escopo | Observações |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | O prop em que o script roda. Retorna `null` fora de um prop |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Chama `CVRSpawnable.Delete()`. Funciona em scripts de mundos e em scripts de props no cliente de quem colocou o prop na cena |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

A máscara “Any (target)” ainda rejeita um identificador interno com escopo `None`, como o de um recurso de prefab.

## Portal

Disponível em todos os linkers. Tipo C# `CVR.Portal`.

| Importação | API C# | Proprietário | Escopo | Observações |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | A chamada é ignorada se o portal já não for válido |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking

Disponível em todos os linkers. Tipo C# `WasmScripting.Networking`. Todas essas funções dispensam `CheckAccess`. Veja como funcionam as mensagens e quais são os limites em [Rede](../networking.md).

| Importação | API C# | Observações |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` ou `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | O host recebe `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. O próprio módulo cuida do loopback. O host nunca enfileira a mensagem para o cliente local |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Retorna verdadeiro se a fila passar de 262144 bytes com a nova mensagem ou se a mensagem, somada aos 15 bytes de cabeçalhos, ultrapassar sozinha o limite de 8128 bytes por lote |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Bytes usados na rajada atual divididos por 32768, sem limitar o resultado a um intervalo |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | A função está reservada para implementação futura e retorna o identificador interno bruto `0` nesta build do jogo. Assim, o módulo recebe um wrapper `Player` sem jogador correspondente, e `GetInstanceOwner() == LocalPlayer.PlayerObject` sempre dá falso. Use o padrão do menor ID de rede descrito em [Rede](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Milissegundos |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Retorna `0` nesta build do jogo |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Tempo Unix atual em milissegundos menos o tempo de início. Nesta build, o resultado é o próprio tempo Unix atual |

As mensagens chegam pela função que o módulo exporta como `CVR_Networking_OnReceiveMessage`. No seu script, ela aparece como o delegate `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils

Disponível em todos os linkers. Tipo C# `WasmScripting.WasmUtils`. `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` e `WasmUtils_fn_CrashVM_1` não têm implementações vazias públicas em `CVR.CCK.Wasm`. Somente o módulo WASM do CCK faz essas chamadas internamente. No host, as funções ficam distribuídas entre `WasmScripting.UtilBindings` e `WasmScripting.WasmUtilsBindings`.

| Importação | API C# | Proprietário | Escopo | Observações |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Escopo do identificador interno segundo o host |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Contexto de proprietário desta máquina virtual |
| `WasmUtils_fn_IsDestroyed_1` | ambiente de execução | none | none | Retorna verdadeiro se o objeto ao qual o wrapper se refere já não existir. No editor, `ProxyExtensions.IsDestroyed()` faz a mesma verificação em C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | ambiente de execução | Any | Self (GameObject) | Adiciona um `WasmRuntimeBehaviour` e chama `LateInitialize` com o ID do componente |
| `WasmUtils_fn_CrashVM_1` | ambiente de execução | none | none | Marca a máquina virtual como encerrada por falha e lança uma exceção |

O próprio módulo responde a `WasmUtils.GetObjectContext()`, sem precisar importar uma função do host.

## World

Disponível no linker de mundos. Tipo C# `CVR.World`.

| Importação | API C# | Observações |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Lança `NotImplementedException` nesta build do jogo |
| `World_get_Name_1` | `Name` | Lança `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Lança `NotImplementedException` |

## WorldSettings

Disponível no linker de mundos. Tipo C# `CVR.WorldSettings`. Veja [Configurações do mundo](world-settings.md).

| Importação | API C# | Proprietário | Escopo | Chama |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

Disponível no linker de mundos. Tipo C# `WasmScripting.WorldPermissions`. O binding do host é `WasmScripting.WorldPermissionsBindings` tanto no CCK quanto no jogo. Veja [Permissões do mundo](../world-permissions.md).

| Importação | API C# | Proprietário | Escopo | Observações |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Lê o conjunto solicitado na memória do módulo e pode abrir a janela de solicitação de permissões |

O conjunto de permissões concedidas volta pela função que o módulo exporta como `CVR_WorldPermissions_OnWorldPermissionsChanged`. Consulte o conjunto em `WorldPermissions.CurrentPermissions`.

## FileStorage

Disponível no linker de mundos. Tipo C# `WasmScripting.FileStorage`. Todas as funções verificam `(Any, Any)`. Em seguida, `FileStorageManager` lança uma exceção caso o mundo não tenha `FileStorageApiAllowed`. Veja [Armazenamento de arquivos](../file-storage.md).

| Importação | API C# |
| --- | --- |
| `FileStorage_fn_ReadFile_1` | `ReadFile(string)` |
| `FileStorage_fn_ReadFile_2` | `ReadFile(string, int offset, int length)` |
| `FileStorage_fn_WriteFile_1` | `WriteFile(string, Span<byte>)` |
| `FileStorage_fn_WriteFile_2` | `WriteFile(string, Span<byte>, int offset)` |
| `FileStorage_fn_DeleteFile_1` | `DeleteFile(string)` |
| `FileStorage_fn_RenameFile_1` | `RenameFile(string, string)` |
| `FileStorage_fn_FileExists_1` | `FileExists(string)` |
| `FileStorage_fn_GetFiles_1` | `GetFiles()` |
| `FileStorage_fn_GetFileSize_1` | `GetFileSize(string)` |
| `FileStorage_fn_GetTotalSize_1` | `GetTotalSize()` |
| `FileStorage_fn_GetTotalCapacity_1` | `GetTotalCapacity()` |

## APIs fora do módulo CVR

Algumas APIs do CVR ficam fora desse módulo. `CVR.CVRInput` dispensa funções do host porque lê uma estrutura que o host grava na memória do módulo (veja [Entrada do CVR](cvr-input.md)). `CVR.CVRCamera` tem implementações vazias no CCK e fica sem funções do host nesta build (veja [Câmeras do CVR](cvr-camera.md)). `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` e `GameObject.GetComponent*` / `AddComponent` são bindings manuais do módulo de importação `UnityEngine`. Eles são implementados no namespace `WasmScripting.Bindings.Manual` em `Assembly-CSharp.dll` (veja [Bindings disponíveis](bindings-surface.mdx)).

## Código-fonte

| Código | Função |
| --- | --- |
| Namespace `WasmScripting` em `Assembly-CSharp.dll` | Cópias dos bindings do host no CCK. |
| Implementações vazias do CCK nos namespaces `CVR` e `WasmScripting` (`Assembly-CSharp.dll`) | API C# usada na compilação dos scripts. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Cópias no jogo. |
| `BindingManager` | Define os grupos disponíveis em cada linker. |
| `WasmNetworkManager` | Fila e limites das mensagens de rede. |

## Veja também

A [Referência da API](index.md) explica a divisão entre os linkers e como funcionam as verificações de acesso. Veja também [LocalPlayer.CharacterController](character-controller.md) e [Permissões](../permissions.md).
