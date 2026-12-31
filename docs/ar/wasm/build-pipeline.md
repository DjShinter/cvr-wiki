---
title: عملية البناء
description: "ما يحدث لنصوص WASM عند Build & Test أو Build & Upload، وما يُثبّت في البناء الأول، وقراءة أخطاء البناء، والبناء بإعدادَي Debug وRelease."
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "6bd203f7a9c0"
---

يصرّف CCK النصوص البرمجية في كل عملية بناء لعالم أو عنصر قابل للاستدعاء أو أفاتار، سواء استُخدم زر Build & Test أم Build & Upload في لوحة تحكّم CCK. وتشمل هذه الصفحة خطوات بناء النصوص البرمجية، والأدوات التي تُثبّت أول مرة، وكيفية قراءة أخطاء البناء، وإعدادات مكوّن CCK Wasm Project Descriptor.

## خطوات البناء [#what-happens-when-you-build]

يعمل CCK على نسخة من المحتوى، فيحتفظ المشهد بنصوصه البرمجية وإعداداته.

1. يجمع جميع مكوّنات النصوص البرمجية في المحتوى على الكائنات النشطة وغير النشطة، بالإضافة إلى النصوص المدرجة في Included Scripts على المكوّن الواصف للمشروع.
2. يحفظ قيم حقول كل نص برمجي من لوحة Inspector (انظر [التسلسل](serialization.md)) ويعيد توجيه استدعاءات UnityEvent التي تستهدف تلك النصوص (انظر [استدعاء النصوص البرمجية من أحداث Unity](unity-events-rewiring.md)).
3. يثبّت أدوات البناء إذا كانت غير موجودة أو كانت إصداراتها قديمة.
4. يصرّف جميع ملفات النصوص البرمجية التي جمعها ضمن وحدة واحدة. يعرض شريط التقدّم "Compiling Wasm" و"Compiling Scripts".
5. يستورد الناتج باسم `Assets/WasmModule.wasm` ("Importing Compiled Wasm Module") ويضمّه إلى حزمة المحتوى.

يتخطّى CCK التصريف عند بناء محتوى بلا نصوص برمجية. وبعد نجاح البناء، يشغّل Build & Test لعبة ChilloutVR بالمحتوى محليًا، بينما ينتقل Build & Upload إلى مرحلة الرفع.

## البناء الأول [#the-first-build]

ينزّل CCK ثلاث أدوات إلى مجلد CVRBuildTools عند البناء أول مرة على الجهاز، ويعيد استخدامها في كل عملية بناء لاحقة.

| المجلد | المحتويات | مصدر التنزيل |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114، وهو المصرّف | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0، مجموعة أدوات بناء WebAssembly | `github.com` |
| `CCKWasmModule` | وحدة CCK WASM 0.0.86، التي توفّر واجهات Unity وCVR البرمجية التي تعتمد عليها النصوص عند التصريف | `files.chilloutvr.net` |

يقع المجلد في `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools` على Windows وفي `~/.local/share/ChilloutVR/CVRBuildTools` على Linux. ويعرض شريط التقدّم أثناء التنزيل "Installing .NET SDK" و"Installing WASI SDK" و"Installing CCK Wasm Module". وعند التصريف أول مرة، تُنزّل أيضًا حزم المصرّف، ومنها مصرّف WebAssembly من مصدر الحزم `dotnet-experimental` التابع لـ Microsoft على `pkgs.dev.azure.com`، وبقية الحزم من `nuget.org`. لذا يستغرق البناء الأول بضع دقائق ويتطلّب اتصالًا بالإنترنت يتيح الوصول إلى كلا المصدرين. وعندما يحدّد تحديث CCK إصدارات أحدث، ينزّلها البناء التالي من جديد. ولا يثبّت CCK الأدوات إلا في محرّر Unity على Windows وLinux.

عند فشل التثبيت، تعرض نافذة Console الرسالة `Failed to install .NET SDK 10.0.100-preview.5.25277.114` أو `Failed to install WASI SDK 25.0` أو `Failed to install latest CCK Wasm Module` مع سبب الفشل. يلزم عندئذ التحقّق من إمكانية وصول المحرّر إلى المضيفين المذكورين أعلاه، وحذف مجلد الأداة التي تعذّر تثبيتها داخل CVRBuildTools، ثم إعادة البناء. وإذا فشل التصريف الأول أثناء استعادة الحزم، يلزم التحقّق أيضًا من إمكانية الوصول إلى `pkgs.dev.azure.com` و`nuget.org`.

## موضع ظهور أخطاء البناء [#where-build-errors-appear]

تظهر أخطاء المصرّف في نافذة Console في Unity على هيئة أسطر حمراء، لكل مشكلة سطر بالصيغة الآتية.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

