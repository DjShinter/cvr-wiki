---
title: Utgåvebyggen av 4.0.0
description: CCK-byggen med WASM från 4.0.0 Release-WASM.28 till Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Här beskrivs `Release-WASM.N`-byggena av CCK 4.0.0. Den största ändringen kom i Release-WASM.32, där serialiseraren gjordes om.

## 4.0.0-Release-WASM.28

Det första bygget som släpptes som `CCK_4.0.0_Release-WASM.28.unitypackage` utan prefixet `Preview.N`. Inlägget angav varken gren eller bygg-ID.

**Utvecklarnas inlägg.** Undantag ska nu vara lättare att förstå. Alla undantag omsluts av ett `ScriptException` med en tydligare `ToString`. Utskriften visar nu källfilens sökväg, radnumret, raden som orsakade felet och varje anropsram i stacken.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[Verifierat]** En jämförelse av `CCK_4.0.0_Preview.27-WASM.27.unitypackage` och `CCK_4.0.0_Release-WASM.28.unitypackage` visar att den enda ändringen av betydelse i CCK-koden finns i `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

CCK anger bara den nya versionen av körmiljömodulen. Koden som omsluter undantagen finns i WASM-modulen som hämtas automatiskt till `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`. `ScriptException` finns därför inte i CCK-paketets källkod.

Övriga skillnader i innehållshasharna (cirka 194 `*Links`-filer samt `RegisterLinks.TMPro`) beror på att bindningarna genererades om. Jämfört med WASM.27 är raderna identiska och bara filernas metadata skiljer sig. Båda paketen har 1135 poster eftersom inga filer lades till eller togs bort.

**[Nämndes inte i inlägget]** Paketnamnet ändrades från `CCK_4.0.0_Preview.27-WASM.27.unitypackage` till `CCK_4.0.0_Release-WASM.28.unitypackage`. Det är det första bygget i arkivet utan prefixet `Preview.N`.

## 4.0.0-Release-WASM.29

Publicerades 2026-05-12 av Exterrata. Gren och bygg-ID angavs inte.

**Utvecklarnas inlägg.** Undantagshanteringen fungerar nu även när projektet innehåller mycket kod.

Det här följer upp arbetet med `ScriptException` i WASM.28. Stora WASM-moduler fick den nya koden som omsluter undantag att sluta fungera.

**[Verifierat]** En jämförelse av `CCK_4.0.0_Release-WASM.28.unitypackage` och `CCK_4.0.0_Release-WASM.29.unitypackage` visar att bara `WasmBuildUtility` ändrades.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

**Inga** `*Links`-filer genererades om den här gången. Bindningarna är identiska med dem i WASM.28, byte för byte. Hashvärdet för `AnimatorLinks` är till exempel oförändrat. Inga filer lades till eller togs bort och båda paketen har 1135 poster. Hela rättningen finns i körmiljömodulens version `0.0.67`, som CCK nu anger.

## 4.0.0-Release-WASM.30

Publicerades 2026-05-12 av Exterrata, cirka tre timmar efter WASM.29. Gren och bygg-ID angavs inte.

**Utvecklarnas inlägg.** Flera fel i Unitys matematiktyper rättades.

Rättningarna gäller typerna i `Unity.Mathematics` (`float3`, `quaternion` med flera), som lades till i modulen i Preview.16-WASM.19. Dataöverföringen mellan WASM-modulen och värden för de typerna hade slutat fungera korrekt.

**[Verifierat]** En jämförelse av `CCK_4.0.0_Release-WASM.29.unitypackage` och `CCK_4.0.0_Release-WASM.30.unitypackage` visar samma mönster som mellan .28 och .29. Bara `WasmBuildUtility` ändrades.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Inga bindningar genererades om och inga filer lades till eller togs bort. Paketet har 1135 poster. Rättningen finns i körmiljömodulens version `0.0.68`.

**[Iakttagelse]** WASM.28, .29 och .30 uppdaterade bara körmiljömodulen (från `0.0.66` via `0.0.67` till `0.0.68`). I CCK-paketets källkod ändrades bara raden som anger versionen. [Bindningsöversikten](/wasm/api/bindings-surface/) för WASM.28 gäller därför även för .29 och .30. WASM.31, som beskrivs nedan, är det första bygget sedan .28 som ändrar vilka typer som har bindningar.

## 4.0.0-Release-WASM.31

Gren `feature_wasm`. Bygg-ID **23402374**. Publicerades av NotAKid.

**Utvecklarnas inlägg.** Typerna `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` och `UnityEngine.WheelCollider` samt attributet `UnityEngine.RequireComponent` fick bindningar. Omkopplingen av Unity-händelser gjordes om så att den fungerar när målegenskapen finns på den `Behaviour` som händelsen riktar sig till. I praktiken spelade det framför allt roll för `enabled`. Flera händelser som saknar stöd lämnas nu orörda eftersom omkopplingen annars skulle göra dem obrukbara.

**[Verifierat]** En jämförelse av `CCK_4.0.0_Release-WASM.30.unitypackage` och `CCK_4.0.0_Release-WASM.31.unitypackage` visar att **3 filer lades till**.

| Fil | Anmärkningar |
| --- | --- |
| `JointSpringLinks` | Genereras automatiskt och registreras via `JointSpringLink.BindFunctions` i `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Skriven för hand. Även `WheelFrictionCurve` får sin bindning här och har därför ingen egen `WheelFrictionCurve`-fil. |
| `WheelHitLinksManual` | Skriven för hand. Innehåller bindningen för strukturen som `WheelCollider.GetGroundHit` returnerar. Strukturen följde med bygget även om utvecklarna **inte** nämnde den i inlägget. |

