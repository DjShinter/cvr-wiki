---
title: عملية بناء وحدات WASM
description: تحويل نصوص C# البرمجية إلى وحدة .wasm في CCK باستخدام مصرّف NativeAOT من النسخة التجريبية لـ .NET 10، وWASI SDK 25، ووحدة CCK WASM 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

عند بناء أفاتار أو عنصر قابل للاستدعاء أو عالم باستخدام CCK، يجمع `WasmBuildProcessor` جميع مكوّنات `WasmBehaviour` والنصوص البرمجية المدرجة في `CCKWasmProjectDescriptor.includedScripts`، ثم يولّد ملف `WasmModule.csproj` ويشغّل عليه الأمر `dotnet publish`. ويُحفظ الملف الناتج `Assets/WasmModule.wasm` في مكوّن `WasmVMAnchor` على الكائن الجذري. عند الحاجة إلى أدوات البناء للمرة الأولى، ينزّل CCK النسخة التجريبية من .NET 10 SDK وWASI SDK 25 ووحدة CCK WASM 0.0.86 إلى `ChilloutVR/CVRBuildTools/` داخل مجلد بيانات التطبيقات المحلية.

## الإصدارات المحدّدة لأدوات البناء [#pinned-tool-versions]

تحدّد الثوابت في `WasmBuildUtility` إصدار كل أداة.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| الأداة | الدور |
|------|------|
| .NET SDK 10.0.100-preview | مصرّف NativeAOT ‏(ILC) الذي يستهدف WASI/WASM. |
| WASI SDK 25.0 | مجموعة أدوات `clang` و`wasm-ld`. |
| وحدة CCK WASM 0.0.86 (CCK 4.0.3-Preview.2-WASM) | ملف `WasmModule.props` والتجميعات التي تحتوي على التعريفات الوسيطة التي يعتمد عليها تصريف نصوصك البرمجية. |

## مجلد تثبيت الأدوات [#tool-install-location]

تُثبَّت الأدوات في المجلد الفرعي `ChilloutVR/CVRBuildTools/` ضمن `Environment.SpecialFolder.LocalApplicationData`، الذي يقابله `%LOCALAPPDATA%` في Windows.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

تفحص الدوال `EnsureDotnetInstalled` و`EnsureWasiInstalled` و`EnsureCCKWasmModuleInstalled` في `WasmBuildUtility` الإصدار المثبّت من كل أداة، وتُنزّل الإصدار المحدّد للبناء إذا اختلف عنه. ينزّل CCK حزمة .NET SDK لمعمارية x64 باستخدام النص البرمجي الرسمي `dotnet-install.ps1` أو `dotnet-install.sh`، ويحصل على WASI SDK من الإصدارات المنشورة في `github.com/WebAssembly/wasi-sdk` وعلى وحدة CCK WASM في ملف `release-0.0.86.zip` من `files.chilloutvr.net/wasm_module/`. عند تفعيل إعداد المحرّر `UseDevWasmModule`، يتخطّى CCK تنزيل الوحدة ويستورد ملف csproj إعدادات `CCKWasmModule-dev` بدلًا منها.

## ملف المشروع csproj المُولَّد [#generated-csproj]

في مسار البناء المعتاد، تكون قيمة `externalProjectPath` فارغة، فتكتب الدالة `WasmBuildUtility.GenerateCsproj` ملف المشروع بالصيغة الآتية.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{Unity Application.dataPath}/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_{AVATAR|PROP|WORLD};{custom defines}</DefineConstants>
    <!-- Added only if enableReflection == false on the descriptor: -->
    <IlcDisableReflection>true</IlcDisableReflection>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="{absolute path 1}" />
    <Compile Include="{absolute path 2}" />
    <!-- ... one line per script path collected ... -->
  </ItemGroup>

  <Import Project="{CVRBuildTools/CCKWasmModule[-dev]}/WasmModule.props" />
