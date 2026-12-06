---
title: "DebugAPI"
description: "Globalny obiekt DebugAPI udostępnia RuntimeGizmos do rysowania linii, strzałek, brył, koliderów, siatek i tekstu podczas obsługi zdarzenia OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` rysuje podczas działania gry między innymi linie, kule i tekst, dzięki czemu można obserwować działanie skryptu podczas debugowania. Wywołuj metody rysujące wyłącznie wewnątrz funkcji `OnDrawRuntimeGizmos()`. Aby zobaczyć wynik, włącz w ustawieniach gry zarówno eksperymentalne gizma, jak i kategorię Lua.

## Warunki rysowania gizm [#when-gizmos-are-drawn]

Jeśli skrypt definiuje globalną funkcję `OnDrawRuntimeGizmos()`, komponent rejestruje gizmo na czas, w którym pozostaje włączony. Gra wywołuje tę funkcję za każdym razem, gdy rysuje gizma, czyli tylko u graczy, którzy włączyli eksperymentalne gizma i kategorię Lua. Rozgrywka powinna więc działać niezależnie od gizm, ponieważ przy wyłączonych ustawieniach gracze ich nie widzą.

Każda próba wywołania metody rysującej poza `OnDrawRuntimeGizmos()` kończy się błędem.

## DebugAPI [#debugapi]

| Właściwość | Opis |
| --- | --- |
| `RuntimeGizmos` | Obiekt do rysowania gizm, opisany w następnej sekcji. |

## RuntimeGizmos [#runtimegizmos]

### Właściwości [#properties]

| Nazwa | Opis |
| --- | --- |
| `Color : Color` | Kolor używany, gdy wywołanie nie podaje koloru. |
| `Opacity : float` | Nieprzezroczystość używana, gdy wywołanie jej nie podaje. |

### Metody [#methods]

Każda metoda ma także dwa przeciążenia, które na końcu listy argumentów przyjmują samo `Color` albo parę `Color` i `opacity`.

| Metoda | Opis |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Linia. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Strzałka od `from` do `to`. |
| `DrawSphere(Vector3 position, float radius)` | Kula. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Prostopadłościan. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Walec. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Stożek. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Siatka. |
| `DrawCollider(Collider collider)` | Kształt pojedynczego kolidera. |
| `DrawColliders(Collider[] colliders)` | Kształty wielu koliderów. |
| `DrawText(Vector3 position, string text, float size)` | Etykieta tekstowa. |

## Przykład [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
