# AlNawras API

واجهة برمجة تطبيقات (RESTful Web API) مبنية باستخدام ASP.NET Core (.NET 9) وقاعدة بيانات MySQL 8.0 مع دعم التشغيل الكامل عبر Docker.

---

## المتطلبات الأساسية (Prerequisites)
- [.NET 9 SDK](https://microsoft.com) (الإصدار المثبت في global.json)
- [Docker Desktop](https://docker.com) (مع دعم Docker Compose)

---

## خطوات التثبيت والتشغيل

### 1. استنساخ المستودع (Clone)
git clone <رابط-المستودع-على-GitHub>
cd AlNawras.Api
### 2. إعداد متغيرات البيئة
انسخي ملف المثال .env.example إلى ملف جديد باسم .env وعدّلي القيم إذا لزم الأمر:
cp .env.example .env
### 3. بناء وتشغيل الحاويات عبر Docker
docker compose up --build
*(للتشغيل في الخلفية: docker compose up -d --build)*

### 4. تطبيق الترحيلات (Database Migrations)
في حال عدم تطبيقها تلقائياً عند التشغيل، نفذي الأمر التالي لتحديث قاعدة البيانات:
dotnet ef database update --project AlNawras.Api
---

## التحقق من عمل التطبيق
- فحص الجاهزية (Health Check): افتحي الرابط http://localhost:8080/health (يجب أن يعيد Healthy).
- توثيق الواجهة (OpenAPI / Swagger): متاح في بيئة التطوير عبر http://localhost:8080/openapi/v1.json.
## CI/CD Pipeline Proof
- Failed Run URL: [
- <img width="1776" height="916" alt="image" src="https://github.com/user-attachments/assets/94634dea-d6a7-4ead-be31-d06a58d47d45" /> 
]
---

## إيقاف التشغيل
لإيقاف الحاويات:
docker compose down
لإيقاف الحاويات وحذف بيانات قاعدة البيانات التجريبية بالكامل:
docker compose down -v
