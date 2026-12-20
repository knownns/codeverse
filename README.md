# WORLD DOMINION

**2D qlobal dövlət idarəetməsi və strategiya simulyatoru** — Unity 2D, C#, Android.

Bu versiya oyunun **Daxili Təhlükəsizlik, Hərbi Çevriliş, Əks-Kəşfiyyat və İstintaq** modulunu ehtiva edir. Oyunçu seçdiyi ölkənin Prezidenti və Ali Baş Komandanıdır; digər 194 ölkə müstəqil AI tərəfindən idarə olunur. Bütün interfeys Azərbaycan dilindədir.

| Parametr | Dəyər |
|---|---|
| Platforma | Android APK (Android 7.0+, arm64-v8a / armeabi-v7a) |
| Mühərrik | Unity 2022.3 LTS (2D, uGUI) |
| Dil | C# |
| Rejim | Offline (məlumat modelləri gələcək multiplayer üçün hazırdır) |
| Başlanğıc | 1 yanvar 2026, Sandbox |
| Yaddaş | SQLite (`com.gilzoide.sqlite-net`) |

## İmkanlar

- **Hərbi çevriliş və daxili qiyam** — ambisiyalı, sədaqəti aşağı generallar gizli qruplar yaradır, tərəfdar toplayır, gizlilik və güc balansı hesablanır. Çevriliş cəhdi zamanı qərar (müqavimət, xalqa müraciət, danışıqlar, istefa); uğursuz qiyamdan sonra avtomatik istintaqlar.
- **Təhlükəsizlik qurumu** — rəhbərin təyini/azad edilməsi, büdcə, prioritet (dövlət təhlükəsizliyi, hərbi əks-kəşfiyyat, daxili araşdırmalar, məxfi məlumatların qorunması, korrupsiyaya qarşı mübarizə). Qurumun imkanı kəşfiyyatın dəqiqliyinə təsir edir; zəif qurum yanlış siqnallar da verir.
- **Şəxsi dosyelər** — hər general, zabit, nazir və məmur üçün prosedural portret, yaş, vətəndaşlıq, rütbə, vəzifə, xidmət tarixçəsi, etibarlılıq, intizam, əlaqəli şəxslər, mükafatlar, xəbərdarlıqlar, istintaq tarixçəsi. **Rütbə və vəzifə müstəqil idarə olunur.**
- **8 mərhələli istintaq** — məlumat → ilkin araşdırma → sübutların ekspertizası → şahid ifadələri → dindirmə → hüquqi qiymətləndirmə → yekun → məhkəmə/bağlanma.
- **İnteraktiv dindirmə** — sual seçimi, sübut təqdimatı, cavabların müqayisəsi, ziddiyyətlərin aşkarlanması, könüllü ifadə. Şübhəlinin susmaq və vəkil hüququ var; vəkilsiz alınan ifadələr sübut sayılmır. Zorakılıq mexanikası yoxdur.
- **Saxlanılma** — yalnız qanuni əsasla (ilkin araşdırmadan sonra), 90 günlük qanuni limit, vəkil hüququ.
- **Hərbi və mülki məhkəmə** — müstəqil hökm (yalnız sübut balına əsasən), təqsirli bilindikdə tədbir seçimi: intizam tədbiri, rütbənin dəyişdirilməsi, vəzifədən azad edilmə, təqaüd, qanuni məhkəmə cəzası. Əsassız ittihamlar ordunun və institutların etimadını azaldır.
- **Dinamik hadisələr** — qayda əsaslı generator (istefa, vəzifədən uzaqlaşdırma tələbi, rəhbərlikdə mübahisə, korrupsiya, hərbi büdcə, sızma, hökumət böhranı, əmrə tabe olmama, hakimiyyət mübarizəsi, orduda parçalanma, zabitin siyasi fəaliyyəti, komandanlıq böhranı, çevriliş, uğursuz qiyam, məhkəmə, istintaq nəticələrinin açıqlanması). Hər hadisədə səbəblər, iştirakçılar, risklər və təsirlər göstərilir.
- **8 dövlət göstəricisi** — siyasi sabitlik, ordunun etimadı, əhalinin etimadı, hərbi rəhbərliyin münasibəti, institutların nüfuzu, iqtisadiyyat, beynəlxalq münasibətlər, hökumətin davamlılığı. Təsirlər dərhal və uzunmüddətli ola bilər.
- **AI** — generallar və nazirlər xarakterlərinə (sədaqət, ambisiya, liderlik, təcrübə, intizam, etibarlılıq, münasibətlər) görə davranır; digər ölkələr abstrakt səviyyədə öz böhranlarını, islahatlarını və çevrilişlərini yaşayır.
- **Save/Load** — SQLite, avtomatik yadda saxlama (hər 4 həftədən bir və tətbiq fona keçəndə), hadisələr arxivi ayrıca cədvəldə.

## Arxitektura

