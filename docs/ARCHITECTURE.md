# Arxitektura

## Qatlar

1. **Core** (`WorldDominion.Core`, `noEngineReferences: true`) — bütün oyun qaydaları. UnityEngine-ə istinad yoxdur.
2. **Runtime** (`WorldDominion.Runtime`) — UI (uGUI, koddan qurulur), SQLite anbarı, tətbiqin həyat dövrü.
3. **Editor** (`WorldDominion.Editor`) — build konfiqurasiyası.

## Növbə (1 həftə)

`GameSession.NextTurn()`:

1. Uzunmüddətli təsirlərin tətbiqi (`PendingEffects`).
2. Oyunçu ölkəsinin göstəricilərinin təbii dinamikası.
3. Şəxslərin AI-ı: sədaqət, ambisiya, korrupsiya, münasibətlər, təqaüd, kadr ehtiyatı.
4. Dünya AI-ı: 194 ölkənin abstrakt simulyasiyası (böhran, islahat, çevriliş).
5. Təhlükəsizlik qurumu: gizli həqiqətə əsasən kəşfiyyat hesabatları, saxlanılma limitləri.
6. Sui-qəsdlər: yaranma, tərəfdar toplama, gizlilik, hazır olma → çevriliş cəhdi hadisəsi.
7. Məhkəmələr: vaxtı çatmış iclaslar, tədbir müddəti.
8. Vaxtı keçmiş hadisələrin avtomatik bağlanması və yeni hadisələrin generasiyası.

## Gizli həqiqət

| Gizli sahə | Oyunçunun gördüyü |
|---|---|
| `Loyalty`, `Ambition` | Qurumun imkanından asılı təxmini söz ("yüksək", "orta"...) |
| `Corruption`, `Leaker`, `PlotId` | Kəşfiyyat hesabatları, `Suspicion` |
| `Investigation.SuspectActuallyGuilty` | Sübutların ekspertizası, ifadələr, ziddiyyətlər |

## Saxlama (SQLite)

| Cədvəl | Məzmun |
|---|---|
| `save_slot` | Meta: ölkə, növbə, tarix, generator vəziyyəti |
| `save_section` | JSON bölmələr: ölkələr, qurum, kəşfiyyat, istintaqlar, məhkəmə, sui-qəsdlər, hadisələr, təsirlər, əmrlər |
| `person` | Hər şəxs üçün sətir (indekslənmiş sahələr + JSON) |
| `archive` | Hadisələr jurnalı |

## Multiplayer hazırlığı

- Bütün ID-lər sətir tiplidir və vəziyyət daxilindəki sayğacdan yaranır.
- Generator vəziyyəti saxlanılır: eyni vəziyyət + eyni əmrlər = eyni nəticə.
- Oyunçu əməliyyatları `CommandRecord` kimi qeydə alınır.
