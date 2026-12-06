---
title: "DebugAPI"
description: "Globaali DebugAPI-muuttuja ja RuntimeGizmos-työkalu viivojen, nuolten, muotojen, törmäyttimien, meshien ja tekstin piirtämiseen OnDrawRuntimeGizmos-tapahtumassa."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` havainnollistaa skriptin toimintaa piirtämällä pelin aikana esimerkiksi viivoja, palloja ja tekstiä. Kutsu piirtometodeja vain `OnDrawRuntimeGizmos()`-funktiossa ja ota pelin kokeellisista asetuksista käyttöön sekä gizmot että Lua-gizmojen luokka, jotta piirretyt gizmot näkyvät pelissä.

## Gizmojen piirtäminen ja näkyvyys [#when-gizmos-are-drawn]

Jos skripti määrittelee globaalin `OnDrawRuntimeGizmos()`-funktion, käytössä oleva komponentti rekisteröi ajonaikaisen gizmon. Peli kutsuu funktiota jokaisella gizmojen piirtokerralla, mutta piirtää gizmot vain, jos pelaaja on ottanut asetuksista käyttöön sekä kokeelliset gizmot että Lua-gizmojen luokan. Älä rakenna pelimekaniikkaa gizmojen varaan, sillä ne eivät näy pelaajille, joilla nämä asetukset eivät ole käytössä.

Piirtokutsu aiheuttaa virheen, jos se tehdään `OnDrawRuntimeGizmos()`-funktion ulkopuolella.

## DebugAPI [#debugapi]

| Ominaisuus | Kuvaus |
| --- | --- |
| `RuntimeGizmos` | Gizmojen piirtotyökalu, jonka ominaisuudet ja metodit kuvataan alla. |

## RuntimeGizmos [#runtimegizmos]

### Ominaisuudet [#properties]

| Nimi | Kuvaus |
| --- | --- |
| `Color : Color` | Oletusväri, jota käytetään, jos piirtokutsussa ei anneta väriä. |
| `Opacity : float` | Oletuspeittävyys, jota käytetään, jos piirtokutsussa ei anneta peittävyyttä. |

### Metodit [#methods]

Kullakin metodilla on lisäksi kaksi ylikuormitusta. Toinen ottaa viimeiseksi argumentiksi `Color`-arvon, toinen kahdeksi viimeiseksi argumentiksi `Color`- ja `opacity`-arvot.

| Metodi | Kuvaus |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Piirtää viivan. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Piirtää nuolen pisteestä `from` pisteeseen `to`. |
| `DrawSphere(Vector3 position, float radius)` | Piirtää pallon. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Piirtää suorakulmaisen särmiön. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Piirtää lieriön. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Piirtää kartion. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Piirtää meshin. |
| `DrawCollider(Collider collider)` | Piirtää yhden törmäyttimen muodon. |
| `DrawColliders(Collider[] colliders)` | Piirtää usean törmäyttimen muodot. |
| `DrawText(Vector3 position, string text, float size)` | Piirtää tekstiselitteen. |

## Esimerkki [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