```
Assets/
├── link.xml                         IL2CPP stripping qorunması
└── WorldDominion/
    ├── Core/                        Unity-dən asılı olmayan simulyasiya (noEngineReferences)
    │   ├── Model/                   Enums, Entities, GameState — seriallaşdırıla bilən DTO-lar
    │   ├── Data/                    Ölkələr, adlar, Azərbaycan dilində terminlər
    │   ├── Simulation/              Rng (determinist), World (kontekst), GameSession (növbə)
    │   └── Systems/                 Personnel, Security, Investigation, Interrogation,
    │                                Court, Coup, Event, AI
    ├── Runtime/                     Unity qatı
    │   ├── AppController.cs         Giriş nöqtəsi (səhnə boşdur, UI koddan qurulur)
    │   ├── Persistence/             SQLite anbarı (save_slot, save_section, person, archive)
    │   └── UI/                      Mövzu, UIKit, portretlər, modallar, ekranlar
    ├── Editor/BuildScript.cs        Android build konfiqurasiyası
    └── Tests/EditMode/              NUnit testləri
tools/coretests/                     Nüvə testlərini Unity olmadan (Mono) işə salmaq
```

Əsas prinsiplər:

- **Nüvə təmiz C#-dır** — bütün oyun qaydaları Unity olmadan kompilyasiya və test olunur.
- **Determinizm** — bütün təsadüfilik vəziyyəti saxlanılan `Rng` ilə; eyni toxum və eyni əmrlər eyni nəticəni verir. Oyunçu əmrləri `CommandRecord` kimi jurnallaşdırılır — gələcək şəbəkə sinxronizasiyası üçün əsas.
- **Gizli həqiqət və müşahidə ayrılığı** — şəxsin real sədaqəti, korrupsiyası və sui-qəsddə iştirakı gizlidir; oyunçu yalnız təhlükəsizlik qurumunun (imkanından asılı) qiymətləndirməsini görür.

## Quraşdırma (Android)

1. [Releases](../../releases) bölməsindən son `WorldDominion-*.apk` faylını yükləyin.
2. Telefonda "Naməlum mənbələrdən quraşdırma" icazəsini verin.
3. APK-nı açıb quraşdırın.

## Yığım

### GitHub Actions (avtomatik)

`main` və `world-dominion` budaqlarına hər push-da:

1. Nüvə testləri Mono ilə işləyir (lisenziya tələb etmir).
2. Unity lisenziyası secret-ləri varsa: Unity EditMode testləri, APK yığımı, artefakt və GitHub Release.

Unity lisenziyasını bir dəfə əlavə etmək lazımdır (**Settings → Secrets and variables → Actions**):

| Secret | Məzmun |
|---|---|
| `UNITY_LICENSE` | Unity Personal lisenziya faylının (`Unity_lic.ulf`) tam mətni |
| `UNITY_EMAIL` | Unity hesabının e-poçtu |
| `UNITY_PASSWORD` | Unity hesabının şifrəsi |

`Unity_lic.ulf` faylı Unity Hub-da Personal lisenziyanı aktivləşdirdikdən sonra yaranır:
Windows — `C:\ProgramData\Unity\Unity_lic.ulf`, macOS — `/Library/Application Support/Unity/Unity_lic.ulf`, Linux — `~/.local/share/unity3d/Unity/Unity_lic.ulf`.

### Lokal

1. Unity Hub ilə **Unity 2022.3.50f1** + Android Build Support (SDK, NDK, OpenJDK) quraşdırın.
2. Layihəni açın (paketlər avtomatik yüklənəcək).
3. Menyu: **World Dominion → Android APK yığ**. Nəticə: `Build/Android/WorldDominion.apk`.

Komanda sətrindən:

```bash
Unity -batchmode -quit -projectPath . -buildTarget Android \
  -executeMethod WorldDominion.Editor.BuildScript.BuildAndroid \
  -customBuildPath Build/Android/WorldDominion.apk
```

## Testlər

```bash
# Nüvə (Unity tələb etmir): Mono lazımdır
bash tools/coretests/run.sh
```

Unity-də: **Window → General → Test Runner → EditMode** (nüvə testləri + SQLite Save/Load testi).

Əhatə olunan ssenarilər: yeni oyun və bütün ölkələr, determinizm, 300 həftəlik uzun simulyasiya (4 ölkə), rütbə/vəzifə müstəqilliyi, tam 8 mərhələli istintaq, saxlanılmanın qanuni əsası və müddəti, əsassız ittihamın nəticələri, vəkilsiz dindirmənin qəbul edilməməsi, uğurlu/uğursuz çevriliş, uzunmüddətli təsirlər, təhlükəsizlik rəhbərinin təyini, hadisə generatoru, SQLite round-trip.

## Yol xəritəsi

- Online multiplayer (əmr jurnalı əsasında sinxronizasiya)
- Xəritə və xarici siyasət modulları
- Əlavə dillər

## Lisenziya

© knownns. Bütün hüquqlar qorunur.
