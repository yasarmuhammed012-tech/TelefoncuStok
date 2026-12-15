# Kod haritası

Bu belge, her butonun ve özelliğin **hangi dosyadaki hangi metodu** çalıştırdığını gösterir.

## Haritayı kullanma

Kodda `[KH-07b]` gibi etiketler var (KH = kod haritası).

1. Aşağıdaki tablolardan merak ettiğin özelliğin numarasını bul. Örneğin satış için **KH-07**.
2. VS Code'da **Ctrl+Shift+F** ile `KH-07` ara.
3. Akışın geçtiği her yer listelenir. Harfler sırayı gösterir: `KH-07a → KH-07b → KH-07c → KH-07d`.

> Bir metodun nereden çağrıldığını görmek için metodun üstüne gelip **Shift+F12** (Find All References), tanımına gitmek için **F12** kullanabilirsin.

Masaüstü ve web aynı Business katmanını kullanır. Bu yüzden çoğu akışın yalnızca **ilk adımı** (ekran) iki sürümde farklıdır, sonraki adımlar ortaktır.

| Kısaltma | Klasör |
| --- | --- |
| Domain | `src/TelefoncuStok.Domain` |
| Data | `src/TelefoncuStok.Data` |
| Business | `src/TelefoncuStok.Business` |
| Desktop | `src/TelefoncuStok.Desktop` |
| Web | `src/TelefoncuStok.Web` |

---

### KH-00 · Ürün sınıfları
| Dosya | İçerik |
| --- | --- |
| `Domain/Urunler.cs` | `Urun` (soyut), `Telefon`, `Aksesuar` (soyut), `Kilif`, `SarjAleti`, `Kulaklik`, `Kategoriler`, `UrunFabrikasi` |
| `Domain/Varliklar.cs` | `Dukkan`, `Kullanici`, `Satis`, `Rol` |
| `Domain/Siparisler.cs` | `Sepet`, `SepetKalemi`, `Siparis`, `SiparisKalemi`, `SiparisDurumu` |
| `Domain/Hatalar.cs` | `IsKuraliHatasi`, `YetkisizErisimHatasi` |

### KH-01 · Program açılışı ve giriş
| Adım | Masaüstü | Web | Ne yapar |
| --- | --- | --- | --- |
| KH-01 | `Desktop/Program.cs → Main()` | `Web/Program.cs` | Veritabanını ve `Servisler`'i kurar |
| KH-01a | `Business/Servisler.cs → UygulamaBaslatici.Baslat()` | (bellek içi veritabanı) | SQLite dosyasını oluşturur, migration'ları uygular |
| KH-01b | `Data/VeriTohumlayici.cs → Tohumla()` | aynı | Veritabanı boşsa demo kullanıcıları, 9 ürünü ve geçmiş satışları ekler |
| KH-01c | `Data/StokDbContext.cs → OnModelCreating()` | aynı | Tabloları ve TPH kalıtım eşlemesini tanımlar |
| KH-01d | `Desktop/GirisForm.cs` | `Web/Sayfalar/GirisSayfasi.razor → Gir()` | `KimlikServisi.GirisYap()`: parola özetini doğrular, oturumu açar |

### KH-02 · Ürün listesi
| Adım | Masaüstü | Web | Ne yapar |
| --- | --- | --- | --- |
| KH-02 | `Desktop/AnaForm.cs` | `Web/App.razor` | Sol menüyü kurar; Raporlar yalnızca yöneticiye görünür |
| KH-02a | `Desktop/UrunlerSekmesi.cs → Yenile()` | `Web/Sayfalar/UrunlerSayfasi.razor → Listele()` | Tabloyu doldurur, kritik satırları kırmızıya boyar |

### KH-03 · Arama ve kategori filtresi
| Adım | Dosya → Metot | Ne yapar |
| --- | --- | --- |
| KH-03 | `Desktop/UrunlerSekmesi.cs` (`TextChanged`) / `UrunlerSayfasi.razor` (`@bind:after`) | Her harf yazıldığında liste yenilenir |
| KH-03a | `Business/UrunServisi.cs → Listele(arama, kategori)` | Türkçe harf duyarsız arama (ad, marka, uyumlu model) ve sıralama |

### KH-04 · Yeni ürün (yönetici)
| Adım | Dosya → Metot | Ne yapar |
| --- | --- | --- |
| KH-04 | `Desktop/UrunlerSekmesi.cs → YeniUrun()` / Web: "+ Yeni ürün" | Formu boş açar |
| KH-04a | `Desktop/UrunForm.cs` / `UrunlerSayfasi.razor` | Kategoriye göre ilgili alanlar görünür |
| KH-04b | `Domain/Urunler.cs → UrunFabrikasi.Olustur()` | Kategoriden doğru sınıfın nesnesi üretilir |
| KH-04c | `Business/UrunServisi.cs → Ekle()` | Yetki + kurallar (zararına fiyat olmaz, telefonda RAM/depolama zorunlu) |
| — | `Data/Depolar.cs → Depo<T>.Ekle()` | `INSERT` (EF Core) |

