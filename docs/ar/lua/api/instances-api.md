---
title: "InstancesAPI"
description: "الاسم العمومي InstancesAPI لمعرفة زمن الاستجابة وحالة الاتصال وما إذا كانت الجلسة جلسة عالمك الرئيسي، وقراءة معرّف الجلسة الحالية واسمها وخصوصيتها."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

يتيح لك `InstancesAPI` معرفة زمن الاستجابة وحالة الاتصال وما إذا كانت الجلسة التي تتصل بها جلسة عالمك الرئيسي، إلى جانب معرّفها واسمها وخصوصيتها. استخدم معه [أحداث الجلسة](./events#instances-events) لتستجيب لتغيّر حالة الاتصال.

## خصائص على مستوى النوع

| الاسم | الوصف |
| --- | --- |
| `Ping : int` | زمن الاستجابة لخادم اللعبة. |
| `IsConnected : bool` | ما إذا كان اللاعب المحلي متصلًا بخادم اللعبة. |
| `IsHomeInstance : bool` | ما إذا كانت هذه الجلسة جلسة العالم الرئيسي للاعب المحلي. |
| `InstanceID : string` | معرّف الجلسة الحالية. |
| `InstanceName : string` | اسم الجلسة الحالية (اسم العرض والمعرّف). |
| `InstancePrivacy : string` | خصوصية الجلسة على هيئة سلسلة نصية، وقيمتها `Public` أو `FriendsOfFriends` أو `Friends` أو `Group` أو `EveryoneCanInvite` أو `OwnerMustInvite` أو `GroupPlus` أو `GroupPublic` (أو `Invalid` إذا كانت الخصوصية مجهولة). |
