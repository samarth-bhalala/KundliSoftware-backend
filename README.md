# Kundli order API

A layered ASP.NET Core API for collecting birth details and paid Kundli orders. The owner creates and sends the PDF manually; this service never generates PDFs.

## Configuration
Use environment variables (`__` separates sections) or `dotnet user-secrets`; do not commit secrets.

- `ConnectionStrings__Default`: SQL Server connection string.
- Product prices are stored in SQL Server and managed by admins; clients never submit an amount.
- `Razorpay__KeyId`, `Razorpay__KeySecret`, `Razorpay__WebhookSecret`.
- `Jwt__SigningKey`: long random signing key.
- `Admin__PasswordHash`: ASP.NET Core `PasswordHasher` hash (generate with a small one-off console program using `PasswordHasher<object>`).
- `Cors__Origins__0`: Angular origin.
- `WhatsApp__AccessToken`, `WhatsApp__PhoneNumberId`, `WhatsApp__OwnerNumber`, optional `WhatsApp__TemplateLanguage`.
- `Smtp__Host`, `Smtp__Port`, `Smtp__Username`, `Smtp__Password`, `Smtp__From`, `Smtp__OwnerEmail`. Customer sign-in codes are sent to the customer's checkout email using the same SMTP settings.
- `PdfStorage__Provider=Local` for development, or `PdfStorage__Provider=AzureBlob`, `PdfStorage__AccountUrl`, and `PdfStorage__ContainerName` for deployment. Azure Blob access uses the app's managed identity; keep the container private and grant it the `Storage Blob Data Contributor` role.

For production, configure all required settings in the host's secret store/environment, including a 32-byte-or-longer JWT signing key, admin username/password hash, Razorpay credentials, SMTP settings, Azure Blob settings, and HTTPS frontend origins in `Cors__Origins__0`. The app rejects incomplete production configuration, disables Swagger outside Development, and exposes `/health` for host health checks. Keep the API to one instance while customer one-time codes use in-memory storage.

The Angular production API base URL is configured in `KundliSoftware Frontend/public/app-config.js`; set it to the API's HTTPS URL ending in `/api`. The Static Web Apps configuration provides SPA fallback for routes such as `/admin`.

Apply the existing database migrations with `dotnet ef database update --project KundliSoftware --startup-project KundliSoftware`; do not create a second initial migration. Existing PDFs in a local `PrivateFiles` folder are not copied automatically to Azure Blob Storage. Razorpay webhook URL is `/api/webhooks/razorpay`; configure the same webhook secret in Razorpay. The background worker retries each notification up to five processing attempts and logs no customer data.

Endpoints include active product listing (`GET /api/products`), product CRUD (`/api/admin/products`), order creation/status and signed Razorpay checkout verification (`POST /api/orders/verify`), Razorpay webhook, admin login, all-order administration, PDF upload/replacement (`PUT /api/admin/orders/{id}/pdf`) and PDF deletion (`DELETE /api/admin/orders/{id}/pdf`), customer email-code login (`POST /api/customer/login` and `/api/customer/verify`), and customer order/PDF access (`/api/customer`). Admin and customer endpoints use bearer JWTs. PDFs are uploaded by the admin and stored privately in Azure Blob Storage in production or under `PrivateFiles/orders` during local development; this application does not generate PDFs.
