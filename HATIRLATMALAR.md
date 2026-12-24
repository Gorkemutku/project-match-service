# Hatırlatmalar

Proje bitince dönüp bakılacak işler.

- [ ] **Mail kodu halledilecek.** Şu an `@posta.mu.edu.tr` ile biten her adresle, mail doğrulanmadan kayıt olunabiliyor. Bu yüzden "Güvensiz" olan biri uydurma bir adresle yeni hesap açabilir.
  - Kayıttan sonra maile 6 haneli kod gidecek, kod girilmeden giriş yapılamayacak.
  - Kodun süresi ve deneme sayısı sınırlı olacak.
  - Mevcut hesaplar doğrulanmış sayılacak.
  - Geliştirirken mailleri görmek için Mailpit (Docker) kullanılacak, yayına alırken gerçek bir mail sunucusu seçilecek.
  - Değişecek yerler: `Identity.Service` ve `Frontend/src/pages/LoginPage.tsx`.
