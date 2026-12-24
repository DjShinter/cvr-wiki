---
title: Funções do host do CVR
description: "Referência de todas as importações do módulo WASM do CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions e FileStorage), com a disponibilidade por linker e as verificações de acesso."
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

O módulo de importação `CVR` reúne tudo o que um script pode chamar da API específica do ChilloutVR, desde funções para jogadores e props até rede e armazenamento de arquivos. São 226 funções do host escritas manualmente, com nomes como `Player_fn_GetUserId_1`. Os grupos World, WorldSettings, WorldPermissions e FileStorage são exclusivos de scripts de mundos, e os demais atendem também a scripts de props e avatares. A maioria dos métodos de consulta dispensa `CheckAccess`, enquanto os métodos que alteram o estado verificam o proprietário e o escopo.

As tabelas se referem ao CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86) em conjunto com a build 27217775 do jogo, publicada na branch public-scripting em 2026-12-08 e correspondente à versão estável 2026.4.0 com suporte a scripts. O módulo do CCK importa as 226 funções com os mesmos nomes usados no jogo e declara mais 12 importações `CVRClone_*` que o jogo não define. Assim, scripts que usam `CVR.CVRClone` compilam, mas só encontram uma implementação vazia em qualquer contexto. Consulte [APIs não expostas](not-exposed.md#in-the-module-but-not-callable).

## Convenções [#conventions]

Os nomes das importações do módulo `CVR` seguem dois padrões, `<Type>_fn_<Method>_<n>` e `<Type>_get_<Property>_<n>`, descritos na [Referência da API](index.md#import-naming).

A coluna API C# indica o membro que o script usa, conforme a declaração nas implementações vazias do CCK nos namespaces `CVR` e `WasmScripting` (`Assembly-CSharp.dll`). As colunas Proprietário e Escopo registram as máscaras passadas a `CheckAccess(owner, scope, targetScope)`, e `none` indica que a função não chama `CheckAccess`. Se a máscara de escopo for comparada com o escopo de um identificador interno recebido por argumento, a célula nomeia esse argumento, como em `Self (target)`. A indicação de disponibilidade no início de cada seção distingue os grupos expostos nos dois linkers, o de mundos e o de props (que também atende a avatares), dos grupos exclusivos de scripts de mundos. Em scripts de props e avatares, as importações exclusivas de mundos recebem implementações vazias que retornam valores padrão.

Qualquer uma dessas funções lança `InvalidOperationException` quando a chamada ocorre fora da thread principal do Unity.

A limitação descrita na [Referência da API](index.md#world-linker-versus-prop-linker) vale para todas as tabelas. Nesta build do jogo, os scripts de avatar têm contexto de proprietário `None`, por isso qualquer chamada com máscara de proprietário lança `WasmAccessDeniedException` em um avatar, inclusive com a máscara `Any`. Nesses scripts, só funcionam as chamadas marcadas com `none`.

## Player [#player]

O tipo C# `CVR.Player` está disponível nos dois linkers.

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

Para mover o jogador local, use os métodos de [LocalPlayer.CharacterController](character-controller.md), como `TeleportTo` e `SetPosition`, pois as funções `SetOrigin*` da tabela lançam uma exceção.

## LocalPlayer [#localplayer]

O tipo C# `CVR.LocalPlayer` está disponível nos dois linkers. A classe aninhada `LocalPlayer.CharacterController` reúne as funções de movimento e física do jogador local e tem uma [página de referência própria](character-controller.md).

| Importação | API C# | Proprietário | Escopo | Observações |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | Identificador interno `Player` do jogador local |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Oculta a cabeça do avatar local nessa câmera. A câmera precisa fazer parte do seu conteúdo |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Ao adaptar um script antigo, atualize as chamadas a métodos como `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` e `IgnoreCollision`. Esses métodos deixaram de fazer parte de `LocalPlayer` e têm equivalentes em `LocalPlayer.CharacterController`.

## Avatar [#avatar]

O tipo C# `CVR.Avatar` está disponível nos dois linkers.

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

## AvatarPoint [#avatarpoint]

O tipo C# `CVR.AvatarPoint` está disponível nos dois linkers e é o retorno de `Player.GetViewPoint()` e `GetVoicePoint()`. Nenhuma das funções deste grupo chama `CheckAccess`.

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

A tabela a seguir apresenta as assinaturas declaradas no módulo do CCK.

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

`ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` e `AvatarHeadPoint`, em `Assembly-CSharp.dll`, criam os pontos de vista e de voz. Ao carregar o avatar, o jogo cria o transform de referência do ponto de vista como filho do osso da cabeça e usa, para o ponto de voz, o osso que a configuração de voz do avatar define como pai. O jogo coloca cada transform na posição do ponto correspondente e ajusta a rotação para que a direção frontal coincida com a do avatar em repouso. Assim, o ponto de vista acompanha a posição e a rotação do osso da cabeça, inclusive quando esse osso se inclina para cima ou para baixo. Como o ponto de vista é independente da câmera, use `Camera.main` quando a mira precisar coincidir com a retícula. Consulte [Câmeras do CVR](cvr-camera.md#the-players-view-cameramain).

Quando o avatar não é humanoide ou o ponto está marcado como oculto, todos os métodos de consulta recorrem a um ponto alternativo situado 1,6 m acima do objeto do jogador. A build atual do jogo nunca ativa o sinalizador que oculta o ponto. Como o ponto alternativo assume a rotação do objeto do jogador, o vetor frontal não tem inclinação vertical. Os transforms de referência e os do ponto alternativo são objetos do jogo com a tag `ABI_INTERNAL_OBJECT`. Os identificadores internos desses objetos têm escopo `ExternalContent`, que permite consultar os transforms e impede que o script os mova.

## Prop [#prop]

O tipo C# `CVR.Prop` está disponível nos dois linkers e funciona como wrapper de `CVRSpawnable`.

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

A máscara “Any (target)” também rejeita identificadores internos com escopo `None`, como o de um asset de prefab.

## Portal [#portal]

O tipo C# `CVR.Portal` está disponível nos dois linkers.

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

## Networking [#networking]

O tipo C# `WasmScripting.Networking` está disponível nos dois linkers, e nenhuma das funções deste grupo chama `CheckAccess`. O funcionamento e os limites das mensagens estão descritos em [Rede](../networking.md).

| Importação | API C# | Observações |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` ou `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | O host recebe `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. O próprio módulo cuida do loopback. O host nunca enfileira a mensagem para o cliente local |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Retorna verdadeiro se a fila passar de 262144 bytes com a nova mensagem ou se a mensagem, somada aos 15 bytes de cabeçalhos, ultrapassar sozinha o limite de 8128 bytes por lote |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Bytes usados na rajada atual divididos por 32768, sem limitar o resultado a um intervalo |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | A função está reservada para implementação futura e retorna o identificador interno bruto `0` nesta build do jogo. Assim, o módulo recebe um wrapper `Player` sem jogador correspondente, e `GetInstanceOwner() == LocalPlayer.PlayerObject` sempre dá falso. Use o padrão do menor ID de rede descrito em [Rede](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Milissegundos |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Retorna `0` nesta build do jogo |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Tempo Unix atual em milissegundos menos o tempo de início. Nesta build, o resultado é o próprio tempo Unix atual |

As mensagens recebidas passam pela função que o módulo exporta como `CVR_Networking_OnReceiveMessage` e chegam ao script por meio do delegate `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils [#wasmutils]

O tipo C# `WasmScripting.WasmUtils` está disponível nos dois linkers. As funções `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` e `WasmUtils_fn_CrashVM_1` são de uso interno do módulo WASM do CCK, sem chamadas diretas por scripts nem implementações vazias públicas em `CVR.CCK.Wasm`. No host, essas funções se distribuem entre `WasmScripting.UtilBindings` e `WasmScripting.WasmUtilsBindings`.

| Importação | API C# | Proprietário | Escopo | Observações |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Escopo do identificador interno segundo o host |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Contexto de proprietário desta máquina virtual |
| `WasmUtils_fn_IsDestroyed_1` | ambiente de execução | none | none | Retorna verdadeiro se o objeto ao qual o wrapper se refere já não existir. No editor, `ProxyExtensions.IsDestroyed()` faz a mesma verificação em C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | ambiente de execução | Any | Self (GameObject) | Adiciona um `WasmRuntimeBehaviour` e chama `LateInitialize` com o ID do componente |
| `WasmUtils_fn_CrashVM_1` | ambiente de execução | none | none | Marca a máquina virtual como encerrada por falha e lança uma exceção |

O próprio módulo atende à chamada de `WasmUtils.GetObjectContext()` e, por isso, dispensa uma importação do host.

## World [#world]

O tipo C# `CVR.World` está disponível no linker de mundos.

| Importação | API C# | Observações |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Lança `NotImplementedException` nesta build do jogo |
| `World_get_Name_1` | `Name` | Lança `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Lança `NotImplementedException` |

## WorldSettings [#worldsettings]

O tipo C# `CVR.WorldSettings` está disponível no linker de mundos e tem uma referência em [Configurações do mundo](world-settings.md).

| Importação | API C# | Proprietário | Escopo | Chama |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

O tipo C# `WasmScripting.WorldPermissions` está disponível no linker de mundos e usa o binding do host `WasmScripting.WorldPermissionsBindings` tanto no CCK quanto no jogo. Consulte [Permissões do mundo](../world-permissions.md).

| Importação | API C# | Proprietário | Escopo | Observações |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Lê o conjunto solicitado na memória do módulo e pode abrir a janela de solicitação de permissões |

O módulo recebe as permissões concedidas pela função que exporta como `CVR_WorldPermissions_OnWorldPermissionsChanged`, e os scripts podem consultar esse conjunto em `WorldPermissions.CurrentPermissions`.

## FileStorage [#filestorage]

O tipo C# `WasmScripting.FileStorage` está disponível no linker de mundos. Em cada chamada, a função verifica `(Any, Any)` e, em seguida, `FileStorageManager` lança uma exceção se o mundo não tiver `FileStorageApiAllowed`. Consulte [Armazenamento de arquivos](../file-storage.md).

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

## APIs fora do módulo CVR [#not-in-the-cvr-module]

Algumas APIs ligadas ao CVR ficam fora desse módulo. `CVR.CVRInput` dispensa funções do host porque lê uma estrutura que o host grava na memória do módulo, conforme descrito em [Entrada do CVR](cvr-input.md). O CCK fornece implementações vazias de `CVR.CVRCamera`, cujas funções do host estão ausentes nesta build. Consulte [Câmeras do CVR](cvr-camera.md). As funções `Debug.Log*`, `Object.Destroy`, `Object.Instantiate`, `GameObject.GetComponent*` e `AddComponent` usam bindings manuais do módulo de importação `UnityEngine`, implementados no namespace `WasmScripting.Bindings.Manual` em `Assembly-CSharp.dll`. Consulte [Bindings disponíveis](bindings-surface.mdx).

## Código-fonte [#source]

| Código | Função |
| --- | --- |
| Namespace `WasmScripting` em `Assembly-CSharp.dll` | Cópias dos bindings do host no CCK. |
| Implementações vazias do CCK nos namespaces `CVR` e `WasmScripting` (`Assembly-CSharp.dll`) | API C# usada na compilação dos scripts. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Cópias no jogo. |
| `BindingManager` | Define os grupos disponíveis em cada linker. |
| `WasmNetworkManager` | Fila e limites das mensagens de rede. |

## Tópicos relacionados [#related]

A [Referência da API](index.md) descreve quais funções ficam em cada linker e como o jogo verifica o acesso. Consulte também [LocalPlayer.CharacterController](character-controller.md) e [Permissões](../permissions.md).
