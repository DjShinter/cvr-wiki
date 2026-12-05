---
title: Tillgängliga attribut
description: De C#-attribut som styr serialisering och UnityEvent-anrop i CVR:s WASM-skript, och vilka Unity-attribut körmiljön ignorerar.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR lägger till fyra egna attribut i namnrymden `WasmScripting`. De heter `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]` och `[WasmRuntimeInitializeOnLoadMethod]`, där det sista är en platshållare. Med de tre första styr du vad som serialiseras i modulen och vilka metoder värden kan anropa med namn. Unitys attribut för Inspector fungerar fortfarande i redigeraren. CVR läser dem aldrig vid körtid. Det här fungerar likadant i CCK 4.0.3-Preview.2-WASM.

## CVR-attribut

CCK definierar attributen i namnrymden `WasmScripting` (Assembly-CSharp.dll). Spelet har motsvarande typer i sin egen namnrymd `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attribut | Kan sättas på | Syfte |
| --- | --- | --- |
| `[WasmSerialized]` | fält, klass | Gör att ett privat fält serialiseras. På en klass gör attributet att fält av den klasstypen kan serialiseras. |
| `[NonWasmSerialized]` | fält | Undantar ett publikt fält från serialisering. |
| `[ExternallyVisible]` | metod | Gör att värden kan anropa metoden med namn via UnityEvent eller skripthändelser. |
| `[WasmRuntimeInitializeOnLoadMethod]` | ingen begränsning | Platshållare. Källkoden har en TODO och ingen kod läser attributet. |

### `[WasmSerialized]`

Attributet definieras i `WasmScripting.allow`. Enligt dokumentationskommentaren serialiseras grundtyper i C# (`int`, `bool`, `string`, ...), Unity-objekt, arrayer, `IList` och `IDictionary` som standard. Om ett fält har en egen klass som typ och klassen saknar `[WasmSerialized]` hoppas fältet över helt. Värdet du ställer in i Inspector når då aldrig modulen.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;            // serialized: Checkpoint has the attribute
    [WasmSerialized] private int privateState;  // private field opted in
}
```

Serialiseraren (`WasmScripting.Serialization.WasmSerializer`) körs när du bygger och skriver värdena från varje skriptkomponent till dess `WasmRuntimeBehaviour`. Se [Serialisering](../serialization.md).

### `[NonWasmSerialized]`

Det här attributet finns också i `WasmScripting.allow`. Sätt det på publika fält som ska utelämnas ur modulen, till exempel värden som du bara använder för felsökning eller i redigeraren.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

Attributet definieras i `WasmScripting.ExternallyVisibleAttribute` som `[AttributeUsage(AttributeTargets.Method)]`.

Alla metoder som värden anropar med namn behöver attributet. Det gäller beständiga UnityEvent-lyssnare (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, animationshändelser) och skripthändelser som värden utlöser via metodens namn. Byggprocessen kopplar om lyssnaren oavsett om attributet finns. Om det saknas kan modulen inte slå upp metoden och anropet får ingen effekt. Knappen ser ut att vara kopplad i Inspector, men inget händer när du trycker på den.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Attributet behövs inte för Unitys livscykel- och fysikmetoder (`Start`, `Update`, `OnTriggerEnter`, ...), spelhändelser i CVR (`OnPlayerJoined`, `OnPlayerLeft`, ...), prenumerationer via delegater som `Networking.OnReceiveMessage` eller direkta anrop mellan dina egna skriptkomponenter. Se [Omkoppling av Unity-händelser](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` består av en klassdeklaration och en TODO om att implementera den. Attributet läses varken när CCK bygger innehållet eller när spelet körs, så det utlöser aldrig något anrop.

## Unity-attribut

| Attribut | Effekt i ett WASM-skript |
| --- | --- |
| `[SerializeField]` | Visar ett privat fält i Inspector. Du behöver också `[WasmSerialized]` för att värdet ska nå modulen, eftersom bara publika fält serialiseras som standard. |
| `[Serializable]` | Gör att du kan redigera en egen klass i Inspector. Använd det tillsammans med `[WasmSerialized]` så att värdena serialiseras. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Gäller bara i redigeraren. De påverkar hur Inspector ser ut när du arbetar med `WasmBehaviour`. |
| `[ContextMenu]` | Körs bara i redigeraren. |
| `[DefaultExecutionOrder]` | Påverkar aldrig när den virtuella maskinen körs i förhållande till systemen i Unity eller CVR. För vart och ett av `Update`, `LateUpdate` och `FixedUpdate` skickar värden ett anrop per virtuell maskin med handtagen till alla aktiva skriptkomponenter. Körordningen mellan dem avgörs därför inne i modulens körmiljö, vars källkod inte ingår i referensen. Förlita dig inte på den ordningen. |
| `[RuntimeInitializeOnLoadMethod]` | WASM-körmiljön anropar aldrig metoder via Unitys variant av attributet. |
| `[DllImport]` | Fungerar inte. Modulen kan bara importera det som CVR:s länkare definierar. |
| `[Preserve]` | Påverkar inte vilken kod NativeAOT rensar bort. |

## Relaterat

[Arbeta med skript](../authoring.md) visar när du behöver attributen, [Serialisering](../serialization.md) beskriver vad som serialiseras och hur, och [Omkoppling av Unity-händelser](../unity-events-rewiring.md) förklarar varför `[ExternallyVisible]` behövs.