</Project>
```

يأتي معظم إعداد البناء من ملف `WasmModule.props` الذي يستورده المشروع. فهو يحدّد إطار العمل المستهدف لـ WASI/WASM ومعرّف بيئة التشغيل (RID)، والتجميعات التي توفّر التعريفات الوسيطة لأنواع Unity وواجهات CVR البرمجية المتاحة، وخيارات ILC، ومسار الإخراج `{WasmOutputPath}WasmModule.wasm`.

## جمع النصوص البرمجية [#script-discovery]

تعمل الدالة `WasmBuildProcessor.BuildScripts` عند استدعاء `OnPreProcess{Avatar|Spawnable|World}`. ويمكن تتبّع عملها بالخطوات الآتية.

1. افحص كل مكوّن `WasmBehaviour` في التسلسل الهرمي الحالي، وأدرج مسار ملفه المصدري `MonoScript` ضمن الملفات المطلوب تصريفها. أضف `WasmRuntimeBehaviour` في موضع المكوّن الأصلي باستخدام `CCKCommonTools.AddComponentInPlace`، مع نسخ قيمة `enabled` وبيانات الحقول المتسلسلة، ثم أتلف المكوّن الأصلي بعد إعادة توجيه المراجع وإعادة توصيل أحداث Unity.
2. افحص `CCKWasmProjectDescriptor.includedScripts` وأدرج مسار ملف كل `MonoScript`، مع استبعاد الأنواع المجرّدة والأنواع التي لا ترث من `WasmBehaviour`.
3. افحص كل نوع جُمع باستخدام الاستبطان. تبحث `ScanForUnityEvents`، لكل مؤشّر حالة في التعداد `UnityEvents`، عن دالة تحمل اسمه، وتضبط البتّ المقابل إذا وجدتها. وتتّبع `ScanForGameEvents` الآلية نفسها مع `GameEvents`. تُسجَّل النتيجة في `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. رتّب الأصناف بحسب ناتج `WasmBuildUtility.GetHash`، وهو قيمة تجزئة اسم الصنف بخوارزمية FNV-1a، ورقّمها بدءًا من 0. يمثّل رقم كل صنف قيمة `behaviourId`.
5. ولّد `UnityEventRegister.cs` بالاستناد إلى `UnityEventSerializationContext` وضعه بجانب ملف csproj. يسجّل الملف جميع المستمعين الدائمين للأحداث الذين عُثر عليهم في المشهد.
6. شغّل `dotnet publish -c Release`، أو استخدم `-c Debug` عند تنقيح الأخطاء أو في Play Mode، وأضف `--source https://api.nuget.org/v3/index.json` عند بناء المشروع المُولَّد. اقرأ المخرجات القياسية ومخرجات الأخطاء القياسية سطرًا سطرًا، واستخدم `Debug.LogWarning` لتسجيل السطور التي تحتوي على `: warning ` و`Debug.LogError` للسطور التي تحتوي على `: error `. وعند تفعيل التسجيل المفصّل للبناء، سجّل سائر السطور عبر `Debug.Log`. إذا ظهر سطر خطأ أو كان رمز الخروج غير صفري، يفشل البناء ويُطرح الاستثناء `WasmCompilationException`.
7. استورد الملف الناتج `Assets/WasmModule.wasm`، علمًا بأن عملية البناء تطرح الاستثناء `FileNotFoundException` عند غياب الملف أو تعذّر استيراده. أضف `WasmVMAnchor` إلى الكائن الجذري إذا لم يكن عليه هذا المكوّن، ثم عيّن `moduleAsset` و`behaviourInfos` واتحاد جميع مجموعات `definedGameEvents` و`bindingVersion` ‏(تحدّده قيمة `WasmBuildProcessor.CurrentBindingInterfaceVersion`، وهي حاليًا `1`).

إذا لم يجد معالج البناء أيّ مسار لنص برمجي، توقّف قبل التصريف وصدر المحتوى من دون وحدة WASM.

## مجلد المشروع [#project-directory]

في غياب مشروع خارجي، يُنشأ المشروع في `Library/CCKWasmBuilds/{localEditorIdentifier}/` داخل مشروع Unity. ولا يعيد CCK كتابة ملف csproj أو `UnityEventRegister.cs` إلا عند تغيّر محتواه، ليظلّ البناء تزايديًا عند غياب التغييرات.

## وحدات العناصر القابلة للاستدعاء والأفاتارات [#prop-and-avatar-modules]