يحدّد الجزء السابق لـ `: error` الملف ورقم السطر والعمود، ويليه معرّف الخطأ ورسالته. ثم يتوقّف البناء بالاستثناء `WasmCompilationException` الذي يكرّر مخرجات المصرّف، ويظهر مربع حوار بعنوان "Script Compilation Failed" لا يتضمّن سوى عبارة "Check logs for more info"، لذا يلزم الرجوع إلى الأسطر الحمراء أعلاه. ولا توقف أسطر التحذير الصفراء البناء.

يصرّف Unity النصوص البرمجية أيضًا، اعتمادًا على واجهته البرمجية الكاملة. أما تصريف WASM فيعتمد على وحدة CCK WASM الأصغر، لذا قد يفشل تصريف شيفرة يقبلها Unity، وغالبًا ما يظهر الخطأ `CS0103` أو `CS0246` عند استخدام نوع أو عضو غير متاح في البيئة المعزولة. وتشير بعض الأخطاء إلى ملفات تولّدها عملية البناء، مثل `Door.WasmBehaviour.g.cs`، ويعود سببها إلى تعريفات النص البرمجي، مثل حقل `public readonly` (الخطأ `CS0192`) أو دالة حدث من نوع `private` في صنف أساسي (الخطأ `CS0122`). وتشرح صفحة [أخطاء المصرّف وتنقيح الأخطاء](errors-and-debugging.md) المعرّفات الشائعة، كما تعرض [أداة التحقق من النصوص البرمجية](validator.mdx) الأخطاء نفسها دون الحاجة إلى البناء في Unity.

إذا نجح التصريف وتعذّر استيراد الوحدة، يتوقّف البناء بالاستثناء `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.`

## إعدادا البناء Debug وRelease [#debug-and-release-builds]

| إعداد البناء | متى يُستخدم | النتيجة |
| --- | --- | --- |
| Release | Build & Test وBuild & Upload ما لم يُفعّل Enable Debugging | وحدة أصغر وأسرع. لا تتضمّن رسالة الاستثناء تتبّع مكدّس الاستدعاءات. |
| Debug | عند تفعيل Enable Debugging في المكوّن الواصف للمشروع، ودائمًا في وضع اختبار CCK داخل المحرّر | وحدة أكبر وأبطأ. يسرد سجلّ الاستثناء الذي يكتبه النص البرمجي كل دالة مرّ بها التنفيذ مع اسم الملف ورقم السطر، ويعرض التعليمة التي كانت تُنفّذ هناك. |

