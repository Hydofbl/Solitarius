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
| mus_ambient_loop_72bpm_Ddorian (v2) | Motif: Sonic Bat Music Boxes (A 013, B 028, C 059; tek notalar, en fazla 4 yarım ses kaydırılmış). Arp: Karplus-Strong tel sentezi. Pad ve bas: sentez. Doku: The Noisery Moaning Metal, Bowed Screech Tonal Reverb 7 (filtreli) | Sonniss GDC 2026 |
| stg_level_complete (v2) | Müzik kutusu D majör arpej (A4 D5 F#5 A5 D6), tel arpeji, D majör pad, bas | Sonniss GDC 2026 |

Vuruşu sert olaylarda (key_take, key_insert, plate_press, plate_release) ilk vuruşun tepesi 3-5 dB bastırıldı. Buna rağmen
hedefin 2-4 dB altında kaldılar, çünkü kısa tık sesleri 400 ms ölçümünde düşük çıkar. v1 yedeği ve A/B dosyası `AudioReview/` altında.

Sonniss EULA: oyuna gömülü kullanım serbest, atıf gerekmez. Sesler tek başına satılamaz/dağıtılamaz,
yapay zeka eğitiminde kullanılamaz. Üretim betikleri: `dsp.py`, `synth.py`, `hybrid.py`, `sfx_v2.py` (oturum çalışma klasöründe).

## Müzik (v2)

- **mus_ambient_loop:** 72 BPM, D Dorian, 4/4, 64 ölçü (213.33 sn, 10 240 000 örnek). -20 LUFS integrated, tepe -4 dBTP. Yankı ve LFO'lar döngü boyunca dairesel hesaplandı, bu yüzden dikiş yok.
- **Form:**

  | Ölçü | Bölüm | İçerik |
  |---|---|---|
  | 0-7 | Giriş | Pad, pedal ve birkaç müzik kutusu notası |
  | 8-15 | A | Motif müzik kutusunda |
  | 16-23 | A' | Motif bir oktav aşağıda arpta, müzik kutusu üstte cevap veriyor |
  | 24-39 | B | Kırık akorlar, yavaş bas nabzı, metal kabarması, motifin açılışı bir kez yankı gibi |
  | 40-47 | A'' | Tam motif, arp iki oktav aşağıdan eşlik ediyor |
  | 48-55 | Coda | Soru yarım hızda |
  | 56-63 | Dinlenme | Pad ve metal, sonra yeniden giriş |

- **Motif:** Soru A4 D5 E5 F5 E5 D5 B4 (Dorian'ın B'sinde açık kalıyor). Cevap A4 D5 F5 A5 G5 F5 E5 D5 (D'ye dönüyor).
- **Bitiş sesi:** Çalarken `Sfx.DuckMusic` müziği 3.5 sn boyunca %30'a kısıyor, sonra 2.5 sn'de geri açıyor.
- **Dosyalar:** Üretim betiği `AudioReview/compose.py` (dsp.py ile). v1 yedeği ve A/B dosyası `AudioReview/` altında.
