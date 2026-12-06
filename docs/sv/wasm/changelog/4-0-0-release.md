---
title: Builds i Release-serien för CCK 4.0.0
description: WASM-ändringar i CCK 4.0.0 från Release-WASM.28 till Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Den största ändringen bland alla builds av CCK 4.0.0 i serien `Release-WASM.N` kom i Release-WASM.32, då serialiseraren gjordes om.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

`CCK_4.0.0_Release-WASM.28.unitypackage` var det första paketet som publicerades utan prefixet `Preview.N` i namnet. Tillkännagivandet angav varken gren eller build-ID.

**Utvecklarnas inlägg.** Felutskrifterna bör bli lättare att förstå eftersom alla undantag nu omsluts av ett `ScriptException` med en tydligare `ToString`-utskrift. Den visar källfilens sökväg, radnumret, den kodrad som utlöste felet och varje ram i anropsstacken.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[Verifierat]** En jämförelse av `CCK_4.0.0_Preview.27-WASM.27.unitypackage` och `CCK_4.0.0_Release-WASM.28.unitypackage` visar att den enda ändringen som påverkar hur CCK-koden fungerar finns i `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

CCK ändrar endast vilken version av körmiljömodulen som ska användas. Själva koden som omsluter undantagen ligger i WASM-modulen som hämtas automatiskt till `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, så `ScriptException` går inte att hitta i CCK-paketets källkod.

De övriga skillnaderna i innehållets hashvärden, för omkring 194 `*Links`-filer samt `RegisterLinks.TMPro`, uppstod när bindningskoden genererades om. Koden är identisk med WASM.27 rad för rad och det är bara filernas metadata som har ändrats. Eftersom inga filer tillkom eller försvann ligger antalet poster kvar på 1 135 i båda paketen.

**[Nämndes inte i inlägget]** Paketet bytte namn från `CCK_4.0.0_Preview.27-WASM.27.unitypackage` till `CCK_4.0.0_Release-WASM.28.unitypackage`. Detta är den första builden i arkivet utan prefixet `Preview.N` i paketnamnet.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Exterrata publicerade denna build den 12 maj 2026 utan att ange gren eller build-ID.

**Utvecklarnas inlägg.** Ett fel som slog ut undantagshanteringen i projekt med mycket kod har rättats.

Rättningen följer upp arbetet med `ScriptException` i WASM.28, där stora WASM-moduler kunde få den nya koden som omsluter undantag att sluta fungera.

**[Verifierat]** Mellan `CCK_4.0.0_Release-WASM.28.unitypackage` och `CCK_4.0.0_Release-WASM.29.unitypackage` ändrades bara `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Den här gången genererades **inga** `*Links`-filer om. Bindningskoden är identisk med WASM.28 byte för byte, vilket bland annat framgår av att hashvärdet för `AnimatorLinks` är oförändrat. Båda paketen innehåller 1 135 poster eftersom inga filer tillkom eller försvann. Hela rättningen ligger i version `0.0.67` av körmiljömodulen, som är den version CCK nu använder.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Exterrata publicerade denna build den 12 maj 2026, ungefär tre timmar efter WASM.29, utan att ange gren eller build-ID.

**Utvecklarnas inlägg.** En rad fel som gjorde att Unitys matematiktyper inte fungerade rättades.

Rättningarna gäller typerna i `Unity.Mathematics` (`float3`, `quaternion` med flera), som lades till i modulen redan i Preview.16-WASM.19. Efter en senare ändring fungerade dataöverföringen för de här typerna mellan WASM-modulen och värden inte längre som avsett.

**[Verifierat]** Mellan `CCK_4.0.0_Release-WASM.29.unitypackage` och `CCK_4.0.0_Release-WASM.30.unitypackage` syns samma mönster som mellan .28 och .29. Det är bara `WasmBuildUtility` som har ändrats.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Ingen bindningskod genererades om och antalet poster i paketet är kvar på 1 135, eftersom inga filer tillkom eller försvann. Rättningen finns i version `0.0.68` av körmiljömodulen.

**[Iakttagelse]** I WASM.28, .29 och .30 består ändringarna av att körmiljömodulen uppdaterades, från `0.0.66` via `0.0.67` till `0.0.68`. Den enda ändringen i CCK-paketets källkod är raden som anger vilken version som ska användas, så [Bindningsöversikten](/wasm/api/bindings-surface/) för WASM.28 stämmer även för .29 och .30. Först i WASM.31, som beskrivs nedan, ändrades vilka bindningar som var tillgängliga.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

NotAKid publicerade denna build på grenen `feature_wasm` med build-ID **23402374**.

**Utvecklarnas inlägg.** Typerna `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` och `UnityEngine.WheelCollider` samt attributet `UnityEngine.RequireComponent` fick bindningar. Omkopplingen av Unity-händelser fungerar nu även när egenskapen finns på den `Behaviour` som händelsen riktar sig till. I praktiken var det främst `enabled` som berördes. För flera händelser som saknar stöd utförs numera ingen omkoppling, så att de inte blir obrukbara på grund av en felaktig koppling.

**[Verifierat]** Jämförelsen mellan `CCK_4.0.0_Release-WASM.30.unitypackage` och `CCK_4.0.0_Release-WASM.31.unitypackage` visar **tre nya filer**.

| Fil | Beskrivning |
| --- | --- |
| `JointSpringLinks` | Filen genereras automatiskt. Bindningarna registreras via `JointSpringLink.BindFunctions` i `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Filen skrevs för hand och innehåller även bindningen för `WheelFrictionCurve`, så det finns ingen separat fil för `WheelFrictionCurve`. |
| `WheelHitLinksManual` | Filen skrevs för hand och innehåller bindningen för den struktur som `WheelCollider.GetGroundHit` returnerar. Bindningen ingick i builden, även om utvecklarna **utelämnade** den i inlägget. |

