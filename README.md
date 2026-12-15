# Mobile Advisor

منصة استشارات للهواتف تربط العملاء بخبراء، وتدعم طلب الاستشارة ومتابعتها، المحادثات المباشرة، إدارة الخبراء والهواتف، والدفع عبر Paymob.

## مكوّنات المشروع

| المسار | الوظيفة |
| --- | --- |
| `Mobile-Advisor-Front/Mobile-Advisor-Front-main` | واجهة React وTypeScript تعمل عبر Vite. |
| `Mobile-Advisor-back/WebApplicationIdentity` | واجهة ASP.NET Core API، المصادقة، SignalR، وصفحات Scalar/OpenAPI في بيئة التطوير. |
| `Mobile-Advisor-back/BLL` | منطق التطبيق وخدمات الاستشارات والمستخدمين وPaymob. |
| `Mobile-Advisor-back/DAL` | Entity Framework Core وSQL Server وIdentity وmigrations وبيانات البداية. |

تُرسل الواجهة طلباتها إلى المسار `/api/v1/app`، بينما توجد واجهات مستقلة مثل `/api/v1/experts` و`/api/v1/payments`. يستخدم الخادم SQL Server. عند بدء الخادم، يطبّق migrations تلقائيًا ويضيف الأدوار والحسابات والبيانات التجريبية إذا لم تكن موجودة. تُحفظ الملفات المرفوعة محليًا تحت `Mobile-Advisor-back/WebApplicationIdentity/App_Data`.

## المتطلبات

- .NET SDK `11.0.100` أو أحدث من سلسلة .NET 11.
- Node.js وnpm. تم التحقق محليًا باستخدام Node `24.11.0` وnpm `11.21.3`.
- نسخة SQL Server يمكن الوصول إليها من الجهاز، مثل SQL Server LocalDB أو SQL Server Express/Developer.
- ngrok عند اختبار callback الخاص بـ Paymob من جهازك.
- حساب Paymob ومفاتيح API وHMAC ومعرّفا integration وiframe لتجربة الدفع.

## الإعداد لأول مرة

نفّذ الأوامر التالية عند الحاجة من مجلد المشروع الرئيسي في PowerShell. إعدادات Development تتضمن connection string افتراضيًا لـ SQL Server LocalDB ومفتاح JWT للاستخدام المحلي فقط؛ يمكن تشغيل المشروع بهذه القيم بعد تثبيت LocalDB، أو استبدالها بالقيم المناسبة لبيئتك.

```powershell
$backendProject = ".\Mobile-Advisor-back\WebApplicationIdentity\WebApplicationIdentity.csproj"

dotnet user-secrets set "ConnectionStrings:cs" "Server=(localdb)\MSSQLLocalDB;Database=MobileAdvisorDb;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True" --project $backendProject
dotnet user-secrets set "JwtSettings:SecretKey" "<ضع هنا سرًا عشوائيًا بطول 32 بايت على الأقل>" --project $backendProject
```

خزّن connection strings الإنتاجية ومفاتيح Paymob وأي مفاتيح حقيقية عبر .NET User Secrets أو مدير أسرار بيئة النشر، ولا ترفعها إلى Git. مفتاح JWT في إعدادات Development قيمة معلنة للتطوير المحلي فقط؛ لا تشغّل هذه الإعدادات على خدمة عامة أو بيئة إنتاج.

### إعداد Paymob

أدخل بيانات حساب Paymob للاختبار في User Secrets. استخدم بيانات بيئة الاختبار التي يوفرها حسابك، ولا تخلط بيانات الاختبار ببيانات الإنتاج:

```powershell
dotnet user-secrets set "PaymobSettings:ApiKey" "<PAYMOB_API_KEY>" --project $backendProject
dotnet user-secrets set "PaymobSettings:HmacSecret" "<PAYMOB_HMAC_SECRET>" --project $backendProject
dotnet user-secrets set "PaymobSettings:IntegrationId" "<INTEGRATION_ID>" --project $backendProject
dotnet user-secrets set "PaymobSettings:IframeId" "<IFRAME_ID>" --project $backendProject
dotnet user-secrets set "PaymobSettings:NotificationUrl" "https://<NGROK_HOST>/api/v1/payments/webhook" --project $backendProject
dotnet user-secrets set "PaymobSettings:RedirectionUrl" "http://localhost:5173/home" --project $backendProject
```

`BaseUrl` و`IframeBaseUrl` لهما قيم تطوير افتراضية في إعدادات الخادم. يمكن تغييرهما من User Secrets إذا زوّدك Paymob بعناوين مختلفة. تسجيل الدخول بواسطة Google اختياري؛ عند استخدامه اضبط `Google:ClientId` على الخادم و`VITE_GOOGLE_CLIENT_ID` للواجهة.

