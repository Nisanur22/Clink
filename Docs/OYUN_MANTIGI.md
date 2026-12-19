# CLINK – Oyunun Mantığı ve Yapılanlar

*Clinkers · Unity 6000.4.2f1 · son güncelleme: 19.12.2026*

## 1. Oyun ne?

Oyuncu küçük bir robot olan **Clink**'i yönetir. Kapalı bir laboratuvardan kaçmak için 5 odadan **5 enerji hücresi** toplar ve bunları çıkış paneline takar.

Odalardaki bekçi robotlar (**The Listener**) **kördür, sesle avlanır**. Oyunun özeti şu cümle: *"Every sound is a choice."*

## 2. Kontroller

| Tuş | İş |
|---|---|
| WASD | Yürü (ayak sesi çıkarır) |
| Shift (basılı) | Sessiz sinsi yürüyüş (yavaş, ses yok) |
| E | Al / kullan (hurda, hücre, çıkış paneli) |
| Sol tık | Hurda fırlat (gürültü yapar) |
| R | Odanın başına dön |
| Esc | Duraklat menüsü |
| F1 | Geliştirici bilgisi (robot durumları, ses halkaları) |

## 3. Temel döngü

1. Odaya girersin, kontrol noktası kaydedilir.
2. Robotun devriyesini izlersin.
3. Hurda toplayıp fırlatırsın. Hurdanın düştüğü yer gürültü yapar ve robot oraya gider.
4. Robot uzaktayken sinsi yürüyüşle hücreye ulaşırsın.
5. Yakalanırsan odanın başına dönersin. Bu odada aldığın hücre yerine geri konur, hurdaların sende kalır.

## 4. Ses sistemi

Her ses bir **yarıçapla** yayılır. Robot bu yarıçapın içindeyse sesi duyar.

