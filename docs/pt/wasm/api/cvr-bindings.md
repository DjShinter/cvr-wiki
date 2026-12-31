---
title: API do CVR
description: "API WASM do ChilloutVR por tipo (Player, LocalPlayer, Avatar, Prop, Portal, Networking, World, FileStorage e outros), com assinaturas e contextos de uso."
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "3dac43cd83bc"
---

Os scripts usam estes tipos do ChilloutVR para localizar jogadores, props, avatares e portais, mover o jogador local, enviar mensagens pela rede e salvar arquivos. Para cada membro, a referência apresenta a assinatura em C#, o que ele retorna ou faz, os tipos de conteúdo em que funciona e os detalhes necessários para a chamada.

As tabelas descrevem o CCK 4.0.3-Preview.2-WASM (módulo WASM do CCK 0.0.86) em execução na build public-scripting de 2026-12-31 do jogo (build 27800895).

## Leitura das tabelas [#reading-the-tables]

A coluna Onde funciona indica em quais contextos a chamada tem efeito. «Todos» abrange scripts de mundos, props e avatares. «Mundo, prop» indica que o membro realiza uma verificação de acesso: funciona em mundos e props e lança uma exceção em scripts de avatares, pois na build atual do jogo esses scripts não têm proprietário e toda verificação exige um (consulte [Conteúdo próprio](index.md#your-own-content)). «Mundo» indica apenas scripts de mundos. Em um prop ou avatar, a chamada compila normalmente, mas não tem efeito e retorna um valor padrão.

Uma chamada atua no cliente local. O resultado só é enviado a outros jogadores quando a linha da tabela indica isso. Entretanto, os scripts de mundos são executados em todos os clientes da instância, e os de props, em todos os clientes que permitem sua execução. Assim, uma linha que altera o jogador local (reaparecimento, teletransporte, velocidade) afeta todos os jogadores cujos clientes a executam. Quando apenas um jogador deve ser afetado, faça uma verificação antes, por exemplo, `player == LocalPlayer.PlayerObject` em um evento de gatilho ou `WasmUtils.GetOwnerContext()` em um prop.

`Player`, `Prop`, `Avatar` e os demais objetos são referências a objetos do jogo. Duas referências ao mesmo jogador são iguais na comparação com `==`. Uma referência a algo que deixou de existir (um jogador que saiu ou um prop que foi excluído) é igual a `null`. Os erros chegam ao script como exceções que contêm a mensagem do jogo. Consulte [Quando uma chamada não funciona no contexto atual](index.md#when-a-call-does-not-work-where-you-are).

Inclua tanto `using CVR;` quanto `using WasmScripting;` no início dos scripts. `Networking` e `SendType` pertencem a `WasmScripting` quando o Unity compila o script e a `CVR` quando o CCK gera a build. Por isso, o nome totalmente qualificado falha em um dos ambientes.

## Player [#player]

`CVR.Player` representa um jogador na instância, seja ele local ou remoto.

| Membro | Retorno ou efeito | Onde funciona | Observações |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | Todos os jogadores da instância | todos | Os jogadores remotos vêm primeiro, e o local é o último elemento |
| `static Player[] GetRemotePlayers()` | Todos, exceto o jogador local | todos | |
| `string GetUserId()` | ID de usuário do jogador | mundo, prop | `00000000-0000-0000-0000-000000000000` a menos que o jogador tenha concedido `AccessUserIdentity` ao mundo atual, conforme descrito adiante |
| `string GetUsername()` | Nome de exibição do jogador | mundo, prop | Independe de permissão |
| `short GetNetworkId()` | ID de destino das mensagens pela rede | todos | Envie esse ID aos outros clientes para identificar o jogador, em vez de enviar o objeto `Player` |
| `GameObject GetGameObject()` | Objeto raiz do jogador | todos | De somente leitura, pois está fora do conteúdo do script |
| `AvatarPoint GetViewPoint()` | Ponto dos olhos do avatar | todos | Consulte [AvatarPoint](#avatarpoint) |
| `AvatarPoint GetVoicePoint()` | Ponto de origem da voz do jogador | todos | Cabeça, uma das mãos ou quadril, conforme o pai do ponto de voz definido no avatar |
| `float GetInitialHeight()` | Altura dos olhos do avatar no momento do envio, em metros | todos | 1,8 para um jogador remoto cujo avatar ainda não esteja carregado |
| `float GetCurrentHeight()` | Altura atual dos olhos acima dos pés do jogador, em metros | todos | Muda ao agachar, deitar de bruços e ajustar a escala do avatar |
| `Vector3 GetGravity()` | Gravidade que atua sobre o jogador | todos | Inclui as zonas de gravidade |
| `Avatar GetWornAvatar()` | Avatar do jogador | todos | `null` enquanto o avatar do jogador não estiver carregado no cliente local: durante o download ou processamento, enquanto aguarda quem o usa, quando filtros ou moderação pessoal o bloqueiam ou forçam o uso do Lookalike, após uma falha ou após ser descarregado por permanecer oculto devido à distância ou ao limite de avatares exibidos por 60 segundos (valor padrão). Nesse intervalo, aparece o Lookalike, a figura substituta ou, no caso de um avatar genérico, o modelo genérico de substituição. Para o jogador local, o retorno é `null` durante o carregamento do avatar, após falha ou bloqueio e durante a prévia do Lookalike. Antes da versão 2026.6.0, um avatar bloqueado ou com falha retornava o avatar substituto do jogo |
| `Prop[] GetSpawnedProps()` | Props colocados na cena pelo jogador local | todos | Retorna os props do jogador local independentemente do jogador usado na chamada. Um elemento é `null` enquanto o prop está carregando |
| `void SetOriginPosition(Vector3 targetPos)` | Nada | mundo, prop | Sem implementação na build atual do jogo: a chamada lança uma exceção, e o script recebe uma `WasmRemoteException` com a mensagem "The method or operation is not implemented." Use `LocalPlayer.CharacterController.SetPosition` |
| `void SetOriginRotation(Quaternion targetRot)` | Nada | mundo, prop | Sem implementação na build atual do jogo: a chamada lança uma exceção, e o script recebe uma `WasmRemoteException` com a mensagem "The method or operation is not implemented." Use `LocalPlayer.CharacterController.SetRotation` |

`GetUserId()` respeita a escolha do jogador para o mundo atual, inclusive em scripts de props. Dentro de `OnWorldPermissionsChanged`, logo após o jogador aceitar a solicitação, o método ainda retorna o ID vazio, pois o jogo só aplica a nova escolha depois de chamar os scripts. Leia o valor mais tarde, por exemplo, no próximo `Update`. Consulte [Permissões do mundo](../world-permissions.md).

## LocalPlayer [#localplayer]

`CVR.LocalPlayer` é uma classe estática que representa o jogador local. O movimento e a física ficam em `LocalPlayer.CharacterController`, que tem uma página própria: [LocalPlayer.CharacterController](character-controller.md).

| Membro | Retorno ou efeito | Onde funciona | Observações |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | Jogador local como um `Player` | todos | Compare com `==` para identificar o jogador local em eventos e listas |
| `static float GetPlaySpaceScale()` | Altura do avatar dividida pela altura real do jogador em VR ou por 1,6 m no modo desktop | todos | |
| `static Vector3 GetPlaySpaceOffset()` | Em VR, deslocamento do headset em relação ao centro da área de jogo ao longo do piso | todos | `Vector3.zero` no modo desktop |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | Oculta a cabeça do avatar local na imagem renderizada por `camera` | mundo, prop | A câmera precisa fazer parte do conteúdo do script. Passe `false` para voltar a mostrar a cabeça |
| `static void Respawn()` | Envia o jogador local a um dos pontos de entrada do mundo | mundo, prop | Respeita a regra e o raio de reaparecimento do mundo, levanta o jogador caso esteja sentado, mantém os menus abertos e dispara `OnPlayerRespawned` |

`Respawn()` e todos os métodos de escrita de `CharacterController` atuam sobre o jogador que executa a linha. Em um prop, isso significa cada jogador cujo cliente executa o script do prop (por padrão, quem colocou o prop na cena e seus amigos). Portanto, um prop que chama `LocalPlayer.Respawn()` em `Start` faz todos eles reaparecerem. Scripts antigos que chamam `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` ou `IgnoreCollision` precisam usar as versões de `LocalPlayer.CharacterController`.

## Avatar [#avatar]

`CVR.Avatar` representa um avatar carregado na instância. O Unity também tem uma classe `Avatar`. Em um script que inclui tanto `using CVR;` quanto `using UnityEngine;`, escreva `CVR.Avatar` para evitar que a build falhe com CS0104.

| Membro | Retorno ou efeito | Onde funciona | Observações |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | Todos os avatares carregados, inclusive o local | todos | |
| `static Avatar GetCurrentAvatar()` | Em um script de avatar, o avatar em que é executado | todos | `null` em scripts de mundos e props |
| `Player GetWearer()` | Jogador que usa o avatar | todos | `null` se ninguém o usa |
| `string GetName()` | Nome do avatar conforme publicado | todos | |
| `string GetContentId()` | ID de conteúdo do avatar | todos | |
| `GameObject GetRootObject()` | Objeto raiz do avatar | todos | De somente leitura |
| `Transform GetRootTransform()` | Transform raiz do avatar | todos | De somente leitura |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Faz todos os colliders do avatar ignorarem essas camadas | mundo, prop | Qualquer avatar, apenas no cliente local. Substitui as camadas excluídas de cada collider, inclusive os inativos |
| `LayerMask GetCollisionExcludeLayers()` | Última máscara definida por esta API | todos | `0` até que algo a defina. Não consulta os colliders |
| `void ResetCollisionExcludeLayers()` | Remove as camadas excluídas de todos os colliders do avatar | mundo, prop | Deixa a máscara vazia, sem restaurar a configuração original do avatar enviado |

## AvatarPoint [#avatarpoint]

`CVR.AvatarPoint` representa um ponto rastreado no avatar de um jogador. É possível obtê-lo com `Player.GetViewPoint()` ou `Player.GetVoicePoint()`. Nenhum desses membros realiza verificação de acesso, por isso todos funcionam em scripts de mundos, props e avatares.

| Membro | Retorno |
| --- | --- |
| `Transform GetPointTransform()` | Transform do ponto no avatar, ou `null` enquanto nenhum avatar estiver carregado (veja adiante) |
| `Vector3 GetPointPosition()` | Posição no espaço do mundo |
| `Vector3 GetLocalPointPosition()` | Posição em relação ao objeto ao qual o ponto está vinculado (osso da cabeça para o ponto de vista, osso pai para o ponto de voz, raiz do avatar para um avatar não humanoide) |
| `Vector3 GetRelativePointPosition()` | Posição no espaço do mundo menos a posição da raiz do avatar (ou do objeto do jogador enquanto nenhum avatar estiver carregado), sem aplicar rotação |
| `Quaternion GetPointRotation()` | Rotação no espaço do mundo |
| `Quaternion GetLocalPointRotation()` | Rotação em relação ao objeto ao qual o ponto está vinculado |
| `Quaternion GetRelativePointRotation()` | Rotação em relação à rotação da raiz do avatar (ou do objeto do jogador enquanto nenhum avatar estiver carregado) |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Eixos do ponto no espaço do mundo |

Ao carregar um avatar, o jogo coloca o ponto de vista no osso da cabeça, na posição de visão do avatar, e ajusta a rotação para coincidir com a direção frontal do avatar em repouso. O ponto de voz fica no osso definido como pai na configuração de voz do avatar, na posição de voz. Ambos se movem com os respectivos ossos, de modo que o ponto de vista acompanha a inclinação vertical do osso da cabeça. O ponto de vista é independente da câmera. Quando a mira precisar coincidir com a retícula no modo desktop, use `Camera.main` (consulte [Câmeras do CVR](cvr-camera.md#the-players-view-cameramain)).

Um avatar não humanoide não tem osso da cabeça. Nesse caso, o jogo vincula os dois pontos ao objeto raiz do avatar, nas respectivas posições de visão e de voz. `GetPointTransform()` ainda retorna um transform, mas o ponto só gira com a raiz do avatar. Por isso, o vetor frontal nunca se inclina para cima ou para baixo.

Enquanto o cliente local exibe um jogador remoto como [Lookalike](/avatars/lookalikes) ou como figura substituta (porque o avatar está carregando, foi ocultado pela distância, bloqueado ou apresentou falha), todos os métodos de consulta, exceto `GetPointTransform()`, leem o ponto de vista ou de voz da representação substituta, que acompanha a cabeça. Os valores locais passam a ser relativos à cabeça dessa representação. `GetPointTransform()` continua retornando o ponto do próprio avatar: o ponto do avatar oculto enquanto ele permanece carregado, e `null` quando nenhum avatar está carregado.

Quando o avatar de um jogador é identificado pela rede como genérico, os demais jogadores veem o modelo genérico de substituição do jogo no lugar do Lookalike humanoide ou da figura substituta, embora a figura substituta vermelha ainda apareça se o carregamento do avatar falhar. Esse modelo não tem ponto de vista nem de voz. Nesse caso, os métodos de consulta leem o ponto do avatar oculto enquanto ele está carregado e, caso contrário, um ponto a 1,6 m acima do objeto do jogador, com a rotação desse objeto. O mesmo ponto a 1,6 m é usado para um jogador remoto sem avatar carregado, Lookalike ou figura substituta.

Para o jogador local, a figura substituta usada durante o carregamento do avatar ou após falha ou bloqueio, assim como o Lookalike durante a prévia, é configurada como um avatar. Os pontos e `GetPointTransform()` acompanham essa representação. Os transforms dos pontos ficam fora do conteúdo do script e só permitem leitura.

## Prop [#prop]

`CVR.Prop` representa um prop colocado na cena da instância.

| Membro | Retorno ou efeito | Onde funciona | Observações |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | Todos os props da instância | todos | Um elemento é `null` quando o objeto do prop não está carregado no cliente local, por exemplo, durante o download ou depois que o jogador o ocultou |
| `static Prop GetCurrentProp()` | Em um script de prop, o prop em que é executado | todos | `null` em scripts de mundos e avatares |
| `Player GetSpawner()` | Jogador que colocou o prop na cena | todos | `null` quando esse jogador não está na instância |
| `string GetName()` | Nome do prop conforme publicado | todos | |
| `string GetContentId()` | ID de conteúdo do prop | todos | |
| `GameObject GetRootObject()` | Objeto raiz do prop | todos | De somente leitura, exceto se o prop fizer parte do conteúdo do script |
| `Transform GetRootTransform()` | Transform raiz do prop | todos | De somente leitura, exceto se o prop fizer parte do conteúdo do script |
| `void Destroy()` | Remove o prop | mundo, prop | Em um prop, apenas a cópia de quem o colocou na cena pode fazer a chamada. Todas as outras lançam uma exceção. Veja adiante |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Faz todos os colliders do prop ignorarem essas camadas | mundo, prop | Qualquer prop, apenas no cliente local. Substitui as camadas excluídas de cada collider |
| `LayerMask GetCollisionExcludeLayers()` | Última máscara definida por esta API | todos | `0` até que algo a defina |
| `void ResetCollisionExcludeLayers()` | Remove as camadas excluídas de todos os colliders do prop | mundo, prop | Deixa a máscara vazia |

O efeito de `Destroy()` depende de quem colocou o prop na cena. Se foi o jogador local, o prop é excluído para todos. Qualquer outro prop é apenas ocultado no cliente local, como ao selecionar Hide no menu. Props integrados ao mundo ou colocados na cena pelo próprio jogo não são afetados. Um script de mundo é executado em todos os clientes. Portanto, chamar `Destroy()` em todos eles exclui o prop, pois o cliente de quem o colocou na cena o remove para todos.

Este script de prop remove o próprio prop após um minuto. A ação ocorre apenas na cópia de quem colocou o prop na cena, a única autorizada a chamar `Destroy()`.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class TimedProp : WasmBehaviour
{
    public float lifetime = 60f;
    float timer;

    void Update()
    {
        // Every client runs this script. Only the spawner's copy may delete the prop.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        timer += Time.deltaTime;
        if (timer < lifetime) return;

        Prop prop = Prop.GetCurrentProp();
        if (prop != null) prop.Destroy();   // spawned by this player: removed for everyone
        enabled = false;
    }
}
```

## Portal [#portal]

`CVR.Portal` representa um portal na instância. O script recebe portais em `OnPortalCreated(Portal portal)` e `OnPortalDestroyed(Portal portal)`. Consulte [Eventos](../events.md).

| Membro | Retorno ou efeito | Onde funciona | Observações |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | Jogador que colocou o portal na cena | todos | `null` quando o portal deixa de existir ou o jogador sai da instância |
| `GameObject RootObject { get; }` | Objeto raiz do portal | todos | `null` quando o portal deixa de existir |
| `Transform RootTransform { get; }` | Transform raiz do portal | todos | `null` quando o portal deixa de existir |
| `Vector3 GetPosition()` | Posição do portal | todos | `Vector3.zero` quando o portal deixa de existir |
| `Quaternion GetRotation()` | Rotação do portal | todos | `Quaternion.identity` quando o portal deixa de existir |
| `void SetPosition(Vector3 position)` | Move o portal | mundo, prop | Qualquer portal, apenas no cliente local. A chamada é ignorada quando o portal deixa de existir |
| `void SetRotation(Quaternion rotation)` | Gira o portal | mundo, prop | Mesmas condições de `SetPosition` |
| `bool IsAnchored()` | Indica se o portal está vinculado a um objeto pai | todos | Normalmente verdadeiro apenas para portais colocados no mundo com o CCK |

Ao contrário dos outros tipos, um `Portal` nunca é igual a `null` na comparação após o fechamento do portal. Faça a verificação com `portal.RootObject == null`.

## Networking [#networking]

`Networking` envia bytes entre as cópias do script em diferentes clientes. A página [Rede](../networking.md) aborda entrega, limites e padrões de autoridade.

| Membro | Retorno ou efeito | Onde funciona | Observações |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Coloca uma mensagem na fila de envio para o mesmo conteúdo em outros clientes | todos | Com `playerIds` igual a `null` ou um array vazio, envia a todos os outros jogadores. Em uma lista, ignora o ID do jogador local e os IDs de jogadores ausentes. Se nenhum ID restar, não envia nada |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Mesmo efeito, enviando `writer.Span` | todos | Consulte [BufferReader e BufferWriter](buffer-reader-writer.md) |
| `static OnReceiveMessageEvent OnReceiveMessage` | Manipulador, `void (Player sender, Span<byte> message)` | todos | É um campo delegate comum. Adicione o manipulador com `+=`, pois `=` substitui os manipuladores adicionados pelos outros comportamentos. O span só é válido durante a chamada, por isso copie o que precisar conservar |
| `static bool WillMessageBeDropped(int messageSize)` | Indica se uma mensagem desse tamanho seria descartada no momento | todos | |
| `static float NetworkCloggedPercentage()` | Fração do limite para picos de envio em uso | todos | Valor fracionário de 0 a 1, sem conversão em porcentagem |
| `static int Ping { get; }` | Tempo de ida e volta até o servidor do jogo, em milissegundos | todos | |
| `static Player GetInstanceOwner()` | Nenhum jogador real | todos | Reservado para implementação futura nesta build: nunca é igual a nenhum jogador. Use o padrão do menor ID de rede descrito em [Rede](../networking.md) |
| `static long GetServerStartTime()` | `0` | todos | Reservado para implementação futura nesta build |
| `static long GetServerUptime()` | Tempo Unix atual em milissegundos | todos | Porque o tempo de início é `0` |

O jogo descarta sem erro mensagens acima de 8113 bytes ou que fariam a fila ultrapassar 262144 bytes, assim como tudo o que for enviado enquanto o cliente estiver desconectado. `SendType` tem os valores `Unreliable`, `UnreliableSequenced` e `Reliable`. Na build atual do jogo, `UnreliableSequenced` tem o mesmo comportamento de envio de `Unreliable`. Com `loopback: true`, o próprio `OnReceiveMessage` do cliente local também é executado imediatamente, com o jogador local como remetente, sem passar pela rede.

## WasmUtils [#wasmutils]

`WasmScripting.WasmUtils` fornece informações sobre o próprio script e sobre objetos. Nenhum de seus membros realiza verificação de acesso.

| Membro | Retorno | Observações |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`, `Prop` ou `Avatar`: tipo de conteúdo para o qual o script foi compilado | Definido durante a build, sem custo em tempo de execução |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | `Self` para o conteúdo do próprio script, `ExternalContent` para qualquer outro conteúdo, `None` para um asset de prefab | Faça essa verificação antes de alterar um objeto que o script não criou. Um objeto destruído conserva o valor anterior, por isso teste `== null` primeiro |
| `static CVRScriptOwnerContext GetOwnerContext()` | Prop: `Self` no cliente de quem o colocou na cena, `Other` nos demais clientes. Mundo: `Any`. Avatar: `None` nesta build | Um mundo recebe `Any` em vez de `Self`, apesar do comentário no CCK. Em código compartilhado entre mundos e props, teste `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` |

Os valores são `CVRScriptObjectContext.None` 0, `Avatar` 1, `Prop` 2, `World` 4; `CVRScriptScopeContext.None` 0, `Self` 1, `ExternalContent` 2, `Any` 3; e `CVRScriptOwnerContext.None` 0, `Self` 1, `Other` 2, `Any` 3.

`WasmScripting.ProxyExtensions` acrescenta `bool IsDestroyed(this object obj)`, que retorna verdadeiro quando o objeto deixa de existir. É a mesma verificação de `obj == null`. A adição de uma classe própria de `WasmBehaviour` com `GameObject.AddComponent<T>()` parece disponível, mas lança uma exceção na build atual do jogo (consulte [APIs não expostas](not-exposed.md#in-the-module-but-not-callable)). `CVR.CVRUtils.CrashVM()` funciona no jogo: interrompe todos os scripts do mundo ou da cópia do prop ou avatar no cliente local até que o conteúdo seja carregado novamente. Essa chamada só existe na API da build, por isso mantenha-a dentro de `#if CVR_SCRIPTING_ENVIRONMENT` para evitar falha na compilação do Unity (consulte [Limites](../limits.md#what-a-call-that-runs-over-does)).

## World [#world]

`CVR.World` foi concebido para descrever o mundo atual. Os três membros têm binding apenas para scripts de mundos e nenhum está implementado na build atual do jogo. A chamada lança uma exceção, e o script recebe uma `WasmRemoteException` com a mensagem "The method or operation is not implemented." Um `catch (NotImplementedException)` nunca captura essa exceção. Use `Exception`.

| Membro | Retorno previsto |
| --- | --- |
| `static World GetCurrentWorld()` | Mundo atual |
| `string Name { get; }` | Nome do mundo |
| `string ContentId { get; }` | ID de conteúdo do mundo |

## WorldSettings [#worldsettings]

`CVR.WorldSettings` oculta props ou outros jogadores para o jogador local. Ambos os membros funcionam apenas em scripts de mundos. Em props e avatares, não têm efeito. A página [Configurações do mundo](world-settings.md) descreve o que o jogador vê.

| Membro | Efeito |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | `false` remove os props do jogador local, oculta os dos demais e impede a colocação de props na cena pelo cliente local |
| `static void SetPlayerVisibility(bool visibility)` | `false` oculta todos os outros jogadores no cliente local |

## WorldPermissions [#worldpermissions]

`WasmScripting.WorldPermissions` solicita ao jogador acesso a IDs de usuário e ao armazenamento de arquivos. A solicitação só funciona em scripts de mundos. A página [Permissões do mundo](../world-permissions.md) mostra a janela de solicitação e onde as escolhas são salvas.

| Membro | Tipo e valor padrão | Significado |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | `Player.GetUserId()` retorna os IDs reais |
| `FileStorageApiAllowed` | `bool`, `false` | As chamadas de `FileStorage` funcionam |
| `FileStorageReadRawFiles` | `bool`, `false` | `FileStorage` pode ler arquivos que o jogador colocou na pasta de armazenamento do mundo. Na build atual do jogo, a permissão também é necessária para criar arquivos. Consulte [FileStorage](#filestorage) |
| `FileStorageStorageLimit` | `long`, `4194304` | Cota de armazenamento em bytes (4 MiB) |
| `HttpApiAllowed` | `bool`, `false` | Reservado: a build atual do jogo não tem API HTTP |
| `HttpAllowedDomains` | `string[]`, `null` | Reservado. Cada elemento precisa começar com `https://` para que `Request` não lance uma exceção |
| `static WorldPermissions CurrentPermissions { get; }` | | Permissões concedidas pelo jogador, atualizadas antes da execução de `OnWorldPermissionsChanged` |
| `static void Request(WorldPermissions permissions)` | | Mostra a janela de solicitação uma única vez por carregamento do mundo, no máximo, e apenas quando o pedido difere da escolha anterior do jogador |

A resposta do jogador chega em `void OnWorldPermissionsChanged(WorldPermissions permissions)`, que é executado em cada comportamento do mundo, inclusive os desativados. Quando o argumento é dispensável, `void OnWorldPermissionsChanged()` também funciona.

## FileStorage [#filestorage]

`WasmScripting.FileStorage` lê e grava arquivos que pertencem ao mundo atual no computador do jogador. Funciona apenas em scripts de mundos. Enquanto o jogador não conceder acesso ao armazenamento de arquivos, todas as chamadas, exceto `GetTotalCapacity()`, lançam uma exceção com a mensagem `File Storage API is currently not permitted.` A página [Armazenamento de arquivos](../file-storage.md) aborda nomes, cotas e erros.

| Membro | Retorno ou efeito |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | Arquivo completo. Lança uma exceção se o arquivo não existir, por isso verifique `FileExists` primeiro |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length` bytes a partir de `offset`, ou um arquivo vazio se o intervalo ultrapassar o fim do arquivo |
| `static void WriteFile(string fileName, Span<byte> bytes)` | Substitui o arquivo por `bytes` ou cria o arquivo (veja adiante) |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | Previsto para gravar `bytes` na posição `offset` de um arquivo existente. Na build atual do jogo, `offset` 0 sobrescreve o início do arquivo e conserva o restante. Qualquer `offset` maior que 0 acrescenta `bytes` ao fim do arquivo inteiro. Lança uma exceção se ainda não houver arquivo com esse nome. Para alterar bytes no meio do arquivo, leia o arquivo, altere os bytes e grave-o por inteiro com `WriteFile(string, Span<byte>)` (consulte [Armazenamento de arquivos](../file-storage.md#differences-in-the-current-game-build)) |
| `static void DeleteFile(string fileName)` | Exclui o arquivo |
| `static void RenameFile(string oldFileName, string newFileName)` | Renomeia o arquivo. Não faz nada se o arquivo original não existir e lança uma exceção se o novo nome já existir |
| `static bool FileExists(string fileName)` | Indica se o arquivo existe |
| `static string[] GetFiles()` | Nomes dos arquivos do mundo |
| `static int GetFileSize(string fileName)` | Tamanho do arquivo no disco. Nos arquivos gravados pelo mundo, inclui um pequeno cabeçalho. Portanto, é maior que o tamanho dos dados |
| `static long GetTotalSize()` | Quantidade de bytes que os arquivos do mundo ocupam no disco |
| `static long GetTotalCapacity()` | Cota concedida pelo jogador, em bytes |

Na build atual do jogo, a busca por um nome que ainda não corresponde a nenhum arquivo só é bem-sucedida quando o jogador também concedeu `FileStorageReadRawFiles`. Sem essa permissão, `WriteFile` com um novo nome, `RenameFile` para um novo nome e `ReadFile`, `GetFileSize` ou `DeleteFile` com um nome inexistente lançam `ArgumentNullException`. Por isso, solicite `FileStorageReadRawFiles` junto com `FileStorageApiAllowed` e verifique `FileExists` antes da leitura. A página [Armazenamento de arquivos](../file-storage.md) descreve todas as diferenças.

`CVRFile` tem `int Length` e `Bytes`. `Bytes` é um `Span<byte>` na build e um `byte[]` no Unity. Use-o como span (`new BufferReader(file.Bytes)`, `file.Bytes.Length`) para que o código compile nos dois ambientes.

## CVRInput e demais APIs [#cvrinput-and-the-rest]

`CVR.CVRInput` lê os comandos de movimento, direção do olhar e botões do jogador local e permite que um script de mundo os substitua. O tipo tem uma página própria, [Entrada do CVR](cvr-input.md). `CVR.CVRClone` e `CVR.CVRCamera` aparecem em algumas versões da API, mas não podem ser usados nesta build. Consulte [APIs não expostas](not-exposed.md#in-the-module-but-not-callable) e [Câmeras do CVR](cvr-camera.md).

## Tópicos relacionados [#related]

A [Referência da API](index.md) explica a regra de conteúdo próprio e o que acontece quando uma chamada falha. A [Referência de tipos](/wasm/api/types/) tem uma página por tipo com selos de disponibilidade, e [Permissões](../permissions.md) detalha as verificações de acesso.
