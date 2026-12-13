"""Yer tutucu ses üretici (karar 296: stilize ses, büyük patlamalar ağır; karar 440: basit yer tutucu).
Çıktı: game/assets/audio/{sfx,music}/*.wav (44.1 kHz, 16 bit mono). Kararlı: aynı tohumla aynı dosya.
Kullanım: python tools/audiogen/gen.py  (numpy gerekir)
Gerçek sesler gelince aynı adla dosyayı değiştirmek yeter; eşleme game/data/audio.json'da.
"""
import os, wave
import numpy as np

SR = 44100
ROOT = os.path.join(os.path.dirname(__file__), "..", "..", "game", "assets", "audio")
rng = np.random.default_rng(1234)


def t(sec):
    return np.arange(int(SR * sec)) / SR


def env(n, a=0.005, d=0.2, curve=4.0):
    x = np.arange(n) / SR
    e = np.minimum(1, x / max(a, 1e-4)) * np.exp(-curve * np.maximum(0, x - a) / max(d, 1e-4))
    return e


def noise(n):
    return rng.uniform(-1, 1, n)


def lowpass(x, k):
    # basit hareketli ortalama süzgeci (k örnek)
    if k <= 1:
        return x
    c = np.cumsum(np.insert(x, 0, 0))
    y = (c[k:] - c[:-k]) / k
    return np.concatenate([y, np.zeros(k - 1)])


def sweep(f0, f1, sec, shape="sine"):
    tt = t(sec)
    f = np.geomspace(f0, f1, len(tt))
    ph = 2 * np.pi * np.cumsum(f) / SR
    if shape == "square":
        return np.sign(np.sin(ph))
    if shape == "saw":
        return 2 * ((ph / (2 * np.pi)) % 1) - 1
    return np.sin(ph)


