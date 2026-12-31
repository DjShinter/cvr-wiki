---
title: "DebugAPI"
description: "A variável global DebugAPI e seu recurso de desenho RuntimeGizmos: linhas, setas, formas, colliders, malhas e texto desenhados durante o evento OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

`DebugAPI.RuntimeGizmos` desenha formas de depuração, como linhas, esferas e texto, durante a execução do jogo. Com elas, é possível visualizar o comportamento do script, como a trajetória de um raycast, o tamanho de um gatilho ou o alvo selecionado. Chame os métodos de desenho apenas dentro de uma função `OnDrawRuntimeGizmos()` e ative os gizmos experimentais nas configurações do jogo para visualizá-los.

## Exibição dos gizmos [#when-gizmos-are-drawn]

Defina uma função global `OnDrawRuntimeGizmos()` no nível superior do script. Enquanto o componente estiver habilitado, o jogo chama a função sempre que desenha os gizmos e, como em qualquer evento, há um limite de 1 segundo. O jogo só desenha os gizmos para jogadores que tenham ativado os gizmos experimentais nas configurações (desativados por padrão) e mantido a categoria de gizmos Lua ativada (ativada por padrão). Os demais jogadores não os veem, por isso mantenha a jogabilidade independente dos gizmos.

Uma chamada a um método de desenho em qualquer outro ponto do script, por exemplo em `Update`, gera o erro `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` e interrompe o script.

## DebugAPI [#debugapi]

| Propriedade | Descrição |
| --- | --- |
| `RuntimeGizmos` | Objeto responsável por desenhar os gizmos, descrito a seguir. |

## RuntimeGizmos [#runtimegizmos]

### Propriedades [#properties]

| Nome | Descrição |
| --- | --- |
| `Color : Color` | Cor padrão das chamadas de desenho que omitem a cor. |
| `Opacity : float` | Opacidade padrão das chamadas de desenho que omitem a opacidade. |

### Métodos [#methods]

Cada método tem duas sobrecargas adicionais que recebem `Color` como último argumento ou `Color` e `opacity` como os dois últimos argumentos.

| Método | Descrição |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Linha. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Seta de `from` até `to`. |
| `DrawSphere(Vector3 position, float radius)` | Esfera. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Caixa. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Cilindro. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Cone. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Malha. |
| `DrawCollider(Collider collider)` | Forma de um collider. |
| `DrawColliders(Collider[] colliders)` | Formas de vários colliders. |
| `DrawText(Vector3 position, string text, float size)` | Rótulo de texto. |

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
