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

---

## إيقاف التشغيل
لإيقاف الحاويات:
docker compose down
لإيقاف الحاويات وحذف بيانات قاعدة البيانات التجريبية بالكامل:
docker compose down -v


## Staging Environment & Deployment

- Configuration File: docker-compose.staging.yml (runs AlNawras.Api with ASPNETCORE_ENVIRONMENT=Staging alongside MySQL 8.0).
- GitHub Environment: staging (triggered automatically on pushes to main after the build job succeeds).
- Secrets & Variables: Managed securely via GitHub Environment Secrets (MYSQL_ROOT_PASSWORD, MYSQL_DATABASE, MYSQL_USER, MYSQL_PASSWORD, and ConnectionStrings__DefaultConnection) — no credentials are hardcoded in the repository.
- Healthcheck Endpoint: /health (verified via curl -fsS <STAGING_URL>/health).

### Declared Blocker (عائق معلن)
- Status: Live Staging deployment is currently blocked due to the unavailability of a hosted server/VPS.
- Required to Unblock:
  1. Hosting / VPS: A Linux server (e.g., Ubuntu) with Docker and Docker Compose installed, exposing port 80/443 (or 8080).
  2. Domain & Access: A staging subdomain (e.g., staging-api.alnawras.example) with HTTPS/reverse-proxy access restricted to authorized team members.
  3. Deployment Credentials: SSH access credentials (STAGING_HOST, STAGING_USER, STAGING_SSH_KEY) and the STAGING_URL variable configured in the staging GitHub Environment.
 
---
## CI/CD Pipeline Proof

### 1. Successful CI & Staging Validation Run (main branch)
- Run URL:[<img width="1820" height="811" alt="image" src="https://github.com/user-attachments/assets/c2c78f0e-a127-4662-8242-ab178ba76ead" />
]

 ### 2. Intentional Failure Proof (ci/failure-proof branch)
- Run URL:[<img width="1776" height="916" alt="image" src="https://github.com/user-attachments/assets/600e5bc1-a8f4-4228-92ab-fcd185901f0c" />
]
