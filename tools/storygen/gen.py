#!/usr/bin/env python3
"""Ana hikâye + bölge hikâyeleri + doktrin ağı verisinin tek kaynağı.

Çalıştır:  python3 tools/storygen/gen.py <depo kökü>
Yazar:     game/data/story/main.json, game/data/story/side.json, game/data/techweb.json
           game/locale/strings.csv (MS_/ARC_/TW_ anahtarlı satırları günceller; başka satırlara dokunmaz, yeni anahtarı sona ekler)

Ton (karar 371 + kullanıcı 13.12 19:28Z "hikâye çok canlı olmalı"): cümleler kısa ve düz; canlılığı karakterler,
olaylar ve seçimler taşır. Her ana görevin birden çok çözüm yolu var (kullanıcı 19:31Z: her rol oyunu bitirebilmeli).
Bölge hikâyeleri elle yazılmış, yere özgü, oyunda bir kez olur ve seçimle biter (kullanıcı 19:32Z: şablon dolgu yok).
"""
import csv
import io
import json
import os
import sys

ROOT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "..", "..")
STRINGS = {}  # key -> (en, tr)


def S(key, en, tr):
    if key in STRINGS and STRINGS[key] != (en, tr):
        raise SystemExit(f"çift anahtar farklı metin: {key}")
    STRINGS[key] = (en, tr)
    return key


def line(who, expr, key, en, tr):
    S(key, en, tr)
    return {"who": who, "expr": expr, "key": key}


def kp(step_id):
    return "MS_" + step_id.upper()


def alt(type_, role="any", **kw):
    d = {"type": type_, "role": role}
    d.update(kw)
    return d


def opt(step_id, oid, label_en, label_tr, text_en, text_tr, **kw):
    S(f"{kp(step_id)}_OPT_{oid.upper()}", label_en, label_tr)
    S(f"{kp(step_id)}_OPT_{oid.upper()}_TEXT", text_en, text_tr)
    d = {"id": oid}
    d.update(kw)
    return d


def step(sid, act, title, text, say=None, done=None, alts=None, choice=None, spawn=None, reward=None, site="", near_station=False,
         next="", if_flag="", end=False):
    S(kp(sid) + "_TITLE", *title)
    S(kp(sid) + "_TEXT", *text)
    d = {"id": sid, "act": act}
    if say: d["say"] = say
    if done: d["done"] = done
    if alts: d["alts"] = alts
    if choice: d["choice"] = choice
    if spawn: d["spawn"] = spawn
    if reward: d["reward"] = reward
    if site: d["site"] = site
    if near_station: d["nearStation"] = True
    if next: d["next"] = next
    if if_flag: d["ifFlag"] = if_flag
    if end: d["end"] = "1"
    return d


# =====================================================================================================================
# Genel arayüz metinleri
# =====================================================================================================================
for who, en, tr in [("USTA", "Usta (Tamay Ersoy)", "Usta (Tamay Ersoy)"), ("VELA", "Vela Kor, Amber Watch", "Vela Kor, Kehribar Gözcü Dairesi"),
                    ("NOOR", "Admiral İdris Noor", "Amiral İdris Noor"), ("KUZGUN", "Raven (Sela Brann)", "Kuzgun (Sela Brann)"),
                    ("DORT_CAN", "Four Chimes, Orun envoy", "Dört Çan, Orun elçisi"), ("WHISPER", "??? (comms static)", "??? (telsiz paraziti)"),
]:
    S("MS_WHO_" + who, en, tr)