### KH-05 · Ürün düzenleme (yönetici)
| Adım | Dosya → Metot | Ne yapar |
| --- | --- | --- |
| KH-05 | `Desktop/UrunlerSekmesi.cs → Duzenle()` (çift tık da açar) / Web: "Düzenle" | Formu ürünün bilgileriyle açar |
| KH-05b | `Business/UrunServisi.cs → Guncelle()` | Yetki + kurallar |
| KH-05c | `Data/Depolar.cs → UrunDeposu.Guncelle()` | Kategori değişmemişse değerleri kayda aktarır, `UPDATE` |

### KH-06 · Ürün silme (yönetici)
| Adım | Dosya → Metot | Ne yapar |
| --- | --- | --- |
| KH-06 | `Desktop/UrunlerSekmesi.cs → Sil()` / Web: "Sil → Evet" | Onay sorar |
| KH-06b | `Business/UrunServisi.cs → Sil()` | Yetki kontrolü |
| KH-06c | `Data/Depolar.cs → Depo<T>.Sil()` | `DELETE`; satış kayıtları kalır, `UrunId` boşalır |

### KH-07 · Satış
| Adım | Dosya → Metot | Ne yapar |
| --- | --- | --- |
| KH-07a | `Desktop/SatisSekmesi.cs → SatisYap()` / `Web/Sayfalar/SatisSayfasi.razor → SatisYap()` | Ürün, adet ve fiyatı alır |
| KH-07b | `Business/SatisServisi.cs → SatisYap()` | Ürünü güncel haliyle okur, fiyat yetkisini denetler (satıcı maliyet altına inemez) |
| KH-07c | `Domain/Urunler.cs → Urun.StokDusur()` | Stok yetersizse hata; hiçbir şey değişmez |
| KH-07d | `Data/Depolar.cs → Depo<T>.Ekle()` | Satış kaydı ve yeni stok **tek `SaveChanges`** ile yazılır |

### KH-08 · Kritik stok uyarısı
| Adım | Dosya → Metot | Ne yapar |
| --- | --- | --- |
| KH-08a | `Business/UrunServisi.cs → event KritikStokOlustu` | Uyarı olayı |
| KH-08b | `Business/UrunServisi.cs → KritikStokDenetle()` | Ekleme, güncelleme ve satıştan sonra; stok ≤ kritik seviye ise olayı tetikler |
| KH-08c | `Business/UrunServisi.cs → KritikStoktakiler()` | Kritik ürün listesi (en az stoktan başlayarak) |
| KH-08d | `Desktop/AnaForm.cs → KritikStokOlustu()` | Olay gelince uyarı penceresi |
| KH-08e | `Desktop/AnaForm.cs → AcilistaKritikStokUyarisi()` | Açılışta kritik ürünleri tek mesajda listeler |
| KH-08f | `Desktop/UrunlerSekmesi.cs → Yenile()` | Kritik satırlar kırmızı, alt satırda özet |
| KH-08g | `Web/Sayfalar/SatisSayfasi.razor → SatisYap()` | Web'de satıştan sonra uyarı kutusu; menüde kırmızı sayı rozeti (`App.razor`) |

