# Truy vết yêu cầu và checklist công việc – Fate Bastion

> Phiên bản 1.1 (09/10/2026: B-17, C-14, C-15, C-18; hợp đồng 3.1 #9, #10) · khớp GDD v1.3, `Docs/Specs/S0–S11`, `Docs/TEAM_ASSIGNMENT.md`, `Docs/ROADMAP.md`.
> **Cách dùng:** mỗi người chỉ tick ☐ → ☑ ở **phần của mình** (mục 4 = A, 5 = B, 6 = C; mục 3 tick chung trong PR S0) trong PR của việc đó. Không sửa phần của người khác → không xung đột khi merge. Bảng mục 2 do trưởng nhóm kỹ thuật cập nhật cuối tuần.
> Cột **Ngày** khớp lịch `ROADMAP.md` mục 2 (dời ngày ở đây thì dời cả ở ROADMAP và ngược lại). Cột **Vùng file** khớp `TEAM_ASSIGNMENT.md` mục 2.
> Ký hiệu cột **Kiểm tra**: `EM` = unit test EditMode, `PM` = test PlayMode, `Tay` = kiểm tra tay trong Unity (ghi người kiểm và ngày vào cột Ghi chú).

---

## 1. Danh sách yêu cầu (từ GDD v1.3)

| Mã | Yêu cầu | Nguồn | Spec | Chủ |
|---|---|---|---|---|
| R01 | Gacha x1 (100 Ngọc) / x10 (900, ≥ 1 Epic+), tỉ lệ 65/25/8.5/1.5 công khai, pity 25 | GDD 5 | S8 | B |
| R02 | Ghép 3 bản thừa cùng độ hiếm → 1 tướng ngẫu nhiên bậc kế, luôn giữ ≥ 1 bản | GDD 5 | S8 | B |
| R03 | Deck đúng 5 tướng khác nhau; người chơi mới có 5 tướng khởi đầu + 1.000 Ngọc | GDD 5 | S8 | B |
| R04 | Đặt tướng tự do, kiểm tra hợp lệ, quân số 15, giới hạn số con theo độ hiếm | GDD 3, 8 | S4 | B |
| R05 | Nâng cấp 3 cấp (75% / 150% giá đặt), bán hoàn 50% | GDD 8 | S4 | B |
| R06 | Một chỗ tính sát thương; Vật lý/Phép/True; kháng kẹp [0; 0.8]; không chí mạng | GDD 2 | S1 | A |
| R07 | 3 hệ: Bỏng, Làm chậm (boss 50%), Sét nảy | GDD 6 | S1 | A |
| R08 | Đòn đánh/bị động của 9 tướng; quy tắc cộng buff, trần +60% | GDD 6 | S6 | A |
| R09 | Ultimate Long Vương: Nộ +5 mỗi đòn, kích hoạt tay | GDD 6 | S6 | A |
| R10 | 4 loại quái + boss; quái Bay đường riêng; boss gọi 3 quái Nhanh mỗi 12 s | GDD 7 | S2 | A |
| R11 | 15 wave mỗi màn; máu = HP₀ × 1.12^(n−1) × k_màn; boss wave 5/10/15 | GDD 7 | S2 | A |
| R12 | 3 màn chiến dịch + Vô tận (dùng màn 3) | GDD 9 | S2, S5 | A, B |
| R13 | Thành 20 máu; thắng/thua; sao ≥15/≥8/còn sống | GDD 7 | S5 | B |
| R14 | Vàng trong trận: khởi đầu 300, hạ quái, thưởng cuối wave, bỏ qua +50 | GDD 8 | S4, S5 | B |
| R15 | Ngọc ngoài trận: qua màn +300, sao mới +50, Vô tận +10/5 wave, tướng mới +50 | GDD 8 | S5, S8 | B |
| R16 | Triệu Hồi Sư đi bằng WASD, Shift chạy; camera góc nhìn thứ 3 xoay/zoom | GDD 4 | S3 | C |
| R17 | Hào quang Chỉ huy: 6 m, +25% tốc đánh | GDD 4 | S7 | A |
| R18 | Thiên thạch: Q, tầm 20 m, nổ 4 m, rơi 0.8 s, hồi 45 s, True damage theo wave | GDD 4 | S7 | A |
| R19 | Phím tắt đầy đủ; Esc theo thứ tự ưu tiên; chuột phải giữ = xoay, bấm nhanh = hủy | GDD 4 | S3 | C |
| R20 | Tốc độ ×1/×2; tạm dừng; Alt-Tab tự tạm dừng | GDD 9 | S5 | B |
| R21 | HUD trận + bảng thông tin tướng + cảnh báo quái sắp tới Thành | GDD 9 | S10 | B, C |
| R22 | Màn hình ngoài trận: Sảnh, Chọn màn, Gacha, Túi & Deck, Kết quả, Cài đặt | GDD 9 | S10 | B, C |
| R23 | Hướng dẫn màn 1 (4 bước, chỉ lần đầu) | GDD 9 | S10 | B |
| R24 | Bảng Debug F1, chỉ Editor/Development | GDD 9 | S9, S10 | B |
| R25 | Lưu tiến trình an toàn (tmp → Replace/Move → bak) | GDD 11 | S9 | A |
| R26 | Âm thanh, rung camera, số sát thương | GDD 9 | S11 | C |
| R27 | Hiệu năng: ≥ 60 FPS (RTX 3050), ≥ 30 FPS (GPU tích hợp), GC ≈ 0 B/frame, 100 quái | GDD 10, 13 | S1–S11 | C (tối ưu, đo), mọi người (giữ) |
| R28 | Dữ liệu cân bằng import từ CSV, không hardcode | GDD 12 | S0 | B (công cụ), A (số liệu) |
| R29 | Đổi ngoại hình tướng không cần sửa code (HeroVisual) | GDD 12 | S0b | C |
| R30 | Build Release IL2CPP + Development cho buổi bảo vệ | GDD 9, 10 | — | C |
| R31 | Chữ tiếng Việt hiển thị đủ dấu | GDD 10 | S10 | C |

---

## 2. Ma trận truy vết (yêu cầu → việc)

| Yêu cầu | Việc thực hiện | Trạng thái |
|---|---|---|
| R01 | B-08, B-09 | ☑ |
| R02 | B-10 | ☑ |
| R03 | B-11, B-12 | ☑ |
| R04 | B-01, B-02, B-03 | ☑ |
| R05 | B-04, B-05 | ☑ |
| R06 | A-01 | ☑ |
| R07 | A-02 | ☑ |
| R08 | A-07, A-08, A-09 | ☐ |
| R09 | A-10 | ☐ |
| R10 | A-04, A-05 | ☐ |
| R11 | A-04, A-06 | ☐ |
| R12 | A-06, B-07 | ☐ |
| R13 | B-06 | ☑ |
| R14 | B-03, B-06 | ☑ |
| R15 | B-07, B-11 | ☑ |
| R16 | C-03, C-04 | ☐ |
| R17 | A-11 | ☐ |
| R18 | A-12, A-13 | ☐ |
| R19 | C-05 | ☐ |
| R20 | B-06 | ☑ |
| R21 | B-13, B-14, C-11, C-14 | ☐ |
| R22 | B-15, C-12 | ☑ |
| R23 | B-17 | ☐ |
| R24 | B-16 | ☑ |
| R25 | A-14, A-15 | ☐ |
| R26 | C-13, C-14, C-18 | ☑ |
| R27 | C-14, C-15, mọi PR (mục 6) | ☐ |
| R28 | S0-04, S0-05, A-06, A-17 | ☑ công cụ · ☐ số liệu |
| R29 | C-01, C-02, C-08 | ☐ |
| R30 | C-16 | ☐ |
| R31 | C-10 | ☑ |

---

Việc nền không gắn với một yêu cầu đơn lẻ (vẫn bắt buộc, kiểm tra ở mục 6 và mục 8):

| Việc | Vì sao không có mã R | Chủ |
|---|---|---|
| C-06 Map graybox, C-17 map thật, ánh sáng, LOD | Là nền cho R10–R16 và R27, không phải một yêu cầu riêng | C |
| C-07 Chọn asset pack + `CREDITS.md` | Nghĩa vụ giấy phép, kiểm ở mục 8 | C |
| C-09 VFX đạn, nổ, hệ, hào quang, Thiên thạch, Ultimate | Phần hình ảnh của R07, R08, R09, R18 | C |
| A-17 Cân bằng lần 1 và 2 | Thuộc R28 (dữ liệu từ CSV), không phải tính năng mới | A |

---

## 3. S0 – Việc chung (Ngày 1–2)

| ID | Ngày | Việc | Vùng file | Kiểm tra | Xong | Ghi chú |
|---|---|---|---|---|---|---|
| S0-01 | 1 | Repo, Git LFS, `.gitignore`, `.gitattributes`, Force Text, project Unity ở gốc repo | gốc repo, `ProjectSettings/` | Tay: clone mới trên máy khác mở được | ☑ | LFS 3.7.0, `m_SerializationMode: 2` |
| S0-02 | 1 | Cấu trúc thư mục + 13 asmdef theo `TEAM_ASSIGNMENT.md` mục 2 | `Assets/_Project/Scripts/*` | Tay: compile không lỗi, không phụ thuộc vòng | ☑ | 0 lỗi, 0 warning CS |
| S0-03 | 1–2 | Enum, `HeroData`, `EnemyData`, `WaveData`, `SpawnGroup`, `LevelData` (+`hpMultiplier`), `SkillData`, `StatusEffectData`, `DamageInfo`, `IDamageable`, 4 event hub (`GameEvents`, `CombatEvents`, `HeroEvents`, `AbilityEvents`), `InputRouter` (khai báo) | `Core/`, `Combat/`, `Heroes/Data/`, `Enemies/`, `Skills/` | Tay: compile | ☑ | |
| S0-04 | 1–2 | Bộ đọc CSV: BOM, ngoặc kép, `,`/`;`, InvariantCulture | `Editor/Import/` | EM: 3 trường hợp file mẫu | ☑ | 19 test `CsvReaderTests` |
| S0-05 | 2 | Tools → Import Balance CSV | `Editor/Import/` | Tay: 9 HeroData, 9 SkillData, 5 EnemyData, 45 WaveData, 3 LevelData; chạy lại không tạo thêm | ☑ | 20 test `BalanceImporterTests` |
| S0-06 | 1 | Tags & Layers: Placeable, Path, Obstacle, Hero, Enemy | `ProjectSettings/` | Tay | ☑ | User Layer 6–10 |
| S0-07 | 1 | Scene Boot, Lobby, Game, Sandbox/A_, B_, C_ (trống) | `Scenes/` | Tay | ☑ | Build list: Boot (0), Lobby, Game |
| S0-08 | 1 | Package: Splines, Cinemachine 3.x, TextMeshPro, Newtonsoft Json; PrimeTween vào `ThirdParty/` | `Packages/manifest.json` | Tay: compile sau khi thêm | ☑ | Splines 2.9.1, Cinemachine 3.1.7, Newtonsoft 3.2.1, PrimeTween 1.3.3 qua OpenUPM (không nằm trong `ThirdParty/`; cảnh báo "no signature" là bình thường) |
| S0-09 | 1 | UnityYAMLMerge làm merge tool cho `.unity`/`.prefab` | `.git/config` hoặc `~/.gitconfig` (mỗi máy) | Tay: tạo xung đột scene thử rồi merge | ◐ | Đã cấu hình trên máy mở PR #1 ☑ · 2 máy còn lại ☐ |
| S0-10 | 2 | Gắn tay (người làm: A) field `LevelData` không có trong CSV: `hpMultiplier` (1.0 / 1.15 / 1.3), `displayName`, `enemyTypesPreview` | `Data/Levels/` | Tay: đối chiếu cột `calc_totalHP` sheet Wave | ☑ | `hpMultiplier` 1.0/1.15/1.3 · `displayName` "Màn 1/2/3" · `enemyTypesPreview` màn 1: thường, nhanh, boss; màn 2 + `enemy_giap`; màn 3 + `enemy_giap`, `enemy_bay` |
| S0-11 | 1 | Xóa rác template URP (`Assets/Scenes/`, `TutorialInfo/`, `Readme.asset`, `InputSystem_Actions.inputactions`); giữ `Assets/Settings/` | `Assets/` | Tay: project vẫn mở và chạy được | ◐ | Còn: xóa thư mục rỗng `TutorialInfo/`; Project Settings → Input System Package → Project-wide Actions đang trỏ tới file đã xóa → đặt None |
| S0-12 | 2 | Bổ sung tham chiếu asmdef theo `S0.md` mục "Assembly và hướng phụ thuộc" (Enemies → Splines; Skills/Heroes/Player → Enemies; Game → Meta; UI → Game, Meta, TMP, PrimeTween; asmdef test đủ assembly) | `*.asmdef` | Tay: compile 0 lỗi **sau** S0-08 | ☑ | Merge PR #1 (Console 0 lỗi khi mở PR) |
| S0-13 | 2 | Chốt tài liệu: ghi tên trưởng nhóm kỹ thuật (`TEAM_ASSIGNMENT.md` mục 1), điền ngày thật vào `ROADMAP.md` | `Docs/` | Tay | ☑ | Trưởng nhóm: Thuận · Ngày 1 = 10/10/2026, khóa 30/10, nộp 06/11 |
| S0-14 | 2 | Mỗi người: `git lfs install`, clone `main` sau khi merge S0, mở Unity compile được | máy từng người | Tay: A ☐ · B ☐ · C ☐ | ◐ | A ☐ · B ☐ · C ☐ (mỗi người tự tick) |
| S0-15 | 3 | Hợp đồng API giữa hệ thống (`TEAM_ASSIGNMENT.md` 3.1, 4.1); `Core/CancelStack`, `ICancelable`, `InputRouter.PauseRequested` + 7 test `CancelStackTests`; đồng bộ S0, S2–S7, S10 | `Core/`, `Docs/` | EM: `CancelStackTests` xanh | ☐ | Cần PR 3 người duyệt |

---

## 4. Người A – Gameplay

| ID | Ngày | Việc | Spec | Vùng file | Kiểm tra | Xong | Ghi chú |
|---|---|---|---|---|---|---|---|
| A-01 | 3 | `DamageCalculator` (`DamageInfo` đã có từ S0, vùng khóa) (kháng 0/50/80%, True, hệ số kỹ năng, làm tròn, tối thiểu 1) | S1 | `Combat/` | EM | ☑ | 33 test EditMode pass; làm tròn xuống có epsilon tương đối 1e-6 (ASSUMPTION) |
| A-02 | 4 | `StatusEffectController`: Bỏng lấy mạnh nhất, Chậm ≤ 60% và boss 50%, Nảy không lặp | S1 | `Combat/` | EM | ☑ | `StatusEffectController`, `ChainLightning`, `CombatSettings` (trần chậm, boss, nảy); Sandbox `A_Combat` |
| A-03 | 4 | Chết một lần khi 3 đòn cùng frame; đạn bay tới vị trí cuối khi mục tiêu chết; XZ | S1 | `Combat/`, `Heroes/Runtime/` | EM + PM | ☑ | `Health`, `ProjectileFlight`/`Projectile` (đặt ở `Combat/` để S6 dùng chung), `CombatMath`; 93 EM + 5 PM |
| A-04 | 5 | `EnemyController` trên Spline (lấy từ `LevelPaths`), `EnemyManager` (≤ 100 quái), `WaveManager` (nhóm song song, lệch 2 s), pool · API 3.1 #1, #2: `OnEnemyReachedCastle`, `Init/StartWave/StopAndClear/OnWaveFinished`; không đụng `Wallet` (#8) · API 3.1 #9 cho UI thế giới (C): `OnEnemySpawned/Despawned`, `ActiveEnemies`, `CurrentHP/MaxHP/IsBoss/Progress/HealthBarAnchor`, `OnHealthChanged` | S2 | `Enemies/` | PM: tới Thành trừ đúng 1 lần ở ×1 và ×2 | ☑ | 49 EM + 27 PM; đếm riêng từng wave, quái chết trả pool ngay, pool thiếu thì tạo thêm + cảnh báo 1 lần; Sandbox `A_Enemies` (`WaveSandboxDemo`); Vô tận là STUB chờ A-06 |
| A-05 | 6 | Quái Bay (đường riêng, cao 2 m), boss gọi 3 quái Nhanh mỗi 12 s | S2 | `Enemies/` | PM: wave kết thúc đúng khi có quái con | ☐ | |
| A-06 | 6, 13 | Máu theo công thức có `hpMultiplier`; dữ liệu 3 màn + Vô tận kiểm tra sau import | S2 | `Enemies/`, `Data/Balance/` | EM: wave 1/5/15 cả 3 màn khớp sheet Wave | ☐ | |
| A-07 | 6–7 | `HeroController`, `TargetingModule` (Đầu đoàn, DPS đơn ưu tiên boss, Melee không chọn Bay), `AttackModule` (timer, bắn từ `HeroVisual.Muzzle`) · API 3.1 #3, #4: `Init(HeroData)`, `ResetState()`, `OnDespawn()`, `HeroStats.SetLevelMultipliers` | S1, S6 | `Heroes/Runtime/` | PM | ☐ | |
| A-08 | 8–9 | `SkillData`, `SkillRunner`, 7 kind: MeleeHit, Projectile, AreaAtPoint, Cone, Line, Zone, Buff | S6 | `Skills/` | PM: mỗi kind một kỹ năng mẫu | ☐ | Để gỡ block PR #38, TVA (A) đã tạo `Prefabs/FX/Projectile_Base.prefab` dạng draft và gán vào `Hero_Base`; component `Projectile` giữ nguyên hợp đồng. |
| A-09 | 9 | Cộng buff: cùng loại lấy mạnh nhất, khác nguồn cộng, trần +60% | S6 | `Heroes/Runtime/`, `Skills/` | EM: 2 Thánh Nữ = +30%, Thánh Nữ + Hào quang = +55% | ☐ | |
| A-10 | 10 | Nộ +5 mỗi đòn, Ultimate Long Vương kích hoạt tay · API 3.1 #5: `OnRageChanged`, `TryActivateUltimate()` | S6 | `Skills/` | EM | ☐ | |
| A-11 | 11 | `CommandAura` (6 m, +25%, 5 lần/s, chỉ tính lại khi vào/ra) · event `OnHeroEnteredAura` cho Hướng dẫn (3.1 #10) | S7 | `Player/Abilities/` | PM: vào/ra đổi tốc đánh; bán tướng gỡ buff | ☐ | |
| A-12 | 12 | `MeteorAbility` (state machine thuần): hủy không tốn hồi chiêu, hồi 45 s game time · `CancelStack` + nghe `DeckSlot` để hủy ngắm (3.1 #6, #7) | S7 | `Player/Abilities/` | EM: 45 s (×1), 22.5 s thực (×2) | ☐ | |
| A-13 | 12 | `MeteorAimIndicator`, tầm 20 m, sát thương theo wave × k_màn, trúng quái Bay | S7 | `Player/Abilities/` | EM: sát thương wave 1/5/15 | ☐ | |
| A-14 | 15 | `SaveData`, `SaveService` ghi an toàn | S9 | `Meta/Save/` | EM: lưu/đọc giống hệt; lần lưu đầu | ☐ | |
| A-15 | 16 | Đọc lỗi → bak → tạo mới từ `StarterSettings` | S9 | `Meta/Save/` | EM: file hỏng, cả hai hỏng | ☐ | |
| A-17 | 18–19, 23 | Cân bằng lần 1 và 2 (Excel → CSV → import), ghi lý do vào cột ghi chú | — | `Docs/root/Can bang…xlsx`, `Data/Balance/` | Tay: chơi 3 màn | ☐ | |

---

## 5. Người B – Hệ thống và UI

| ID | Ngày | Việc | Spec | Vùng file | Kiểm tra | Xong | Ghi chú |
|---|---|---|---|---|---|---|---|
| B-01 | 3 | `PlacementRules`, kiểm tra hợp lệ theo thứ tự 6 bước (class thuần) | S4 | `Heroes/Placement/` | EM: giới hạn số con, quân số 15, thiếu Vàng | ☑ | PR #31 · EM `PlacementValidatorTests` |
| B-02 | 4–5 | `PlacementSystem`, `GhostPreview`; giữ chế độ đặt nếu còn đặt được; Q hủy xem trước · `HeroPool` (3.1 #3), `CancelStack` (#6), nghe `InputRouter.Meteor` để thoát (#7) | S4 | `Heroes/Placement/` | PM: không đặt trên đường, nước, vách, chồng tướng | ☑ | PR #33 · PM `PlacementProbePlayModeTests` (đường, nước, vách đá, chồng tướng) · Sandbox `B_Placement` |
| B-03 | 4 | `Wallet` + `OnGoldChanged` · nghe `OnEnemyKilled` cộng `GoldReward` (3.1 #8) | S4 | `Heroes/Placement/` | EM | ☑ | PR #31 · EM `WalletTests` |
| B-04 | 8 | `HeroLevel`, `HeroLevelTable` 3 cấp, hiệu ứng cấp 3 qua `HeroVisual.AuraAnchor` · gọi `HeroStats.SetLevelMultipliers` (3.1 #4) | S4 | `Heroes/Placement/` | EM: giá và chỉ số khớp bảng | ☑ | PR #33 · EM `PlacedHeroTests`, PM `HeroLevelPlayModeTests` (chỉ số cấp 1–3 qua `HeroStats` của A) |
| B-05 | 5 | Bán: `floor(goldSpent × 0.5)` | S4 | `Heroes/Placement/` | EM: Epic cấp 2 bán 306 | ☑ | PR #31 · EM `HeroEconomyTests` (Epic cấp 2 bán 306) |
| B-06 | 6–7 | `GameManager` (state machine thuần), `TimeController`, `Castle`, sao, Alt-Tab tạm dừng · gọi `WaveManager` + nghe `OnWaveFinished` (3.1 #2); `Castle` nghe `OnEnemyReachedCastle` (#1); Tạm dừng nghe `PauseRequested` (#6) | S5 | `Game/` | EM: mọi dòng bảng chuyển trạng thái; sao ở 20/15/14/8/7/1 | ☑ | PR #35 · EM `MatchFlowTests` (mọi dòng bảng S5), `MatchSystemsTests` (×2 sau tạm dừng) |
| B-07 | 7, 17 | Ngọc thưởng sau trận, chỉ trả phần sao cao hơn; Vô tận ghi kỷ lục | S5 | `Game/` | EM: lần đầu 2 sao, lần sau 3 sao +50 | ☑ | PR #32 · EM `StarRatingTests` (20/15/14/8/7/1), `MatchRewardsTests` (2 sao rồi 3 sao +50) |
| B-08 | 15 | `GachaService`: x1, x10 tính trước trong bộ nhớ, bảo đảm Epic+ | S8 | `Meta/Gacha/` | EM: 100.000 lượt lệch ≤ 0.5 điểm % | ☑ | PR #34 · EM `Tests/EditMode/S8` (`GachaServiceTests`) |
| B-09 | 15 | Pity 25, giữ qua lưu/tải | S8 | `Meta/Gacha/` | EM | ☑ | PR #34 · EM pity 25, giữ qua `SaveData` |
| B-10 | 16 | `CollectionService`: ghép 3 bản thừa cùng độ hiếm, không ghép Legendary | S8 | `Meta/Collection/` | EM: không bao giờ về 0 bản | ☑ | PR #34 · EM `CollectionServiceTests` (không về 0 bản) |
| B-11 | 16 | `StarterSettings`: 5 tướng + 1.000 Ngọc, `ownedEver` có sẵn 5 tướng | S8 | `Meta/Collection/` | EM | ☑ | PR #34 · EM `StarterSaveFactoryTests` |
| B-12 | 16 | `DeckService`: 5 tướng khác nhau, kiểm tra trước khi vào trận | S8 | `Meta/Collection/` | EM | ☑ | PR #34 · EM `DeckServiceTests` |
| B-13 | 9 | `UIManager` (Push/Pop, Esc đóng màn trên cùng), `ConfirmDialog` | S10 | `UI/` | PM | ☑ | PR #29 · EM `ScreenStack`, `ConfirmPrompt`; PM `UIManager`, `ConfirmDialog` · Sandbox `B_UI` |
| B-14 | 9–10, 12 | HUD trận (Canvas tĩnh): thanh trên, 5 ô deck, ô Thiên thạch, bảng tướng – chỉ nhận event · thanh Nộ (3.1 #5); bảng tướng dùng `CancelStack` (#6). Thanh máu, cảnh báo, số sát thương: xem C-14 | S10 | `UI/` | EM: phát event giả, giá trị khớp | ☐ | · `fix/hero_info_stats_refresh` (C tiếp quản, draft chờ B duyệt): bảng tướng nghe `HeroStats.StatsChanged` nên tốc đánh/DPS cập nhật khi Hào quang Chỉ huy bật/tắt |
| B-15 | 13, 18–20 | Script cho màn hình sảnh: Chọn màn, Gacha, Túi & Deck, Kết quả, Cài đặt · ngày 13 màn Kết quả; 18 sảnh; 19 hiệu ứng gacha, xác nhận Ghép; 20 Cài đặt | S10 | `UI/` | Tay | ☑ | PR #36 · Tay: Quang 29/10/2026 (`B_UI`: chọn màn, gacha x10, ghép, đổi deck); 31/10/2026 Tạm dừng, Cài đặt, Kết quả trong `B_Match` |
| B-16 | 22 | Bảng Debug F1 (`#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD`) | S9, S10 | `UI/Debug/`, `Editor/Debug/` | Tay: không có trong build Release | ☑ | PR #37 · EM `DebugCommandsTests`; Tay: Quang 31/10/2026 (F1, Thua ngay). Chưa kiểm bản build Release |
| B-17 | 11, 17 | Hướng dẫn màn 1: `TutorialController`, 4 bước theo event (đặt tướng `OnHeroPlaced`, nâng cấp `OnHeroUpgraded`, Hào quang, Thiên thạch `OnMeteorExploded`), nút Bỏ qua, chỉ lần đầu. Ngày 11: khung + bước 1–2; ngày 17: bước 3–4 + lưu `tutorialDone` (S9) · bước 3 nghe `CommandAura.OnHeroEnteredAura` (3.1 #10) | S10 | `UI/Tutorial/` | Tay: chơi màn 1 lần đầu và lần hai | ☐ | Chuyển từ A-16 (phiên bản 1.1) |

---

## 6. Người C – Art và kỹ thuật hình ảnh

| ID | Ngày | Việc | Spec | Vùng file | Kiểm tra | Xong | Ghi chú |
|---|---|---|---|---|---|---|---|
| C-01 | 3 | `HeroVisual` (`Muzzle`, `Overhead`, `AuraAnchor`, `Animator`) | S0b | `Heroes/Visual/` | Tay | ☑ | `HeroVisual` 4 property chỉ đọc; merge PR #6, #7 |
| C-02 | 3, 16 | Tools → Validate Hero Prefabs, Tools → Render Hero Icons | S0b | `Editor/Heroes/` | Tay: báo thiếu đúng; icon 256×256 | ☑ | Công cụ xong (PR #6, test `Tests/EditMode/S0b`) · ngày 24/11 (C, batchmode): render 9 icon cả người `Art/Icons/<id>.png` 256×256 nền trong suốt, gán `HeroData.icon`; khung theo mesh model (bỏ particle) + render 2 lượt căn giữa, lề `HeroIconSettings.distanceMultiplier` 1.08 (`HeroIconFraming`, 8 EM); chạy lại ghi đè đúng 9 file · **→ B**: dùng `HeroData.icon` cho Gacha, Túi, ô deck |
| C-03 | 3 | `PlayerController` (6 / 9 m/s, `unscaledDeltaTime`, không nhảy) | S3 | `Player/Movement/` | PM: ở ×2 vẫn 6 m/s thực | ☑ | `PlayerController` + `SummonerMotor` (class thuần), `PlayerMovementSettings`; `minMoveDistance` = 0 (mất bước khi FPS cao); 11 EM + 6 PM |
| C-04 | 4 | `CameraRig` Cinemachine 3 (Third Person Follow, Deoccluder, Impulse), Brain Ignore Time Scale | S3 | `Player/Movement/`, `Prefabs/Player/` | Tay: không xuyên vật cản | ☑ | `CameraRig` + `CameraOrbit` (class thuần), `CameraSettings`, `CursorController`; prefab `Prefabs/Player/Player`; 12 EM; tay trong Sandbox `C_Main` |
| C-05 | 4 | `InputRouter` + Input Actions: Hold/Tap chuột phải, thứ tự Esc, 1 Action Map bật tại một thời điểm, click UI không xuyên · `SummonerInputRouter` điều phối `CancelStack`, phát `PauseRequested` (3.1 #6) | S3 | `Player/Movement/`, `Input/` | EM/PM: chuyển Action Map; Esc 3 tình huống | ☑ | `SummonerInputRouter`, `CancelPressRouter`, `TapMovementGuard`, `FateBastion.inputactions`; `Cancel` thô phát trước `PauseRequested`; Alt-Tab → `PauseRequested` (ASSUMPTION, tắt trong Editor); Player asmdef + `UnityEngine.UI`; 13 EM + 7 PM |
| C-06 | 5 | Map graybox thành prefab `Map_Level1`: mặt đất, Spline đường chính (~130 m, trước là ~90 m) + đường bay gắn vào `LevelPaths`, Cổng, Thành, layer Placeable/Path/Obstacle | GDD 3, S2 | `Prefabs/Map/`, `Scenes/Game.unity` | Tay | ☑ | `Map_Level1` (Paths / Gameplay / Landmarks / Visuals – C-17 chỉ thêm vào `Visuals/`); đường chính ≈ 90,5 m, đường bay ≈ 69,6 m cắt góc, cao 2 m (sau đó kéo dài: chính ≈ 132,1 m chữ S 3 làn, bay ≈ 102,6 m – nhánh `feature/GDD03_path_130`); mặt đường `SplineExtrude` rộng 3 m; tường viền vô hình (ASSUMPTION); 13 EM `Tests/EditMode/Map`; Sandbox `C_Main` và `Game.unity` |
| C-07 | 6 | Chọn asset pack, ghi `ThirdParty/CREDITS.md` | — | `Assets/ThirdParty/` | Tay | ☑ | Quaternius + Kenney (CC0), luật import FBX + test `Tests/EditMode/ThirdParty`; merge PR #15 |
| C-08 | 8–10, 12 | Model + animation 9 tướng, 5 loại quái, Triệu Hồi Sư; Prefab Variant + `HeroVisual`; gắn prefab + icon vào `HeroData` | GDD 12 | `Art/`, `Prefabs/Heroes/`, `Prefabs/Enemies/` | Tay: Validate Hero Prefabs không báo lỗi | ☑ | 9 tướng: model Hunyuan3D + rig Humanoid + 4 clip Idle/Attack/Spawn/Ultimate, Variant `Hero_<Tên>` + `HeroVisual` + collider thân (`Tools → Heroes → Build Hero Variants`); 5 quái + Triệu Hồi Sư: Quaternius; `HeroData.prefab` + `icon` đã gắn; Validate Hero Prefabs 0 lỗi (EM `HeroPrefabAssetTests`) · Hợp đồng animation 3.1 #11 xong: A nối trigger/`AttackSpeed` (#70), C bật Multiplier `AttackSpeed` cho state Attack (#71) · Còn lại (không chặn): clip Attack Cung Thủ 0,83 s > nhịp đánh 0,8 s – cắt còn ~22 frame nếu thấy lệch nhịp; dòng 3.1 #11 trong `TEAM_ASSIGNMENT.md` vẫn ghi "chờ A duyệt" (vùng dùng chung, cần PR 3 người) · PR #88: `HeroFacing` (`Heroes/Visual/`) xoay model về mục tiêu, gắn vào 10 Variant; hướng lúc đặt (nhìn ra đường) còn `// STUB:` chờ getter `EnemyManager.GetPath` – issue `[Cần A]` |
| C-09 | 11, 13 | VFX: đạn, nổ, Bỏng, Băng, Sét, Hào quang độ hiếm, Thiên thạch, Ultimate | GDD 6, 12 | `Prefabs/FX/` | Tay | ◐ | `Projectile_Base.prefab` hiện là draft do TVA (A) tạo để unblock A-08; C có thể review, sửa/thay prefab hoặc phối hợp với A nếu cần. Phần draft không ghi công cho C. · PR 1 (`GDD12_C09`): `FxService` (Audio/, pool, `FxBudget` giới hạn + giãn cách, thời gian có tỉ lệ) phát FX trúng đòn theo hệ / quái chết / boss chết / Thiên thạch nổ qua event Core; `Tools → FX` dựng prefab (+ 4 Variant đạn, 4 hào quang độ hiếm, vòng Hào quang Chỉ huy 6 m), texture Kenney Particle Pack (CC0, có texture dự phòng); 30 EM + 8 PM `S11` · PR 2 (`GDD12_C09_2`): 12 prefab – `FX_Skill_Area_Fire/Ice/Lightning`, `FX_Skill_Cone_Fire`, `FX_Ult_DragonLine`, `FX_Skill_FrostZone`, `FX_Status_Burn/Slow`, `FX_Meteor_Fall`, `FX_Hero_Level3`, ký hiệu buff `FX_Buff_Damage/AttackSpeed` + `HeroBuffIndicator` (`Heroes/Visual/`, nối `HeroStats.BuffsChanged`/`HasSkillBuff` – #57) · `Tools → FX → 5` gán `FX_Meteor_Fall` vào `Player.prefab`; `FX_Hero_Level3` chờ `HeroPool` có trong `Game.unity` → phát/gán: issue `[Cần A]`, `[Cần B]` · bỏ tia buff Hào quang và FX chém Chiến binh Sấm; tia nảy Sét làm sau cùng · PR 3 (`GDD12_C09_readability`, dễ đọc): `CommandAuraView` (`Player/Movement/`) – vòng 6 m mờ khi không có tướng, sáng khi có; tướng trong Hào quang có `HeroAuraGlow` + `FX_AuraLinked` (hạt vàng ở chân, `Heroes/Visual/`) – chỉ hiển thị, không đụng buff · thân quái đổi màu theo trạng thái (Bỏng cam, Chậm xanh, qua `HitFlash` + `WorldUiSettings`) · tia nảy Sét `LightningArcFx` (`Audio/`), suy từ `OnDamageDealt` (đòn Lôi cùng frame, ≤ 3.5 m – `// ASSUMPTION:`) · `Tools → FX → 10. Add Aura Readability` (10 prefab tướng, `Player`, `_Audio`) · 28 EM + 4 PM · PR #88 (`fix/ultimate_animation`): `FX_Ult_DragonLine` 3 pha khớp clip Ultimate (tụ cầu lửa trên tay 0,35–1,15 s → ném → nổ ở `castDelay` 1,6 s, A duyệt) + camera cận cảnh Ultimate (`UltimateCloseUpBehaviour` → `CameraRig`, `CameraSettings`) |
| C-10 | 9 | Font TextMeshPro Dynamic có đủ dấu tiếng Việt | S10 | `Art/Fonts/` | EM: đủ 146 ký tự có dấu; Tay: mọi màn hình | ☑ | Be Vietnam Pro Regular/SemiBold (OFL), `FA_*` Dynamic + Multi Atlas, mặc định trong TMP Settings (fallback LiberationSans); `Tools → Create Vietnamese Font Assets`; 6 EM `Tests/EditMode/UI` |
| C-11 | 9–10 | Bố cục prefab HUD trận (theo hình HUD trong GDD mục 9) | S10 | `Prefabs/UI/`, `Editor/UI/` | EM: cấu trúc prefab; Tay: 1920×1080 và 1366×768 | ☑ | `Tools → Create HUD Layout` (`Editor/UI/`, chỉ tạo một lần) → `HUD_Match`, `DeckSlot`, `CooldownSlot`; 43 EM `Tests/EditMode/UI`; Sandbox `C_UI`; đã xem tay 1920×1080 và 1366×768 · **→ giao B**: bảng node → event trong mô tả PR |
| C-12 | 17 | Bố cục prefab màn hình sảnh | S10 | `Prefabs/UI/` | Tay | ☑ | `Tools → Create Lobby Layout` (`Editor/UI/`, chỉ tạo prefab còn thiếu) → `Lobby_Canvas` (Sảnh, Chọn màn, Gacha, Túi & Deck, Cài đặt, ConfirmDialog) + `MatchMenus_Canvas` (Tạm dừng, Cài đặt, Kết quả, ConfirmDialog); `HeroCard`, `LevelCard`; hàm dựng chung `UiBuildKit`; 93 EM `Tests/EditMode/UI`; đã xem 1920×1080 và 1366×768 · **→ giao B** (B-15): bảng node trong mô tả PR |
| C-13 | 18–19 | `AudioManager` (Mixer Master/Music/SFX, pool 24, tối đa 4 bản cùng lúc), `MusicPlayer` | S11 | `Audio/` | PM: 100 quái chết không quá 4 âm thanh | ☑ | `AudioManager` (pool 24, `VoiceLimiter`, âm lượng static qua scene), `MusicPlayer` (sảnh/trận/boss, crossfade thời gian thật), `GameAudioBridge` (nghe Core event), `UIButtonSound`/`UIPanelSound`, `FootstepSound`, `HeroSoundSet` + `AnimatorSoundBehaviour` (Attack/Ultimate, chờ 3.1 #11); 30 `SoundData` + 3 nhạc CC0 (Kenney, OpenGameArt); `Tools → Audio → Create Sound Assets / Add UI Sounds / Reapply Import Settings`; 26 EM + 8 PM `S11`; `_Audio` mỗi scene (Game, Lobby) · **→ B**: nối Settings (âm lượng + lưu S9), gacha/ghép/lỗi, asmdef UI → Audio (issue `[Cần B]`) |
| C-14 | 14, 19 | **UI thế giới** (`UI/World/`, Canvas động): `WorldHealthBar` (pool, gắn/gỡ theo `OnEnemySpawned/Despawned`, ẩn khi đầy máu, thanh to cho boss), `OffscreenWarning` (quái `Progress` ≥ 0.8, mũi tên rìa màn hình), `DamageNumberSpawner` (pool, ≤ 60 số cùng lúc), `HitFlash` (nháy trắng, MaterialPropertyBlock). Ngày 14: thanh máu + cảnh báo; ngày 19: số sát thương + nháy trắng. API 3.1 #9 | S10, S11 | `UI/World/` | PM: 100 quái, GC Alloc 0 B/frame khi thanh máu cập nhật; Tay: Profiler | ☑ | Chuyển từ B-14 (phiên bản 1.1) · Ngày 14: `WorldUiRoot`, `WorldHealthBar(Presenter)`, `OffscreenWarning` · Ngày 19: `DamageNumberSpawner` (pool 60 tạo khi load, `DamageNumberBudget` đầy thì thay số nhỏ nhất, màu theo hệ, Thiên thạch = True → scale lớn – ASSUMPTION), mỗi lần trúng đòn chỉ `SetText` (cull + `CanvasRenderer.SetColor` + scale); `HitFlash` (MPB `_EmissionColor`, gỡ block khi hết) qua `EnemyUiBinding`, `HitFlashTracker`; `Tools → Create Damage Number Layout`; 17 EM + 13 PM (3 test GC của `SetText` chỉ chạy trên player: TMP tạo chuỗi Inspector trong Editor) · material quái phải bật Emission; đo GC trên Development Build ở C-15 |
| C-15 | 7, 20, 23 | **Tối ưu hiệu năng** (không chỉ đo): ngày 7 đo mốc ban đầu; ngày 20 GPU Instancing, SRP Batcher, LOD quái, giảm draw call, gộp Canvas, kiểm GC Alloc; ngày 23 đo lại. Số liệu trước/sau: FPS 2 cấu hình, draw call, GC Alloc, Memory sau 50 wave Vô tận ×2 · đổi `ProjectSettings/` (Quality, Graphics) → PR 3 người; LOD đặt trên Variant quái của C, không sửa `Enemy_Base` của A | GDD 13 | `Art/`, `Prefabs/`, `Data/Settings/` | Tay: bảng trước/sau + ảnh Profiler vào báo cáo | ◐ | C, 05/12 (nhánh `GDD13_C15`): `Tools → Perf` – benchmark cố định (Development build, Vô tận wave 50 ×2, 100 quái, Thành bất tử, chụp 20–30 s; `-perfBenchmark`), `Build Perf Player`, `Analyze GC In Profile` (GC.Alloc theo đường mẫu + bộ đếm render từ file `.raw`); cờ thử URP lúc chạy `-perfCascades/-perfShadowDistance/-perfNoSsao`; 18 EM · **GC:** 4,3–5 KB/frame trước đây **không phải code game** mà là IMGUI chỉ có trong Development build: Developer Console bật do lỗi `HeroRageSettings is not assigned` lặp (sửa: port bản T-16 của A, nhánh `fix/hero_rage_settings`, chờ A duyệt) + `OnGUI` của DebugPanel F1 (B; Release bị bỏ) + overlay của package `com.unity.pipeline` (đã gỡ); benchmark tắt Console/DebugPanel cho giống Release → GC 5–14 B/frame · **Draw call:** trang trí map đã static batch (753 draw → 8 batch); phần tốn là ~155 skinned mesh × 4 cascade bóng + lượt DepthNormals của SSAO → nhánh `GDD13_C15_2` (PR 3 người): 2 cascade, bóng 35 m, tắt SSAO · **Trước → sau** (1920×1080 cửa sổ, 3 lần): RTX 3050 Laptop 128 → 209–228 FPS, 1% thấp 33 → 87–90, draw/batch 1637/919 → 589/382, 412 → 365 MB; Intel UHD (i5-12500H) 42–46 → 75–82 FPS, 1% thấp 18–34 → 47–61, frame chậm nhất 112–122 → 19–23 ms, 323 → 278 MB · **Soak 50 wave ×2** (RTX, cài đặt mới): 353,5 MB (w10) → 355,0 MB (w50), GC heap 10,0 → 10,2 MB – không rò rỉ · Còn: merge `GDD13_C15_2`, ảnh Profiler cho báo cáo (Tay), đo lại ngày 23 có đặt tướng |
| C-16 | 22, 24 | Build Release IL2CPP + Development | GDD 9 | `Builds/` (không commit) | Tay: chạy trên máy sạch | ☐ | |
| C-17 | 15–16 | Dựng map thật, ánh sáng, LOD | GDD 3 | `Scenes/Game.unity`, `Art/` | Tay: FPS vẫn đạt mục tiêu | ◐ | PR 1 (`GDD03_C17`, C, 25/11): `Tools → Map → Dress Map_Level1` dựng `Visuals/Dressing` từ Kenney Nature Kit + Castle Kit (CC0): 328 cây/đá ngoài tường, 345 cỏ/hoa/sỏi trong sân (không collider, cách đường ≥ 0,8 m), Thành, Cổng, đá, hồ; hộp graybox ẩn, collider/layer gameplay giữ nguyên; seed cố định (`Data/Settings/MapDressingSettings`); mặt trời + `MapAtmosphere` (`Audio/`, ambient + sương khi map bật) – không sửa scene; `PP_Match` thêm Tonemapping Neutral + Vignette; `Tools → Map → Render Map Preview`; 17 EM `Tests/EditMode/Map` · Tay: xóa Directional Light mặc định ở `Game.unity`, `C_Main` (C) và `B_Match` (**→ B**) · PR 2 (`GDD03_C17_2`, C, 05/12): `Tools → Enemies → Generate Enemy Mesh LODs` bật Mesh LOD (Unity 6.3, import) cho 5 FBX quái Quaternius, tối đa LOD 4 (vd Orc 2 587 → 283 tam giác); không `LODGroup`, không mức Culled (quái ở xa vẫn phải thấy), Animator quái đã `CullCompletely` từ C-08; không sửa `Enemy_Base`/Variant; 9 EM `Tests/EditMode/Map/EnemyLodTests` · Còn: đo FPS ở C-15 |
| C-18 | 19 | `FeedbackService`: rung camera (Impulse) khi Thiên thạch nổ, boss xuất hiện, Thành mất máu; tắt được trong Cài đặt | S11 | `Audio/` | Tay | ☑ | Tách từ C-14 cũ · `FeedbackService` (nguồn rung duy nhất, Impulse thời gian thật, `SetShakeEnabled` dừng ngay rung đang chạy), `FeedbackSettings` (shape/lực/giãn cách mỗi loại; Thành 0.5 s), `ShakeGate`, Ultimate qua `AnimatorShakeBehaviour` (chờ 3.1 #11); 6 EM + 7 PM `S11`; tay: `Test Shake/…` trong Sandbox `C_Main` · **→ B**: toggle Cài đặt + lưu `settings.cameraShake` · **→ A**: không tự tạo Impulse, `SkillData.cameraShake` = 0 |
| C-19 | phát sinh | **Tướng Thương nhân** (`hero_thuong_nhan`, Rare): cuối mỗi wave +52/91/143 Vàng theo cấp (ban đầu 40/70/110, tăng 30% ở `fix/lightning_chain`), tối đa 3 trên sân; vào gacha và bộ tướng khởi đầu. Lý do: chơi thử thấy không tích đủ Vàng để thủ (cùng lúc kéo dài đường đi, `feature/GDD03_path_130`) | S0, S4, S5, S8 | `heroes.csv`/Excel, `HeroData`, `HeroCsvImporter`, `PlacementRules`/`Validator`/`HeroPool`, `HeroEconomy`, `GameManager`, `StarterSettings`, `Editor/Heroes/PlaceholderHeroModel`, `Prefabs/Heroes/Hero_ThuongNhan` | 13 EM (`S4/MerchantEconomyTests`, `S0/BalanceImporterTests`); Tay: đặt 3 Thương nhân, cuối wave Vàng tăng đúng | ◐ | Ngoài lịch, A/B đồng ý; model tạm Quaternius Rogue (CC0) mượn animation Tu sĩ, icon tư thế Idle (`HeroArtEntry.iconIdlePose`); thay bằng model Hunyuan sau chỉ sửa `HeroArtCatalog` |
| C-20 | phát sinh | **Đổi tên hiển thị 10 tướng** (giữ nguyên `id`, file lưu cũ vẫn đọc được): Lôi Tiễn Thủ, Hỏa Pháp Sư, Băng Vệ Binh, Hỏa Tu Sĩ, Tuyết Ma, Lôi Pháp Sư, Lôi Thần Tướng, Hỏa Thánh Nữ, Hỏa Long Vương, Kim Thương Gia. Lý do: tên cũ nghe quê mùa (chơi thử) | GDD, S0, S6, S8 | `heroes.csv`/Excel (A), GDD/Đặc tả (.md + .docx), `Specs/S0,S4,S5,S6,S8`, `SRS`, `ROADMAP`, `TEAM_ASSIGNMENT`, `CLAUDE.md`, chữ mẫu `HudLayoutBuilder`/`LobbyLayoutBuilder` | Tay: `Tools → Import Balance CSV` rồi xem tên ở Gacha, Túi, ô deck, bảng tướng | ◐ | **C tiếp quản vùng của A** (CSV/Excel) và vùng dùng chung, nhánh `rename_heroes`, **draft chờ A và cả nhóm duyệt**; đã chạy importer (batchmode): 10 HeroData + 10 SkillData nội tại chỉ đổi `displayName`, 0 lỗi · nhật ký cũ trong `Docs/Tson/` giữ tên cũ |
| C-21 | phát sinh | **Gọi wave sớm**: đang wave vẫn bấm N / nút Bỏ qua để gọi wave sau, quái dồn lên, +50 Vàng; khóa khi wave mới nhất còn đang sinh quái (chặn bấm liên tục) hoặc ≥ 25 quái trên sân (còn sống + xếp hàng, `MatchEconomySettings.earlyCallMaxEnemies`), giết bớt thì mở lại; mỗi wave sạch trả Vàng cuối wave của nó, chỉ sang Nghỉ/Thắng khi mọi wave đang chạy đều sạch. Lý do: chơi thử muốn dồn quái lấy Vàng thay vì chỉ bỏ qua lúc nghỉ | S5 | `Game/MatchFlow`, `Game/GameManager`, `Game/MatchEconomySettings` (B), `Enemies/WaveManager` (A: thêm `IsSpawning`, `OnWaveSpawned`), `UI/Hud/HudController`, `UI/Match/MatchMenusController` (B), `Specs/S5`, `SRS`, `CLAUDE.md` | EM: `MatchFlowTests` (12 test gọi sớm) · Tay: wave 1 bấm N → wave 2 chạy cùng; dồn tới 25 quái thì nút ẩn | ◐ | **C tiếp quản vùng của B** (và 2 API đọc trong `WaveManager` của A) cùng vùng dùng chung, nhánh `early_wave_call`, **draft chờ A, B và cả nhóm duyệt** · GDD .docx chưa sửa |
| C-23 | phát sinh | **Hiệu ứng ghép tướng** (làm đẹp tính năng đã có, không đổi luật): ghép xong mở `MergeRevealScreen` (overlay trong `Screen_Collection`) – 3 thẻ bản thừa hiện ra, gom vào giữa, chớp sáng màu độ hiếm mới, tướng mới lật ra trên nền tia sáng xoay, âm thanh ra tướng theo độ hiếm như gacha; Epic/Legendary nảy mạnh hơn, Legendary dừng 0,3 s trước khi lật (`MergeRevealTiming`); bấm sân khấu để bỏ qua, Esc/“Tiếp tục” đóng; đóng xong Túi cuộn tới tướng mới, thẻ nháy và số bản thừa đếm lùi | GDD 5, 9 | `UI/Lobby/MergeRevealScreen.cs`, `MergeRevealTiming.cs`, `CollectionScreen.cs`, `LobbySounds.cs`; `Editor/UI/LobbyLayoutBuilder.MergeReveal.cs` (`Tools → UI → Add Merge Reveal`, `Redraw Merge Reveal Sprites`); `Prefabs/UI/Screen_Collection.prefab`; `Art/UI/UI_MergeRays.png`, `UI_MergeFlash.png` | 9 EM `Tests/EditMode/UI/MergeRevealTests` · Tay: ghép Common/Rare/Epic trong Lobby | ◐ | C tiếp quản phần code sảnh của B (`CollectionScreen`, `LobbySounds`, TEAM_ASSIGNMENT mục 5) – PR draft (`GDD10_C12_merge_fx`) chờ B duyệt; prefab, art, công cụ là vùng C · chạy thử Play Mode trong `Lobby.unity` (không lưu scene): Common→Rare đủ 4 nhịp, Epic→Legendary bỏ qua ra ngay trạng thái cuối, 0 lỗi |

---

## 7. Checklist cho mọi PR (người mở PR tự tick trong mô tả PR)

- [ ] Chỉ sửa file trong vùng của mình (`TEAM_ASSIGNMENT.md` mục 2), hoặc có issue `cross-owner` được chủ vùng đồng ý.
- [ ] Không hardcode số cân bằng; số mới nằm trong SO hoặc CSV.
- [ ] Không `Instantiate`/`Destroy` trong trận; không tạo rác trong `Update`.
- [ ] Không đọc input ngoài `InputRouter`; không sửa `Time.timeScale` ngoài `TimeController`.
- [ ] Test mới chạy xanh trong Test Runner; test cũ không đỏ.
- [ ] Đã tick dòng tương ứng ở mục 3–6 của file này.
- [ ] Nếu đổi luật, event, asmdef, chủ sở hữu hoặc lịch: đã cập nhật đủ các file theo bảng "Khi thay đổi một thứ" ở `CLAUDE.md` mục 1.
- [ ] Có "Hướng dẫn lắp trong Unity" nếu cần lắp component/prefab.
- [ ] Liệt kê `// STUB:` và `// ASSUMPTION:` còn lại.

---

## 8. Kiểm tra trước khi nộp (Ngày 27)

- [ ] Mọi dòng R01–R31 ở mục 2 đã ☑.
- [ ] Chơi trọn 3 màn và 15 wave Vô tận không lỗi trên build Release.
- [ ] Mở game lần đầu: có 5 tướng, 1.000 Ngọc, hướng dẫn màn 1 hiện.
- [ ] Tắt game ngay sau khi quay gacha, mở lại: còn tướng vừa quay, Ngọc đã trừ.
- [ ] Bảng Debug có trong bản Development, không có trong bản Release.
- [ ] FPS và GC đạt mục tiêu (C-15), có ảnh Profiler cho báo cáo.
- [ ] `ThirdParty/CREDITS.md` đủ nguồn và giấy phép.