for k, en, tr in [
    ("MS_CONTINUE", "Continue", "Devam"),
    ("MS_CHOICE_HEAD", "Decision", "Karar"),
    ("MS_CHOICE_LOCKED", "Not available: {0}", "Şu an yok: {0}"),
    ("MS_REQ_CREDITS", "needs {0} cr", "{0} kr gerekir"),
    ("MS_REQ_REP_BOTH", "needs standing {0} with both republics", "iki cumhuriyetle de {0} itibar gerekir"),
    ("MS_REQ_FLAG", "needs an earlier step", "önceki bir adım gerekir"),
    ("MS_MAIN_HEAD", "Main story", "Ana hikâye"),
    ("MS_SIDE_HEAD", "Local story", "Bölge hikâyesi"),
    ("MS_WAYS", "Ways to finish:", "Bitirme yolları:"),
    ("MS_PAY", "Pay {0:0} cr", "{0:0} kr öde"),
    ("MS_STEP_DONE", "Story: {0} done.", "Hikâye: {0} tamam."),
    ("MS_ERA_OPEN", "A new era opens: tier {0} technology can now be researched.", "Yeni çağ açıldı: {0}. kademe teknolojiler artık araştırılabilir."),
    ("MS_ERA_LOCKED", "The next era opens with the main story.", "Sonraki çağ ana hikâyeyle açılır."),
    ("QUESTS_MAIN", "★ {0} → {1}", "★ {0} → {1}"),
    ("QUESTS_SIDE", "◇ {0}: {1} → {2}", "◇ {0}: {1} → {2}"),
    ("QUESTS_ANCIENT", "◈ {0}: {1} → {2}", "◈ {0}: {1} → {2}"),
    ("QUESTS_RUMOR", "? Rumor: {0} → {1}", "? Söylenti: {0} → {1}"),
    ("MS_ROLE_COMBAT", "Fight", "Savaş"), ("MS_ROLE_TRADE", "Trade", "Ticaret"), ("MS_ROLE_EXPLORE", "Explore", "Keşif"),
    ("MS_ROLE_INDUSTRY", "Industry", "Sanayi"), ("MS_ROLE_DIPLOMACY", "Diplomacy", "Diplomasi"), ("MS_ROLE_ESCAPE", "Escape", "Kaçış"),
    ("MS_ROLE_FLEET", "Admiral", "Amiral"),
    # yol açıklamaları: {0} ilerleme, {1} gerekli, {2} mal, {3} sistem
    ("MS_ALT_SITE", "Slow down at the marked spot and scan ({0:0}/{1:0} s)", "İşaretli yerde yavaşla ve tara ({0:0}/{1:0} sn)"),
    ("MS_ALT_DOCK", "Dock at a station in {3}", "{3} sistemindeki istasyona yanaş"),
    ("MS_ALT_DOCK_ALIEN", "Dock at the Orun outpost in {3}", "{3} sistemindeki Orun karakoluna yanaş"),
    ("MS_ALT_REACH", "Travel to {3}", "{3} sistemine git"),
    ("MS_ALT_LEAVE", "Jump to any other system", "Başka bir sisteme atla"),
    ("MS_ALT_KILL", "Defeat pirates in {3} ({0:0}/{1:0})", "{3} sisteminde korsan yen ({0:0}/{1:0})"),
    ("MS_ALT_KILL_ANY", "Defeat pirates ({0:0}/{1:0})", "Korsan yen ({0:0}/{1:0})"),
    ("MS_ALT_KILL_ASH", "Defeat Ash shades ({0:0}/{1:0})", "Kül gölgesi yen ({0:0}/{1:0})"),
    ("MS_ALT_SOLD", "Sell goods at any station ({0:0}/{1:0})", "Herhangi bir istasyonda mal sat ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_ANOMALIES", "Scan anomalies ({0:0}/{1:0})", "Anomali tara ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_SCANS", "Survey or scout ({0:0}/{1:0})", "Tarama ya da keşif yap ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_MINED", "Mine ore ({0:0}/{1:0})", "Maden kaz ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_CONTRACTS", "Finish contracts ({0:0}/{1:0})", "Sözleşme bitir ({0:0}/{1:0})"),
    ("MS_ALT_LORE_READ", "Read ancient inscriptions or ruins ({0:0}/{1:0})", "Kadim yazıt ya da kalıntı oku ({0:0}/{1:0})"),
    ("MS_ALT_LORE", "Gather key fragments ({0:0}/{1:0}): read inscriptions and ruins", "Anahtar parçası topla ({0:0}/{1:0}): yazıt ve kalıntı oku"),
    ("MS_ALT_REP", "Reach standing {1:0} with a republic (best {0:0})", "Bir cumhuriyetle {1:0} itibara ulaş (en iyi {0:0})"),
    ("MS_ALT_FLEET", "Have {1:0} ships in your fleet ({0:0})", "Filonda {1:0} gemi olsun ({0:0})"),
    ("MS_ALT_CREDITS", "Hold {1:0} cr ({0:0})", "{1:0} kr biriktir ({0:0})"),
    ("MS_ALT_CARGO", "Carry {1:0} {2} ({0:0})", "Ambarda {1:0} {2} taşı ({0:0})"),
    ("MS_ALT_DELIVER", "Bring {1:0} {2} to {3} ({0:0} aboard)", "{3} sistemine {1:0} {2} götür (ambarda {0:0})"),
    ("MS_ALT_PAY", "Pay {1:0} cr in {3}", "{3} sisteminde {1:0} kr öde"),
    ("MS_ALT_AWAKE", "Wake the Silent Gate in {3}", "{3} sistemindeki Sessiz Kapı'yı uyandır"),
    ("MS_ALT_STAGE", "Follow the gate's trail", "Kapının izini sür"),
    ("MS_ALT_ENDING", "Decide at the Silent Gate", "Sessiz Kapı'da karar ver"),
]:
    S(k, en, tr)
