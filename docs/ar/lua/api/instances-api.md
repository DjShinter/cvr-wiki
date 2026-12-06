---
title: "InstancesAPI"
description: "الاسم العمومي InstancesAPI لإتاحة زمن الاستجابة وحالة الاتصال ومعرّف الجلسة الحالية واسمها وخصوصيتها، وبيان ما إذا كانت جلسة العالم الرئيسي للاعب."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

يعرض `InstancesAPI` زمن الاستجابة وحالة الاتصال بالجلسة الحالية ومعرّفها واسمها وخصوصيتها، ويبيّن ما إذا كانت جلسة العالم الرئيسي للاعب المحلي. ويمكن استخدامه مع [أحداث الجلسة](./events#instances-events) ليستجيب النص البرمجي لتغيّر حالة الاتصال.

## خصائص على مستوى النوع [#static-properties]

| الاسم | الوصف |
| --- | --- |
| `Ping : int` | زمن استجابة خادم اللعبة. |
| `IsConnected : bool` | حالة اتصال اللاعب المحلي بخادم اللعبة. |
| `IsHomeInstance : bool` | يبيّن ما إذا كانت الجلسة الحالية هي جلسة العالم الرئيسي للاعب المحلي. |
| `InstanceID : string` | معرّف الجلسة الحالية. |
| `InstanceName : string` | اسم الجلسة الحالية، ويضمّ اسم العرض والمعرّف. |
| `InstancePrivacy : string` | إعداد خصوصية الجلسة في سلسلة نصية تحمل إحدى القيم `Public` أو `FriendsOfFriends` أو `Friends` أو `Group` أو `EveryoneCanInvite` أو `OwnerMustInvite` أو `GroupPlus` أو `GroupPublic`، وتكون `Invalid` إذا تعذّر تحديد الإعداد. |
