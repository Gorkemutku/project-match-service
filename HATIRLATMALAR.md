# Hatırlatmalar

- [x] **Mail kodu halledildi.** Kayıt olan kişinin okul mailine 6 haneli kod gidiyor, kod girilmeden hesap açılmıyor.

## Yayına alırken

- [ ] **Gerçek mail sunucusu bağlanacak.** Şu an mailler Mailpit'e düşüyor (`http://localhost:8025`), gerçek adreslere gitmiyor. `Identity.Service` klasöründe şu ayarlar girilecek, şifre asla `appsettings.json` içine yazılmayacak:
  ```
  dotnet user-secrets set "Smtp:Host" "..."
  dotnet user-secrets set "Smtp:Port" "587"
  dotnet user-secrets set "Smtp:UseTls" "true"
  dotnet user-secrets set "Smtp:From" "CampusBite <gonderen-adres>"
  dotnet user-secrets set "Smtp:UserName" "..."
  dotnet user-secrets set "Smtp:Password" "..."
  ```

## Yeni bilgisayarda

- [ ] Mailpit bir kez kurulacak:
  `docker run -d --name campus-mailpit -p 127.0.0.1:1025:1025 -p 127.0.0.1:8025:8025 axllent/mailpit`
