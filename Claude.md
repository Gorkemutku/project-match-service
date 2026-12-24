# CampusBite — Claude Code Çalışma Rehberi

## Proje Yapısı
- Solution: `CampusBite.slnx`. Bütün servisler .NET 10 Web API + EF Core 10 + PostgreSQL.
- `Identity.Service` (port `5101`, veritabanı `campusbite_identity`): kayıt, giriş, JWT üretimi.
- `FoodQr.Service` (port `5181`, veritabanı `campusbite_foodqr`): yemek QR devri.
- `ProjectMatch.Service` (port `5291`, veritabanı `project_match_db`): okul içi LinkedIn; ilan, rol, başvuru, profil.
- `Frontend` (port `5173`): React + Vite + TypeScript.
- Altyapı (Docker): `campus-postgres`, `campus-rabbitmq` (`guest` / `guest`, portlar `5672` ve `15672`).

Çalıştırma (her biri ayrı terminalde, Docker açıkken):
`dotnet run --project Identity.Service`, `dotnet run --project FoodQr.Service`, `dotnet run --project ProjectMatch.Service`, `npm run dev --prefix Frontend`

## Mevcut Durum (24.12.2026)

### Kimlik
- Kayıt yalnızca `@posta.mu.edu.tr` ile. JWT RS256, 60 dakika geçerli.
- Gizli anahtar user-secrets içinde (`Jwt:PrivateKeyPem`), açık anahtar diğer servislerin `appsettings.json` dosyasında. Yeni bilgisayarda yeni anahtar çifti üretilip açık anahtar iki serviste de güncellenmeli.
- Kullanıcı kimliği her zaman token'dan (`sub`, `name`) okunur, istek gövdesinden asla alınmaz.
- Aynı hesaba 15 dakikada 5 yanlış şifre girilirse giriş 15 dakika durur (429). Sayaç `Users` tablosunda, kural `AuthController` içinde.

### Yemek QR (backend + ekran tamam)
- İlan, talep, onay, ret, geri çekme, iptal, QR görüntüleme ve şikayet çalışıyor.
- Öğle 11.00-14.30, akşam 16.00-19.00 (Türkiye saati). Kişi günde bir ilan açar (iptal edilen sayılmaz), bir gün için tek öğün.
- 2 farklı kişi şikayet edince satıcı "Güvensiz" olur: yeni ilan açamaz, yemek alabilir. Şikayet öğün başlangıcından bitişinden 24 saat sonrasına kadar, devir başına bir kez.

### Ekip eşleştirme (backend + ekran tamam)
- İlanda 1-10 rol ve isteğe bağlı son başvuru tarihi var. Bir kişi birden çok role başvurabilir.
- Kişi sayısı yalnızca bilgidir; rolü ilan sahibi elle kapatır/açar. Katı kural ve kilit eklenmeyecek, bu gerçek bir iş değil öğrenci projesi.
- Sahibi kabul/ret eder, üyeyi çıkarır; üye projeden ayrılabilir.
- Kişisel iletişim e-postası yalnızca kabulden sonra karşılıklı görünür.
- Profil: bölüm, yetenekler, hakkında (`/api/profiles/me`, `/api/profiles/{userId}`).
- Ekranlar: `/projeler`, `/projeler/{id}` (paylaşılabilir link), `/basvurularim`, `/profil`, `/profil/{userId}`. Yemek ekranı `/` adresinde.
- İlan açma ve düzenleme aynı formu kullanır: `src/components/ProjectForm.tsx`.
- Yemek, ilanlar, ilan detayı ve başvurularım sayfaları 20 saniyede bir kendiliğinden yenilenir (polling, `src/hooks/useAutoRefresh.ts`); arka plandaki sekmede durur.
- Frontend'de bütün servis istekleri `src/api/http.ts` üzerinden geçer (token ekleme ve 401 burada). Sayfaların yükleme/işlem/mesaj işi `src/hooks/usePageData.ts` içinde.
- Görünüm: bütün renkler ve stiller `src/index.css` içinde, ortak etiket ve mesaj bileşenleri `src/components/ui.tsx` içinde. Sayfalara satır içi stil yazılmaz.

### Servisler arası mesaj (RabbitMQ)
- Mesajlar önce aynı transaction'da `OutboxMessages` tablosuna yazılır, `OutboxDispatcher` gönderir.
- `campusbite.identity.events` / `identity.user-registered`: Identity yayınlar, ProjectMatch dinler ve boş profil açar.
- `campusbite.foodqr.events` / `foodqr.transferred`: FoodQr yayınlar, şimdilik yine FoodQr dinleyip log yazar.

## Sıradaki Adımlar
B6 (görünüm) tamamlandı, iki çekirdek modülün planlanan adımları bitti. Sıradaki iş henüz seçilmedi; aşağıdaki eksikler aday.

Bilinen eksikler: e-posta doğrulaması yok (proje bitince, bkz. `HATIRLATMALAR.md`), haksız şikayeti silecek yönetici ekranı yok.

## Kapsam ve Öncelik Sırası
Şu an **yalnızca iki çekirdek modüle** odaklan:
1. Yemek QR devri (`FoodQr.Service` + `Frontend`)
2. Arkadaş / proje ekibi eşleştirme (`ProjectMatch.Service` + `Frontend`)

Kayıp eşya ve diğer modüllere bu iki akış doğrulandıktan sonra geçilecek; şimdilik dokunma.

## Çalışma ve Öğretme Kuralları
- Kod yazmadan önce ilgili dosyaları incele ve **detaylı, adım adım bir plan** çıkar.
- Ben onaylamadan toplu değişiklik yapma; her adımı ayrı onaylat.
- Her adımda hangi dosyaya neden dokunduğunu, veri akışını ve riskleri **öğretici ve kısa** biçimde açıkla.
- Gereksiz refaktör veya "ileride şöyle yaparız" uzatması yapma; doğrudan çalışan kod yaz.
- Her adım sonunda build/doğrulama (`dotnet build`, `npm run build` veya ilgili test) ve kısa özet ver.
- Her adım bitince ayrı commit yap ve `main` dalına push'la. Commit mesajı kısa, düz Türkçe olsun; sabit satır veya imza ekleme.
- Testleri gerçek veritabanında değil, geçici bir kopyada yap.
