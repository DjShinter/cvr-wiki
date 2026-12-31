---
title: "DebugAPI"
description: "Globaali DebugAPI-muuttuja ja sen RuntimeGizmos-piirtotyökalu viivojen, nuolten, muotojen, törmäyttimien, meshien ja tekstin piirtämiseen OnDrawRuntimeGizmos-tapahtumassa."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

`DebugAPI.RuntimeGizmos` piirtää pelin aikana virheenkorjauksessa käytettäviä muotoja, kuten viivoja, palloja ja tekstiä. Niiden avulla voi havainnollistaa skriptin toimintaa, esimerkiksi sädetestin suuntaa, laukaisualueen kokoa tai skriptin valitsemaa kohdetta. Kutsu piirtometodeja vain `OnDrawRuntimeGizmos()`-funktiossa ja ota kokeelliset gizmot käyttöön pelin asetuksissa, jotta ne näkyvät.

## Gizmojen piirtäminen ja näkyvyys [#when-gizmos-are-drawn]

Määritä globaali `OnDrawRuntimeGizmos()`-funktio skriptin ylimmällä tasolla. Kun komponentti on käytössä, peli kutsuu funktiota jokaisella gizmojen piirtokerralla. Sen suoritusaika on muiden tapahtumien tapaan rajattu yhteen sekuntiin. Peli piirtää gizmot vain pelaajalle, joka on ottanut kokeelliset gizmot käyttöön asetuksissa (oletusarvoisesti pois käytöstä) ja jättänyt Lua-gizmojen luokan käyttöön (oletusarvoisesti käytössä). Muut pelaajat eivät näe niitä lainkaan, joten älä rakenna pelimekaniikkaa gizmojen varaan.

Piirtometodin kutsuminen muualla, esimerkiksi funktiossa `Update`, aiheuttaa virheen `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` ja pysäyttää skriptin.

## DebugAPI [#debugapi]

| Ominaisuus | Kuvaus |
| --- | --- |
| `RuntimeGizmos` | Alla kuvattu gizmojen piirtotyökalu. |

## RuntimeGizmos [#runtimegizmos]

### Ominaisuudet [#properties]

| Nimi | Kuvaus |
| --- | --- |
| `Color : Color` | Oletusväri, jota käytetään, jos piirtokutsussa ei anneta väriä. |
| `Opacity : float` | Oletuspeittävyys, jota käytetään, jos piirtokutsussa ei anneta peittävyyttä. |

### Metodit [#methods]

Jokaisella metodilla on lisäksi kaksi ylikuormitusta, joissa viimeisinä argumentteina annetaan joko pelkkä `Color` tai `Color` ja `opacity`.

| Metodi | Kuvaus |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Viiva. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Nuoli pisteestä `from` pisteeseen `to`. |
| `DrawSphere(Vector3 position, float radius)` | Pallo. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Suorakulmainen särmiö. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Lieriö. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Kartio. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Mesh. |
| `DrawCollider(Collider collider)` | Yhden törmäyttimen muoto. |
| `DrawColliders(Collider[] colliders)` | Usean törmäyttimen muodot. |
| `DrawText(Vector3 position, string text, float size)` | Tekstiselite. |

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
