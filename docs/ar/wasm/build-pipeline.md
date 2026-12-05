---
title: عملية البناء
description: كيف يحوّل CCK نصوص C# البرمجية إلى وحدة .wasm باستخدام NativeAOT في الإصدار التجريبي من .NET 10 وWASI SDK 25 ووحدة CCK WASM 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

كلما بنيت شخصية افتراضية أو عنصرًا قابلًا للاستدعاء أو عالمًا باستخدام CCK، يجمع `WasmBuildProcessor` كل مكوّن `WasmBehaviour` وكل نص برمجي في `CCKWasmProjectDescriptor.includedScripts`، ثم يولّد ملف `WasmModule.csproj` ويشغّل عليه `dotnet publish`. يُحفظ الملف الناتج `Assets/WasmModule.wasm` في مكوّن `WasmVMAnchor` على الكائن الجذري. تُنزّل أدوات البناء (الإصدار التجريبي من .NET 10 SDK وWASI SDK 25 ووحدة CCK WASM 0.0.86) عند أول استخدام إلى `ChilloutVR/CVRBuildTools/` داخل مجلد بيانات التطبيقات المحلية.

## إصدارات الأدوات المثبّتة

تُحدَّد الإصدارات بثوابت في `WasmBuildUtility`.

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

## موقع تثبيت الأدوات

تُثبّت الأدوات في `ChilloutVR/CVRBuildTools/` داخل `Environment.SpecialFolder.LocalApplicationData`، أي `%LOCALAPPDATA%` على Windows.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

تتحقّق كل من `EnsureDotnetInstalled` و`EnsureWasiInstalled` و`EnsureCCKWasmModuleInstalled` في `WasmBuildUtility` من الإصدار المثبّت وتُنزّل الإصدار المحدّد إذا اختلف عنه. يُنزّل .NET SDK عبر النص البرمجي الرسمي `dotnet-install.ps1` أو `dotnet-install.sh` ‏(x64)، ويُنزّل WASI SDK من إصدارات `github.com/WebAssembly/wasi-sdk`، وتُنزّل وحدة CCK WASM في ملف `release-0.0.86.zip` من `files.chilloutvr.net/wasm_module/`. إذا فعّلت إعداد المحرّر `UseDevWasmModule`، يتخطّى CCK تنزيل الوحدة ويستورد ملف csproj الوحدة `CCKWasmModule-dev` بدلًا منها.

## ملف csproj المُولّد

في المسار المعتاد الذي يكون فيه `externalProjectPath` فارغًا، تكتب `WasmBuildUtility.GenerateCsproj` ملف المشروع الآتي.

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

تأتي معظم الإعدادات من استيراد `WasmModule.props`. يشمل ذلك إطار العمل المستهدف لـ WASI/WASM ومعرّف بيئة التشغيل RID، والتجميعات التي تحتوي على التعريفات الوسيطة لأنواع Unity وواجهات CVR البرمجية المتاحة، وخيارات ILC، ومسار الإخراج `{WasmOutputPath}WasmModule.wasm`.

## العثور على النصوص البرمجية

تعمل `WasmBuildProcessor.BuildScripts` عند استدعاء `OnPreProcess{Avatar|Spawnable|World}` وتنفّذ الخطوات الآتية.

