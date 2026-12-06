---
title: "DebugAPI"
description: "A variável global DebugAPI oferece RuntimeGizmos para desenhar linhas, setas, formas, colliders, malhas e texto durante o evento OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` desenha linhas, esferas, texto e outros elementos de depuração que ajudam a inspecionar o comportamento de um script no jogo. Chame os métodos de desenho apenas dentro de uma função `OnDrawRuntimeGizmos()` e, para ver o resultado, habilite os gizmos experimentais e a categoria de gizmos Lua nas configurações do jogo.

## Exibição dos gizmos em tempo de execução [#when-gizmos-are-drawn]

Se o script definir uma função global `OnDrawRuntimeGizmos()`, o componente mantém um gizmo em tempo de execução registrado enquanto estiver habilitado. O jogo chama a função a cada vez que desenha os gizmos, o que só ocorre se o jogador tiver ativado os gizmos experimentais e a categoria de gizmos Lua nas configurações. Como quem deixa essas opções desativadas não vê os gizmos, mantenha a jogabilidade independente deles.

Qualquer chamada a um método de desenho fora de `OnDrawRuntimeGizmos()` resulta em erro.

## DebugAPI [#debugapi]

| Propriedade | Descrição |
| --- | --- |
| `RuntimeGizmos` | Objeto que desenha os gizmos, descrito abaixo. |

## RuntimeGizmos [#runtimegizmos]

### Propriedades [#properties]

| Nome | Descrição |
| --- | --- |
| `Color : Color` | Cor padrão quando a chamada de desenho omite a cor. |
| `Opacity : float` | Opacidade padrão quando a chamada de desenho omite a opacidade. |

### Métodos [#methods]

Cada método oferece ainda duas sobrecargas, uma com `Color` como argumento final e outra com `Color` e `opacity` como os dois últimos argumentos.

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

## Exemplo [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