for k, en, tr in [
    ("MS_ALT_CAREER_PLANET_SURVEYS", "Survey planets ({0:0}/{1:0})", "Gezegen tara ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_DISCOVERIES", "Discover new places ({0:0}/{1:0})", "Yeni yer keşfet ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_WRECKS_RECOVERED", "Recover wrecks ({0:0}/{1:0})", "Enkaz topla ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_SCOUT_REPORTS", "File scout reports ({0:0}/{1:0})", "Keşif raporu ver ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_CHARTS", "Chart routes ({0:0}/{1:0})", "Rota haritala ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_RESCUES", "Rescue crews ({0:0}/{1:0})", "Mürettebat kurtar ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_CAMPS_CLEARED", "Clear enemy camps ({0:0}/{1:0})", "Düşman kampı temizle ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_PROBES", "Launch probes ({0:0}/{1:0})", "Sonda fırlat ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_DERELICTS", "Board derelicts ({0:0}/{1:0})", "Terk edilmiş gemiye çık ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_CONTRACTS_DONE", "Finish contracts ({0:0}/{1:0})", "Sözleşme bitir ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_BEACON_JUMPS", "Jump via beacons or ancient gates ({0:0}/{1:0})", "İşaretçi ya da kadim kapıyla atla ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_WORMHOLES", "Travel through wormholes ({0:0}/{1:0})", "Solucan deliğinden geç ({0:0}/{1:0})"),
    ("MS_ALT_CAREER_FABRICATED", "Fabricate parts aboard ({0:0}/{1:0})", "Gemide parça üret ({0:0}/{1:0})"),
    ("MS_ALT_DAYS", "Let time pass: {0:0}/{1:0} days (do anything else meanwhile)", "Zaman geçsin: {0:0}/{1:0} gün (bu arada başka şey yap)"),
    ("MS_ALT_STILL", "Hold still, weapons silent ({0:0}/{1:0} s)", "Kıpırdama, silahlar sussun ({0:0}/{1:0} sn)"),
    ("MS_ALT_CHRONICLE", "Read chapters of the Eight Houses' chronicle ({0:0}/{1:0})", "Sekiz Hane kroniğinden bölüm oku ({0:0}/{1:0})"),
    ("MS_ALT_DAY", "Wait until day {1:0} (day {0:0})", "{1:0}. güne kadar bekle ({0:0}. gün)"),
    ("MS_ALT_FLAG", "Finish the earlier story step", "Önceki hikâye adımını bitir"),
    ("MS_ALT_KILL_ASH_IN", "Defeat Ash shades in {3} ({0:0}/{1:0})", "{3} sisteminde Kül gölgesi yen ({0:0}/{1:0})"),
    ("MS_ALT_GEAR", "needs: {0}", "gerekir: {0}"),
    ("TITLE_KEEPER_HEARD", "Heard by the Last Keeper", "Son Bekçi'nin Dinlediği"),
]:
    S(k, en, tr)
