---
title: Serialization
description: "Mga value sa Inspector na umaabot sa field ng WASM script sa ChilloutVR: suportadong type, object at asset reference, UnityEvent field at hindi nase-save."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "5145a39ff112"
---

Nase-save sa pag-build ang mga value ng script na itinakda sa Inspector ng Unity. Inilalagay muli ng laro ang mga value sa mga field kapag nilo-load ang content, bago ang `Awake`. Ito lamang ang ginagawa ng serialization, ang paglipat ng mga value mula sa editor papunta sa laro. Hindi nase-save ang anumang pagbabagong ginagawa ng script habang tumatakbo, at sa bawat pag-load ay nagsisimula muli sa mga value sa Inspector. Para mapanatili ang data sa pagitan ng mga pagbisita, kailangang isulat ito ng script ng world gamit ang [Storage ng file](file-storage.md).

## Mga field na kasama sa serialization [#which-fields-are-included]

| Field | Kasama |
| --- | --- |
| `public` na instance field na may suportadong type | Oo, maliban kung mayroon itong `[NonWasmSerialized]` o `[System.NonSerialized]`. |
| `private`, `protected` o `internal` na field na may `[SerializeField]` | Oo, at ipinapakita ito ng Unity sa Inspector. |
| `private` na field na may `[WasmSerialized]` | Oo, pero hindi ito ipinapakita o sine-save ng Unity, kaya ang value lamang ng field sa editor sa oras ng pag-build ang naipapasa. |
| Mga `static` at `const` field | Hindi. |
| Mga property, kabilang ang mga auto-property | Hindi. |
| `public readonly` na field | Mabibigo ang build at lalabas ang `CS0192`. Idagdag ang `[NonWasmSerialized]` o alisin ang `readonly`. |

Para sa private field na kailangang ma-edit sa Inspector, gamitin ang `[SerializeField]`, gaya sa Unity. Kapaki-pakinabang lamang ang `[WasmSerialized]` para sa value na kinukuwenta sa editor, halimbawa sa `OnBeforeSerialize`.

May value pa rin sa laro ang field na hindi kasama sa serialization. Nakukuha nito ang anumang value na ibinibigay ng field initializer o constructor, dahil ginagawa ng laro ang script gamit ang `new` bago ilapat ang mga na-save na value.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using WasmScripting;

[Serializable]
public partial class Checkpoint
{
    public string name;
    public Transform marker;
    public float bonusSeconds;
}

public partial class FieldsDemo : WasmBehaviour
{
    [Header("Race")]
    [Range(1, 10)] public int laps = 3;
    [Tooltip("Seconds before the race starts")]
    public float countdown = 5f;
    public Checkpoint[] checkpoints;
    public List<Color> teamColors;
    public AnimationCurve speedCurve;

    [SerializeField] private Transform startLine;
    [NonWasmSerialized] public float elapsed;
    private int currentLap = 1;

