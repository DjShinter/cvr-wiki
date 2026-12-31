---
title: Convenções da API
description: "API WASM do ChilloutVR: métodos Get e Set nos tipos do CVR, propriedades nos tipos do Unity, namespaces a importar e listas que são cópias."
tags: [wasm, api, conventions]
sourceHash: "e685847facf2"
---

Os tipos do CVR na API WASM usam métodos `Get` e `Set`, enquanto os tipos do Unity mantêm as propriedades da API original. Esta página explica essas convenções, os namespaces a importar, alguns comportamentos que podem surpreender quem costuma programar no Unity e os nomes que mudaram nas versões recentes do CCK. A API ainda passa por alterações durante os testes fechados, então consulte esta página quando uma chamada que compilava deixar de compilar.

## Métodos nos tipos do CVR [#methods-on-cvr-types]

Nos tipos do CVR (`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` e os demais), quase todo acesso a dados do jogo é feito por método. Assim, fica explícito no código que cada chamada consulta o jogo. Leia o valor uma vez por quadro e armazene-o em uma variável local para evitar chamar o mesmo método de consulta repetidamente em um laço.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;   // UnityEngine also has an Avatar type

public partial class ApiShapes : WasmBehaviour
{
    void Start()
    {
        Player player = LocalPlayer.PlayerObject;
        string name    = player.GetUsername();
        short netId    = player.GetNetworkId();
        AvatarPoint view = player.GetViewPoint();
        Avatar avatar  = player.GetWornAvatar();
        Prop[] props   = player.GetSpawnedProps();

        Player wearer  = avatar.GetWearer();
        string avatarId = avatar.GetContentId();
        Transform root = avatar.GetRootTransform();

        foreach (Prop prop in props)
        {
            Player spawner = prop.GetSpawner();
            Debug.Log("[Api] " + prop.GetName() + " by " + spawner.GetNetworkId());
        }

        Debug.Log("[Api] " + name + " " + netId + " " + avatarId + " " + root.position + " " + view.GetPointPosition() + " " + wearer.GetNetworkId());
    }