De tre filerna gav bindningar för **fyra** typer, `JointSpring`, `WheelCollider`, `WheelFrictionCurve` och `WheelHit`, så antalet typer i [Bindningsöversikten](/wasm/api/bindings-surface/) steg från 285 till 289.

**Övriga källkodsändringar.** Omkopplingen av händelser ändrades i `WasmBuildProcessor`. Ändringar i `BindingManager`, `TypeMap` och `WasmAccessManager` gör att de nya typerna och attributet `RequireComponent` kan registreras och användas. Även `RegisterLinks.UnityEngine` och `RegisterLinks.CVR` ändrades. I `ABI.CCK.Components.CVRWheelController`, en ny CCK-komponent i `Assembly-CSharp.dll`, används `WheelFrictionCurve`.

När de nya typerna lades till försköts typ-ID:n, vilket gjorde att 126 `*Links`-filer genererades om. Inga filer togs bort och antalet poster steg från 1 135 till 1 138. CCK gick från version `0.0.68` till **`0.0.71`** av körmiljömodulen och hoppade över de interna versionerna `0.0.69` och `0.0.70`.

**[Iakttagelse]** Bindningarna för `WheelCollider` och `WheelHit` använder **handskrivna adaptrar** (`*LinksManual`), liksom `Debug`, `GameObject`, `GraphicsBuffer` och `Object`. Kodgeneratorn kan inte skapa bindningarna automatiskt, eftersom WheelCollider har överlagringar och metoder med `out`-parametrar, exempelvis `GetGroundHit(out WheelHit)`. Eftersom `RequireComponent` är ett attribut går typen inte att anropa och visas därför inte i typlistan. Däremot tar byggprocessen nu hänsyn till attributet vid kontrollen av komponentkrav.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

Tillkännagivandet angav inget `Build ID`, och utvecklarnas ursprungliga inlägg finns inte sparat ordagrant. Därför bygger avsnittet på en jämförelse med paketet för WASM.31.

**Iakttagelser från paketjämförelsen.** Följande är samtliga ändringar mellan `CCK_4.0.0_Release-WASM.31.unitypackage` och `CCK_4.0.0_Release-WASM.32.unitypackage`.

**CCK:s basversion ändrades från `4.0.0` till `4.0.1`** i `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Den statiska egenskapen `CCK_UNITYPACKAGE_NAME` ersattes av metoden `GetUnityPackageName(bool isWasm = false)`, som lägger till suffixet `_WASM` när WASM-verktygen anropar den och suffixet `.<PreviewNumber>` för utgåvor av typen `Preview`. Därmed kunde **nästa förhandsbuild** få filnamnet `CCK_WASM_4.0.1_Preview.1.unitypackage` i stället för att följa det äldre formatet `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. För de aktuella paketen av typen `Release` används fortfarande formatet `CCK_4.0.0_Release-WASM.<n>.unitypackage`, eftersom `ReleaseType == Release` väljer varianten utan förhandsversionsnummer.

**Ny hantering av null i `WasmSerializer`.** Serialiseraren följer nu Unitys regler för jämförelser med null och hanterar därför fält av objekttyp enligt följande.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

Instruktionen `return` i exemplet ändrades till `continue` i WASM.33, som beskrivs nedan. Tidigare typomvandlade serialiseraren direkt till `UnityEngine.Object` och kontrollerade `obj == null`. Det gjorde att Unitys särskilda markörvärde för ett förstört objekt som ändå inte är null passerade genom serialiseringen utan att något fel märktes.