## تشغيل المشروع

### تشغيل API

من مجلد المشروع الرئيسي:

```powershell
$backendProject = ".\Mobile-Advisor-back\WebApplicationIdentity\WebApplicationIdentity.csproj"
dotnet run --project $backendProject --launch-profile http
```

يستمع ملف launch profile عادةً على `http://localhost:5199`. عند التشغيل الأول، يحتاج الخادم إلى SQL Server متاح كي يطبّق migrations ويزرع البيانات.

### تشغيل الواجهة

افتح نافذة PowerShell ثانية:

```powershell
cd .\Mobile-Advisor-Front\Mobile-Advisor-Front-main
Copy-Item .env.example .env.local
npm ci
npm run dev
```

تحقق من أن `.env.local` يحتوي على عنوان API الصحيح:

```dotenv
VITE_API_BASE_URL=http://localhost:5199
VITE_GOOGLE_CLIENT_ID=
```

افتح `http://localhost:5173`. أعد تشغيل Vite بعد تعديل `.env.local`.

### حسابات البيانات التجريبية

يضيف `DbInitializer` حسابات تطوير عند غيابها:

| الدور | البريد | كلمة المرور |
| --- | --- | --- |
| مدير | `admin@mobileadvisor.local` | `Admin@Mobile9!` |
| عميل | `customer@mobileadvisor.local` | `Customer@Mobile9!` |
| خبير | `karim.expert@mobileadvisor.local` | `Expert@Mobile9!` |

هذه الحسابات للاستخدام المحلي فقط. غيّرها أو أزلها قبل نشر التطبيق، ولا تستخدم كلمات المرور الافتراضية على بيانات إنتاجية.

## التحقق من التشغيل

بعد تشغيل الخادمين، افتح الواجهة وتحقق من صفحة توثيق الـ API ونقطة فحص webhook:

- الواجهة: `http://localhost:5173`
- Scalar: `http://localhost:5199/scalar/v1`
- OpenAPI: `http://localhost:5199/openapi/v1.json`
- فحص webhook: `http://localhost:5199/api/v1/payments/webhook` — يعيد `available: true` إذا وصل الطلب إلى API.

أوامر فحص البناء:

```powershell
dotnet build .\Mobile-Advisor-back\WebApplicationIdentity.slnx

cd .\Mobile-Advisor-Front\Mobile-Advisor-Front-main
npm run typecheck
npm run build
```

## استقبال callbacks عبر ngrok

يحتاج Paymob إلى عنوان عام يستطيع الوصول إليه لإرسال نتيجة الدفع إلى webhook المحلي. اترك API يعمل على المنفذ `5199`، ثم شغّل ngrok في نافذة مستقلة:

```powershell
ngrok config add-authtoken "<NGROK_AUTHTOKEN>"  # مرة واحدة لكل جهاز
ngrok config check
ngrok http 5199
```

انسخ عنوان HTTPS الذي يعرضه ngrok، ثم حدّث `NotificationUrl` ليطابقه. أبقِ بقية المسار `/api/v1/payments/webhook` كما هو:

```powershell
$hookUrl = "https://<عنوان-ngrok-الحالي>/api/v1/payments/webhook"
dotnet user-secrets set "PaymobSettings:NotificationUrl" $hookUrl --project $backendProject
```

أعد تشغيل API بعد تغيير الإعداد. عنوان ngrok المجاني قد يتغير عند إعادة تشغيل النفق؛ حدّث `NotificationUrl` كل مرة يتغير فيها العنوان. أرسل callback URL نفسه إلى إعداد callback الخاص ببوابة Paymob إذا كان إعداد حسابك يتطلب تسجيله في لوحة التحكم.

تحقق من النفق بهذه الخطوات:

1. قد يعرض ngrok المجاني صفحة تحذير عند فتح الرابط في المتصفح. افحص API من PowerShell مع header تجاوز التحذير:

   ```powershell
   $hookUrl = "https://<عنوان-ngrok-الحالي>/api/v1/payments/webhook"
   Invoke-RestMethod -Uri $hookUrl -Headers @{"ngrok-skip-browser-warning"="1"}
   ```

   يجب أن يعيد الرد `available: true`. تحذير ngrok خاص بطلبات GET القادمة من متصفح؛ callbacks التي يرسلها Paymob من خوادمه لا تمر بصفحة التحذير. راجع [شرح ngrok للتحذير](https://ngrok.com/docs/faq/browser-warning).
2. افتح لوحة فحص الطلبات المحلية على `http://localhost:4040`، ثم تأكد من وصول الطلبات وتحويلها إلى المنفذ المحلي `5199`.
3. يمكن فحص حالة النفق والطلبات باستخدام واجهة ngrok المحلية على `http://127.0.0.1:4040/api`.

رد فحص الصحة يثبت أن المسار العام يصل إلى التطبيق، لكنه لا يثبت وحده صحة HMAC أو إتمام عملية دفع.

## التحقق من Paymob

التطبيق يستخدم `PaymobService` للحصول على auth token، وإنشاء order ومفتاح الدفع، ثم فتح صفحة الدفع المستضافة في Paymob. يبدأ العميل الدفع من استشارة مقبولة ومدفوعة. يرسل الخادم `NotificationUrl` إلى Paymob، ويتحقق من HMAC ومعرّف integration ومبلغ العملة في callback قبل تحديث حالة الدفع. رجوع المتصفح من صفحة Paymob للواجهة لا يُعد تأكيدًا للدفع؛ نتيجة webhook الموثقة هي التي تحدّث الحالة.

ابدأ بفحص الاتصال والمفتاح دون إنشاء عملية شراء: يرسل Paymob auth token عند `POST https://accept.paymob.com/api/auth/tokens`. يوجد شرح رسمي في [توثيق Paymob لإنشاء auth token](https://developers.paymob.com/paymob-docs/developers/authentication-request-generate-auth-token-1). بعد ذلك لاختبار دورة الدفع كاملة:

1. استخدم مفاتيح وintegration وiframe للاختبار من لوحة Paymob.
2. سجّل الدخول بحساب العميل المحلي، واطلب استشارة مدفوعة.
3. اقبل الاستشارة من حساب الخبير، ثم وافق على السعر وابدأ الدفع من حساب العميل.
4. أكمل معاملة الاختبار في صفحة Paymob.
5. تحقق من وصول `POST /api/v1/payments/webhook` إلى ngrok، ومن رد ناجح، ومن تحديث حالة الدفع في الواجهة.

تحقق دائمًا من callback باستخدام HMAC؛ راجع [شرح Paymob الرسمي لـ HMAC](https://developers.paymob.com/paymob-docs/developers/webhook-callbacks-and-hmac/hmac) و[توثيق callbacks للمعاملات](https://developers.paymob.com/paymob-docs/developers/webhook-callbacks-and-hmac/transaction-callbacks). يمكن متابعة الطلبات وإعادة تشغيلها من [واجهة فحص ngrok](https://ngrok.com/docs/gateway/agent/web-inspection-interface). لا تستخدم بيانات بطاقة أو مفاتيح إنتاج لإجراء تجربة محلية.

## ملاحظات وحل مشاكل شائعة

- **فشل بدء API أو migrations:** تأكد من تشغيل SQL Server ومن صحة `ConnectionStrings:cs`، ثم أعد تشغيل API. يتوقف التطبيق عند فشل اتصال قاعدة البيانات.
- **المنفذ 5199 مستخدم:** أوقف نسخة API التي تستمع عليه أو اختر منفذًا آخر وحدّث `VITE_API_BASE_URL` وعناوين CORS و`NotificationUrl`.
- **طلبات المتصفح محجوبة:** الإعداد الافتراضي يسمح بـ `http://localhost:5173` و`http://127.0.0.1:5173`. أضف عنوان الواجهة الجديد إلى `Cors:AllowedOrigins` على الخادم.
- **Google Sign-In لا يعمل:** يلزم ضبط `Google:ClientId` على الخادم و`VITE_GOOGLE_CLIENT_ID` في الواجهة. باقي تسجيل الدخول بالبريد وكلمة المرور لا يحتاج Google.
- **Paymob لا يرسل callback:** تحقق من أن ngrok ما زال يعمل، وأن `NotificationUrl` يحمل عنوان النفق الحالي والمسار الصحيح، وافحص الطلب في لوحة ngrok وHMAC secret وintegration ID.
- **صفحة Scalar غير متاحة:** Scalar وOpenAPI مفعّلان في بيئة `Development`؛ شغّل API باستخدام ملف `http` أعلاه.

للنشر، استخدم قاعدة بيانات وتخزين ملفات دائمين، أسرارًا من مدير أسرار الخادم، إعدادات CORS وعناوين callback خاصة بالنشر، وحسابات Paymob الملائمة للبيئة. لا تستخدم حسابات seed أو إعدادات التطوير في الإنتاج.