    void Start()
    {
        Debug.Log("[Race] lap " + currentLap + ", " + checkpoints.Length + " checkpoints, start at " + startLine.position);
    }
}
```

## Mga suportadong type [#supported-types]

| Kategorya | Mga type |
| --- | --- |
| Mga value sa C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string`, at anumang `enum` |
| Mga value sa Unity | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Mga object ng Unity | `GameObject`, anumang component kabilang ang iba pang sariling script, at mga asset gaya ng `Material`, `Mesh`, `Texture2D` o `AudioClip` |
| Mga curve | `AnimationCurve`, `Gradient` |
| Mga event | Nako-compile ang `UnityEvent` at nananatili sa Inspector ang mga listener nito, pero hindi kailanman tumatakbo ang mga ito sa kasalukuyang CCK (tingnan ang [Mga field ng UnityEvent](#unityevent-fields)) |
| Mga sariling type | Mga class at struct na may `[Serializable]` at `partial` (tingnan sa ibaba) |
| Mga collection | `T[]` at `List<T>` ng anumang type sa itaas |

Hindi suportado ang mga sumusunod, at nilalaktawan ang mga field na may ganitong mga type nang walang warning. Kabilang dito ang `decimal`, `Dictionary` at iba pang collection type, mga array o list na naglalaman ng mga array o list (`int[][]`, `List<int[]>`), mga sariling generic class, at mga field na interface ang type. Hindi talaga nako-compile ang `UnityEvent<T>`.

## Mga sariling class at struct [#your-own-classes-and-structs]

Lagyan ang class o struct ng `[System.Serializable]` at `partial`. Kailangan ng Unity ang `[Serializable]` para ipakita ang type sa Inspector, at ginagawa ng build sa kabilang `partial` na bahagi ang code na magse-save nito. Gumagana rin sa build ang `[WasmSerialized]` sa isang class, pero hindi na ipinapakita o sine-save ng Unity ang field, at hindi maaaring ilagay ang attribute na ito sa struct.

Kailangang kasama rin sa serialization ang bawat instance field ng type ayon sa mga tuntunin sa itaas. Dapat public ang field at suportado ang type nito, o mayroon itong `[SerializeField]`. Sapat na ang isang private helper field, isang field na may `[NonSerialized]` o `[NonWasmSerialized]`, o isang auto-property para hindi na masuportahan ang buong type, at lalaktawan nang walang warning ang bawat field na may ganoong type. Ilagay na lang ang helper state sa script mismo o sa pangalawang type na hindi sine-serialize. Walang problema sa mga method, `static` field at `const` field.

## Mga reference sa object at asset [#references-to-objects-and-assets]

Naglalaman ang reference field ng handle sa object sa laro (tingnan ang [Pagpapatakbo ng mga script](architecture.md#object-references-are-handles)). Depende sa tinutukoy ng reference kung ano ang maaaring gawin dito.

| Tinutukoy ng field | Sa laro |
| --- | --- |
| Object o component sa loob ng sariling content | Reference sa aktuwal na object na maaaring basahin at baguhin. |
| Isa pang sariling script | Ang mismong script object na iyon, kasama ang mga field at method nito. |
| Asset gaya ng material, mesh, texture o audio clip | Reference na maaaring basahin at baguhin. |
| Prefab asset mula sa project | Hindi magagamit. Nabibigo ang lahat ng tawag dito na may pagsusuri ng access, kabilang ang `Instantiate`. Gumamit na lang ng reference sa kopya sa scene o prop. |
| Sariling ScriptableObject | Hindi suportado. Walang kopya ng class o data ng asset sa module, kaya ilagay na lang sa script ang data na kailangang pagsaluhan. |

Dumarating ang mga field na `AnimationCurve` at `Gradient` bilang mga reference sa aktuwal na kopya sa laro, kaya tawag sa laro ang `speedCurve.Evaluate(t)`. I-cache ang mga resulta kung madalas na kinukuwenta ang mga ito.

## Mga field ng UnityEvent [#unityevent-fields]

Nako-compile ang field na `public UnityEvent` at ipinapakita ang karaniwang listahan ng mga event sa Inspector, pero sa kasalukuyang CCK, hindi ikinakabit ng build ang mga listener na idinagdag doon. Walang ginagawa ang pagtawag sa `Invoke()` sa field anuman ang mga listener nito, at walang ibinibigay na warning ang build o ang laro. Direktang tawagin mula sa script ang mga kailangang method, halimbawa gamit ang field na tumutukoy sa ibang script.

Gumagana naman ang kabaligtaran, ang pagtawag ng UI button o CVR Interactable sa script, pati ang pagpasa ng mga argument. Tinatalakay ito sa [Pag-redirect ng mga UnityEvent](unity-events-rewiring.md).

## Pagpapatakbo ng code bago at pagkatapos ng serialization [#running-code-around-serialization]

May dalawang event na maaaring gamitin. Tumatakbo ang `OnBeforeSerialize` sa Unity Editor habang nagbi-build, bago basahin ang mga value, kaya maaaring magkalkula ng data na maisasama sa build. Tumatakbo ang `OnAfterDeserialize` sa laro agad pagkatapos mailapat ang mga value at bago ang `Awake`. Kapag nagkaroon ng exception sa `OnAfterDeserialize`, hihinto ang buong module, kaya panatilihing simple ito.

```csharp
using UnityEngine;
using WasmScripting;

public partial class BuildTimeTable : WasmBehaviour
{
    public float[] sineTable;

    // Runs in the Unity editor when you build, before the values are saved.
    void OnBeforeSerialize()
    {
        sineTable = new float[64];
        for (int i = 0; i < sineTable.Length; i++)
            sineTable[i] = Mathf.Sin(i / 64f * Mathf.PI * 2f);
    }

    // Runs in the game right after the saved values are applied, before Awake.
    void OnAfterDeserialize()
    {
        Debug.Log("[Table] loaded " + sineTable.Length + " entries");
    }
}
```

## Mga attribute sa Inspector [#inspector-attributes]

Kinikilala ng module ang mga sumusunod na attribute ng Unity, kaya maaaring gamitin ang mga ito sa mga field. Kabilang dito ang `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]`, `[ColorUsage]` at, sa mga class, ang `[RequireComponent]` at `[DefaultExecutionOrder]` (na nako-compile pero walang epekto, tingnan ang [Pagkakasunod ng pagpapatakbo](events.md#execution-order)). Nako-compile sa Unity ang iba pang attribute nito gaya ng `[TextArea]`, `[Min]`, `[ContextMenu]` o `[FormerlySerializedAs]`, pero nagdudulot ang mga ito ng error na `CS0246` sa WASM build. Ilagay ang mga ito sa loob ng `#if !CVR_SCRIPTING_ENVIRONMENT` kung kailangan sa editor (tingnan ang [Paggawa ng WASM script](authoring.md#compile-defines)).

## Mga hindi nase-save [#what-is-not-saved]

| Ano | Resulta |
| --- | --- |
| Mga pagbabagong ginagawa ng script habang tumatakbo | Nawawala kapag inalis sa memory ang content. I-save ang data ng world gamit ang [Storage ng file](file-storage.md). |
| State sa ibang client | Nagsisimula ang bawat client, kabilang ang client ng manlalarong sumali kalaunan, mula sa mga value sa Inspector. Ipadala ang state gamit ang [Networking](networking.md). |
| Mga value ng field ng orihinal kapag kinopya ito gamit ang `Instantiate` | Natatanggap ng mga script sa kopya ang mga value sa Inspector na na-save sa build. Itakda ang mga kailangang value sa kopya pagkatapos ng `Instantiate`. |
| Mga `static` field | Pinagsasaluhan ng lahat ng script ng iisang content at nire-reset sa bawat pag-load ng content. |
| Mga field na hindi suportado ang type | Ang value mula sa initializer ng bawat field. |

## Mga kaugnay na pahina [#related]

Ipinapaliwanag sa [Paggawa ng WASM script](authoring.md) kung saan ginagamit ang mga attribute na ito sa pagsulat ng script, at sa [Lifecycle ng script](runtime-lifecycle.md) kung kailan inilalapat ang mga value. Nasa [Mga Event](events.md) naman ang buong listahan ng mga event.