تتّبع جميع أنواع المحتوى خطوات البناء نفسها، ويختلف بينها رمز التصريف `CVR_SCRIPTING_CONTEXT_*`. أما عند التحميل، فتُربط وحدات العوالم بأداة ربط العوالم، وتُربط وحدات العناصر القابلة للاستدعاء والأفاتارات بأداة ربط العناصر القابلة للاستدعاء. وإذا استدعت إحدى وحدات العناصر أو الأفاتارات واجهة برمجية مخصّصة للعوالم فقط، اكتمل بناؤها وتحميلها كالمعتاد، لكن الاستدعاء يمرّ بلا أثر. يشرح [قسم أداتَي الربط في صفحة البنية](architecture.md#two-linkers-world-and-prop) سبب هذا السلوك.

## مسار المشروع الخارجي [#external-project-path]

عند تعيين `CCKWasmProjectDescriptor.externalProjectPath`، يتخطّى CCK توليد ملف csproj ويشغّل `dotnet publish` على المشروع الخارجي مباشرةً. يناسب هذا المسار المشاريع التي تحتاج إلى حزم NuGet، إذ تُضاف أسطر `<PackageReference>` يدويًا، أو إلى تنظيم خاص للمجلدات، أو إلى إتاحة مشروع وحدة WASM لأدوات تعمل خارج Unity. ينشر CCK المشروع الخارجي من دون الوسيط `--source`، فيستعيد الحزم من المصادر المحدّدة في إعدادات NuGet، بينما يستعيدها المشروع المُولَّد دائمًا من nuget.org.

قبل تشغيل `dotnet`، يحذف CCK المتغيّر `MSBuildSDKsPath`، إن وُجد، من البيئة التي ترثها العملية من المحرّر، كي لا يوجّه البناء إلى مسار SDK محدّد في موضع آخر على الجهاز.

## إعدادا البناء Debug وRelease [#debug-vs-release]

| الإعداد | متى يُستخدم | الأمر | النتيجة |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` وخارج Play Mode | `dotnet publish -c Release` | ملف `.wasm` أصغر وأسرع يخلو من معلومات تنقيح الأخطاء. |
| Debug | `enableDebugging == true` أو في Play Mode | `dotnet publish -c Debug` | ملف `.wasm` أكبر يحتوي على أقسام DWARF. يتيح خيار Wasmtime ‏`WithDebugInfo(true)` في إعدادات `WasmManager` الاستفادة من تتبّع مكدّس الاستدعاءات. |

عند تفعيل `CCKEditorPrefs.WasmVerboseBuild`، يُضاف الخيار `-bl` إلى أمر النشر لإنشاء سجلّ ثنائي، ويُسجَّل كل سطر من المخرجات عبر `Debug.Log`.

## الاستبطان [#reflection]

يتضمّن ملف csproj افتراضيًا الخاصية `<IlcDisableReflection>true</IlcDisableReflection>`، التي توجّه مصرّف ILC إلى حذف جداول البيانات الوصفية للاستبطان. يظلّ ملف الوحدة صغيرًا بذلك، ويتعطّل أي مسار في الشيفرة يستخدم الاستبطان لفحص الأنواع. عند تفعيل `CCKWasmProjectDescriptor.enableReflection`، يحذف CCK هذه الخاصية وينشر وحدة تدعم الاستبطان بالكامل، لكن حجم ملفها يزيد كثيرًا.

## إعادة توصيل أحداث Unity [#unity-event-rewiring]

يفحص المعالج أيضًا، أثناء تنفيذ `BuildScripts`، كل `SerializedProperty` من نوع `PersistentCall`، الذي تمثّل به Unity بيانات معالجات الأحداث المتسلسلة. وإذا استهدف الاستدعاء مثيلًا من `WasmBehaviour`، وجّهه المعالج إلى المكوّن البديل `WasmRuntimeBehaviour` مع تحديد اسم الدالة في سلسلة نصية. وترد التفاصيل في صفحة [إعادة توصيل أحداث Unity](unity-events-rewiring.md).

## المخرجات [#output]

| المخرج | الوصف |
|--------|-------------|
| `Assets/WasmModule.wasm` | الملف الثنائي للوحدة. يُعاد توليده عند كل بناء، فلا تودعه في المستودع ولا تعدّله يدويًا. |
| `WasmVMAnchor` على كائن GameObject الجذري | يشير إلى الوحدة في وقت التشغيل ويحمل البيانات الوصفية لمكوّنات التشغيل. |
| `{projectDirectory}/UnityEventRegister.cs` | يُعاد كتابته عند تغيّر محتواه. يسجّل المستمعين الدائمين لأحداث UnityEvent. |
| `{projectDirectory}/WasmModule.csproj` | يُعاد كتابته عند تغيّر محتواه. |

## مشكلات شائعة [#common-issues]

غالبًا ما يبقى شريط التقدّم عند 50 % أثناء التثبيت الأول لـ .NET SDK أو WASI SDK. ويشير ظهور العبارة «Installing .NET SDK» على الشريط إلى أن التنزيل ما زال جاريًا.

يظهر الخطأ `error CS0103` داخل أصناف `WasmModule` لأن عملية البناء تستخدم `Microsoft.NET.Sdk` عبر ملف csproj عوضًا عن مصرّف Unity. وتأتي أنواع مثل `UnityEngine.Object` من تجميعات التعريفات الوسيطة التي يحدّدها `WasmModule.props`، لذا يفشل تصريف الشيفرة إذا اختلفت نطاقات أسمائها عمّا تتيحه هذه التجميعات، حتى إن نجح التصريف داخل محرّر Unity.

لا تزال بعض الدوال المربوطة تطرح الاستثناء `NotImplementedException`، ومنها `Player.SetOriginPosition`، وترد قائمتها في صفحة [دوال مضيف CVR](api/cvr-bindings.md). وإذا نجح تصريف استدعاء ولم يُحدِث أثرًا داخل عنصر قابل للاستدعاء أو أفاتار، فالاستدعاء مخصّص للعوالم فقط، وهو ما يمكن التحقّق منه في صفحة [الأنواع والأعضاء المربوطة](api/bindings-surface.mdx).

## صفحات ذات صلة [#related]

تتناول صفحة [كتابة النصوص البرمجية](authoring.md) تأليف النصوص، وتشرح صفحة [دورة الحياة في وقت التشغيل](runtime-lifecycle.md) سلوك الوحدة بعد بنائها، وتبيّن صفحة [الحدود](limits.md) ما يحدث عند تجاوز الاستدعاء الوقت المسموح به.