    void OnPortalCreated(Portal created)
    {
        Player spawner = created.Spawner;         // still a property
        Vector3 where  = created.GetPosition();   // a method
        bool anchored  = created.IsAnchored();
        Debug.Log("[Api] portal by " + spawner.GetNetworkId() + " at " + where + " anchored " + anchored);
    }
}
```

O exemplo funciona em scripts de mundo e prop. Em um script de avatar, `GetUsername()` e `root.position` lançam exceções (veja [Scripts de avatar](permissions.md#avatar-scripts)).

Algumas propriedades ainda existem. As propriedades `LocalPlayer.PlayerObject` e `Networking.Ping` consultam o jogo a cada leitura. `Portal` ainda tem as propriedades `Spawner`, `RootObject` e `RootTransform`, além dos métodos `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()` e `IsAnchored()`. O tipo `World` tem o método `World.GetCurrentWorld()` e as propriedades `Name` e `ContentId`, mas na build atual do jogo os três falham em scripts de mundo. O jogo lança `NotImplementedException`, que chega ao script como `WasmRemoteException` com a mensagem `The method or operation is not implemented.`

## Propriedades nos tipos do Unity [#properties-on-unity-types]

Os tipos do Unity com binding mantêm as propriedades e os métodos, como `transform.position`, `rigidbody.mass`, `light.color` e `text.text` em um `TextMeshProUGUI`. Cada acesso ainda corresponde a uma chamada ao jogo, e os métodos de escrita só funcionam em objetos do mesmo conteúdo que o script (veja [Permissões](permissions.md#reading-and-changing)). Nem todos os membros do Unity têm binding. Consulte a [Referência de tipos](/wasm/api/types/) antes de usar um membro.

Tipos por valor como `Vector3`, `Quaternion`, `Color`, `Matrix4x4` e `Mathf` funcionam inteiramente dentro do módulo, de modo que os cálculos com esses tipos não exigem chamadas ao jogo.

## Namespaces a importar [#namespaces-to-import]

Inicie cada script com `using CVR;` e `using WasmScripting;` e use os tipos da API sem o prefixo do namespace. Alguns tipos, como `Networking` e `SendType`, estão em namespaces diferentes no editor do Unity e no módulo. Por isso, um nome totalmente qualificado que funciona em um deles não compila no outro.

| Tipo | Finalidade |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` e a mesma assinatura com um `Span<byte>`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` e o delegate `OnReceiveMessage`. Na build atual do jogo, `GetServerStartTime()` retorna 0, então `GetServerUptime()` retorna simplesmente o tempo Unix atual em milissegundos, e `GetInstanceOwner()` não retorna nenhum jogador real. Veja [Rede](networking.md). |
| `BufferWriter`, `BufferReader` | Empacotamento e desempacotamento de mensagens de rede. Veja [BufferReader e BufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Exclusivo de scripts de mundo, mediante autorização do jogador. Veja [Armazenamento de arquivos](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` e `CurrentPermissions`. Exclusivo de scripts de mundo. Veja [Permissões de mundo](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Exclusivo de scripts de mundo. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)` e `GetObjectContext()`, que retorna o tipo de conteúdo para o qual o módulo foi compilado, sem consultar o jogo. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | Movimento, gravidade, salto, teletransporte e velocidade do jogador local. Veja [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | Entrada do jogador local e substituição dos valores de entrada em mundos. Veja [CVR Input](api/cvr-input.md). |

`Avatar` existe tanto como `CVR.Avatar` quanto como `UnityEngine.Avatar`. Quando os dois namespaces são importados, o nome `Avatar` sem prefixo não compila (`CS0104`). Adicione `using Avatar = CVR.Avatar;`, como no exemplo acima.

## Cópias de listas e arrays [#lists-and-arrays-are-copies]

Um membro com binding que retorna uma lista ou um array, como `Dropdown.options`, `Mesh.vertices` ou `Renderer.materials`, entrega ao script uma nova cópia a cada chamada. Alterar essa cópia, como em `dropdown.options.Add(...)` ou `mesh.vertices[0] = ...`, não altera nada no jogo. Leia o valor em uma variável, modifique-o e atribua-o novamente à propriedade (`renderer.materials = mats;`) ou use o método do próprio tipo para fazer a alteração (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Os objetos dentro da lista funcionam de outra forma. Um elemento como `Dropdown.OptionData` contém uma referência ao objeto original, então é possível alterá-lo diretamente.

## Chamadas que compilam sem efeito [#calls-that-compile-but-do-nothing]

`Debug.DrawLine` e `Debug.DrawRay` compilam, mas não desenham nada. As chamadas exclusivas de mundos compilam em scripts de prop e avatar, nos quais retornam valores padrão (veja [Execução de scripts](architecture.md#what-only-world-scripts-can-call)). Alguns membros estão declarados no módulo WASM do CCK, mas não têm binding no jogo, como todos os membros de `CVR.CVRClone`. A página [APIs não expostas](api/not-exposed.md) lista esses casos.

## Mudanças de nomes na API [#names-that-have-moved]

`BufferReaderWriter` foi removido. Use `BufferWriter` para escrever e `BufferReader` para ler. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` e as demais chamadas de movimento foram transferidas para `LocalPlayer.CharacterController`. Dados de jogador que antes eram propriedades, como `player.Username`, agora são acessados por métodos como `player.GetUsername()`.

O nome de usuário não requer permissão. Apenas `GetUserId()` depende da permissão de mundo `AccessUserIdentity` e, sem ela, retorna um ID zerado.

Quando uma chamada que compilava falhar com um erro como `error CS1061: 'Player' does not contain a definition for 'Username'`, procure primeiro o método correspondente ao nome (`GetUsername()`). Depois, consulte a página do tipo na [Referência de tipos](/wasm/api/types/) ou cole o script no [Validador de scripts](validator.mdx), que lista os membros existentes e sugere o mais próximo.

## Tópicos relacionados [#related]

A [API do CVR](api/cvr-bindings.md) lista todas as chamadas do CVR e suas regras. [Criação de um script WASM](authoring.md) explica as regras para classes de scripts, e [Permissões](permissions.md) descreve por que uma chamada pode lançar uma exceção.
