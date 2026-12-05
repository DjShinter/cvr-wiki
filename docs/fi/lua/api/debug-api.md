---
title: "DebugAPI"
description: "Globaali DebugAPI-muuttuja ja RuntimeGizmos-piirtotyökalu, jolla piirrät viivoja, nuolia, muotoja, törmäyttimiä, verkkoja ja tekstiä OnDrawRuntimeGizmos-tapahtumassa."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` piirtää pelissä esimerkiksi viivoja, palloja ja tekstiä, kun haluat nähdä, mitä skripti tekee. Kutsu piirtometodeja vain `OnDrawRuntimeGizmos()`-funktion sisällä. Saat gizmot näkyviin ottamalla pelin kokeellisista asetuksista käyttöön sekä gizmot että Lua-gizmojen luokan.

## Milloin gizmot piirretään

Jos määrität skriptissäsi globaalin `OnDrawRuntimeGizmos()`-funktion, komponentti rekisteröi ajonaikaisen gizmon ollessaan käytössä. Peli kutsuu funktiota joka kerta, kun se piirtää gizmot. Piirto tapahtuu vain, jos pelaaja on ottanut asetuksissa käyttöön kokeelliset gizmot ja Lua-gizmojen luokan. Pelaajat, joilla nämä asetukset ovat pois käytöstä, eivät näe gizmojasi, joten älä rakenna pelimekaniikkaa niiden varaan.

Piirtometodin kutsuminen `OnDrawRuntimeGizmos()`-funktion ulkopuolella aiheuttaa virheen.

## DebugAPI

| Ominaisuus | Kuvaus |
| --- | --- |
| `RuntimeGizmos` | Alla kuvattu gizmojen piirtotyökalu. |

## RuntimeGizmos

### Ominaisuudet

| Nimi | Kuvaus |
| --- | --- |
| `Color : Color` | Oletusväri, jos et anna väriä piirtokutsussa. |
| `Opacity : float` | Oletuspeittävyys, jos et anna peittävyyttä piirtokutsussa. |

### Metodit

Kullakin metodilla on myös kaksi ylikuormitusta. Voit antaa viimeiseksi argumentiksi `Color`-arvon tai kahdeksi viimeiseksi argumentiksi `Color`- ja `opacity`-arvot.

| Metodi | Kuvaus |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Viiva. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Nuoli pisteestä `from` pisteeseen `to`. |
| `DrawSphere(Vector3 position, float radius)` | Pallo. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Suorakulmainen särmiö. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Lieriö. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Kartio. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Verkko. |
| `DrawCollider(Collider collider)` | Yhden törmäyttimen muoto. |
| `DrawColliders(Collider[] colliders)` | Usean törmäyttimen muodot. |
| `DrawText(Vector3 position, string text, float size)` | Tekstiselite. |

## Esimerkki

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
