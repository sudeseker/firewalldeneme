# SENTINEL v52.24 — Advanced Network Sentinel & Firewall Manager

C# ve WPF mimarisi ile geliştirilmiş, doğrudan Windows Advanced Firewall COM API entegrasyonuna sahip sistem ve ağ güvenlik yönetim aracı.

---

## Proje Hakkında

SENTINEL, Windows işletim sistemlerinde ağ trafiğini anlık olarak izlemek, kural tabanlı IP engelleme süreçlerini otomatize etmek ve sistem kalıcılığını sağlamak amacıyla geliştirilmiş bir masaüstü güvenlik panelidir. Arayüz bileşenleri XAML kullanılmadan, tamamen C# Code-Behind mimarisiyle dinamik olarak oluşturulmuştur.

---

## Temel Özellikler

* **Güvenlik Duvarı Entegrasyonu:** Windows Firewall COM kütüphanesi (`NetFwTypeLib`) üzerinden sistem seviyesinde IP engelleme ve kural kaldırma.
* **Canlı Trafik ve CPU Görselleştirme:** Aktif TCP bağlantılarını anlık yakalayan dinamik grafik ve canlı akış paneli.
* **Asenkron Mimari:** `Task` tabanlı asenkron yapılar ve thread-safe koleksiyon yönetimi ile donmasız arayüz performansı.
* **Toplu Veri Aktarımı:** IP engelleme listelerini TXT/CSV formatında dışarı aktarma ve içeri aktarma (Import/Export).
* **Windows Başlangıç Kalıcılığı:** Registry entegrasyonu ile sistem açılışında otomatik çalışma seçeneği.
* **Sağ Tık Menüsü:** DataGrid üzerinden seçilen kuralı tek tıkla sistemden kaldırma.
* **Dinamik Tema:** Dark ve Light mod desteği.

---

## Teknolojiler

| Bileşen | Teknoloji | Açıklama |
| --- | --- | --- |
| **Dil & Platform** | C# / .NET Framework | Temel uygulama mantığı |
| **UI Framework** | WPF (Code-Behind) | C# ile çizilen responsive arayüz |
| **Güvenlik API** | `NetFwTypeLib` (COM) | Windows Firewall alt seviye yönetimi |
| **Ağ İzleme** | `System.Net.NetworkInformation` | Aktif TCP soketlerinin ve IP bağlantılarının tespiti |
| **Sistem Entegrasyon** | `Microsoft.Win32.Registry` | Startup yönetimi |

---

## Kurulum ve Çalıştırma

Uygulamanın Windows Güvenlik Duvarı'na müdahale edebilmesi için **Yönetici Yetkileri** gereklidir.

1. Projeyi klonlayın:
```bash
git clone https://github.com/kullanici-adi/sentinel-firewall.git

```


2. Visual Studio ile projeyi açın ve **Release / x64** modunda derleyin.
3. Oluşan derleme çıktısına **Sağ Tık ➔ Yönetici Olarak Çalıştır** diyerek uygulamayı başlatın.

---

## Yasal Uyarı

*Bu proje yalnızca eğitim, akademik gösterim ve siber güvenlik araştırmaları amacıyla geliştirilmiştir.*