for n in range(1, 6):
    S(f"MS_ALT_TECH_{n}", f"Learn tier {n}+ technologies or doctrines ({{0:0}}/{{1:0}})", f"{n}. kademe ve üstü teknoloji ya da doktrin öğren ({{0:0}}/{{1:0}})")
for n in range(2, 6):
    S(f"MS_ERA_OPEN_{n}", f"A new era opens: tier {n} parts and doctrines can now be researched.", f"Yeni çağ açıldı: {n}. kademe parçalar ve doktrinler artık araştırılabilir.")
for n, en, tr in [(1, "Act 1: The Blinking Gate", "Perde 1: Kırpışan Kapı"), (2, "Act 2: Ash Dust", "Perde 2: Kül Tozu"),
                  (3, "Act 3: Servants of the Keepers", "Perde 3: Bekçilerin Hizmetkârları"), (4, "Act 4: The Silent Gate", "Perde 4: Sessiz Kapı")]:
    S(f"MS_ACT_{n}", en, tr)

SIDE = []


def arc(aid, where, title, rumor, steps, kind="side", mood="", atmos=None):
    S(f"ARC_{aid.upper()}_TITLE", *title)
    S(f"ARC_{aid.upper()}_RUMOR", *rumor)
    d = {"id": aid, "kind": kind, "where": where, "steps": steps}
    if mood: d["mood"] = mood
    if atmos:
        d["atmos"] = [S(f"ARC_{aid.upper()}_ATMO_{i}", en, tr) for i, (en, tr) in enumerate(atmos, 1)]
    SIDE.append(d)


def tale(aid, where, family, verb, title, rumor, steps, mood="", atmos=None):
    """Yol hikâyesi: elle yazılmış, oyunda bir kez; family/verb tekrar önleme için (MainStory.Ready/PlaceSide)."""
    arc(aid, where, title, rumor, steps, kind="tale", mood=mood, atmos=atmos)
    SIDE[-1]["family"] = family
    SIDE[-1]["verb"] = verb


M = []
HERE = os.path.dirname(os.path.abspath(__file__))
for _part in ("main_arc.py", "main_arc2.py", "main_arc3.py", "companion.py", "main_order.py", "side_arcs.py", "ancient_arcs.py", "alien_arcs.py", "tales.py", "tales2.py", "aftermath.py", "lore.py"):
    _p = os.path.join(HERE, _part)
    if os.path.exists(_p):
        exec(compile(open(_p, encoding="utf-8").read(), _p, "exec"), globals())

# BİRİNCİ KURAL (kullanıcı 14.12 04:31Z): tekrara düşme. Hikâye metinlerinde aynı satır iki kez olmaz;
# yol hikâyelerinin satırları hiçbir hikâye satırına %80'den fazla benzemez.
import difflib
_story = {k: v for k, v in STRINGS.items() if k.startswith(("MS_", "ARC_", "T_", "S_", "AL_", "A_", "CODEX_LORE_")) and "_ALT_" not in k}
_seen = {}
for _k, (_en, _tr) in _story.items():
    for _txt in (_en, _tr):
        if len(_txt) < 25: continue
        if _txt in _seen and _seen[_txt] != _k:
            raise SystemExit(f"tekrar eden satır: {_k} = {_seen[_txt]}: {_txt[:60]}")
        _seen[_txt] = _k
