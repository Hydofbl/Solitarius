# itch.io sayfası

Sayfa metni İngilizce (itch.io okuru için). Kurulum notları Türkçe.

## Yükleme

1. Unity'de **Solitarius → Build for itch.io → Windows + WebGL**. Çıktılar `Builds/itch/` altında:
   - `Solitarius-Windows-1.0.zip`
   - `Solitarius-WebGL-1.0.zip`
   İlk WebGL build'i uzun sürer: Unity hedefi WebGL'e çevirip varlıkları yeniden içe aktarır, sonra Windows'a geri döner.
2. itch.io → oyunun sayfası → **Edit game**:
   - **Kind of project:** HTML.
   - **Windows zip:** Yükle, "Windows" işaretle.
   - **WebGL zip:** Yükle, "This file will be played in the browser" işaretle.
3. **Embed options:**
   - Viewport 1280 × 720.
   - "Fullscreen button" açık.
   - "Click to launch in fullscreen" kapalı.
   - "Mobile friendly" kapalı.
   - "SharedArrayBuffer support" kapalı.
4. **Kapak:** 630 × 500 (`Tools/itch/cover.py`). **Ekran görüntüleri:** 3-5 tane, 1920 × 1080.

## Ekran görüntüsü almak

- Unity'de Game görünümünü 1920 × 1080 yap ve Play'e bas.
- **F12:** Oyunun kendi karesini proje klasöründeki `Screenshots/` altına kaydeder. Masaüstünden bir şey girmez, Windows filigranı da çıkmaz.
- Yalnız editörde çalışır, oyunun build'ine girmez.

İyi kareler:
- L1'de ışıklar açıldıktan sonra soket ve kablo.
- L3'te yüksek oda, nervürler.
- L4 tavanı ve atlama halkası.
- Eşyalı bir köşe.
- Işınlanma anı.

---

## Short description / tagline

> Restore power to an empty station, one dark room at a time.

## Description

**Solitarius** is a short first-person puzzle game set on a silent, powerless space station.

Every room is dark until you bring its power back. Pull key balls out of their sockets and send them into empty ones, carry cubes onto pressure plates, and blink across the room with your teleport gun. Follow the red power cables to see which socket opens which door. Then watch the lights come on.

- 4 levels, each teaching one idea and then mixing it with the others
- Teleport anywhere the crosshair shows green corners
- Power cables, room lighting and signage that show what each puzzle does

Made at Parma Game Jam, then rebuilt and polished.

## Controls

| | |
|---|---|
| Move | W A S D |
| Look | Mouse |
| Jump | Space |
| Teleport | Left mouse |
| Take / send key ball, carry cube | Right mouse |
| Pause | Esc |

In the browser, click the game once so it can take the mouse.

## What's new in 1.0

- Levels reworked, with a control hint in every room
- Pause menu with mouse sensitivity and volume
- New sound: every effect rebuilt from real recordings, new music with a music-box theme
- The station got a look:
  - lights that come on as you restore each room
  - power cables from sockets to doors
  - sector colours and signage
  - station hardware for scale
- Upgraded to Unity 6, many bugs fixed

## Credits

- **Game developer:** Hidayet Furkan Birel
- **3D artist:** Eren İnce
- **Game designer:** Burak Şahingöz
- **Sound:** Kenney (CC0), Sonniss GDC Game Audio Bundle
- **Station props:** Kenney Space Station Kit (CC0)

## Tags

puzzle, first-person, sci-fi, 3D, singleplayer, short, atmospheric, teleportation, physics, game-jam
