---
title: "DebugAPI"
description: "Globalny obiekt DebugAPI i mechanizm RuntimeGizmos do rysowania linii, strzałek, kształtów, koliderów, siatek i tekstu podczas obsługi zdarzenia OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

`DebugAPI.RuntimeGizmos` rysuje podczas działania gry elementy do debugowania, takie jak linie, kule i tekst. Dzięki nim można obserwować działanie skryptu, na przykład sprawdzić przebieg rzutowanego promienia, rozmiar kolidera w trybie Is Trigger lub wybrany cel. Wywołuj metody rysujące wyłącznie wewnątrz funkcji `OnDrawRuntimeGizmos()` i włącz eksperymentalne gizma w ustawieniach gry, aby zobaczyć wynik.

## Warunki rysowania gizm [#when-gizmos-are-drawn]

Zdefiniuj globalną funkcję `OnDrawRuntimeGizmos()` na najwyższym poziomie skryptu. Dopóki komponent jest włączony, gra wywołuje tę funkcję za każdym razem, gdy rysuje gizma. Tak jak w przypadku każdego zdarzenia, obowiązuje limit jednej sekundy. Gra rysuje gizma tylko u gracza, który włączył eksperymentalne gizma w ustawieniach (domyślnie wyłączone) i nie wyłączył kategorii gizm Lua (domyślnie włączonej). Pozostali gracze w ogóle ich nie widzą, dlatego rozgrywka powinna działać niezależnie od gizm.

Wywołanie metody rysującej w dowolnym innym miejscu, na przykład w `Update`, zgłasza błąd `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` i zatrzymuje skrypt.

## DebugAPI [#debugapi]

| Właściwość | Opis |
| --- | --- |
| `RuntimeGizmos` | Obiekt służący do rysowania gizm, opisany poniżej. |

## RuntimeGizmos [#runtimegizmos]

### Właściwości [#properties]

| Nazwa | Opis |
| --- | --- |
| `Color : Color` | Domyślny kolor dla wywołań metod rysujących bez podanego koloru. |
| `Opacity : float` | Domyślna nieprzezroczystość dla wywołań metod rysujących bez podanej nieprzezroczystości. |

### Metody [#methods]

Każda metoda ma również dwa przeciążenia, które jako ostatnie argumenty przyjmują `Color` lub parę `Color` i `opacity`.

| Metoda | Opis |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Linia. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Strzałka od `from` do `to`. |
| `DrawSphere(Vector3 position, float radius)` | Kula. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Prostopadłościan. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Walec. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Stożek. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Siatka. |
| `DrawCollider(Collider collider)` | Kształt jednego kolidera. |
| `DrawColliders(Collider[] colliders)` | Kształty kilku koliderów. |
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