_tales = [(k, en) for k, (en, tr) in _story.items() if (k.startswith("T_") or k.startswith(("MS_T_", "ARC_T_"))) and len(en) >= 40]
_all = [(k, en) for k, (en, tr) in _story.items() if len(en) >= 40]
for _k, _a in _tales:
    for _k2, _b in _all:
        if _k2 == _k: continue
        _m = difflib.SequenceMatcher(None, _a, _b)
        if _m.real_quick_ratio() > 0.8 and _m.quick_ratio() > 0.8 and _m.ratio() > 0.8:
            raise SystemExit(f"çok benzer satır: {_k} ~ {_k2}")

# her career yolunun arayüz metni olmalı
for _arc in [{"steps": M}] + SIDE:
    for _st in _arc["steps"]:
        for _a in _st.get("alts", []):
            if _a["type"] == "career" and "MS_ALT_CAREER_" + _a["key"].upper() not in STRINGS:
                raise SystemExit("career metni yok: " + _a["key"])

# =====================================================================================================================
# DOKTRİN AĞI
# =====================================================================================================================
BR = [("line", "Line ships", "Hat Gemisi", "Large warships (L and up): damage, armor and shields.", "Büyük savaş gemileri (L ve üstü): hasar, zırh ve kalkan."),
      ("escort", "Escorts and interceptors", "Avcı ve Önleyici", "Small and medium warships: speed, evasion and bite.", "Küçük ve orta savaş gemileri: hız, kaçınma ve diş."),
      ("carrier", "Carriers", "Taşıyıcı", "Ships with hangars: more drones and harder-hitting drones.", "Hangarlı gemiler: daha çok dron ve daha sert vuran dronlar."),
      ("support", "Supply and repair", "İkmal ve Onarım", "Support ships: repair, fleet shields and lower upkeep.", "Destek gemileri: onarım, filo kalkanı ve düşük bakım gideri."),
      ("scout", "Scouting and sensors", "Keşif ve Algı", "Scouts: sensor range, scouting speed, reading ancient sites.", "Keşif gemileri: algı menzili, keşif hızı, kadim yerleri okuma."),
      ("industry", "Mining and trade", "Maden ve Ticaret", "Miners and freighters: dig faster, sell higher, survive longer.", "Madenci ve yük gemileri: daha hızlı kaz, daha pahalı sat, daha uzun yaşa."),
      ("command", "Command", "Komuta", "The whole fleet: command points, fleet damage and armor.", "Tüm filo: komuta puanı, filo hasarı ve zırhı.")]
for b, en, tr, den, dtr in BR:
    S(f"TW_BRANCH_{b.upper()}", en, tr)
    S(f"TW_BRANCH_{b.upper()}_TEXT", den, dtr)

BASE = {1: 15, 2: 30, 3: 50, 4: 80, 5: 130}
NODES = []


def node(nid, branch, tier, en, tr, eff, excl="", cross="", gear=""):
    S(f"TW_{nid.upper()}", en, tr)
    d = {"id": nid, "branch": branch, "tier": tier, "era": tier, "cost": BASE[tier], "effects": eff, "excl": excl, "cross": cross}
    if gear: d["gear"] = gear  # rol eşyası: filoda bu etiketli parça olmadan açılmaz (araştırmacı/madenci/tüccar)
    NODES.append(d)


node("line1", "line", 1, "Heavy batteries", "Ağır bataryalar", {"dmg": 0.08})
node("line2", "line", 2, "Armor belts", "Zırh kuşakları", {"armor": 0.10}, cross="t_reactive")
node("line3a", "line", 3, "Broadside doctrine", "Yaylım ateşi", {"dmg": 0.15}, excl="line3")
node("line3b", "line", 3, "Fortress stance", "Kale duruşu", {"armor": 0.15, "shield": 0.10}, excl="line3")
node("line4", "line", 4, "Fire control net", "Ateş kontrol ağı", {"dmg": 0.10, "armor": 0.05}, cross="t_targeting")
node("line5a", "line", 5, "Doomsday battery", "Kıyamet bataryası", {"dmg": 0.25}, excl="line5")
node("line5b", "line", 5, "Walking fortress", "Yürüyen kale", {"armor": 0.30, "shield": 0.15}, excl="line5")

