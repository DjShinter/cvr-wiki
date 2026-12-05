---
title: "DebugAPI"
description: "A variável global DebugAPI e o recurso RuntimeGizmos para desenhar linhas, setas, formas, colliders, malhas e texto no evento OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` desenha linhas, esferas e texto no jogo, entre outros elementos de depuração, para você ver o que seu script está fazendo. Chame os métodos de desenho apenas dentro de uma função `OnDrawRuntimeGizmos()`. Para ver os desenhos, habilite os gizmos experimentais e a categoria de gizmos Lua nas configurações do jogo.

## Quando os gizmos aparecem

Se o seu script define uma função global `OnDrawRuntimeGizmos()`, o componente registra um gizmo em tempo de execução enquanto estiver habilitado. O jogo chama essa função sempre que desenha os gizmos, o que só acontece se o jogador habilitar os gizmos experimentais e a categoria de gizmos Lua nas configurações. Como os jogadores podem deixar essas opções desativadas, evite usar gizmos em algo de que a jogabilidade dependa.

Chamar um método de desenho fora de `OnDrawRuntimeGizmos()` gera um erro.

## DebugAPI

| Propriedade | Descrição |
| --- | --- |
| `RuntimeGizmos` | Objeto que desenha os gizmos, descrito abaixo. |

## RuntimeGizmos

### Propriedades

| Nome | Descrição |
| --- | --- |
| `Color : Color` | Cor padrão quando a chamada de desenho omite a cor. |
| `Opacity : float` | Opacidade padrão quando a chamada de desenho omite a opacidade. |

### Métodos

Cada método também tem duas sobrecargas. Você pode passar `Color` ou `Color` e `opacity` como argumentos finais.

| Método | Descrição |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Uma linha. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Uma seta de `from` até `to`. |
| `DrawSphere(Vector3 position, float radius)` | Uma esfera. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Uma caixa. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Um cilindro. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Um cone. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Uma malha. |
| `DrawCollider(Collider collider)` | A forma de um collider. |
| `DrawColliders(Collider[] colliders)` | As formas de vários colliders. |
| `DrawText(Vector3 position, string text, float size)` | Um rótulo de texto. |

## Exemplo

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