| Ses | Yarıçap |
|---|---|
| Normal yürüme (0,5 sn'de bir adım) | 3 m |
| Sinsi yürüme | 0 (duyulmaz) |
| Hurda çarpması | 10 m |
| Hücre alma | 4 m |
| Basınç plakası tıkı | 6 m |

Aynı anda birden fazla ses gelirse robot **en yüksek sese** gider. Sesler eşitse **en yenisine** gider.

## 5. Robot zekâsı (durum makinesi)

`Patrol → Investigate → Search → Return → Patrol`

- **Patrol**: Belirlenen rotada 1,5 m/sn ile dolaşır.
- **Investigate**: Bir ses duyunca 0,5 sn tepki gecikmesinden sonra sesin geldiği yere 3 m/sn ile koşar. Yolda yeni bir ses duyarsa hedefini değiştirir.
- **Search**: Sesin geldiği yerde 3,5 sn bekleyip etrafı dinler.
- **Return**: Rotasına geri döner.
- **Yakalama**: Robot oyuncuya 0,9 m kadar yaklaşırsa oyuncu yakalanır. Bu her durumda geçerlidir.
- Robot 3 sn boyunca takılı kalırsa devriyesine döner.
- Ulaşılamayan bir ses duyarsa en yakın yürünebilir noktaya gider.
- Robotlar odalarından çıkamaz, koridorlarda NavMesh yoktur.
- Gözünün rengi ve kafasındaki ikon (`?` / `!`) o anki durumunu gösterir.

Robot (3 m/sn) her zaman yürüyen oyuncudan (3,5 m/sn) yavaştır. Bu bir testle sabitlenmiştir.

## 6. Bulmaca parçaları

- **Hurda (Scrap)**: En fazla 3 tane taşınır. Fırlatılan hurda yere düşünce tek bir çarpma sesi çıkarır ve tekrar alınabilir.
- **Basınç plakası**: Sarı kenarlı, yerde parlayan kare. Oyuncu basınca bir şey olmaz, **yalnızca ağır robot basınca** çalışır.
  - Robot plakada 0,2 sn durursa kapı açılır ve plaka yeşile döner.
  - Robot plakadan inince kapı **8 sn sonra** kapanır.
- **Dolap kapısı**: Plakaya bağlıdır.
  - *Yeni*: Oyuncu dolabın içindeyken ya da kapı aralığındayken kapı **kapanmaz**. Oyuncu çıkınca kapanır, yani içeride kilitli kalınmaz.
- **Çıkış paneli**: E ile taşıdığın hücreleri takarsın. 5 hücre takılınca (19 Aralık'tan önce 3) çıkış kapısı açılır. Panel Oda 5'te.
- **Çıkış koridoru**: İçine yürüyünce oyun kazanılır ve bitiş ekranı açılır (süre ve yakalanma sayısıyla).

## 7. Bölüm ve çözümü (oyuncu rehberi)

**Oda 1 – Supply Room (z 0–12)**
- Başlangıcın yanında 3 hurda var (biri masanın üstünde).
- Hücre, dolap sırasının arkasındaki tezgâhta (batı). Dolap sırasındaki boşluk doğu taraftadır.
- Robot, dolap sırasının arka tarafında, geçit ile hücre arasında devriye geziyor.
- **Çözüm**: Geçide yaklaşınca hurdayı kuzeydoğu köşeye (konsolun yanına) fırlat. Robot oraya giderken Shift ile batıya, tezgâha git ve hücreyi al. Sonra kuzey kapıdan çık.
- Sinsi yürürken robot seni duymaz, ama ona çarparsan (0,9 m) yakalanırsın.

**Oda 2 – Test Chamber (z 16–30)**
- Hücre kuzeydoğudaki **kilitli dolapta**. Bu kapıyı oyuncu açamaz.
- Plaka batıda, (-4.5, 24) noktasında.
- **Çözüm**: Hurdayı **plakanın üstüne** fırlat. Robot sese gidip plakaya basar ve dolap açılır. Robot ararken koşup hücreyi al. Robot inse bile kapı 8 sn açık kalır.
- Kuzeydeki kapıdan Oda 3'e geç. Bu kapı her zaman açıktır, kilit yok.

**Oda 3 – Archive Hall (z 34–50)**
- İki uzun dolap sırası üç dar koridor oluşturur. Robot ortadaki koridorda ileri geri gider.
- Plaka doğu koridorunda, hücre batıdaki dolapta.
- **Çözüm**: Hurdayı doğu koridorundaki plakaya fırlat. Robot oraya gidince batı koridorundan dolaba koş.
- Sonra kuzeydeki kapıdan Oda 4'e geç (19 Aralık'tan beri çıkış paneli Oda 5'te).

**Oda 4 – Server Hall (z 54–72)**
- İki sıra sunucu dolabı üç koridor oluşturur. Sıraların ortasında (z≈63) 2 m'lik bir geçit var; robotlar ve fırlatılan hurda bu geçitten koridorlar arasında geçebilir. Dolapların üstünde yeşil ve turuncu ışıklar yanıp söner, iki dolaptan fan sesi gelir.
- **Metal ızgaralar** (sarı çerçeveli zemin): girişte bir şerit, ortadaki koridorun tamamı ve kuzey koridorun doğu ucu hariç her yeri. Izgarada yürümek 7 m'den, **Shift ile sinsi yürümek bile 4,5 m'den** duyulur. Ekranın altında "Metal grate" uyarısı çıkar.
- Hücre kuzeydoğu köşede. Doğu robotu tam o koridorda devriye geziyor, kuzey robotu ise batı koridoru ve kuzey ızgarasında.
- **Çözüm**: Girişin batısında dur, hurdayı ortadaki koridorun içine (kuzeye) fırlat. Doğu robotu ortadaki geçitten sese gider. O sırada girişteki ızgarayı geç, doğu koridorundan (ızgarasız) köşeye git ve hücreyi al. Ortadaki koridor kısa yoldur ama ızgaralıdır.

**Oda 5 – Reactor Control (z 76–94, diğerlerinden geniş: x -9..9)**
- Ortada parlayan reaktör çekirdeği var. Odayı kuzey ve güney diye iki yola böler, derin bir uğultu çıkarır.
- Son hücre kuzeybatıdaki **kasada** (vault). Kasayı doğu duvarındaki **kol** (lever) açar.
- Kol çekilince kasa 20 saniye açık kalır, ama kolun sesi 17 m'den duyulur. Odadaki iki robot da kola doğru gelir. Ekranın ortasında "Vault closes in .. s" sayacı çıkar. Oyuncu içerideyken kasa kapanmaz.
- **Çözüm**: Kolu çek, robotların gelmediği yoldan (genelde kuzey duvarına yakın) kasaya git, hücreyi al. Sonra kuzey duvarındaki çıkış paneline 5 hücreyi tak ve ortadaki çıkış kapısından geç.
- Yakalanırsan panele taktığın hücreler panelde kalır, geri verilmez. Kol ve kasa da sıfırlanır.

## 8. Ekran (HUD)

- Sol üst: `Cells x/5`
- Sağ üst: `Scraps x/3`
- Orta: Bakılan şeyin ipucu (`E – Take power cell` gibi)
- *Yeni*: Sol üstte **"şimdi ne yapmalıyım" görev satırı**. Odaya, hücre ve hurda sayısına ve dolabın açık olup olmamasına göre değişir. Görev değişince kısa süre sarı yanıp söner.
- *Yeni*: Oyunun ilk 20 saniyesinde altta **kontroller satırı** gösterilir.
- Yakalanınca ekran kırmızı yanıp söner ve *"The Listener caught you!"* yazısı çıkar.
- Ana menü: Start game, How to play, Credits, Quit. Fare veya klavyeyle (oklar, Enter, Esc) kullanılır.

**Arayüz tasarımı (26 Kasım)**
- Renkler laboratuvarın kendisinden alındı:
  - çelik mavisi #1C252D
  - duvar şeritlerindeki tehlike turuncusu #F0731E
  - plakanın sinyal sarısı #FFC23A (seçili menü satırı ve tuş adları)
  - robot ses halkalarının camgöbeği #74E0F5
- Font: **Chakra Petch** (Google Fonts reposundan, SIL Open Font License; `Resources/UI`).
- Ana menünün arka planı oyunun kendi laboratuvarından alınmış, karartılmış bir kare. Başlık ve menü solda koyu bir sütunda.
- Bir satır seçilince küçük bir "clink" sesi çalar ve başlıktan camgöbeği bir ses halkası yayılır (oyundaki duyma halkası gibi).
- Duraklat ve bitiş ekranları aynı düzende. Bitiş ekranında süre ve yakalanma sayısı tek bir cümleyle yazılır.
- `MenuUiTest` testi menüyü, How to play sayfasını, HUD'u ve duraklat menüsünü açar, ekran görüntülerini `AgentBridge/shots/ui_*.png` olarak kaydeder.

## 9. Ses efektleri

10 ses kendi scriptimizle üretildi (`Tools/make_sfx.py`), lisans sorunu yok:
- ayak sesi ×3, hurda çarpması, kapı kayması, plaka tıkı, hücre alma
- robot motoru (döngü), laboratuvar ambiyansı (döngü), yakalanma alarmı

İstenirse daha sonra gerçek seslerle değiştirilebilir (lisans kaydı tutulmalı).

## 10. Teknik yapı

Kodlar `Assets/_Project/Scripts` altında:
- **Core**: `GameManager` (hücre, kazanma, yakalanma), `CheckpointManager`, `GameTuning` (tüm sayılar tek bir ScriptableObject'te: `Resources/SO_GameTuning`)
- **Sound**: `SoundEventBus` (ses olayları), `SoundMath`, `SoundRingFx` (F1 halkaları)
- **Player**: `PlayerController`, `PlayerInteractor`, `PlayerInventory`, `ScrapThrower`
- **Robot**: `RobotStateMachine` (saf C#, test edilebilir), `RobotBrain` (NavMesh), `RobotStateVisuals`, `RobotAnimatorBridge`
- **Puzzle**: `Door`, `PressurePlate`, `PowerCell`, `MetalPiece`, `ExitPanel`, `ExitTrigger`
- **UI**: `HUDController`, `ObjectiveText` (yeni), `PauseMenu`, `EndScreen`, `MainMenu`, `DevOverlay`

**Editör menüsü (Clink)**:
- `Setup Project`: prefab, materyal ve ses atamalarını yapar.
- `Build Scene_Game`: bölümü sıfırdan kurar. Bütün yerleşim sayıları `LevelBuilder.cs` içinde olduğu için Özge bir şeyi taşımak isterse sayıyı değiştirip menüden yeniden kurması yeterli.
- `Check Scene_Game`: sahneyi kontrol eder.
- `Build Windows`: `Builds/Windows/Clink.exe` üretir.

**Testler** (Window > General > Test Runner):
- EditMode 21 test: durum makinesi, ses, ayarlar, görev metinleri.
- PlayMode 13 test. Bunlardan:
  - `WholeLevelCanBeCompleted`: bölümün mekanik olarak bitirilebildiğini kontrol eder.
  - `PlayerCanWalkTheWholeLevel` (*yeni*): oyuncuyu **gerçek fizikle yürüterek** bütün bölümü dolaşır ve takılan bir yer olursa hangi nesnenin engellediğini yazar.

## 11. 25 Kasım akşamı yapılan iyileştirmeler

1. **Oda 2 → Oda 3 geçişi açıldı.** Tarayıcı robot kolu (Scanner_Base_1) kuzey kapının tam önündeydi ve geçişi kapatıyordu ("kapı kilitli" sanılmasının sebebi buydu). Kol batı tarafa taşındı.
2. **Oda 3 dolabına giriş genişletildi.** Dolap sıraları dolap kapısının önüne kadar uzanıyordu. Sıralar kısaltıldı, dolabın önünde bir ara koridor açıldı.
3. **Dolap kapısı oyuncuyu kilitlemiyor.** Oyuncu içerideyken kapı kapanmayı bekliyor.
4. **Görev satırı ve kontrol ipuçları** HUD'a eklendi.
5. **Ana menüye How to Play** ekranı eklendi.
6. **Fiziksel yürüme testi** eklendi. Eski test oyuncuyu ışınladığı için kapıyı kapatan kolu yakalayamamıştı, yeni test bunu yakaladı.
7. Bütün testler geçti (34/34), sahne yeniden kuruldu, Windows build'i yenilendi.

## 12. İnsan kontrolü gereken yerler

- **Özge**: Denge testi (robot hızı, plaka süresi 8 sn, ses yarıçapları), `Docs/AI/PLAYTEST_CHECKLIST.md`.
- **Nisanur**: Görev metinlerinin dili ve tonu (İngilizce bırakıldı). İstenirse sesler değiştirilebilir.
- **Herkes**: Unity 6000.4.2f1 kurulumu, PR incelemesi ve birleştirme, final raporunda yapay zekâ kullanımının belirtilmesi.

## 13. 19 Aralık iyileştirmeleri (tam proje taraması sonrası)

1. **Kurulum araçları ekibin seslerini koruyor.** `Clink > Setup Project` ve `Clink > Build Scene_Game` artık Özge'nin 17 Aralık ses paketini (`Apply Sound Pack`) ve Audio Mixer bağlantısını kendileri uyguluyor. Önceden bu araçlar çalıştırılınca eski sesler geri geliyordu. Araçlar çalıştırıldıktan sonra prefab'lardaki ses dosyaları ve seviyeler birebir aynı kaldı.
2. **README'de "Planned" kalan üç ses eklendi.** Hepsi kendi script'imizle üretildi (`Tools/make_sfx.py`), mevcut hiçbir sesin yerine geçmedi:
   - robot sesi duyup "?" olduğunda kısa bir uyarı cıvıltısı (her araştırmada bir kez)
   - çıkış panelinde her hücre için bir kilit sesi, üçüncü hücrede çıkışın açıldığını haber veren akor
   - ana menü müziği: 32 saniyelik, kesintisiz dönen sakin bir döngü. Oyun başlarken sesi kısılarak kapanır.
3. **Ayarlar ekranı** (ana menü ve duraklat menüsü):
   - Ana ses, müzik, efektler ve ortam sesi kaydırıcıları. Bunlar mixer'daki `MasterVolume`, `MusicVolume`, `SfxVolume`/`UiVolume` ve `AmbienceVolume` parametrelerini değiştirir.
   - Fare hassasiyeti (0.25x–2.5x) ve fareyi ters çevirme.
   - Ayarlar oyuncunun bilgisayarında saklanır. Klavye ile oklar ve Enter, fare ile tıklama ve sürükleme çalışır.
4. **Bulmaca daha görünür:**
   - Dolap ve çıkış kapılarının üstünde lamba var: kırmızı = kilitli, turuncu = açılıyor ya da senin çıkmanı bekliyor, yeşil = açık.
   - Basınç plakası robot gelene kadar yavaşça "nefes alır" gibi parlayıp söner.
5. **Gürültü göstergesi:** Ekranın altında, yürürken "Walking: robots nearby can hear you" yazısı her adımda parlar. Shift'e basınca "Sneaking: silent" yazısı çıkar.
6. **En iyi süre:** Bitiş ekranı en hızlı kaçışı saklar ve gösterir ("New best time!").
7. **Hata düzeltmesi:**
   - Süreler Türkçe Windows'ta "3:20,0" gibi virgülle yazılıyordu. Artık her bilgisayarda "3:20.0".
   - Çıkış panelinde elinde hücre yokken ya da kapı zaten açıkken E'ye basmak artık ses çalmıyor.
8. **Testler:** Ayarlar, en iyi süre, kapı lambası, robot uyarı sesi, gürültü göstergesi ve duraklat menüsündeki ayarlar için yeni testler eklendi (`SettingsTests`, `PolishPlayModeTests`, `MenuUiTest`).

## 14. 19 Aralık: harita büyüdü, ortam sesleri eklendi

1. **İki yeni oda, beş hücre.** Server Hall (Oda 4) ve Reactor Control (Oda 5) eklendi. Seviye artık 98 m uzunluğunda (önce 54 m). Hücre sayısı 3'ten 5'e çıktı. Çıkış paneli ve çıkış kapısı son odaya taşındı. Yedi robot var.
2. **İki yeni mekanik:**
   - Metal ızgara (`NoisyFloor`): sinsi yürümeyi bile duyulur yapar. Oyuncu kısa ama gürültülü yol ile uzun ama devriyeli yol arasında seçim yapar.
   - Kasa kolu (`NoiseLever`): kasayı açar ama robotları çağırır. Ses aynı zamanda yem olur.
3. **Ortam (ambiyans):**
   - Her odanın kendi yankısı var (Audio Reverb Zone): küçük oda, taş oda, koridor, taş koridor, salon.
   - Oda 4'te sunucu fanları, Oda 5'te reaktör uğultusu duyulur (3D döngü sesler).
   - Rastgele uzak sesler: metal gıcırtısı, buhar, uzakta düşen bir şey. 9–20 saniyede bir, oyuncudan uzak bir köşeden gelir. Bu sesler **robotlara gitmez**, oynanışı değiştirmez.
   - İki koridorda ve Oda 5'teki bir acil durum lambasında bozuk lamba titremesi. Reaktör ışığı yavaşça nefes alır.
   - Kalp atışı: avlanan bir robot yaklaşınca yavaşça duyulmaya başlar ve yaklaştıkça hızlanır.
4. **Ekran:** Yeni odaya girince üstte "Room 4/5 – Server Hall" gibi oda adı belirir. Kasa açıkken geri sayım görünür. Hedef yazısı Oda 4 ve 5'i de anlatır. Hücre sayacı "Cells x/5" oldu.
5. **Hata düzeltmesi:** Yakalanınca, panele takılmış hücreler oyuncuya geri veriliyordu. Panel artık son odada olduğu için bu çıkışı erken açabilirdi. Düzeltildi.
6. **Testler:** `ExpansionTests` (EditMode), `ExpansionPlayModeTests` (ızgara, kol, ortam seslerinin robotlara gitmemesi, kalp atışı, oda başlıkları, yakalanma kuralı). `FullRunThroughTest` ve `WalkabilityTest` 5 odayı baştan sona geçiyor.
7. Özge'nin 17 Aralık ses paketi değiştirilmedi. Izgara adımları ayrı bir sesle çalınıyor, normal ayak sesinin ses düzeyi aynı kaldı.

## 15. 19 Aralık: bir oyuncu gibi baştan sona oynama (bot testi)

`PlayerBotPlaythrough` testi oyunu dikkatli bir oyuncu gibi oynar: gerçekten yürür (ışınlanma yok), robotlar açıktır, robot yakındaysa sinsi yürür, robot üstüne gelirse geri çekilir, hurdayı E ile alır ve gerçek bir yayla fırlatır. Yakalanırsa odayı baştan dener. Rapor ve ekran görüntüleri `AgentBridge/shots/bot/` klasörüne yazılır.

İlk oyunda bulunanlar ve düzeltmeler:
1. **Oda 4'te doğu robotu kendi koridorundan çıkarılamıyordu.** Dolap sıraları baştan sona kapalıydı, hurda dolaplara çarpıp robotun yanına düşüyordu. Oyuncu iki kez yakalandı, sonra koridorda sıkıştı. Sıraların ortasına 2 m'lik bir geçit açıldı. Şimdi oda 33 saniyede, yakalanmadan geçiliyor.
2. **Oda 5'te kasa süresi yetmiyordu.** Kolu çektikten sonra sinsi yürüyen oyuncu kapının çerçevesine takılınca 14 saniye bitiyordu (3 deneme, 3 yakalanma). Süre 20 saniyeye çıktı. Oyuncu kasaya 13,7 saniye kala vardı.
3. **En iyi süre:** Eski 3 odalı seviyenin süreleri yeni 5 odalı seviyeyle karşılaştırılıyordu, yani "New best time!" hiç çıkmazdı. En iyi süre artık yeni bir anahtarla saklanıyor.

Sonuç: dikkatli oyuncu 5 odayı yakalanmadan yaklaşık 3,5 dakikada (oyun içi süre) bitiriyor. Bot yolu bildiği için gerçek bir oyuncu daha uzun sürer.
Not: İlk bot testinden sonra Unity editörü kapanmıştı (çökme olabilir); yeniden açıldı ve sonraki koşular sorunsuzdu.