node("esc1", "escort", 1, "Nimble pilots", "Çevik pilotlar", {"thrust": 0.10})
node("esc2", "escort", 2, "Jinking", "Kaçamak manevra", {"evade": 0.05})
node("esc3a", "escort", 3, "Wolf pack", "Kurt sürüsü", {"dmg": 0.15}, excl="esc3")
node("esc3b", "escort", 3, "Escort screen", "Refakat perdesi", {"shield": 0.20, "armor": 0.05}, excl="esc3")
node("esc4", "escort", 4, "Afterburners", "Art yakıcılar", {"thrust": 0.15, "evade": 0.03}, cross="t_gimbal")
node("esc5a", "escort", 5, "Death dance", "Ölüm dansı", {"evade": 0.08, "dmg": 0.15}, excl="esc5")
node("esc5b", "escort", 5, "Guardian shield", "Koruyucu kalkan", {"shield": 0.30, "armor": 0.10}, excl="esc5")

node("car1", "carrier", 1, "Deck crews", "Güverte ekipleri", {"drone_dmg": 0.10})
node("car2", "carrier", 2, "Hardened decks", "Sağlam güverte", {"armor": 0.10, "shield": 0.10})
node("car3a", "carrier", 3, "Wing doctrine", "Kanat doktrini", {"drones": 1}, excl="car3", cross="t_carriers")
node("car3b", "carrier", 3, "Bomber doctrine", "Bombacı doktrini", {"drone_dmg": 0.25}, excl="car3", cross="t_carriers")
node("car4", "carrier", 4, "Flight deck armor", "Uçuş güvertesi zırhı", {"armor": 0.20})
node("car5a", "carrier", 5, "Swarm", "Sürü", {"drones": 1, "drone_dmg": 0.10}, excl="car5")
node("car5b", "carrier", 5, "Heavy wings", "Ağır kanatlar", {"drone_dmg": 0.35}, excl="car5")

node("sup1", "support", 1, "Field repair", "Saha onarımı", {"repair": 0.15})
node("sup2", "support", 2, "Supply chain", "Lojistik zinciri", {"upkeep": -0.10})
node("sup3a", "support", 3, "Shield relay", "Kalkan rölesi", {"shield_all": 0.10}, excl="sup3")
node("sup3b", "support", 3, "Repair teams", "Onarım ekipleri", {"repair": 0.30}, excl="sup3")
node("sup4", "support", 4, "Supply web", "İkmal ağı", {"upkeep": -0.10, "armor": 0.15}, cross="t_supply")
node("sup5a", "support", 5, "Lifeline", "Hayat damarı", {"shield_all": 0.15}, excl="sup5")
node("sup5b", "support", 5, "Endless yard", "Sonsuz tersane", {"repair": 0.50}, excl="sup5")

node("sco1", "scout", 1, "Long ears", "Uzun kulak", {"ping": 0.25})
node("sco2", "scout", 2, "Quick reading", "Hızlı okuma", {"read": 0.30, "scout_time": -0.10})
node("sco3a", "scout", 3, "Trail hunter", "İz sürücü", {"scout_time": -0.25, "ping": 0.25}, excl="sco3")
node("sco3b", "scout", 3, "Ghost running", "Hayalet seyir", {"thrust": 0.15, "evade": 0.08}, excl="sco3")
node("sco4", "scout", 4, "Keeper tongues", "Kadim diller", {"read": 0.40, "lore_pts": 0.25}, gear="archaeology")
node("sco5a", "scout", 5, "Cartographer", "Haritacı", {"scout_time": -0.25, "ping": 0.50}, excl="sco5")
node("sco5b", "scout", 5, "Keeper's eye", "Bekçi gözü", {"read": 0.50, "lore_pts": 0.25, "evade": 0.05}, excl="sco5", gear="lab")

