\# StokErp — ASP.NET Core MVC \& PostgreSQL ERP Sistemi



C# / .NET 9.0, ASP.NET Core MVC, Entity Framework Core ve PostgreSQL kullanılarak geliştirilen; \*\*SAP MM (Malzeme Yönetimi)\*\* iş mantığına uyumlu, modüler stok ve depo yönetimi ERP projesi.



\## Özellikler (Mevcut Sürüm — Pre-SAP Fazı)

\- \*\*Depo Yönetimi:\*\* Depo tanımlama, düzenleme ve listeleme

\- \*\*Ürün Kartı Yönetimi (CRUD):\*\* Ürün oluşturma, güncelleme ve takip

\- \*\*Stok Hareketleri:\*\* Giriş/çıkış hareket kayıtları ve geçmiş takibi

\- \*\*Depolar Arası Transfer:\*\* EF Core Transaction ile atomik transfer işlemleri

\- \*\*Arama, Filtreleme \& Dışa Aktarma:\*\* Ürün ve hareket kayıtlarında filtreleme ve UTF-8 BOM destekli CSV dışa aktarma



\## Teknolojiler

\- C# / .NET 9.0 / ASP.NET Core MVC

\- Entity Framework Core \& PostgreSQL 17

\- Razor Views \& Bootstrap 5



\## Kurulum

1\. Repoyu klonlayın:

&#x20;  ```bash

&#x20;  git clone \[https://github.com/SedefBeysan/StokErp.git](https://github.com/SedefBeysan/StokErp.git)

&#x20;  ```

2\. `StokErp/appsettings.Example.json` dosyasını kopyalayıp aynı klasörde `appsettings.json` adıyla kaydedin ve kendi PostgreSQL bağlantı bilgilerinizi (port ve şifre) girin.

3\. Veritabanı migration'larını uygulayın ve projeyi çalıştırın:

&#x20;  ```bash

&#x20;  dotnet ef database update

&#x20;  dotnet run --project StokErp

&#x20;  ```



\## Yol Haritası

\- \[x] Temel CRUD, Stok Hareketleri, Transfer \& CSV Dışa Aktarma

\- \[ ] SAP Faz 1: Hareket Türleri (`BwArt`: 101, 201, 311, 561, 601) ve Ters Kayıt (Storno) mantığı

\- \[ ] SAP Faz 2: Organizasyon Yapısı (Üretim Yeri / Plant \& Depo Yeri)