يغيّر إعداد Debug سلوكًا ملحوظًا في معالجة الاستثناءات. فكل استثناء يُطرح داخل كتلة `try` يصل إلى عبارات `catch` مغلّفًا داخل استثناء آخر، ويكون الاستثناء الأصلي في `InnerException`. لذا لا تتطابق عبارة تحدّد نوع الاستثناء، مثل `catch (FormatException)`، مع الاستثناء المُغلّف في بناء Debug، ولا تكون قيمة `Message` للاستثناء الخارجي هي الرسالة الأصلية. ويمكن التقاط `Exception` وقراءة `e.GetBaseException()` للحصول على الاستثناء نفسه في إعدادَي البناء (انظر [كيفية تشغيل النصوص البرمجية](architecture.md#when-your-script-throws)).

يُفعّل Enable Debugging أثناء البحث عن سبب الاستثناء، ثم يُعطّل قبل الرفع.

## الاستبطان [#reflection]

تُبنى الوحدة بعد حذف البيانات الوصفية للاستبطان لتقليل حجمها، لذا لا تعمل الاستدعاءات `Type.GetType` و`GetMethod` و`Activator.CreateInstance` وما شابهها. ويتيح Enable Reflection في المكوّن الواصف للمشروع الاحتفاظ بهذه البيانات مقابل زيادة كبيرة في حجم الوحدة.

## المكوّن الواصف للمشروع [#project-descriptor]

مكوّن CCK Wasm Project Descriptor اختياري. يُضاف عند الحاجة إلى أحد إعداداته إلى جذر المحتوى، أي الكائن الذي يحمل مكوّن CVR World أو CVR Spawnable أو CVR Avatar، من خلال Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor. يبقى المكوّن في المحرّر ولا يُرفع مع المحتوى.

| الحقل | الوظيفة |
| --- | --- |
| Enable Debugging | بناء وحدة بإعداد Debug (انظر أعلاه). |
| Enable Reflection | الاحتفاظ بالبيانات الوصفية للاستبطان في الوحدة. |
| Included Scripts | ملفات نصوص برمجية تُصرّف ضمن الوحدة حتى في غياب أي كائن يحملها في المحتوى. لكل إدخال خانة اختيار لتعطيله. |
| Project Defines | رموز تصريف إضافية لاستخدامها مع `#if`، ولكل منها خانة اختيار. |
| External Project Path | مجلد يحتوي على مشروع C# مخصّص لبنائه عوضًا عن المشروع المولّد (انظر أدناه). |

يُستخدم Included Scripts للأصناف المساعدة التي لا تُستخدم كمكوّنات. وتطرح إضافة أصناف النصوص البرمجية المخصّصة في وقت التشغيل عبر `AddComponent<T>()` استثناءً في نسخة اللعبة الحالية، لذا تُضاف هذه النصوص إلى الكائنات مسبقًا. ويمكن إضافة النصوص بسرعة بتحديدها في نافذة Project واختيار Assets > ChilloutVR > Add To Wasm Project Descriptor، ثم تحديد المحتوى. ويضيف CCK المكوّن الواصف إذا لم يكن موجودًا.

ينقّي CCK رموز Project Defines بحيث لا تتضمّن سوى الحروف والأرقام والشرطات السفلية. يلزم بدء كل رمز بحرف أو شرطة سفلية، لأن CCK الحالي إذا اضطرّ إلى حذف محارف من بداية الرمز، حذف العدد نفسه من المحارف من نهايته أيضًا. وترد رموز أنواع المحتوى التي تضيفها عملية البناء تلقائيًا في قسم [رموز التصريف](authoring.md#compile-defines).

## مسار المشروع الخارجي [#external-project-path]

يُضبط External Project Path عند الحاجة إلى حزم NuGet أو تنظيم مخصّص للمشروع. ويشغّل CCK عندئذ الأمر `dotnet publish` في ذلك المجلد عوضًا عن توليد مشروع. ولا يضيف نصوص المشهد البرمجية إلى ذلك المشروع. وتعتمد استعادة الحزم على إعدادات NuGet الخاصة بالمشروع، إلى جانب المصدرين اللذين يضيفهما `WasmModule.props`، وهما `nuget.org` ومصدر الحزم `dotnet-experimental` على `pkgs.dev.azure.com`. وقبل كل بناء، يكتب CCK الملف `UnityEventRegister.cs` في المجلد، ويتوقّع بعد البناء وجود الوحدة في `Assets/WasmModule.wasm` ضمن مشروع Unity.

لذا يجب أن يستورد المشروع ملف `WasmModule.props` الخاص بوحدة CCK WASM، ويحتفظ باسم التجميعة `WasmModule`، ويضبط `WasmOutputPath` على مجلد `Assets` في مشروع Unity، ويعرّف رمز نوع المحتوى، ويصرّف `UnityEventRegister.cs` مع أصناف النصوص البرمجية التي يستخدمها المحتوى بالضبط. وترقّم عملية البناء الأصناف بحسب أسمائها، لذا يؤدّي وجود صنف `WasmBehaviour` إضافي في المشروع لا يستخدمه المحتوى إلى إنشاء اللعبة نصوصًا برمجية غير المقصودة.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{your Unity project}/Assets/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_WORLD</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="{your Unity project}/Assets/Scripts/World/*.cs" />
    <PackageReference Include="{package}" Version="{version}" />
  </ItemGroup>
  <Import Project="{CVRBuildTools}/CCKWasmModule/WasmModule.props" />
</Project>
```

يطلب زر Generate Project تحديد مجلد ويكتب فيه ملف `WasmModule.csproj` أوليًا مع ضبط مسار المخرجات والاستيراد مسبقًا والإبقاء على الاستبطان مفعّلًا، دون رمز لنوع المحتوى أو قائمة بالنصوص البرمجية. ويصرّف المشروع الذي لا يتضمّن قائمة بالنصوص البرمجية كل ملف بامتداد `.cs` في مجلده، بما فيه `UnityEventRegister.cs`.

## Verbose Wasm Build [#verbose-wasm-build]

تضمّ علامة التبويب Settings في لوحة تحكّم CCK خيار Verbose Wasm Build. وعند تفعيله، يظهر كل سطر من مخرجات المصرّف في نافذة Console ويكتب المصرّف سجلّ بناء ثنائيًا (`msbuild.binlog`) في مجلد المشروع. ويقع المشروع المولّد في `Library/CCKWasmBuilds/` داخل مشروع Unity، في مجلد يحمل المعرّف الذي يخصّصه CCK لكل محتوى.

## مخرجات البناء [#build-output]

| المخرج | ملاحظات |
| --- | --- |
| `Assets/WasmModule.wasm` | وحدة آخر محتوى جرى بناؤه. تستبدلها كل عملية بناء، لذا ينبغي تجنّب تعديلها أو حفظها في نظام التحكّم في الإصدارات. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | المشروع المولّد. لا يُعاد كتابته إلا عند تغيّر محتواه. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | ملف يولّد من حقول UnityEvent في النصوص البرمجية. لا يُعاد كتابته إلا عند تغيّره. |

## صفحات ذات صلة [#related]

تشرح صفحة [كتابة النصوص البرمجية](authoring.md) طريقة كتابتها، وتتناول صفحة [أخطاء المصرّف وتنقيح الأخطاء](errors-and-debugging.md) معرّفات الأخطاء وسجلّ اللعبة، وتوضّح صفحة [استكشاف الأخطاء وإصلاحها](troubleshooting.md) مشكلات البناء الأول الشائعة.