node("ind1", "industry", 1, "Efficient lasers", "Verimli lazerler", {"mine": 0.15})
node("ind2", "industry", 2, "Market sense", "Pazar bilgisi", {"sell": 0.04})
node("ind3a", "industry", 3, "Deep cutting", "Derin kazı", {"mine": 0.30}, excl="ind3", gear="prospector")
node("ind3b", "industry", 3, "Trader network", "Tüccar ağı", {"sell": 0.06, "upkeep": -0.05}, excl="ind3")
node("ind4", "industry", 4, "Armored holds", "Zırhlı ambarlar", {"armor": 0.25, "shield": 0.10})
node("ind5a", "industry", 5, "Planet eater", "Gezegen yiyen", {"mine": 0.50}, excl="ind5", gear="drill_heavy")
node("ind5b", "industry", 5, "Trade dynasty", "Ticaret hanedanı", {"sell": 0.10}, excl="ind5", gear="market")

node("cmd1", "command", 1, "Chain of command", "Komuta zinciri", {"fleet": 1})
node("cmd2", "command", 2, "Shared channel", "Ortak telsiz", {"dmg_all": 0.04})
node("cmd3a", "command", 3, "Attack doctrine", "Saldırı doktrini", {"dmg_all": 0.06}, excl="cmd3")
node("cmd3b", "command", 3, "Defense doctrine", "Savunma doktrini", {"armor_all": 0.06}, excl="cmd3")
node("cmd4", "command", 4, "Admiralty", "Amirallik", {"fleet": 1}, cross="t_command")
node("cmd5a", "command", 5, "Grand armada", "Büyük armada", {"fleet": 2}, excl="cmd5")
node("cmd5b", "command", 5, "Unbreakable line", "Sarsılmaz hat", {"armor_all": 0.10, "shield_all": 0.10}, excl="cmd5")

for k, en, tr in [
    ("TW_TITLE", "Doctrine web", "Doktrin ağı"),
    ("TW_INTRO", "Each branch only helps ships of its role. At tiers 3 and 5 you pick one of two specialisations.",
     "Her dal yalnız kendi rolündeki gemilere yarar. 3. ve 5. kademede iki uzmanlıktan birini seçersin."),
    ("TW_LEARN", "Learn ({0:0} pts)", "Öğren ({0:0} puan)"),
    ("TW_OWNED", "Learned", "Öğrenildi"),
    ("TW_BLOCK_EXCL", "Other specialisation chosen", "Öteki uzmanlık seçildi"),
    ("TW_BLOCK_PREV", "Needs the previous tier", "Önceki kademe gerekir"),
    ("TW_BLOCK_CROSS", "Needs technology: {0}", "Teknoloji gerekir: {0}"),
    ("TW_BLOCK_ERA", "Needs era {0}", "{0}. çağ gerekir"),
    ("TW_BLOCK_STORY", "Opens with the main story", "Ana hikâyeyle açılır"),
    ("TW_BLOCK_GEAR", "Needs a role item in your fleet: {0}", "Filoda rol eşyası gerekir: {0}"),
    ("RESEARCH_WHY_GEAR", "Needs a role item in your fleet: {0}", "Filoda rol eşyası gerekir: {0}"),
    ("RESEARCH_WHY_REP", "Needs standing {1} with {0}", "{0} ile {1} itibar gerekir"),
    ("RESEARCH_ROLE_LOCK", "Role item: {0}", "Rol eşyası: {0}"),
    ("TW_YOUR_FLEET", "Your fleet: {0}", "Filon: {0}"),
    ("TW_EFF_DMG", "{0:+0%} damage", "{0:+0%} hasar"),
    ("TW_EFF_ARMOR", "{0:+0%} armor", "{0:+0%} zırh"),
    ("TW_EFF_SHIELD", "{0:+0%} shields", "{0:+0%} kalkan"),
    ("TW_EFF_THRUST", "{0:+0%} thrust", "{0:+0%} itki"),
    ("TW_EFF_EVADE", "{0:+0%} evasion", "{0:+0%} kaçınma"),
    ("TW_EFF_DRONE_DMG", "{0:+0%} drone damage", "{0:+0%} dron hasarı"),
    ("TW_EFF_DRONES", "+{0:0} drone per hangar", "Hangar başına +{0:0} dron"),
    ("TW_EFF_REPAIR", "{0:+0%} repair speed", "{0:+0%} onarım hızı"),
    ("TW_EFF_UPKEEP", "{0:+0%} fleet upkeep", "{0:+0%} filo gideri"),
    ("TW_EFF_SHIELD_ALL", "{0:+0%} shields, whole fleet", "{0:+0%} kalkan, tüm filo"),
    ("TW_EFF_PING", "{0:+0%} sensor range", "{0:+0%} algı menzili"),
    ("TW_EFF_SCOUT_TIME", "{0:+0%} scouting time", "{0:+0%} keşif süresi"),
    ("TW_EFF_READ", "{0:+0%} reading speed (ruins, story sites)", "{0:+0%} okuma hızı (kalıntı, hikâye yeri)"),
    ("TW_EFF_LORE_PTS", "{0:+0%} research from ruins and inscriptions", "{0:+0%} kalıntı ve yazıt araştırması"),
    ("TW_EFF_MINE", "{0:+0%} mining speed", "{0:+0%} kazı hızı"),
    ("TW_EFF_SELL", "{0:+0%} sell prices", "{0:+0%} satış fiyatı"),
    ("TW_EFF_FLEET", "+{0:0} command level (fleet points)", "+{0:0} komuta seviyesi (filo puanı)"),
    ("TW_EFF_DMG_ALL", "{0:+0%} damage, whole fleet", "{0:+0%} hasar, tüm filo"),
    ("TW_EFF_ARMOR_ALL", "{0:+0%} armor, whole fleet", "{0:+0%} zırh, tüm filo"),
    ("TW_ROLE_LINE", "line", "hat"), ("TW_ROLE_ESCORT", "escort", "avcı"), ("TW_ROLE_CARRIER", "carrier", "taşıyıcı"),
    ("TW_ROLE_SUPPORT", "support", "destek"), ("TW_ROLE_SCOUT", "scout", "keşif"), ("TW_ROLE_INDUSTRY", "industry", "sanayi"),
    ("TW_TAB_ENGINEERING", "Engineering", "Mühendislik"), ("TW_TAB_DOCTRINE", "Doctrines", "Doktrinler"),
]:
    S(k, en, tr)