Med `JointSpring`, `WheelCollider`, `WheelFrictionCurve` och `WheelHit` tillkom **4** bundna typer. Antalet i [Bindningsöversikten](/wasm/api/bindings-surface/) gick från 285 till 289.

**Ändringar i källkoden utöver de omgenererade filerna.** `WasmBuildProcessor` fick den nya omkopplingen av händelser. `BindingManager`, `TypeMap` och `WasmAccessManager` ändrades för att registrera och ge åtkomst till de nya typerna och attributet `RequireComponent`. Även `RegisterLinks.UnityEngine` och `RegisterLinks.CVR` ändrades. CCK fick den nya komponenten `ABI.CCK.Components.CVRWheelController` i `Assembly-CSharp.dll`, som använder `WheelFrictionCurve`.

126 `*Links`-filer genererades om eftersom typ-ID:n förskjuts när nya typer läggs till. Inga filer togs bort och antalet poster ökade från 1135 till 1138. Körmiljömodulen uppdaterades från `0.0.68` till **`0.0.71`** och hoppade över de interna versionerna `0.0.69` och `0.0.70`.

**[Iakttagelse]** `WheelCollider` och `WheelHit` binds med adaptrar **skrivna för hand** (`*LinksManual`), precis som `Debug`, `GameObject`, `GraphicsBuffer` och `Object`. Kodgeneratorn kan inte skapa bindningarna automatiskt. WheelCollider har överlagrade metoder och metoder med `out`-parametrar, som `GetGroundHit(out WheelHit)`. `RequireComponent` är ett attribut. Det visas därför inte i typlistan över sådant som kan anropas, men bygget tar nu hänsyn till det när komponentkraven kontrolleras.

## 4.0.0-Release-WASM.32

Inlägget angav inget `Build ID`. Eftersom inläggets exakta ordalydelse saknas bygger det här avsnittet på en jämförelse med paketet för WASM.31.

**Observerade ändringar** (hela listan från jämförelsen mellan `CCK_4.0.0_Release-WASM.31.unitypackage` och `CCK_4.0.0_Release-WASM.32.unitypackage`).

**CCK:s basversion höjdes från `4.0.0` till `4.0.1`.** Ändringen gjordes i `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Den tidigare statiska egenskapen `CCK_UNITYPACKAGE_NAME` ersattes av metoden `GetUnityPackageName(bool isWasm = false)`. Den lägger till suffixet `_WASM` när WASM-verktygen anropar den och suffixet `.<PreviewNumber>` för utgåvor av typen `Preview`. **Nästa förhandsbygge** kunde därför heta `CCK_WASM_4.0.1_Preview.1.unitypackage` och frångå det tidigare formatet `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. De aktuella `Release`-byggena behåller filnamnsformatet `CCK_4.0.0_Release-WASM.<n>.unitypackage` eftersom `ReleaseType == Release` väljer varianten utan förhandsversionsnummer.

**`WasmSerializer` skrevs om** för att följa Unitys regler för jämförelser med null. Fält av objekttyp behandlas nu så här.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

(Lägg märke till `return`. I WASM.33 nedan ändras den till `continue`.) Den tidigare implementationen typomvandlade direkt till `UnityEngine.Object` och använde `obj == null`. Det gjorde att Unitys markörvärde för förstörda objekt som fortfarande hade en referens kunde passera genom serialiseringen utan felmeddelande.