**Ny struktur i `WasmSerializedObject`** (omkring 40 ändrade rader). Referenserna ligger nu i omslag, vilket syns i ändringen av byggprocessorn nedan.

**Ändrad omkoppling av referenser i `WasmBuildProcessor`.** Posterna som nås via `serializedObject.references[i]` ligger nu i omslag med egenskapen `.Value`, som koden använder vid omkopplingen.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Referensen får den mer generella typen `object`, instans-ID:t hämtas från den identifierade instansen `WasmBehaviour b` och det nya värdet tilldelas via `.Value`. När körmiljön senare läser in det serialiserade objektet måste även den läsa fältet via `.Value`.

**Rättad menyetikett för `CVRLineRendererHelper`**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Skrivfelet uppstod när menytexten kopierades från `CVRLeg` i en tidigare utgåva.

**Uppdaterad kodgenerator.** Eftersom `WasmSourceGenerator.dll` är en binärfil går ändringarna inte att jämföra rad för rad. Uppdateringen hänger sannolikt ihop med det nya omslaget med `.Value` och ändringarna i serialiseraren.

När bindningskoden genererades om fick `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` och `CCK_CVRParameterStreamEditorEntries` andra hashvärden trots att koden är identisk rad för rad.

CCK gick upp en version av körmiljömodulen, från `0.0.71` till **`0.0.72`**. 127 `*Links`-filer genererades om, men antalet poster ligger kvar på 1 138 eftersom inga filer tillkom eller försvann.

**[Iakttagelse]** De tillgängliga bindningarna är desamma som i WASM.31, eftersom inga `*Links`-filer tillkom eller försvann. [Bindningsöversikten](/wasm/api/bindings-surface/) för WASM.31 gäller därför fortfarande, med 289 typer.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

WASM.33 är en snabbrättning för WASM.32. Inget `Build ID` angavs och utvecklarnas ursprungliga inlägg finns inte sparat ordagrant.

**Iakttagelser från paketjämförelsen.** En jämförelse rad för rad visar ändringar i två filer.

**Felrättning i `WasmSerializer`. `return` ersattes av `continue`.** Vid serialisering av arrayer och listor kontrollerade WASM.32 varje element i en loop som använde `return` för värden som var null.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Med `return` avbröts *hela* serialiseringen vid det första nullvärdet i en lista. Efterföljande element skrevs därför aldrig och inget fel visades. En array med ett nullvärde mitt bland elementen kapades där när data sparades. Med `continue` hoppas bara det berörda elementet över. **Av ändringarna i .32 och .33 är det här den som märks mest.** Om poster i sparade data verkade försvinna efter uppgraderingen till .32 berodde det på det här felet.

**`WasmBuildProcessor` serialiserar varje skriptkomponent i förväg och hämtar sedan resultatet från en uppslagstabell.** Förut serialiserades komponenten direkt vid varje tilldelning.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Nu görs serialiseringen i förväg och resultatet återanvänds.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Eftersom varje skriptkomponent serialiseras exakt en gång och resultatet återanvänds försvinner dubbelarbetet. Dessutom undviks skillnader mellan målen även om serialiserarens tillstånd skulle variera mellan anropen.

**[Verifierat]** CCK använder fortfarande **version `0.0.72` av körmiljömodulen**, eftersom `WasmBuildUtility` är oförändrad. WASM.33 rättar endast redigerardelen av CCK, så rättningarna kan användas utan en ny build av körmiljön.

**[Iakttagelse]** Bindningarna är desamma som i WASM.31 och .32, så Bindningsöversikten för de versionerna gäller fortfarande.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Exterrata publicerade denna build den 13 juni 2026 utan att ange något build-ID.

**Utvecklarnas inlägg.** Den här gången fungerar serialiseringen av `UnityEngine.AnimationCurve`. Eftersom ändringen är inkompatibel måste allt innehåll som använder WASM byggas om.

Ändringarna omfattar två filer.

**[Verifierat]** **Korrekt serialisering av referenser till `AnimationCurve` och `Gradient`.** `WasmSerializedObject.ReferenceEntry` får särskilda `[SerializeField]`-fält för `AnimationCurve` och `Gradient`, tillsammans med två nya värden i `ReferenceKind`. Tidigare hamnade värdena i `[SerializeReference]`-fältet för hanterade objekt, där Unity inte sparar värden av de här typerna. I kodkommentaren beskrivs det som ”ännu fler specialfall i Unity”. Rättningen gör att kurv- och färgövergångsfält på en `WasmBehaviour` inte längre blir tomma vid körning.

CCK bytte version av körmiljömodulen från `0.0.72` till **`0.0.73`**.