# =====================================================================================================================
# yazma
# =====================================================================================================================
def dump(path, obj):
    with open(path, "w", encoding="utf-8") as f:
        json.dump(obj, f, ensure_ascii=False, indent=1)
        f.write("\n")


os.makedirs(os.path.join(ROOT, "game/data/story"), exist_ok=True)
dump(os.path.join(ROOT, "game/data/story/main.json"), {"arcs": [{"id": "main", "kind": "main", "steps": M}]})
dump(os.path.join(ROOT, "game/data/story/side.json"), {"arcs": SIDE})
dump(os.path.join(ROOT, "game/data/techweb.json"), {"branches": [b[0] for b in BR], "nodes": NODES})

csv_path = os.path.join(ROOT, "game/locale/strings.csv")
with open(csv_path, encoding="utf-8", newline="") as f:
    raw = f.read()
rows = list(csv.reader(io.StringIO(raw)))
index = {r[0]: i for i, r in enumerate(rows) if r}
added = changed = 0
for key, (en, tr) in STRINGS.items():
    en_e, tr_e = en.replace("\n", "\\n"), tr.replace("\n", "\\n")
    if key in index:
        r = rows[index[key]]
        if r[1:3] != [en_e, tr_e]:
            rows[index[key]] = [key, en_e, tr_e]
            changed += 1
    else:
        rows.append([key, en_e, tr_e])
        added += 1
out = io.StringIO()
w = csv.writer(out, lineterminator="\n")
for r in rows:
    w.writerow(r)
with open(csv_path, "w", encoding="utf-8", newline="") as f:
    f.write(out.getvalue())
print(f"main steps {len(M)}, side arcs {len(SIDE)}, nodes {len(NODES)}, strings +{added} ~{changed}")
