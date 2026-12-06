---
title: Tillgängliga attribut
description: C#-attribut för serialisering och UnityEvent-anrop i CVR:s WASM-skript, med en genomgång av vilka Unity-attribut körmiljön ignorerar.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR har fyra egna attribut i namnrymden `WasmScripting`. De tre första, `[WasmSerialized]`, `[NonWasmSerialized]` och `[ExternallyVisible]`, styr vilka värden som serialiseras till modulen och vilka metoder värden får anropa med namn. Det fjärde, `[WasmRuntimeInitializeOnLoadMethod]`, är en platshållare. Unitys attribut för Inspector fungerar som vanligt i redigeraren, men CVR:s körmiljö läser dem aldrig. CCK 4.0.3-Preview.2-WASM ändrade inget av detta.

## CVR-attribut [#cvr-attributes]

CCK:s definitioner finns i namnrymden `WasmScripting` i Assembly-CSharp.dll, och spelet har motsvarande definitioner i sin egen namnrymd `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attribut | Kan sättas på | Syfte |
| --- | --- | --- |
| `[WasmSerialized]` | fält, klass | På ett privat fält innebär attributet att fältet serialiseras. På en klass innebär det att fält av den typen kan serialiseras. |
| `[NonWasmSerialized]` | fält | Gör att ett publikt fält hoppas över vid serialisering. |
| `[ExternallyVisible]` | metod | Låter värden anropa metoden med namn vid Unity-händelser och skripthändelser. |
| `[WasmRuntimeInitializeOnLoadMethod]` | ingen begränsning | Platshållare med en TODO i källkoden. Attributet läses aldrig. |

### `[WasmSerialized]` [#wasmserialized]

Attributet definieras i `WasmScripting.allow`. Enligt dokumentationskommentaren serialiseras grundtyper i C# (`int`, `bool`, `string`, ...), Unity-objekt, arrayer, `IList` och `IDictionary` som standard. Om ett fält har en egen klass som typ och klassen saknar `[WasmSerialized]` utelämnas hela fältet, så värdet som anges i Inspector når aldrig modulen.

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

Under bygget skriver serialiseraren (`WasmScripting.Serialization.WasmSerializer`) varje skriptkomponents värden till motsvarande `WasmRuntimeBehaviour`. Mer om hur värdena överförs finns under [Serialisering](../serialization.md).

### `[NonWasmSerialized]` [#nonwasmserialized]

Även det här attributet definieras i `WasmScripting.allow`. Det sätts på publika fält som ska utelämnas ur modulen, till exempel fält för tillstånd som bara behövs vid felsökning eller i redigeraren.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

I definitionen av `WasmScripting.ExternallyVisibleAttribute` anger `[AttributeUsage(AttributeTargets.Method)]` att attributet bara får sättas på metoder.

Attributet krävs på alla metoder som värden anropar med namn, både för beständiga lyssnare för UnityEvent (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, animationshändelser) och för skripthändelser som värden utlöser via metodnamnet. Byggprocessorn kopplar om lyssnaren även om attributet saknas, men då har modulen ingen post för metodnamnet och anropet får ingen effekt. En knapp kan därför se ut att vara kopplad i Inspector utan att något händer när den trycks ned.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Unitys livscykel- och fysikmetoder (`Start`, `Update`, `OnTriggerEnter`, ...), CVR:s spelhändelser (`OnPlayerJoined`, `OnPlayerLeft`, ...), prenumerationer via delegater som `Networking.OnReceiveMessage` och direkta anrop mellan egna skriptkomponenter fungerar utan attributet. Mer om vilka anrop som behöver det finns under [Omkoppling av Unity-händelser](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` har bara en klassdeklaration och en TODO om att implementera attributet. Eftersom varken CCK:s byggprocess eller spelet läser attributet utlöser det aldrig något anrop.

## Unity-attribut [#unity-attributes]

| Attribut | Effekt i ett WASM-skript |
| --- | --- |
| `[SerializeField]` | Visar ett privat fält i Inspector. Eftersom bara publika fält serialiseras som standard krävs också `[WasmSerialized]` för att fältets värde ska nå modulen. |
| `[Serializable]` | Gör en egen klass redigerbar i Inspector. Med `[WasmSerialized]` serialiseras även klassens värden. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Styr hur en `WasmBehaviour` visas i Inspector och har bara effekt i redigeraren. |
| `[ContextMenu]` | Anrop via menyalternativet fungerar bara i redigeraren och aldrig i CVR. |
| `[DefaultExecutionOrder]` | Ändrar aldrig den virtuella maskinens körordning i förhållande till Unitys eller CVR:s system. Vid varje `Update`, `LateUpdate` och `FixedUpdate` gör värden ett anrop per virtuell maskin och skickar med handtagen till alla aktiva skriptkomponenter. Körordningen mellan komponenterna avgörs därmed i modulens körmiljö, vars källkod inte ingår i referensen. Skript bör därför fungera oberoende av den ordningen. |
| `[RuntimeInitializeOnLoadMethod]` | WASM-körmiljön gör aldrig något anrop till följd av Unitys variant av attributet. |
| `[DllImport]` | Kan inte användas, eftersom modulen bara kan importera det som CVR:s länkare definierar. |
| `[Preserve]` | Har ingen effekt när NativeAOT rensar bort kod. |

## Vidare läsning [#related]

[Skriptarbete i WASM](../authoring.md) visar var attributen hör hemma i arbetsflödet. [Serialisering](../serialization.md) går igenom vilka värden som serialiseras och hur det går till, medan [Omkoppling av Unity-händelser](../unity-events-rewiring.md) förklarar varför `[ExternallyVisible]` krävs.