1. تفحص كل مكوّن `WasmBehaviour` في التسلسل الهرمي الحالي. تضيف مسار `MonoScript` الخاص به إلى مجموعة الملفات المطلوب تصريفها، وتضع مكانه مكوّن `WasmRuntimeBehaviour` باستخدام `CCKCommonTools.AddComponentInPlace` (مع نسخ `enabled` وبيانات الحقول المحفوظة بالتسلسل). ثم تزيل المكوّن الأصلي بعد تحديث المراجع وإعادة توصيل أحداث UnityEvents.
2. تفحص `CCKWasmProjectDescriptor.includedScripts` وتضيف مسار ملف كل `MonoScript`، مع تخطّي الأنواع المجرّدة وأي نوع لا يرث من `WasmBehaviour`.
3. تستخدم الاستبطان لفحص كل نوع عثرت عليه. تبحث `ScanForUnityEvents` عن دالة يطابق اسمها اسم كل علم في التعداد `UnityEvents` وتضبط البت المقابل عند العثور عليها. وتفعل `ScanForGameEvents` الشيء نفسه مع `GameEvents`. تُحفظ النتيجة في `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. ترتّب الأصناف حسب `WasmBuildUtility.GetHash` (قيمة تجزئة FNV-1a لاسم الصنف) وترقّمها بدءًا من 0. يُستخدم هذا الفهرس بوصفه `behaviourId`.
5. تولّد `UnityEventRegister.cs` من `UnityEventSerializationContext` وتضعه بجانب ملف csproj. يسجّل هذا الملف كل مستمع دائم للأحداث عُثر عليه في المشهد.
6. تشغّل `dotnet publish -c Release`، أو تستخدم `-c Debug` عند تنقيح الأخطاء أو في Play Mode، وتضيف `--source https://api.nuget.org/v3/index.json` للمشروع المُولّد. تقرأ المخرجات القياسية ومخرجات الأخطاء القياسية سطرًا سطرًا. تستخدم `Debug.LogWarning` للسطور التي تحتوي على `: warning `، و`Debug.LogError` للسطور التي تحتوي على `: error `، وتسجّل بقية السطور باستخدام `Debug.Log` عند تفعيل التسجيل المفصّل للبناء. إذا ظهر سطر خطأ أو كان رمز الخروج غير صفري، تفشل عملية البناء مع استثناء `WasmCompilationException`.
7. تستورد الملف الناتج `Assets/WasmModule.wasm` (تطلق عملية البناء استثناء `FileNotFoundException` إذا كان الملف مفقودًا أو تعذّر استيراده). تضيف `WasmVMAnchor` إلى الكائن الجذري إذا لم يكن موجودًا، ثم تضبط `moduleAsset` و`behaviourInfos` واتحاد جميع قيم `definedGameEvents` و`bindingVersion` ‏(`WasmBuildProcessor.CurrentBindingInterfaceVersion`، وقيمته الحالية `1`).

إذا لم تعثر على أي مسار لنص برمجي، يتوقّف معالج البناء قبل التصريف ويخرج المحتوى بلا وحدة.

## مجلد المشروع

عندما لا تستخدم مشروعًا خارجيًا، تجد المشروع المُولّد في `Library/CCKWasmBuilds/{localEditorIdentifier}/` داخل مشروع Unity. لا تُعاد كتابة ملف csproj وملف `UnityEventRegister.cs` إلا عند تغيّر محتواهما، ما يسمح للبناء التزايدي بإعادة استخدام النتائج عندما لا يتغيّر شيء.

## وحدات العناصر القابلة للاستدعاء والشخصيات الافتراضية

