# Ses kaynakları

`Assets/Audio/Resources` altındaki dosyalar çevrimdışı üretildi (numpy, 48 kHz).
SFX v2: her olay gerçek kayıtların üst üste bindirilmesiyle kurulur; yalnızca kesme, fade, EQ, yeniden örnekleme,
kazanç ve üstel sönüm kullanılır. Sentez çan, sweep, testere uğultusu ve yapay yankı yok (v1'in "yapay" duyulma nedeni buydu).
Repoya yalnızca karıştırılmış/işlenmiş sonuçlar girer. Ham kayıtlar `D:\Unity Projects\Panpoko\AudioSources` altında kalır.

Ton: D Dorian. Seviye hedefleri (en yüksek 400 ms penceresi, K-ağırlıklı): ödül -16, uyarı/geçiş -17/-18,
onay -19/-21, gezinme -21/-23, ayak sesi -29.5, müzik -20 LUFS (integrated), oda tonu -30 LUFS. Tepe ≤ -1 dBTP.

| Dosya | Katmanlar | Lisans |
|---|---|---|
| sfx_key_take | 344 Audio Car Foley: cup holder release + InMotionAudio ELECBuzz Buzz27 (sönen) | Sonniss GDC 2026 |
| sfx_key_insert | Epic Stock Media MECHLtch Deep Mechanism Latch 02 + The Noisery Metal Hit Thud 1 (vuruş 1, alçak geçiren) + Buzz27 + Car Foley lighting control tık | Sonniss GDC 2026 |
| sfx_key_shoot | Car Foley lighting control tık + 344 Audio WINDDsgn Wind Rush Whoosh | Sonniss GDC 2026 |
| sfx_door_open / close | Kenney Sci-Fi doorOpen_000 / doorClose_000 + ESM ROBTMvmt Servo Whine 04 (kapanışta yavaş) + Noisery Thud (vuruş 1 / 2) | CC0 + Sonniss |
| sfx_plate_press | Kenney Impact impactPlate_heavy_000 + Deep Mechanism Latch 02 | CC0 + Sonniss |
| sfx_plate_release | Kenney Impact impactPlate_medium_001 + Car Foley climate dial tık | CC0 + Sonniss |
| sfx_teleport | InMotionAudio ELECArc ArcDesign15 + Wind Rush Whoosh + 344 Audio Bass Drop Fast 16 (alçak geçiren) | Sonniss GDC 2026 |
| sfx_teleport_denied | Cinematic Sound Design: Deny Muted | Sonniss GDC 2026 |
| sfx_cube_grab / release | Kenney Sci-Fi forceField_000 (+ Buzz27, -14 dB) / forceField_001 | CC0 + Sonniss |
| sfx_cube_impact_01..03 | Kenney impactMetal_medium_000 / _001 / ESM HD Game Materials file impact; altlarında Noisery Thud vuruş 3 / 4 / 5 | CC0 + Sonniss |
| sfx_jump_ring | 344 Audio AEROJet Blast Off Clean (ateşleme) + Wind Rush Whoosh | Sonniss GDC 2026 |
| sfx_ui_hover / sfx_ui_click | 344 Audio Car Foley climate dial tık / InMotionAudio USA Hotel LightSwitch On05 (kısaltılmış) | Sonniss GDC 2026 |
| sfx_step_concrete_01..05 | Kenney Impact footstep_concrete_000..004 (düz kayıt) | CC0 |
| amb_roomtone_ship_loop | Cinematic Sound Design, Sci-Fi Drones: Roomtone Space Ship Interior Muted | Sonniss GDC 2026 |
| stg_level_complete, mus_ambient_loop | yalnızca sentez | — |

Vuruşu sert olaylarda (key_take, key_insert, plate_press, plate_release) ilk vuruşun tepesi 3-5 dB bastırıldı. Buna rağmen
hedefin 2-4 dB altında kaldılar, çünkü kısa tık sesleri 400 ms ölçümünde düşük çıkar. v1 yedeği ve A/B dosyası `AudioReview/` altında.

Sonniss EULA: oyuna gömülü kullanım serbest, atıf gerekmez. Sesler tek başına satılamaz/dağıtılamaz,
yapay zeka eğitiminde kullanılamaz. Üretim betikleri: `dsp.py`, `synth.py`, `hybrid.py`, `sfx_v2.py` (oturum çalışma klasöründe).