**`WasmSerializedObject` fick ny struktur** (cirka 40 ändrade rader). Referenser ligger nu i omslag, vilket framgår av ändringen i byggprocessorn nedan.

**Omkoppling av referenser i `WasmBuildProcessor`.** Posterna i arrayen `serializedObject.references[i]` ligger nu i omslag med egenskapen `.Value`. Koden som kopplar om referenserna ändrades så här.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Referensens typ breddas till `object`, instans-ID:t läses från den identifierade `WasmBehaviour b` och tilldelningen går via `.Value`. Körmiljön som sedan laddar det serialiserade objektet måste också läsa fältet via `.Value`.

**Rättad menytext för `CVRLineRendererHelper`**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Det rättar ett fel som följde med när text kopierades från `CVRLeg` i en tidigare utgåva.

**`WasmSourceGenerator.dll`** uppdaterades. Eftersom det är en binärfil går den inte att jämföra rad för rad. Uppdateringen hör sannolikt ihop med det nya `.Value`-omslaget och ändringarna i serialiseraren.

Följande filer har nya hashvärden men är identiska rad för rad, vilket beror på att bindningarna genererades om. `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream`, `CCK_CVRParameterStreamEditorEntries`.

Körmiljömodulen uppdaterades ett steg, från `0.0.71` till **`0.0.72`**. 127 `*Links`-filer genererades om. Inga filer lades till eller togs bort och antalet poster ligger kvar på 1138.

**[Iakttagelse]** Bindningarna är oförändrade sedan WASM.31. Inga `*Links`-filer lades till eller togs bort. [Bindningsöversikten](/wasm/api/bindings-surface/) för WASM.31 gäller fortfarande och omfattar 289 typer.

## 4.0.0-Release-WASM.33

Snabbrättning för WASM.32. Inget `Build ID` angavs och inläggets exakta ordalydelse saknas.

**Observerade ändringar** (två filer i jämförelsen rad för rad).

**Felrättning i `WasmSerializer` med `return` ersatt av `continue`.** Vid serialisering av arrayer och listor använde WASM.32 `return` i loopen som kontrollerade om varje element var null.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Med `return` avbröt det första null-elementet i en lista *hela* serialiseringen. De efterföljande elementen skrevs aldrig och inget fel visades. Sparade data med null i en array kapades vid det elementet. `continue` hoppar bara över det enskilda elementet. **Det här är ändringen i .32 och .33 som märks mest för dig som skapar innehåll.** Om poster i sparade data verkade försvinna efter uppgraderingen till .32 var det här orsaken.

**`WasmBuildProcessor` serialiserar alla skriptkomponenter en gång i förväg och slår sedan upp resultatet.** Tidigare kördes följande för varje mål.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Nu görs det så här.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Varje skriptkomponent serialiseras exakt en gång och resultatet återanvänds. Det sparar arbete och gör att olika mål får samma resultat även om serialiserarens tillstånd skulle variera mellan anropen.

**[Verifierat]** Körmiljömodulen **ligger kvar på `0.0.72`** eftersom `WasmBuildUtility` är oförändrad. WASM.33 är en rättning i CCK-redigeraren och den befintliga körmiljön kan läsa resultatet.

**[Iakttagelse]** Bindningarna är oförändrade sedan WASM.31 och .32. Bindningsöversikten gäller fortfarande.

## 4.0.0-Release-WASM.34

Publicerades av Exterrata 2026-06-13 utan bygg-ID.

**Utvecklarnas inlägg.** Serialiseringen av `UnityEngine.AnimationCurve` fungerar nu. Det här är en inkompatibel ändring. Du måste bygga om allt innehåll som använder WASM.

Två filer ändrades.

**[Verifierat]** **Referenser till `AnimationCurve` och `Gradient` serialiseras korrekt.** `WasmSerializedObject.ReferenceEntry` får särskilda `[SerializeField]`-fält för `AnimationCurve` och `Gradient` samt två nya värden i `ReferenceKind`. Tidigare hamnade värdena i fältet `[SerializeReference]` för hanterade objekt, som Unity inte sparar för de här typerna (kodkommentaren beskriver dem som ”yet more unity edge cases”). Om kurvor eller färgövergångar på din `WasmBehaviour` var tomma vid körtid löser den här ändringen problemet.

Körmiljömodulen uppdaterades från `0.0.72` till **`0.0.73`**.