تجري عملية البناء بالطريقة نفسها لجميع أنواع المحتوى، باستثناء رمز التصريف `CVR_SCRIPTING_CONTEXT_*`. يظهر الفرق عند التحميل، إذ تستخدم وحدات العوالم رابط العوالم، وتستخدم وحدات العناصر القابلة للاستدعاء والشخصيات الافتراضية رابط العناصر. إذا استدعت وحدة عنصر أو شخصية افتراضية واجهات برمجية مخصّصة للعوالم فقط، تُبنى الوحدة وتُحمّل كالمعتاد، لكن تلك الاستدعاءات لا تفعل شيئًا. تجد السبب في [قسم الرابطين في صفحة البنية](architecture.md#two-linkers-world-and-prop).

## مسار المشروع الخارجي

إذا ضبطت `CCKWasmProjectDescriptor.externalProjectPath`، تتخطّى عملية البناء توليد ملف csproj وتشغّل `dotnet publish` على مشروعك. استخدم هذا المسار إذا احتجت إلى حزم NuGet (أضف أسطر `<PackageReference>` بنفسك)، أو أردت تنظيم المجلدات بطريقتك، أو أردت استخدام مشروع وحدة WASM مع أدوات خارج Unity. ينشر CCK مشروعك من دون الوسيطة `--source`، فتأتي الحزم من المصادر التي عيّنتها في إعدادات NuGet. أما المشروع المُولّد فيسترجع الحزم دائمًا من nuget.org.

قبل تشغيل `dotnet`، يزيل CCK متغيّر `MSBuildSDKsPath` من البيئة التي ترثها العملية من المحرّر، حتى لا يغيّر مسار SDK مضبوط في موضع آخر على جهازك مسار البناء.

## الفرق بين Debug وRelease

| الإعداد | متى يُستخدم | الأمر | النتيجة |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` وخارج Play Mode | `dotnet publish -c Release` | ملف `.wasm` أصغر وأسرع يخلو من معلومات تنقيح الأخطاء. |
| Debug | `enableDebugging == true` أو في Play Mode | `dotnet publish -c Debug` | ملف `.wasm` أكبر يحتوي على أقسام DWARF. يتيح خيار Wasmtime ‏`WithDebugInfo(true)` في إعدادات `WasmManager` الاستفادة من تتبّع مكدّس الاستدعاءات. |

يضيف `CCKEditorPrefs.WasmVerboseBuild` الخيار `-bl` (سجل ثنائي) إلى أمر النشر ويسجّل كل سطر من المخرجات باستخدام `Debug.Log`.

## الاستبطان

يضبط ملف csproj افتراضيًا الخاصية `<IlcDisableReflection>true</IlcDisableReflection>` ليحذف ILC جداول البيانات الوصفية للاستبطان. يبقى حجم الوحدة صغيرًا، لكن أي مسار في الشيفرة يستخدم الاستبطان لفحص الأنواع يتعطّل. فعّل `CCKWasmProjectDescriptor.enableReflection` لإزالة هذه الخاصية ونشر وحدة تدعم الاستبطان بالكامل، مع زيادة كبيرة في حجم الملف.

## إعادة توصيل أحداث Unity

أثناء `BuildScripts`، يفحص المعالج أيضًا كل `SerializedProperty` من نوع `PersistentCall`، وهو النوع الذي يحفظ فيه Unity بيانات معالجات الأحداث بالتسلسل. إذا كان الاستدعاء يستهدف مثيلًا من `WasmBehaviour`، يعيد المعالج توجيهه إلى المكوّن البديل `WasmRuntimeBehaviour` مع تمرير اسم الدالة كسلسلة نصية. تجد التفاصيل في [إعادة توصيل أحداث Unity](unity-events-rewiring.md).

## المخرجات

| المخرج | الوصف |
|--------|-------------|
| `Assets/WasmModule.wasm` | الملف الثنائي للوحدة. يُعاد توليده عند كل بناء، فلا تودعه في المستودع ولا تعدّله يدويًا. |
| `WasmVMAnchor` على كائن GameObject الجذري | يشير إلى الوحدة في وقت التشغيل ويحمل البيانات الوصفية لمكوّنات التشغيل. |
| `{projectDirectory}/UnityEventRegister.cs` | يُعاد كتابته عند تغيّر محتواه. يسجّل المستمعين الدائمين لأحداث UnityEvent. |
| `{projectDirectory}/WasmModule.csproj` | يُعاد كتابته عند تغيّر محتواه. |

## مشكلات شائعة

إذا توقّف تقدّم البناء عند 50 %، فالسبب عادةً هو تثبيت .NET SDK أو WASI SDK للمرة الأولى. افحص النص على شريط التقدّم. إذا ظهر "Installing .NET SDK"، فما زال التنزيل جاريًا.

يظهر الخطأ `error CS0103` في أصناف `WasmModule` لأن ملف csproj يستخدم `Microsoft.NET.Sdk` في البناء، بينما يستخدم المحرّر مصرّف Unity. تأتي أنواع مثل `UnityEngine.Object` من التجميعات التي يحدّدها `WasmModule.props` وتحتوي على تعريفاتها الوسيطة. إذا كانت نطاقات الأسماء في شيفرتك لا تطابق ما تتيحه تلك التعريفات، يفشل التصريف هنا حتى لو نجح في محرّر Unity.

لا تزال بعض عمليات الربط تطلق استثناء `NotImplementedException`، مثل `Player.SetOriginPosition`. تجدها في [دوال مضيف CVR](api/cvr-bindings.md). وإذا نجح تصريف استدعاء لكنه لم يفعل شيئًا على عنصر قابل للاستدعاء أو شخصية افتراضية، فهو مخصّص للعوالم فقط. يمكنك التحقّق من ذلك في [الأنواع والأعضاء المربوطة](api/bindings-surface.mdx).

## صفحات ذات صلة

تشرح صفحة [كتابة النصوص البرمجية](authoring.md) كيف تكتب نصوصك، وتبيّن [دورة الحياة في وقت التشغيل](runtime-lifecycle.md) ما تفعله الوحدة بعد بنائها، وتوضّح [الحدود](limits.md) ما يحدث عندما يستغرق استدعاء وقتًا أطول من المسموح به.