### KH-09 · Raporlar (yönetici)
| Adım | Dosya → Metot | Ne yapar |
| --- | --- | --- |
| KH-09a | `Desktop/RaporlarSekmesi.cs` / `Web/Sayfalar/RaporlarSayfasi.razor` | Tarih seçimi, özet kartları, tablolar (web'de grafikler) |
| KH-09b | `RaporlarSekmesi.Yenile()` / `RaporlarSayfasi.Hesapla()` | Raporları hesaplatıp ekrana basar |
| KH-09c | `Business/RaporServisi.cs → Ozet() / EnCokSatanlar() / KategoriBazli() / Gunluk()` | LINQ ile gruplar ve toplar; yerel günü UTC aralığına çevirir |
| KH-09d | `Data/Depolar.cs → SatisDeposu.Araliktakiler()` | Tarih aralığındaki satışları getirir |

### KH-10 · Stok girişi / mal kabulü (yönetici)
| Adım | Dosya → Metot | Ne yapar |
| --- | --- | --- |
| KH-10 / KH-10a | `Desktop/UrunlerSekmesi.cs → StokGirisi()` / `UrunlerSayfasi.razor → StokGirisiKaydet()` | Gelen adedi sorar |
| KH-10b | `Business/UrunServisi.cs → StokGirisi()` | Yetki kontrolü |
| KH-10c | `Domain/Urunler.cs → Urun.StokEkle()` | Adet > 0 ise stoğu artırır |

### KH-11 · Müşteri mağazası ve siparişler
| Adım | Dosya → Metot | Ne yapar |
| --- | --- | --- |
| KH-11a | `Domain/Siparisler.cs → Sepet` / `Web/Sayfalar/MagazaSayfasi.razor → SepeteEkle()` | Sepete ekleme; adet stoğu geçemez |
| KH-11b | `Business/Oturum.cs → KimlikServisi.KayitOl()` / `Web/Sayfalar/KayitSayfasi.razor` | Müşteri kaydı (e-posta, parola kuralları) |
| KH-11c | `Business/UrunServisi.cs → Katalog()` / `MagazaSayfasi.razor` | Giriş gerektirmeyen vitrin; alış fiyatı dışarı verilmez |
| KH-11d | `Web/Sayfalar/OdemeSayfasi.razor → SiparisVer()` → `Business/SiparisServisi.cs → SiparisVer()` → `Data/Depolar.cs → SiparisDeposu.Ekle()` | Teslimat + demo kart denetimi, stok düşümü, sipariş + satış kayıtları tek `SaveChanges` |
| KH-11e | `Business/SiparisServisi.cs → DemoOdeme.Onayla()` | Luhn, son kullanma, CVC; para çekilmez, yalnızca son 4 hane saklanır |
| KH-11f | `SiparisServisi.Siparislerim()` / `Web/Sayfalar/SiparislerimSayfasi.razor` | Müşterinin kendi siparişleri |
| KH-11g | `SiparisServisi.TumSiparisler() / Ilerlet()` / `Web/Sayfalar/SiparislerSayfasi.razor`, `Desktop/SiparislerSekmesi.cs` | Dükkan: siparişleri listele, sonraki aşamaya geçir (`Siparis.Ilerlet()`) |
| KH-11h | `SiparisServisi.IptalEt()` → `Siparis.IptalEt()` | İptal: stok geri eklenir, siparişe ait satışlar silinir |

### KH-12 · Pazaryeri (dükkanlar)
| Adım | Dosya → Metot | Ne yapar |
| --- | --- | --- |
| KH-12a | `Domain/Varliklar.cs → Dukkan` / `Data/StokDbContext.cs` / `Data/VeriTohumlayici.cs` | Dükkan varlığı; ürün, satış, sipariş ve çalışan bir dükkana bağlıdır; eski veri Telefoncu Merkez'e gider |
| KH-12b | `Data/Depolar.cs → UrunDeposu.Dukkanin()`, `SatisDeposu.Araliktakiler(..., dukkanId)`, `SiparisDeposu.Dukkanin()` | Sorgular dükkana göre süzülür |
| KH-12c | `Business/Oturum.cs → CalisanDukkani() / KendiDukkani()` | Çalışanın dükkanı; başka dükkanın kaydına dokunulursa `YetkisizErisimHatasi` |
| KH-12d | `Business/SiparisServisi.cs → SiparisVer()` | Sepet dükkanlara göre gruplanır, her dükkan için ayrı sipariş; hepsi tek `SaveChanges` |

### KH-13 · Ürün görselleri ve Deniz GSM iPhone kataloğu
| Adım | Dosya → Metot | Ne yapar |
| --- | --- | --- |
| KH-13a | `Domain/Urunler.cs → Urun.Gorsel` / `Data/Depolar.cs → UrunDeposu.Guncelle()` / `Web/Sayfalar/MagazaSayfasi.razor` | Ürünün görsel adresi; güncellemede korunur; vitrin kartında resim, yoksa kategori simgesi |
| KH-13b | `Data/GorselKaynaklari.cs` / `Web/Sayfalar/KaynaklarSayfasi.razor` / `docs/gorsel-listesi.txt` | Commons fotoğraflarının yazar, lisans ve kaynak listesi; indirme adresleri |
| KH-13c | `Data/VeriTohumlayici.cs → DenizGsmUrunleri()` | iPhone 11–18 (düz, Pro, Pro Max) ve kılıfları; görseller `wwwroot/gorseller/` klasöründe |

---

## Testler hangi kuralı sınıyor?

| Test dosyası | Sınadığı |
| --- | --- |
| `GorselTestleri.cs` | 23 iPhone + 23 kılıf, her görsel dosyası var, her fotoğrafın kaynağı yazılı, güncellemede görsel kaybolmaz |
| `UrunModelTestleri.cs` | Kapsülleme kuralları, `StokDusur`, çok biçimli `DetayBilgisi`, fabrika |
| `UrunServisiTestleri.cs` | Rol yetkileri, zararına fiyat, kategori değiştirilemez, Türkçe arama, kritik stok olayı |
| `SatisTestleri.cs` | Stok düşümü, yetersiz stok, maliyet altı satış yetkisi, silinen ürünün satış kaydı |
| `RaporVeKimlikTestleri.cs` | Ciro/kâr hesabı, tarih aralığı, giriş mesajları, parola özeti |
| `DukkanTestleri.cs` | Dükkan ayrımı: başka dükkanın ürününü okuma/değiştirme/silme/satma reddi, ayrı raporlar, siparişin dükkanlara bölünmesi, eski veriyi taşıma |
| `SiparisTestleri.cs` | Sepet, demo ödeme (Luhn, red kartı), kayıt kuralları, sipariş, iptal, müşteri/personel yetkileri |
| `UctanUcaTestleri.cs` | Ekle → sat → raporla ve üye ol → sipariş ver → hazırla → raporla akışları; **SQLite ve bellek içi veritabanında** ayrı ayrı |