def save(kind, name, x, peak=0.9):
    os.makedirs(os.path.join(ROOT, kind), exist_ok=True)
    x = np.asarray(x, dtype=np.float64)
    m = np.max(np.abs(x)) or 1
    x = x / m * peak
    # başta/sonda tık olmasın
    f = min(len(x) // 10, 200)
    if f > 0:
        x[:f] *= np.linspace(0, 1, f)
        x[-f:] *= np.linspace(1, 0, f)
    data = (x * 32767).astype(np.int16)
    p = os.path.join(ROOT, kind, name + ".wav")
    with wave.open(p, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(data.tobytes())
    print(p)


def sfx():
    # mermili top: kısa, sert "tak"
    n = int(SR * 0.18)
    save("sfx", "shot_kinetic", lowpass(noise(n), 3) * env(n, 0.001, 0.05, 3) + 0.6 * sweep(220, 70, 0.18) * env(n, 0.001, 0.06, 3))
    # lazer: inen parlak tıslama
    n = int(SR * 0.22)
    save("sfx", "shot_energy", sweep(1800, 400, 0.22, "square") * 0.35 * env(n, 0.002, 0.12, 3) + sweep(900, 300, 0.22) * env(n, 0.002, 0.15, 3))
    # kalkan vuruşu: cam gibi çınlama
    n = int(SR * 0.3)
    tt = t(0.3)
    save("sfx", "hit_shield", (np.sin(2 * np.pi * 1320 * tt) + 0.6 * np.sin(2 * np.pi * 1980 * tt) + 0.3 * noise(n)) * env(n, 0.001, 0.12, 4), 0.6)
    # zırh/gövde vuruşu: metal tok
    n = int(SR * 0.2)
    tt = t(0.2)
    save("sfx", "hit_hull", (lowpass(noise(n), 6) + np.sin(2 * np.pi * 160 * tt)) * env(n, 0.001, 0.07, 3), 0.7)
    # parça kopması
    n = int(SR * 0.45)
    save("sfx", "part_break", (lowpass(noise(n), 10) * 0.8 + sweep(400, 90, 0.45, "saw") * 0.4) * env(n, 0.002, 0.18, 3))
    # küçük patlama
    n = int(SR * 0.9)
    save("sfx", "explosion_small", (lowpass(noise(n), 18) + 0.8 * sweep(120, 35, 0.9)) * env(n, 0.003, 0.35, 3))
    # büyük patlama: ağır, uzun gürleme (karar 296)
    n = int(SR * 2.2)
    rumble = lowpass(noise(n), 60) * 2.5 + sweep(80, 25, 2.2) * 1.2
    crack = lowpass(noise(n), 4) * env(n, 0.001, 0.08, 3)
    save("sfx", "explosion_big", rumble * env(n, 0.01, 1.0, 2.2) + crack)
    # kazı lazeri döngüsü: uğultu (döngü için başı/sonu yumuşak)
    tt = t(1.0)
    hum = np.sin(2 * np.pi * 110 * tt) * 0.5 + np.sin(2 * np.pi * 220 * tt + np.sin(2 * np.pi * 6 * tt)) * 0.3 + lowpass(noise(len(tt)), 25) * 0.4
    save("sfx", "mining_loop", hum, 0.5)
    # arayüz
    n = int(SR * 0.06)
    save("sfx", "ui_click", np.sin(2 * np.pi * 1400 * t(0.06)) * env(n, 0.001, 0.02, 3), 0.5)
    n = int(SR * 0.25)
    tt = t(0.25)
    save("sfx", "ui_confirm", (np.sin(2 * np.pi * 660 * tt) * (tt < 0.1) + np.sin(2 * np.pi * 990 * tt) * (tt >= 0.1)) * env(n, 0.002, 0.2, 2), 0.5)
    n = int(SR * 0.35)
    save("sfx", "ui_error", sweep(300, 180, 0.35, "square") * env(n, 0.002, 0.2, 2), 0.4)
    # ganimet toplama: yükselen iki nota
    n = int(SR * 0.3)
    tt = t(0.3)
    save("sfx", "pickup", np.sin(2 * np.pi * np.where(tt < 0.12, 880, 1320) * tt) * env(n, 0.002, 0.25, 2), 0.5)
    # kapı atlaması: yükselen süpürme + uğultu
    n = int(SR * 1.6)
    save("sfx", "jump", sweep(60, 900, 1.6) * np.linspace(0.2, 1, n) * env(n, 0.3, 1.2, 1.5) + lowpass(noise(n), 30) * 0.3)
    # uyarı: kısa iki bip
    n = int(SR * 0.5)
    tt = t(0.5)
    save("sfx", "alert", np.sin(2 * np.pi * 740 * tt) * (((tt < 0.15) | ((tt > 0.25) & (tt < 0.4)))) * 0.8, 0.5)


def music():
    # Karar 443-445: elektronik + akustik karışım; katmanlı savaş müziği. Yer tutucu: aynı uzunlukta iki döngü.
    bpm = 80
    beat = 60 / bpm
    bars = 8
    sec = bars * 4 * beat
    tt = t(sec)
    n = len(tt)
    # akor dizisi (Am - F - C - G), yumuşak pad
    chords = [[220.0, 261.63, 329.63], [174.61, 220.0, 261.63], [196.0, 261.63, 329.63], [196.0, 246.94, 293.66]]
    pad = np.zeros(n)
    bar_len = int(SR * 4 * beat)
    for b in range(bars):
        ch = chords[b % 4]
        s0, s1 = b * bar_len, min(n, (b + 1) * bar_len)
        seg = tt[s0:s1] - tt[s0]
        e = np.minimum(1, seg / 1.2) * np.minimum(1, (seg[-1] - seg + 1e-3) / 0.8)
        for f in ch:
            pad[s0:s1] += (np.sin(2 * np.pi * f * seg) + 0.3 * np.sin(2 * np.pi * f * 2.003 * seg)) * e
    # yavaş arpej (akustik his: kısa sönümlü)
    arp = np.zeros(n)
    step = int(SR * beat / 2)
    for i in range(0, n - step, step):
        b = (i // bar_len) % 4
        f = chords[b][(i // step) % 3] * 2
        seg = tt[: step]
        arp[i:i + step] += np.sin(2 * np.pi * f * seg) * np.exp(-seg * 6)
    ambient = pad * 0.5 + arp * 0.35 + lowpass(noise(n), 200) * 0.05
    save("music", "ambient", ambient, 0.55)
    # savaş katmanı: davul + bas, aynı uzunluk ve tempo
    drums = np.zeros(n)
    kick_len = int(SR * 0.25)
    kick = sweep(120, 40, 0.25) * env(kick_len, 0.001, 0.12, 3)
    sn_len = int(SR * 0.18)
    snare = lowpass(noise(sn_len), 2) * env(sn_len, 0.001, 0.06, 3)
    hat_len = int(SR * 0.05)
    hat = noise(hat_len) * env(hat_len, 0.001, 0.01, 3) * 0.3
    eighth = int(SR * beat / 2)
    for k in range(0, n - kick_len, eighth):
        idx = k // eighth
        if idx % 8 in (0, 3, 4):
            drums[k:k + kick_len] += kick
        if idx % 8 in (2, 6):
            drums[k:k + sn_len] += snare
        drums[k:k + hat_len] += hat
    bass = np.zeros(n)
    for b in range(bars):
        f = chords[b % 4][0] / 2
        s0, s1 = b * bar_len, min(n, (b + 1) * bar_len)
        seg = tt[s0:s1] - tt[s0]
        bass[s0:s1] = np.sign(np.sin(2 * np.pi * f * seg)) * 0.4 * (0.6 + 0.4 * np.sin(2 * np.pi * seg / beat) ** 2)
    save("music", "combat_layer", drums + lowpass(bass, 20), 0.6)
    # gerilim katmanı (görev 84, karar 445: üç yoğunluk): alçak nabız + seyrek metal tık + yükselen nefes; aynı uzunluk
    tension = np.zeros(n)
    for b in range(bars):
        f = chords[b % 4][0] / 4
        s0, s1 = b * bar_len, min(n, (b + 1) * bar_len)
        seg = tt[s0:s1] - tt[s0]
        tension[s0:s1] += np.sin(2 * np.pi * f * seg) * (0.55 + 0.45 * np.sin(2 * np.pi * seg / (beat * 2)) ** 2)
    tick_len = int(SR * 0.04)
    tick = sweep(2400, 1800, 0.04) * env(tick_len, 0.001, 0.015, 3) * 0.25
    quarter = int(SR * beat)
    for k in range(0, n - tick_len, quarter):
        if (k // quarter) % 4 == 3:
            tension[k:k + tick_len] += tick
    breath = lowpass(noise(n), 60) * (0.5 + 0.5 * np.sin(2 * np.pi * tt / (bar_len / SR * 2))) * 0.25
    save("music", "tension_layer", tension * 0.6 + breath, 0.5)


if __name__ == "__main__":
    sfx()
    music()
