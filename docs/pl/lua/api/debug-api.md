---
title: "DebugAPI"
description: "Globalny obiekt DebugAPI i rysowanie linii, strzałek, brył, colliderów, siatek i tekstu przez RuntimeGizmos w zdarzeniu OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` rysuje w grze linie, kule, tekst i inne elementy pomocne przy debugowaniu. Dzięki nim zobaczysz, co robi skrypt. Metody rysujące wywołuj tylko wewnątrz funkcji `OnDrawRuntimeGizmos()`. Żeby zobaczyć efekt, włącz w ustawieniach gry eksperymentalne gizma i kategorię gizmo Lua.

## Kiedy gra rysuje gizma

Jeśli w skrypcie zdefiniujesz globalną funkcję `OnDrawRuntimeGizmos()`, komponent rejestruje gizmo na czas, gdy jest włączony. Gra wywołuje tę funkcję przy każdym rysowaniu gizm, a rysuje je tylko wtedy, gdy gracz włączył eksperymentalne gizma i kategorię Lua. Gracze z wyłączonymi ustawieniami nie zobaczą twoich gizm, więc nie uzależniaj od nich rozgrywki.

Wywołanie metody rysującej poza `OnDrawRuntimeGizmos()` powoduje błąd.

## DebugAPI

| Właściwość | Opis |
| --- | --- |
| `RuntimeGizmos` | Opisany poniżej obiekt do rysowania gizm. |

## RuntimeGizmos

### Właściwości

| Nazwa | Opis |
| --- | --- |
| `Color : Color` | Domyślny kolor, gdy nie podasz go w wywołaniu. |
| `Opacity : float` | Domyślna nieprzezroczystość, gdy nie podasz jej w wywołaniu. |

### Metody

Każda metoda ma też dwa przeciążenia. Na końcu listy argumentów przyjmują samo `Color` albo `Color` i `opacity`.

| Metoda | Opis |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Linia. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Strzałka od `from` do `to`. |
| `DrawSphere(Vector3 position, float radius)` | Kula. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Prostopadłościan. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Walec. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Stożek. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Siatka. |
| `DrawCollider(Collider collider)` | Kształt jednego collidera. |
| `DrawColliders(Collider[] colliders)` | Kształty kilku colliderów. |
| `DrawText(Vector3 position, string text, float size)` | Etykieta tekstowa. |

## Przykład

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
