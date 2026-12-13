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


def step(sid, act, title, text, say=None, done=None, alts=None, choice=None, spawn=None, reward=None, site="", near_station=False):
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
for n in range(2, 6):
    S(f"MS_ERA_OPEN_{n}", f"A new era opens: tier {n} parts and doctrines can now be researched.", f"Yeni çağ açıldı: {n}. kademe parçalar ve doktrinler artık araştırılabilir.")
for n, en, tr in [(1, "Act 1: The Blinking Gate", "Perde 1: Kırpışan Kapı"), (2, "Act 2: Ash Dust", "Perde 2: Kül Tozu"),
                  (3, "Act 3: Servants of the Keepers", "Perde 3: Bekçilerin Hizmetkârları"), (4, "Act 4: The Silent Gate", "Perde 4: Sessiz Kapı")]:
    S(f"MS_ACT_{n}", en, tr)

# =====================================================================================================================
# ANA YAY
# =====================================================================================================================
M = []

M.append(step("m1_signal", 1,
    ("The signal", "Sinyal"),
    ("Something fell out of the gate when it went dark. Fly to the wreck near the station, slow down beside it and scan.",
     "Kapı karardığında içinden bir şey düştü. İstasyonun yanındaki enkaza uç, yanında yavaşla ve tara."),
    say=[line("narrator", "act", "MS_ACT_1", "Act 1: The Blinking Gate", "Perde 1: Kırpışan Kapı"),
         line("usta", "worried", "MS_M1_SIGNAL_SAY1",
              "The gate just went quiet for nine seconds. Forty years, not once. And when it went quiet, something fell out of it.",
              "Kapı az önce dokuz saniye sustu. Kırk yıldır bir kez bile susmadı. Sustuğu anda da içinden bir şey düştü."),
         line("usta", "calm", "MS_M1_SIGNAL_SAY2",
              "You can see it from the dock. Go and look. I'll finish my coffee.",
              "İskeleden görünüyor. Git bak. Ben kahvemi bitireyim.")],
    done=[line("narrator", "act", "MS_M1_SIGNAL_DONE1",
               "A courier, the Patience. One pilot, dead in the seat. The last log entry: \"They are closing the gates. All of them.\" In a locked case: a dark stone, warm to the touch.",
               "Bir kurye, Sabır. Tek pilot, koltuğunda ölü. Son seyir kaydı: \"Kapıları kapatıyorlar. Hepsini.\" Kilitli bir kutuda: karanlık bir taş, eline sıcak geliyor."),
          line("whisper", "static", "MS_M1_SIGNAL_DONE2", "...warm... ...open... ...warm...", "...sıcak... ...açık... ...sıcak...")],
    alts=[alt("site", "explore", system="start", time=5)],
    reward={"credits": 120}, near_station=True))

M.append(step("m1_crows", 1,
    ("Carrion crows", "Leş kargaları"),
    ("Two pirate scouts came for the wreck. Fight them, or run for the station.",
     "İki korsan izci enkaz için geldi. Savaş ya da istasyona kaç."),
    say=[line("kuzgun", "smug", "MS_M1_CROWS_SAY1",
              "Well, look at that. A baby captain sitting on my salvage. Hand over the stone and fly home, chick.",
              "Bak sen. Benim hurdamın üstünde oturan bir yavru kaptan. Taşı ver ve evine uç, yavru."),
         line("usta", "worried", "MS_M1_CROWS_SAY2", "That's Raven's crew. Don't argue with them. Either shoot or come home.",
              "Bunlar Kuzgun'un adamları. Onlarla tartışma. Ya ateş et ya eve gel.")],
    done=[line("usta", "calm", "MS_M1_CROWS_DONE1", "You're alive. Good. Bring that stone to my table, and wipe your boots.",
               "Yaşıyorsun. İyi. O taşı masama getir, ayaklarını da sil.")],
    alts=[alt("kill", "combat", count=2), alt("dock", "escape", system="start")],
    spawn={"kind": "pirates", "count": 2, "system": "start"},
    reward={"credits": 100}, near_station=True))

M.append(step("m1_table", 1,
    ("Usta's table", "Usta'nın masası"),
    ("Dock at the station and show Usta what you found.", "İstasyona yanaş ve bulduğunu Usta'ya göster."),
    say=[line("usta", "calm", "MS_M1_TABLE_SAY1",
              "Put it down. Slowly. ...This is a Keeper key. A piece of one. The people who built the gates left a lock, and this is part of the key.",
              "Koy şuraya. Yavaş. ...Bu bir Bekçi anahtarı. Bir parçası. Kapıları yapanlar bir kilit bırakmış, bu da anahtarın bir parçası."),
         line("usta", "worried", "MS_M1_TABLE_SAY2",
              "Sell it and you'll be rich for a week, then dead. Tell someone and they'll own you. Keep it and everybody hunts you. Your call.",
              "Satarsan bir hafta zengin olursun, sonra ölürsün. Birine söylersen seni satın alırlar. Saklarsan herkes seni avlar. Karar senin.")],
    choice=[
        opt("m1_table", "amber", "Report it to the Amber Republic", "Kehribar Cumhuriyeti'ne bildir",
            "Vela Kor pays well and asks few questions. Amber standing +10, 300 cr.",
            "Vela Kor iyi öder, az soru sorar. Kehribar itibarı +10, 300 kr.",
            credits=300, rep={"republic_b": 10}, flag="told_amber",
            then=[line("vela", "polite", "MS_M1_TABLE_AMBER", "Thank you, captain. The Republic remembers its friends. We will be in touch. Often.",
                        "Teşekkürler kaptan. Cumhuriyet dostlarını unutmaz. Görüşeceğiz. Sık sık.")]),
        opt("m1_table", "azure", "Report it to the Azure Union", "Mavi Birlik'e bildir",
            "Admiral Noor wants it logged and buried. Azure standing +10, free repairs on record.",
            "Amiral Noor kayda geçirip gömmek istiyor. Mavi itibarı +10.",
            rep={"republic_a": 10}, flag="told_azure",
            then=[line("noor", "stern", "MS_M1_TABLE_AZURE", "Logged. Fragment, one. Courier, one, deceased. Do not open the case again, captain. That is an order, even if you don't take orders.",
                        "Kayda geçti. Parça, bir. Kurye, bir, ölü. Kutuyu bir daha açmayın kaptan. Bu bir emir, emir almasanız bile.")]),
        opt("m1_table", "secret", "Keep it. Tell no one.", "Sakla. Kimseye söyleme.",
            "No reward. The Orun will trust you more later; Raven will look harder.",
            "Ödül yok. Orun ileride sana daha çok güvenir; Kuzgun daha sıkı arar.",
            flag="kept_secret", morale=5,
            then=[line("usta", "grin", "MS_M1_TABLE_SECRET", "Good. I never saw it. Now I need a new cup, I dropped mine when you walked in.",
                        "İyi. Ben görmedim. Şimdi yeni bir fincan lazım, sen girince elimden düştü.")]),
    ],
    reward={"fragment": True}, site="start", near_station=True))

M.append(step("m1_read", 1,
    ("Can it be read?", "Okunabilir mi?"),
    ("The stone hums near Keeper writing. Read an ancient inscription or ruin, or study anomalies until it answers.",
     "Taş, Bekçi yazısına yaklaşınca uğulduyor. Bir kadim yazıt ya da kalıntı oku, ya da cevap verene dek anomali tara."),
    say=[line("usta", "calm", "MS_M1_READ_SAY1",
              "Old salvagers say the gate rings have writing on them. Most people never slow down to look. You should.",
              "Eski hurdacılar kapı halkalarında yazı olduğunu söyler. Çoğu kimse bakmak için yavaşlamaz. Sen yavaşla.")],
    done=[line("narrator", "act", "MS_M1_READ_DONE1",
               "The stone and the writing hum together. One line becomes clear: \"Eight keys for one door. Let no one carry all eight.\"",
               "Taş ve yazı birlikte uğulduyor. Bir satır netleşiyor: \"Bir kapıya sekiz anahtar. Sekizini birden kimse taşımasın.\""),
          line("whisper", "static", "MS_M1_READ_DONE2", "...eight... ...we are counting too...", "...sekiz... ...biz de sayıyoruz...")],
    alts=[alt("lore_read", "explore", count=1), alt("career", "explore", key="anomalies", count=2)],
    reward={"credits": 150, "research": 10}))

M.append(step("m1_net", 1,
    ("Raven's net", "Kuzgun'un ağı"),
    ("Find out why Raven wants the stone. Hit her crews in {0}, buy the rumors from traders, or slip in and scan her relay.",
     "Kuzgun'un taşı neden istediğini öğren. {0} sistemindeki adamlarına vur, tüccarlardan söylentiyi satın al ya da gizlice girip rölesini tara."),
    say=[line("usta", "worried", "MS_M1_NET_SAY1",
              "Raven doesn't chase rocks. Somebody is paying her. Her people hang around {0}. Traders hear everything too, if you sell to them.",
              "Kuzgun taş peşinde koşmaz. Birisi ona para ödüyor. Adamları {0} civarında takılır. Tüccarlar da her şeyi duyar, onlara mal satarsan."),
         line("kuzgun", "smug", "MS_M1_NET_SAY2", "Still flying, chick? Cute. Come visit. Bring the stone.",
              "Hâlâ uçuyor musun yavru? Tatlı. Gel ziyaret et. Taşı da getir.")],
    done=[line("narrator", "act", "MS_M1_NET_DONE1",
               "Raven's logbook, copied: the Patience did not come from the gate. It came through it, from a system nobody had charted, running from something grey.",
               "Kuzgun'un seyir defteri, kopyalandı: Sabır kapıdan çıkmamış. Kapının içinden geçmiş, kimsenin haritalamadığı bir sistemden, gri bir şeyden kaçarak."),
          line("usta", "worried", "MS_M1_NET_DONE2",
               "Something grey. Fine. I'll pretend that doesn't scare me. The yards will sell you better parts now. Use them.",
               "Gri bir şey. Tamam. Korkmuyormuş gibi yapacağım. Tersaneler artık sana daha iyi parça satar. Kullan.")],
    alts=[alt("kill", "combat", system="pirate_near", count=4), alt("sold", "trade", count=20), alt("site", "explore", system="pirate_near", time=8)],
    spawn={"kind": "pirates", "count": 3, "system": "pirate_near"},
    reward={"credits": 250, "era": 2, "fragment": True}))

# ---- Perde 2
M.append(step("m2_route", 2,
    ("The Patience's route", "Sabır'ın rotası"),
    ("Follow the Patience's route back to {0} and scan its distress beacon.",
     "Sabır'ın rotasını {0} sistemine kadar geri izle ve imdat fişeğini tara."),
    say=[line("narrator", "act", "MS_ACT_2", "Act 2: Ash Dust", "Perde 2: Kül Tozu"),
         line("usta", "calm", "MS_M2_ROUTE_SAY1", "The courier's beacon is still calling, out in {0}. Dead people's beacons always call the longest.",
              "Kuryenin işaret fişeği hâlâ çağırıyor, {0} tarafında. Ölülerin fişekleri hep en uzun çağırır.")],
    done=[line("narrator", "act", "MS_M2_ROUTE_DONE1",
               "The beacon repeats one message in the pilot's voice: \"Convoy's gone. The dust got in. Don't open the hatches.\"",
               "Fişek pilotun sesiyle tek bir mesajı tekrarlıyor: \"Konvoy gitti. Toz içeri girdi. Kapakları açmayın.\"")],
    alts=[alt("site", "explore", system="origin", time=5)],
    reward={"credits": 200}))

M.append(step("m2_convoy", 2,
    ("Grey convoy", "Gri konvoy"),
    ("A dead convoy drifts nearby, covered in grey dust. Scan it.", "Yakında gri tozla kaplı ölü bir konvoy sürükleniyor. Tara."),
    say=[line("whisper", "static", "MS_M2_CONVOY_SAY1", "...come closer... ...it is warm here...", "...yaklaş... ...burası sıcak...")],
    done=[line("narrator", "act", "MS_M2_CONVOY_DONE1",
               "No damage. No bodies. Only dust, in the air vents, in the coffee cups, on the inside of the visors. The scanner goes quiet. Then three shapes that are not on the scanner move.",
               "Hasar yok. Ceset yok. Yalnız toz: havalandırmada, kahve fincanlarında, kaskların içinde. Tarayıcı susuyor. Sonra tarayıcıda olmayan üç şekil kımıldıyor.")],
    alts=[alt("site", "explore", system="origin", time=8)],
    reward={"research": 15}))

M.append(step("m2_shades", 2,
    ("Out of the shadows", "Gölgelerden kurtul"),
    ("Ash shades are on you. Destroy them or jump out of the system.", "Kül gölgeleri üstünde. Yok et ya da sistemden atla."),
    say=[line("whisper", "static", "MS_M2_SHADES_SAY1", "...you carry a piece of the door... ...give...", "...kapının bir parçasını taşıyorsun... ...ver...")],
    done=[line("usta", "worried", "MS_M2_SHADES_DONE1", "...captain? Your signal dropped for a minute. Come home. Now, please.",
               "...kaptan? Sinyalin bir dakika gitti. Eve gel. Şimdi, lütfen.")],
    alts=[alt("kill", "combat", faction="ash", count=3), alt("leave", "escape")],
    spawn={"kind": "ash", "count": 3, "system": "origin"},
    reward={"credits": 150}))

M.append(step("m2_empty", 2,
    ("Empty table", "Boş masa"),
    ("Return to the start station.", "Başlangıç istasyonuna dön."),
    done=[line("narrator", "act", "MS_M2_EMPTY_DONE1",
               "Usta's table is empty. His cup is still warm. Under it, a note in neat handwriting.",
               "Usta'nın masası boş. Fincanı hâlâ ılık. Altında düzgün el yazısıyla bir not."),
          line("kuzgun", "smug", "MS_M2_EMPTY_DONE2",
               "\"Your old man is with me. He makes terrible coffee. Bring me the stone, or something worth as much. — R.\"",
               "\"Yaşlı adamın bende. Berbat kahve yapıyor. Taşı getir, ya da onun kadar değerli bir şey. — K.\"")],
    alts=[alt("dock", "any", system="start")]))

M.append(step("m2_den", 2,
    ("Raven's den", "Kuzgun'un ini"),
    ("Find Raven's hideout: earn a republic's trust so they share their charts, scout it out yourself, or pay an informer.",
     "Kuzgun'un inini bul: haritalarını paylaşsınlar diye bir cumhuriyetin güvenini kazan, kendin keşfet ya da bir muhbire para öde."),
    say=[line("noor", "tired", "MS_M2_DEN_SAY1",
              "We know where Raven hides. We don't share that with strangers. Be less of a stranger, captain.",
              "Kuzgun'un nerede saklandığını biliyoruz. Yabancılarla paylaşmayız. Biraz daha az yabancı olun kaptan."),
         line("vela", "polite", "MS_M2_DEN_SAY2",
              "The Republic has the same chart. Price: your goodwill. Or your credits, if goodwill is short.",
              "Cumhuriyette de aynı harita var. Bedeli: iyi niyetiniz. İyi niyet azsa kredileriniz.")],
    done=[line("usta", "calm", "MS_M2_DEN_DONE1",
               "(a short burst on an old salvage band) Captain. I'm fine. Don't do anything stupid. ...Do something clever.",
               "(eski hurda bandında kısa bir yayın) Kaptan. İyiyim. Aptalca bir şey yapma. ...Akıllıca bir şey yap.")],
    alts=[alt("rep", "diplomacy", amount=25), alt("career", "explore", key="scout_reports", count=2),
          alt("career", "explore", key="planet_surveys", count=3), alt("pay", "trade", amount=1200, station="dock")],
    reward={}))

M.append(step("m2_rescue", 2,
    ("Bring Usta home", "Usta'yı eve getir"),
    ("Raven holds Usta in {0}. Break her guard, pay the ransom there, or bring machinery she can sell.",
     "Kuzgun, Usta'yı {0} sisteminde tutuyor. Muhafızlarını dağıt, fidyeyi orada öde ya da satabileceği makineleri götür."),
    say=[line("kuzgun", "laugh", "MS_M2_RESCUE_SAY1",
              "You came! I was betting against you. Three ways out of here, chick: guns, money, or something shiny in your hold.",
              "Geldin! Gelmeyeceğine bahse girmiştim. Buradan üç çıkış var yavru: silah, para ya da ambarında parlak bir şey.")],
    done=[line("usta", "grin", "MS_M2_RESCUE_DONE1", "My coffee has gone cold. I'm adding that to your bill.",
               "Kahvem soğudu. Bunu da hesabına yazıyorum.")],
    alts=[alt("kill", "combat", system="den", count=5), alt("pay", "trade", system="den", amount=2500),
          alt("deliver", "industry", system="den", good="machinery", amount=12, station="none")],
    spawn={"kind": "pirates", "count": 5, "system": "den", "boss": True},
    reward={"credits": 200}))

M.append(step("m2_raven", 2,
    ("Raven's fate", "Kuzgun'un sonu"),
    ("Raven is in your hands. Decide.", "Kuzgun elinde. Karar ver."),
    say=[line("kuzgun", "furious", "MS_M2_RAVEN_SAY1",
              "Fine. You win. Before you choose: the stone isn't the only piece. Somebody is buying all eight. I never saw their face. Their credits were grey.",
              "Tamam. Kazandın. Seçmeden önce: taş tek parça değil. Biri sekizini de satın alıyor. Yüzünü hiç görmedim. Kredileri griydi.")],
    choice=[
        opt("m2_raven", "spare", "Let her go", "Bırak gitsin",
            "Raven owes you. She will feed you news, and she may come when it matters.",
            "Kuzgun sana borçlu kalır. Haber taşır, belki gerektiğinde gelir.",
            flag="kuzgun_spared",
            then=[line("kuzgun", "laugh", "MS_M2_RAVEN_SPARE", "Huh. Soft. I like soft. I'll be around, chick.",
                        "Hıh. Yumuşak. Yumuşağı severim. Etrafta olacağım yavru.")]),
        opt("m2_raven", "jail", "Hand her to the republics", "Cumhuriyetlere teslim et",
            "Both republics +8 standing and the bounty, 600 cr.",
            "İki cumhuriyetle +8 itibar ve ödül, 600 kr.",
            flag="kuzgun_jailed", credits=600, rep={"republic_a": 8, "republic_b": 8},
            then=[line("noor", "approving", "MS_M2_RAVEN_JAIL", "Prisoner received. Well done, captain. I may start remembering your name.",
                        "Tutuklu teslim alındı. İyi iş kaptan. Adınızı hatırlamaya başlayabilirim.")]),
    ],
    reward={"era": 3, "fragment": True}))

# ---- Perde 3
M.append(step("m3_chime", 3,
    ("A chime in the dark", "Karanlıkta çan sesi"),
    ("The Orun know what the stone is. Dock at their outpost in {0}.", "Orun taşın ne olduğunu biliyor. {0} sistemindeki karakollarına yanaş."),
    say=[line("narrator", "act", "MS_ACT_3", "Act 3: Servants of the Keepers", "Perde 3: Bekçilerin Hizmetkârları"),
         line("usta", "calm", "MS_M3_CHIME_SAY1",
              "When I was young, the Orun bought every grey rock we had and never said why. Ask them. Politely. They hate fast talkers.",
              "Gençken Orun elimizdeki her gri taşı alırdı ve nedenini hiç söylemezdi. Onlara sor. Kibarca. Hızlı konuşanı sevmezler.")],
    done=[line("dort_can", "still", "MS_M3_CHIME_DONE1",
               "We watched the Keepers build the ring of gates. Not roads. A fence. On the other side are the ones you call Ash.",
               "Bekçilerin kapı halkasını kurmasını izledik. Yol değil. Çit. Öbür yanda sizin Kül dediğiniz var."),
          line("dort_can", "dim", "MS_M3_CHIME_DONE2",
               "The key was broken into eight so no one could open the fence. Now the pieces move. The fence is getting thin. That is why your gates blink.",
               "Anahtar sekize bölündü ki kimse çiti açamasın. Şimdi parçalar yer değiştiriyor. Çit inceliyor. Kapılarınız bu yüzden kırpışıyor.")],
    alts=[alt("dock", "any", system="orun", station="alien")],
    reward={"credits": 200, "rep": {"orun": 10}}))

M.append(step("m3_trust", 3,
    ("Orun trust", "Orun'un güveni"),
    ("Earn Four Chimes' trust: bring void shards, read more Keeper writing, or clear Ash shades.",
     "Dört Çan'ın güvenini kazan: boşluk kırığı getir, daha çok Bekçi yazısı oku ya da Kül gölgelerini temizle."),
    say=[line("dort_can", "still", "MS_M3_TRUST_SAY1",
              "We do not give the fence's secrets to a hand we have not felt. Show us your hand. Any hand. We are not picky.",
              "Çitin sırrını tanımadığımız bir ele vermeyiz. Elini göster. Hangi el olursa. Seçici değiliz.")],
    done=[line("dort_can", "bright", "MS_M3_TRUST_DONE1", "Your hand is warm and steady. We will ring for you when the fence breaks.",
               "Elin sıcak ve sakin. Çit kırıldığında senin için çalacağız.")],
    alts=[alt("deliver", "industry", system="orun", good="void_shard", amount=6, station="alien"),
          alt("lore_read", "explore", count=2), alt("kill", "combat", faction="ash", count=4)],
    reward={"rep": {"orun": 15}, "research": 20}))

M.append(step("m3_border", 3,
    ("Spark on the border", "Sınırda kıvılcım"),
    ("Amber and Azure fleets face each other in {0}. Go there. Both admirals want to talk to you.",
     "Kehribar ve Mavi filoları {0} sisteminde karşı karşıya. Oraya git. İki komutan da seninle konuşmak istiyor."),
    say=[line("vela", "cold", "MS_M3_BORDER_SAY1",
              "Captain. The Union blames us for their dark gates. If we hold the key pieces, we decide which gates go dark. No war needed. Bring them to {0}.",
              "Kaptan. Birlik karanlık kapıları için bizi suçluyor. Anahtar parçaları bizde olursa hangi kapının kararacağına biz karar veririz. Savaşa gerek kalmaz. Onları {0} sistemine getirin.")],
    alts=[alt("reach", "any", system="border")],
    reward={}))

M.append(step("m3_spark", 3,
    ("The choice at the border", "Sınırdaki seçim"),
    ("Vela wants the pieces as a weapon. Noor wants them buried. The Ash want them opened. Choose.",
     "Vela parçaları silah olarak istiyor. Noor gömülmesini. Kül açılmasını. Seç."),
    say=[line("noor", "stern", "MS_M3_SPARK_SAY1",
              "If Amber gets a gate switch, the Union loses half its routes in a day. I will not let that happen, captain, with you or through you.",
              "Kehribar bir kapı anahtarı ele geçirirse Birlik bir günde yollarının yarısını kaybeder. Buna izin vermem kaptan, ne sizinle ne sizin üzerinizden."),
         line("whisper", "static", "MS_M3_SPARK_SAY2",
              "...let them fight... ...fighting is loud... ...we like loud...",
              "...bırak dövüşsünler... ...dövüş gürültülüdür... ...gürültüyü severiz...")],
    choice=[
        opt("m3_spark", "vela", "Give Vela the knowledge", "Bilgiyi Vela'ya ver",
            "Amber +25, Azure -25. Amber yards open their best stock to you.",
            "Kehribar +25, Mavi -25. Kehribar tersaneleri en iyi mallarını sana açar.",
            flag="gave_vela", rep={"republic_b": 25, "republic_a": -25}, credits=800,
            then=[line("vela", "polite", "MS_M3_SPARK_VELA", "A wise choice. History is written by the side with the switch.",
                        "Akıllıca bir seçim. Tarihi şalteri elinde tutan yazar.")]),
        opt("m3_spark", "noor", "Warn Admiral Noor", "Amiral Noor'u uyar",
            "Azure +25, Amber -15. Noor puts the border fleet between you and Amber agents.",
            "Mavi +25, Kehribar -15. Noor sınır filosunu seninle Kehribar ajanları arasına koyar.",
            flag="warned_noor", rep={"republic_a": 25, "republic_b": -15},
            then=[line("noor", "approving", "MS_M3_SPARK_NOOR", "Noted. And... thank you. That word is not in my reports, so enjoy it now.",
                        "Not edildi. Ve... teşekkürler. Bu kelime raporlarımda yok, şimdi tadını çıkarın.")]),
        opt("m3_spark", "unite", "Show them both the Ash", "İkisine de Kül'ü göster",
            "Needs standing 0 or better with both. Both +10. They hold fire and turn their guns outward.",
            "İki cumhuriyetle de en az 0 itibar ister. İkisi de +10. Ateşi keser, namlularını dışarı çevirirler.",
            flag="united", rep={"republic_a": 10, "republic_b": 10}, requires="rep_both:0",
            then=[line("vela", "alarmed", "MS_M3_SPARK_UNITE1", "...That recording is real? Then we have been fighting over a fence while something waits outside it.",
                        "...O kayıt gerçek mi? Demek dışarıda bir şey beklerken biz çit için kavga ediyormuşuz."),
                  line("noor", "tired", "MS_M3_SPARK_UNITE2", "Temporary ceasefire. Logged. God help us all if it holds.",
                        "Geçici ateşkes. Kayda geçti. Tutarsa Tanrı hepimize yardım etsin.")]),
    ],
    site="border", reward={"era": 4}))

M.append(step("m3_night", 3,
    ("Ash night", "Kül gecesi"),
    ("The Ash strike the border while the fleets argue. Fight the shades, or bring food to the station's refugees.",
     "Filolar tartışırken Kül sınıra saldırıyor. Gölgelerle savaş ya da istasyondaki kaçaklara yiyecek götür."),
    say=[line("usta", "worried", "MS_M3_NIGHT_SAY1", "Every gate near {0} is blinking. People are running for the station. Help them however you can.",
              "{0} yakınındaki bütün kapılar kırpışıyor. İnsanlar istasyona kaçıyor. Nasıl yardım edebilirsen et.")],
    done=[line("whisper", "static", "MS_M3_NIGHT_DONE1",
               "...Captain... ...my coffee has gone cold...",
               "...Kaptan... ...kahvem soğudu..."),
          line("usta", "worried", "MS_M3_NIGHT_DONE2", "That wasn't me on the comms. I want that very clear. That was not me.",
               "O telsizdeki ben değildim. Bunu çok net söylemek istiyorum. O ben değildim.")],
    alts=[alt("kill", "combat", faction="ash", count=6), alt("deliver", "industry", system="border", good="food", amount=10)],
    spawn={"kind": "ash", "count": 4, "system": "border"},
    reward={"fragment": True, "credits": 300}))

M.append(step("m3_pieces", 3,
    ("Pieces of the key", "Anahtarın parçaları"),
    ("You hold some of the eight pieces. The rest hum near Keeper writing across the galaxy. Read inscriptions and ruins until you have all eight.",
     "Sekiz parçanın bir kısmı sende. Gerisi galaksideki Bekçi yazılarının yanında uğulduyor. Sekizi tamamlanana dek yazıt ve kalıntı oku."),
    say=[line("dort_can", "still", "MS_M3_PIECES_SAY1",
              "Eight keys for one door. You must carry all eight now, though the Keepers said no one should. We will forgive you. Maybe they will too.",
              "Bir kapıya sekiz anahtar. Şimdi sekizini de taşımalısın, Bekçiler kimse taşımasın dese de. Biz affederiz. Belki onlar da.")],
    alts=[alt("lore", "explore", count=8)],
    reward={"credits": 300}))

# ---- Perde 4
M.append(step("m4_muster", 4,
    ("Muster", "Toplanma"),
    ("Prepare for the Silent Gate your own way: gather a fleet, a war chest, void shards for a seal, or friends.",
     "Sessiz Kapı'ya kendi yolunla hazırlan: bir filo, bir savaş kasası, mühür için boşluk kırığı ya da dostlar topla."),
    say=[line("narrator", "act", "MS_ACT_4", "Act 4: The Silent Gate", "Perde 4: Sessiz Kapı"),
         line("usta", "calm", "MS_M4_MUSTER_SAY1",
              "Whatever's behind that gate, don't go alone and don't go poor. Guns, money, rocks or friends. Pick what you're good at.",
              "O kapının ardında ne varsa, yalnız gitme, parasız gitme. Silah, para, taş ya da dost. Neyde iyiysen onu seç.")],
    done=[line("whisper", "static", "MS_M4_MUSTER_DONE1",
               "Open it. We only want to go home too.", "Aç. Biz de yalnızca eve dönmek istiyoruz.")],
    alts=[alt("fleet", "fleet", count=3), alt("credits", "trade", amount=6000), alt("cargo", "industry", good="void_shard", amount=10),
          alt("rep", "diplomacy", amount=40)],
    reward={"era": 5}))

M.append(step("m4_wake", 4,
    ("Awakening", "Uyanış"),
    ("Take all eight pieces to the Silent Gate in {0} and wake it.", "Sekiz parçayı {0} sistemindeki Sessiz Kapı'ya götür ve uyandır."),
    alts=[alt("awake", "any")]))

M.append(step("m4_orun", 4,
    ("The envoy's warning", "Elçinin uyarısı"),
    ("Follow the gate's trail: the Orun know what woke.", "Kapının izini sür: Orun neyin uyandığını biliyor."),
    alts=[alt("stage", "any", count=2)]))

M.append(step("m4_trace", 4,
    ("The trace", "İz"),
    ("Examine the Ash trace at the Silent Gate.", "Sessiz Kapı'daki Kül izini incele."),
    alts=[alt("stage", "any", count=3)]))

M.append(step("m4_choice", 4,
    ("The last decision", "Son karar"),
    ("Seal the gate with void shards, give the key to the Orun, or open it and hold it against the Ash.",
     "Kapıyı boşluk kırığıyla mühürle, anahtarı Orun'a ver ya da aç ve Kül'e karşı tut."),
    alts=[alt("ending", "any")]))

# =====================================================================================================================
# Son sözler (son ekranına eklenir)
# =====================================================================================================================
for k, en, tr in [
    ("TOLD_AMBER", "Vela Kor was promoted the next spring. She sent you a card with no words on it, only the Amber seal.",
     "Vela Kor ertesi bahar terfi etti. Sana içinde tek kelime olmayan, yalnız Kehribar mührü basılı bir kart yolladı."),
    ("TOLD_AZURE", "Admiral Noor's report on the first fragment is still in the Union archive. Your name is spelled right.",
     "Amiral Noor'un ilk parça hakkındaki raporu hâlâ Birlik arşivinde. Adın doğru yazılmış."),
    ("KEPT_SECRET", "Nobody ever learned who found the first piece. Usta took that to his grave, many years later, smiling.",
     "İlk parçayı kimin bulduğunu kimse öğrenmedi. Usta bunu yıllar sonra, gülümseyerek mezarına götürdü."),
    ("KUZGUN_SPARED", "Raven was seen once more, at a far gate, flying a new ship. She dipped her wings when you passed.",
     "Kuzgun bir kez daha görüldü, uzak bir kapıda, yeni bir gemiyle. Yanından geçerken kanatlarını eğdi."),
    ("KUZGUN_JAILED", "Raven escaped from the Union prison in the second year. She left a note: \"Bad coffee here too.\"",
     "Kuzgun ikinci yıl Birlik hapishanesinden kaçtı. Arkasında bir not bıraktı: \"Burada da kahve berbat.\""),
    ("GAVE_VELA", "The Amber Republic learned to dim a gate. It has not used that yet. Everyone knows it could.",
     "Kehribar Cumhuriyeti bir kapıyı karartmayı öğrendi. Henüz kullanmadı. Herkes kullanabileceğini biliyor."),
    ("WARNED_NOOR", "The border stayed tense for a decade. It never broke. Noor retired and kept bees.",
     "Sınır on yıl gergin kaldı. Hiç kırılmadı. Noor emekli oldu ve arı yetiştirdi."),
    ("UNITED", "Azure and Amber fleets stood on both sides of the gate together. Nobody spoke about it again, but everybody remembered.",
     "Mavi ve Kehribar filoları kapının iki yanında birlikte durdu. Kimse bunu bir daha konuşmadı ama herkes hatırladı."),
    ("WANDERER", "Out in the systems, people still tell small stories about a captain who stopped to help.",
     "Sistemlerde insanlar hâlâ, durup yardım eden bir kaptan hakkında küçük hikâyeler anlatır."),
    ("USTA", "Usta still makes coffee at the same table. He keeps a second cup there now, for you.",
     "Usta hâlâ aynı masada kahve yapıyor. Artık orada ikinci bir fincan duruyor, senin için."),
]:
    S("MS_EPILOGUE_" + k, en, tr)

# =====================================================================================================================
# BÖLGE HİKÂYELERİ (elle yazılmış, yere özgü, bir kez; seçimle biter)
# =====================================================================================================================
SIDE = []


def arc(aid, where, title, rumor, steps):
    S(f"ARC_{aid.upper()}_TITLE", *title)
    S(f"ARC_{aid.upper()}_RUMOR", *rumor)
    SIDE.append({"id": aid, "kind": "side", "where": where, "steps": steps})


arc("strike", {"owner": "republic_b", "station": True},
    ("The foundry strike", "Dökümhane grevi"),
    ("An Amber foundry has gone silent. Its workers are said to be hungry.", "Bir Kehribar dökümhanesi sustu. İşçilerinin aç olduğu söyleniyor."),
    [step("s_strike_1", 0, ("The foundry strike", "Dökümhane grevi"), ("Dock at the foundry and hear both sides.", "Dökümhaneye yanaş ve iki tarafı da dinle."),
          say=[line("narrator", "act", "S_STRIKE_SAY1",
                    "The forges are cold. Workers sit on the loading ramps with signs: NO SHIFTS WITHOUT FOOD. Security drones circle above them, waiting for an order.",
                    "Ocaklar soğuk. İşçiler yükleme rampalarında pankartlarla oturuyor: YEMEK YOKSA VARDİYA YOK. Güvenlik dronları tepelerinde dönüyor, emir bekliyor.")],
          alts=[alt("dock", "any", system="anchor")]),
     step("s_strike_2", 0, ("Bread before steel", "Çelikten önce ekmek"),
          ("The strikers need food. Bring 8 food here, or pay the canteen's debt.", "Grevcilerin yiyeceğe ihtiyacı var. Buraya 8 yiyecek getir ya da kantinin borcunu öde."),
          say=[line("narrator", "act", "S_STRIKE_SAY2",
                    "Foreman Ayla Demirci: \"They cut the canteen to break us. We don't want a fight. We want soup.\"",
                    "Ustabaşı Ayla Demirci: \"Bizi kırmak için kantini kestiler. Kavga istemiyoruz. Çorba istiyoruz.\"")],
          alts=[alt("deliver", "industry", system="anchor", good="food", amount=8), alt("pay", "trade", system="anchor", amount=500, station="dock")]),
     step("s_strike_3", 0, ("Whose side?", "Kimin tarafı?"), ("The manager offers you money for the strikers' names.", "Müdür, grevcilerin isimleri için sana para teklif ediyor."),
          say=[line("vela", "polite", "S_STRIKE_SAY3", "Captain, the Republic needs that steel. A list of the organizers would end this quietly. Well paid.",
                    "Kaptan, Cumhuriyet'in o çeliğe ihtiyacı var. Örgütleyicilerin listesi bunu sessizce bitirir. İyi ödenir.")],
          choice=[opt("s_strike_3", "workers", "Stand with the workers", "İşçilerin yanında dur",
                      "Free Ports +10, Mining Guild +10, Amber -5. Ayla's crews will remember.",
                      "Serbest Limanlar +10, Maden Loncası +10, Kehribar -5. Ayla'nın ekipleri unutmaz.",
                      rep={"minor_league": 10, "minor_guild": 10, "republic_b": -5}, flag="strike_workers",
                      then=[line("narrator", "act", "S_STRIKE_W", "The forges light again a week later, on the workers' terms. Someone paints your ship's name on the canteen wall.",
                                  "Ocaklar bir hafta sonra işçilerin şartlarıyla yeniden yanıyor. Biri kantinin duvarına geminin adını yazıyor.")]),
                  opt("s_strike_3", "list", "Sell the list", "Listeyi sat",
                      "900 cr, Amber +8. The strike ends tomorrow.", "900 kr, Kehribar +8. Grev yarın biter.",
                      credits=900, rep={"republic_b": 8}, flag="strike_list",
                      then=[line("narrator", "act", "S_STRIKE_L", "The strike ends the next morning. Ayla Demirci is not at the ramp. Nobody looks at your ship when you leave.",
                                  "Grev ertesi sabah bitiyor. Ayla Demirci rampada yok. Ayrılırken kimse gemine bakmıyor.")])],
          site="anchor", near_station=True)])

arc("school", {"owner": "minor_league"},
    ("The lost school ship", "Kayıp okul gemisi"),
    ("A Free Port school ship missed its jump three days ago.", "Bir Serbest Liman okul gemisi üç gün önce atlamasını kaçırdı."),
    [step("s_school_1", 0, ("The lost school ship", "Kayıp okul gemisi"),
          ("The school ship Starflower is missing. Its last signal came from a nearby system. Go to {0}.",
           "Okul gemisi Yıldızçiçeği kayıp. Son sinyali yakın bir sistemden geldi. {0} sistemine git."),
          say=[line("narrator", "act", "S_SCHOOL_SAY1",
                    "The port's board shows one red line: STARFLOWER, 31 aboard, OVERDUE. Under it, someone has taped a child's drawing of a ship.",
                    "Limanın panosunda tek kırmızı satır: YILDIZÇİÇEĞİ, 31 kişi, GECİKTİ. Altına biri bir çocuğun gemi resmini yapıştırmış.")],
          alts=[alt("reach", "any", system="anchor_near")]),
     step("s_school_2", 0, ("Starflower", "Yıldızçiçeği"), ("Find the drifting ship and scan it.", "Sürüklenen gemiyi bul ve tara."),
          done=[line("narrator", "act", "S_SCHOOL_DONE2",
                     "Engines dead, lights on. Thirty children and one tired teacher wave from the windows. Pirates are circling at the edge of sensor range.",
                     "Motorlar ölü, ışıklar açık. Otuz çocuk ve yorgun bir öğretmen pencerelerden el sallıyor. Sensör menzilinin ucunda korsanlar dönüyor.")],
          alts=[alt("site", "explore", system="anchor_near", time=4)]),
     step("s_school_3", 0, ("Keep them safe", "Onları koru"), ("Drive off the pirates, or give the ship fuel so it can run.", "Korsanları kov ya da gemiye yakıt ver ki kaçabilsin."),
          alts=[alt("kill", "combat", system="anchor_near", count=3), alt("deliver", "industry", system="anchor_near", good="fuel", amount=5, station="none")],
          spawn={"kind": "pirates", "count": 3, "system": "anchor_near"}),
     step("s_school_4", 0, ("Which port?", "Hangi liman?"), ("The teacher asks where to go.", "Öğretmen nereye gideceklerini soruyor."),
          choice=[opt("s_school_4", "home", "Take them home to the Free Ports", "Onları Serbest Limanlar'a, evlerine götür",
                      "Free Ports +15.", "Serbest Limanlar +15.", rep={"minor_league": 15}, flag="school_home",
                      then=[line("narrator", "act", "S_SCHOOL_H", "Thirty-one names turn from red to green on the port board. The child's drawing stays taped there for years.",
                                  "Limanın panosunda otuz bir isim kırmızıdan yeşile dönüyor. Çocuğun resmi yıllarca orada asılı kalıyor.")]),
                  opt("s_school_4", "azure", "Hand them to the nearest Azure patrol", "En yakın Mavi devriyesine teslim et",
                      "Faster and safer. Azure +10, 400 cr reward.", "Daha hızlı ve güvenli. Mavi +10, 400 kr ödül.",
                      rep={"republic_a": 10}, credits=400,
                      then=[line("noor", "approving", "S_SCHOOL_A", "Thirty-one civilians, received. Good work. The Union will send the paperwork. Slowly.",
                                  "Otuz bir sivil teslim alındı. İyi iş. Birlik evrakı yollayacak. Yavaşça.")])])])

arc("deepwell", {"owner": "minor_guild"},
    ("The deep well", "Derin kuyu"),
    ("Guild miners say a shaft started whispering back.", "Lonca madencileri bir kuyunun karşılık fısıldamaya başladığını söylüyor."),
    [step("s_deep_1", 0, ("The deep well", "Derin kuyu"), ("Scan the Guild's deep shaft in this system.", "Bu sistemdeki Lonca kuyusunu tara."),
          say=[line("narrator", "act", "S_DEEP_SAY1",
                    "Shift chief Bora Kaya, over the comms: \"Shaft nine talks at night. Not echoes. Answers. The men won't go down.\"",
                    "Vardiya şefi Bora Kaya telsizden: \"Dokuzuncu kuyu geceleri konuşuyor. Yankı değil. Cevap. Adamlar aşağı inmiyor.\"")],
          done=[line("whisper", "static", "S_DEEP_DONE1", "...dig deeper... ...we are just below...", "...daha derin kaz... ...hemen alttayız...")],
          alts=[alt("site", "explore", system="anchor", time=8)]),
     step("s_deep_2", 0, ("Something climbs", "Bir şey tırmanıyor"), ("Ash shades rise from the shaft. Destroy them or get out.", "Kuyudan Kül gölgeleri yükseliyor. Yok et ya da çık."),
          alts=[alt("kill", "combat", faction="ash", count=3), alt("leave", "escape")],
          spawn={"kind": "ash", "count": 3, "system": "anchor"}),
     step("s_deep_3", 0, ("Shaft nine", "Dokuzuncu kuyu"), ("Bora asks you what to do with the shaft.", "Bora kuyuyla ne yapacaklarını soruyor."),
          choice=[opt("s_deep_3", "seal", "Seal the shaft", "Kuyuyu mühürle",
                      "The Guild loses its richest seam. Guild -5, Orun +10.", "Lonca en zengin damarını kaybeder. Lonca -5, Orun +10.",
                      rep={"minor_guild": -5, "orun": 10}, flag="deep_sealed",
                      then=[line("narrator", "act", "S_DEEP_S", "Concrete pours for two days. On the third night the comms are quiet. Bora sleeps for the first time in a month.",
                                  "İki gün beton dökülüyor. Üçüncü gece telsiz sessiz. Bora bir aydır ilk kez uyuyor.")]),
                  opt("s_deep_3", "mine", "Keep mining", "Kazmaya devam",
                      "The seam is rich. Guild +10, 1000 cr. The whispers continue.", "Damar zengin. Lonca +10, 1000 kr. Fısıltılar sürer.",
                      rep={"minor_guild": 10}, credits=1000, morale=-5, flag="deep_mined",
                      then=[line("whisper", "static", "S_DEEP_M", "...thank you... ...a little more...", "...teşekkürler... ...biraz daha...")])],
          site="anchor")])

arc("deserter", {"owner": "republic_a"},
    ("The deserter", "Kaçak"),
    ("An Azure escape pod is said to be hiding in an asteroid field.", "Bir Mavi kaçış kapsülünün bir asteroit alanında saklandığı söyleniyor."),
    [step("s_desert_1", 0, ("The deserter", "Kaçak"), ("A pod is broadcasting a whisper-quiet signal. Find and scan it.", "Bir kapsül çok kısık bir sinyal yayıyor. Bul ve tara."),
          done=[line("narrator", "act", "S_DESERT_DONE1",
                     "Pilot Lt. Deniz Arat, Azure Border Fleet. \"They ordered us to fire on a refugee convoy at a blinking gate. I didn't. Now I'm a traitor. Please don't call it in.\"",
                     "Pilot Üsteğmen Deniz Arat, Mavi Sınır Filosu. \"Kırpışan bir kapıda mülteci konvoyuna ateş etmemizi emrettiler. Etmedim. Şimdi hainim. Lütfen bildirme.\"")],
          alts=[alt("site", "explore", system="anchor", time=4)]),
     step("s_desert_2", 0, ("Report or hide", "Bildir ya da sakla"), ("Decide what to do with Lt. Arat.", "Üsteğmen Arat'la ne yapacağına karar ver."),
          choice=[opt("s_desert_2", "hide", "Hide her and give her a job", "Sakla ve ona iş ver",
                      "Azure -10. A skilled pilot joins your crew quietly (+morale).", "Mavi -10. Usta bir pilot sessizce tayfana katılır (+moral).",
                      rep={"republic_a": -10}, morale=10, flag="deserter_hidden",
                      then=[line("narrator", "act", "S_DESERT_H", "She takes a new name and the night shift. She never misses a jump.",
                                  "Yeni bir ad ve gece vardiyasını alıyor. Hiç atlama kaçırmıyor.")]),
                  opt("s_desert_2", "report", "Report her", "Bildir",
                      "Azure +12, 300 cr.", "Mavi +12, 300 kr.", rep={"republic_a": 12}, credits=300,
                      then=[line("noor", "tired", "S_DESERT_R", "Lieutenant Arat. ...I know her file. I will see that the court hears why. That's all I can promise.",
                                  "Üsteğmen Arat. ...Dosyasını biliyorum. Mahkemenin nedenini duymasını sağlayacağım. Söz verebileceğim bu kadar.")])],
          site="anchor")])

arc("lighthouse", {"maxDanger": 1},
    ("The ghost lighthouse", "Hayalet fener"),
    ("A navigation buoy here plays a forty-year-old distress call.", "Buradaki bir seyir şamandırası kırk yıllık bir imdat çağrısı çalıyor."),
    [step("s_light_1", 0, ("The ghost lighthouse", "Hayalet fener"), ("Scan the old buoy.", "Eski şamandırayı tara."),
          say=[line("narrator", "act", "S_LIGHT_SAY1",
                    "\"Mayday, mayday, this is the survey ship Kestrel, gate four went dark, we are stranded, coordinates follow...\" The coordinates point two systems away.",
                    "\"İmdat, imdat, burası araştırma gemisi Kerkenez, dördüncü kapı karardı, mahsur kaldık, koordinatlar şöyle...\" Koordinatlar iki sistem ötesini gösteriyor.")],
          alts=[alt("site", "explore", system="anchor", time=5)]),
     step("s_light_2", 0, ("The Kestrel", "Kerkenez"), ("Follow the coordinates to {0} and scan what you find.", "Koordinatları {0} sistemine kadar izle ve bulduğunu tara."),
          done=[line("narrator", "act", "S_LIGHT_DONE2",
                     "The Kestrel, intact, cold. In the captain's log: \"Gate four went dark for six days, forty years ago. The republics said it never happened.\"",
                     "Kerkenez, sağlam, soğuk. Kaptanın seyir defterinde: \"Dördüncü kapı kırk yıl önce altı gün karanlık kaldı. Cumhuriyetler bunun hiç olmadığını söyledi.\"")],
          alts=[alt("site", "explore", system="anchor_near", time=6)]),
     step("s_light_3", 0, ("The old truth", "Eski gerçek"), ("The gates went dark before, and someone hid it.", "Kapılar daha önce de kararmış ve biri bunu saklamış."),
          choice=[opt("s_light_3", "broadcast", "Broadcast the log", "Defteri yayınla",
                      "Everyone hears it. Free Ports +10, Orun +5, both republics -5.", "Herkes duyar. Serbest Limanlar +10, Orun +5, iki cumhuriyet -5.",
                      rep={"minor_league": 10, "orun": 5, "republic_a": -5, "republic_b": -5}, research=10, flag="kestrel_truth",
                      then=[line("usta", "calm", "S_LIGHT_B", "Forty years. My father flew that route. He always said the gate stuttered once. Nobody believed him.",
                                  "Kırk yıl. Babam o rotada uçardı. Kapının bir kez tekledini hep söylerdi. Kimse inanmadı.")]),
                  opt("s_light_3", "salvage", "Salvage the Kestrel quietly", "Kerkenez'i sessizce sök",
                      "1200 cr in parts. The secret stays a secret.", "Parçalardan 1200 kr. Sır sır olarak kalır.", credits=1200,
                      then=[line("narrator", "act", "S_LIGHT_S", "You leave the buoy running. Someone else may come one day.",
                                  "Şamandırayı çalışır bırakıyorsun. Bir gün başka biri de gelebilir.")])],
          site="anchor_near")])

arc("oya", {"minDanger": 1},
    ("Iron-Tooth Oya", "Demir Dişli Oya"),
    ("A pirate captain here wants out of the life. Her old crew disagrees.", "Buradaki bir korsan kaptan bu hayattan çıkmak istiyor. Eski tayfası aynı fikirde değil."),
    [step("s_oya_1", 0, ("Iron-Tooth Oya", "Demir Dişli Oya"), ("A pirate is hailing you on an open channel. Find her lifeboat and scan it.", "Bir korsan açık kanaldan seni çağırıyor. Filikasını bul ve tara."),
          say=[line("narrator", "act", "S_OYA_SAY1",
                    "\"This is Oya. Yes, that Oya. I have a daughter on an Azure world and twelve years of bounties. I want to go see her. My crew wants my ship.\"",
                    "\"Ben Oya. Evet, o Oya. Mavi bir gezegende bir kızım ve on iki yıllık ödülüm var. Onu görmeye gitmek istiyorum. Tayfam gemimi istiyor.\"")],
          alts=[alt("site", "explore", system="anchor", time=3)]),
     step("s_oya_2", 0, ("Her old crew", "Eski tayfası"), ("Her crew is coming. Fight them off, or pay them to forget her.", "Tayfası geliyor. Onları püskürt ya da onu unutmaları için para öde."),
          alts=[alt("kill", "combat", system="anchor", count=4), alt("pay", "trade", system="anchor", amount=900)],
          spawn={"kind": "pirates", "count": 4, "system": "anchor"}),
     step("s_oya_3", 0, ("Oya's road", "Oya'nın yolu"), ("Oya is in your hands.", "Oya senin elinde."),
          choice=[opt("s_oya_3", "free", "Let her go home", "Evine gitsin",
                      "No reward. A pirate captain owes you one.", "Ödül yok. Bir korsan kaptan sana borçlu.",
                      flag="oya_free", morale=5,
                      then=[line("narrator", "act", "S_OYA_F", "Three months later a package arrives: a child's drawing of your ship, and one bullet, unfired.",
                                  "Üç ay sonra bir paket geliyor: bir çocuğun çizdiği gemin ve ateşlenmemiş tek bir mermi.")]),
                  opt("s_oya_3", "bounty", "Collect the bounty", "Ödülü al",
                      "1400 cr, both republics +5.", "1400 kr, iki cumhuriyet +5.", credits=1400, rep={"republic_a": 5, "republic_b": 5},
                      then=[line("narrator", "act", "S_OYA_B", "Oya does not fight. She only asks you to send a message to her daughter. You do.",
                                  "Oya direnmiyor. Yalnızca kızına bir mesaj göndermeni istiyor. Gönderiyorsun.")])],
          site="anchor")])

arc("bell", {"near": "orun"},
    ("The lost bell", "Kayıp çan"),
    ("Something here rings at the edge of hearing. The Orun are looking for it.", "Burada duyulma sınırında bir şey çalıyor. Orun onu arıyor."),
    [step("s_bell_1", 0, ("The lost bell", "Kayıp çan"), ("A small Orun bell-drone is adrift here. Scan it.", "Burada küçük bir Orun çan dronu sürükleniyor. Tara."),
          done=[line("dort_can", "dim", "S_BELL_DONE1", "That is a bell of a child of ours. It went out to listen and did not come back. We would like it home.",
                     "O bizim bir çocuğumuzun çanı. Dinlemek için çıktı, geri dönmedi. Eve gelmesini isteriz.")],
          alts=[alt("site", "explore", system="anchor", time=5)]),
     step("s_bell_2", 0, ("The bell's song", "Çanın şarkısı"), ("The bell recorded the Ash for years. Return it, or keep its recordings.", "Çan yıllarca Kül'ü kaydetmiş. Geri ver ya da kayıtlarını sakla."),
          choice=[opt("s_bell_2", "return", "Return it to the Orun", "Orun'a geri ver",
                      "Orun +15.", "Orun +15.", rep={"orun": 15}, flag="bell_returned",
                      then=[line("dort_can", "bright", "S_BELL_R", "It is ringing in the nursery now. Thank you. We will remember the shape of your ship.",
                                  "Şimdi yuvada çalıyor. Teşekkürler. Geminin şeklini hatırlayacağız.")]),
                  opt("s_bell_2", "keep", "Keep the recordings", "Kayıtları sakla",
                      "+25 research points. The Orun are hurt (-10).", "+25 araştırma puanı. Orun kırılır (-10).", research=25, rep={"orun": -10},
                      then=[line("whisper", "static", "S_BELL_K", "...you are listening to us now... ...good...", "...artık bizi dinliyorsun... ...güzel...")])])])

arc("customs", {"station": True, "minDanger": 0, "maxDanger": 1},
    ("Two customs officers", "İki gümrükçü"),
    ("Amber and Azure customs officers are arguing over one freighter here.", "Burada Kehribar ve Mavi gümrükçüleri tek bir yük gemisi için tartışıyor."),
    [step("s_customs_1", 0, ("Two customs officers", "İki gümrükçü"),
          ("Dock and see what the fuss is about.", "Yanaş ve gürültünün ne olduğuna bak."),
          say=[line("narrator", "act", "S_CUSTOMS_SAY1",
                    "A freighter full of medicine. An Amber officer says it is Amber cargo. An Azure officer says it is Azure cargo. The crew says the colony on the other side is sick.",
                    "İlaç dolu bir yük gemisi. Kehribar memuru Kehribar malı diyor. Mavi memuru Mavi malı diyor. Tayfa öbür taraftaki koloninin hasta olduğunu söylüyor.")],
          alts=[alt("dock", "any", system="anchor")]),
     step("s_customs_2", 0, ("Medicine and paperwork", "İlaç ve evrak"), ("Settle it.", "Çöz."),
          choice=[opt("s_customs_2", "amber", "Back the Amber officer", "Kehribar memurunu destekle", "Amber +10, Azure -5.", "Kehribar +10, Mavi -5.",
                      rep={"republic_b": 10, "republic_a": -5}),
                  opt("s_customs_2", "azure", "Back the Azure officer", "Mavi memurunu destekle", "Azure +10, Amber -5.", "Mavi +10, Kehribar -5.",
                      rep={"republic_a": 10, "republic_b": -5}),
                  opt("s_customs_2", "pay", "Pay both fines, let the medicine through", "İki cezayı da öde, ilaç geçsin",
                      "Costs 600 cr. Both +5, Free Ports +10.", "600 kr tutar. İkisi de +5, Serbest Limanlar +10.",
                      credits=-600, requires="credits:600", rep={"republic_a": 5, "republic_b": 5, "minor_league": 10}, flag="customs_paid",
                      then=[line("narrator", "act", "S_CUSTOMS_P", "Both officers stamp the form at the same time and look slightly embarrassed about it.",
                                  "İki memur da formu aynı anda damgalıyor ve bundan biraz utanmış görünüyor.")])],
          site="anchor", near_station=True)])

arc("chanters", {"minDanger": 2},
    ("The gate chanters", "Kapı ilahicileri"),
    ("Pilgrims here sing to a gate. They say it sings back.", "Buradaki hacılar bir kapıya ilahi söylüyor. Kapının karşılık verdiğini söylüyorlar."),
    [step("s_chant_1", 0, ("The gate chanters", "Kapı ilahicileri"), ("Scan the pilgrims' shrine.", "Hacıların tapınağını tara."),
          say=[line("narrator", "act", "S_CHANT_SAY1",
                    "A ring of old ships, lights dimmed, all pointed at nothing. Their comms carry one long note, held by many voices in shifts.",
                    "Işıkları kısılmış, hepsi boşluğa dönük eski gemilerden bir halka. Telsizlerinde, nöbetleşe tutulan uzun tek bir nota.")],
          done=[line("whisper", "static", "S_CHANT_DONE1", "...they sing so nicely... ...we are almost there...", "...ne güzel söylüyorlar... ...neredeyse vardık...")],
          alts=[alt("site", "explore", system="anchor", time=6)]),
     step("s_chant_2", 0, ("What answers", "Karşılık veren"), ("The singing draws Ash. Destroy the shades or bring the pilgrims void shards to break the note.", "İlahi Kül'ü çekiyor. Gölgeleri yok et ya da notayı bozmak için hacılara boşluk kırığı götür."),
          alts=[alt("kill", "combat", faction="ash", count=3), alt("deliver", "industry", system="anchor", good="void_shard", amount=3, station="none")],
          spawn={"kind": "ash", "count": 3, "system": "anchor"}),
     step("s_chant_3", 0, ("The song", "İlahi"), ("The eldest pilgrim asks you to join them, or to leave.", "En yaşlı hacı onlara katılmanı ya da gitmeni istiyor."),
          choice=[opt("s_chant_3", "join", "Hold the note with them", "Notayı onlarla tut",
                      "+20 research points. You hear the Ash more clearly from now on.", "+20 araştırma puanı. Bundan sonra Kül'ü daha net duyarsın.",
                      research=20, morale=-5, flag="chant_joined",
                      then=[line("whisper", "static", "S_CHANT_J", "...hello, captain...", "...merhaba kaptan...")]),
                  opt("s_chant_3", "break", "Break the shrine's transmitter", "Tapınağın vericisini kır",
                      "Both republics +5. The pilgrims curse you and go home.", "İki cumhuriyet +5. Hacılar sana lanet edip evlerine dağılır.",
                      rep={"republic_a": 5, "republic_b": 5}, flag="chant_broken",
                      then=[line("narrator", "act", "S_CHANT_B", "The note stops. For a moment, everything is very quiet. Then ordinary static returns, and it has never sounded so friendly.",
                                  "Nota kesiliyor. Bir an her şey çok sessiz. Sonra sıradan parazit geri geliyor ve hiç bu kadar dostça gelmemişti.")])],
          site="anchor")])

arc("lastcargo", {"station": True},
    ("The last cargo", "Son kargo"),
    ("An old trader here is looking for someone to make one last delivery.", "Buradaki yaşlı bir tüccar son bir teslimat yapacak birini arıyor."),
    [step("s_cargo_1", 0, ("The last cargo", "Son kargo"), ("Dock and talk to Captain Hasan Reis.", "Yanaş ve Kaptan Hasan Reis'le konuş."),
          say=[line("narrator", "act", "S_CARGO_SAY1",
                    "Hasan Reis, eighty-one, coughing: \"My ship is sold, my license is gone, but I promised my daughter six crystals for her wedding. She lives in {0}. I can pay. Not much.\"",
                    "Hasan Reis, seksen bir yaşında, öksürerek: \"Gemim satıldı, ruhsatım gitti, ama kızıma düğünü için altı kristal söz verdim. {0} sisteminde yaşıyor. Ödeyebilirim. Çok değil.\"")],
          alts=[alt("dock", "any", system="anchor")]),
     step("s_cargo_2", 0, ("Six crystals", "Altı kristal"), ("Bring 6 crystal to a station in {0}.", "{0} sistemindeki bir istasyona 6 kristal götür."),
          alts=[alt("deliver", "trade", system="anchor_near", good="crystal", amount=6)]),
     step("s_cargo_3", 0, ("The wedding", "Düğün"), ("The daughter, Leyla, is surprised. Her father has not called in years.", "Kızı Leyla şaşırıyor. Babası yıllardır aramamış."),
          choice=[opt("s_cargo_3", "tell", "Tell her he is sick and wants to see her", "Hasta olduğunu ve onu görmek istediğini söyle",
                      "No pay. She flies to him the same week.", "Ödeme yok. Aynı hafta ona uçuyor.", flag="cargo_told", morale=8,
                      then=[line("narrator", "act", "S_CARGO_T", "Hasan Reis dances at the wedding, badly, for one whole song.",
                                  "Hasan Reis düğünde dans ediyor, kötü, bir şarkı boyunca.")]),
                  opt("s_cargo_3", "paid", "Take the old man's payment and leave", "Yaşlı adamın ücretini al ve git",
                      "700 cr.", "700 kr.", credits=700,
                      then=[line("narrator", "act", "S_CARGO_P", "The crystals sit on a shelf in Leyla's house. She never asks where they came from.",
                                  "Kristaller Leyla'nın evinde bir rafta duruyor. Nereden geldiklerini hiç sormuyor.")])],
          site="anchor_near", near_station=True)])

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


def node(nid, branch, tier, en, tr, eff, excl="", cross=""):
    S(f"TW_{nid.upper()}", en, tr)
    NODES.append({"id": nid, "branch": branch, "tier": tier, "era": tier, "cost": BASE[tier], "effects": eff, "excl": excl, "cross": cross})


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
node("sco4", "scout", 4, "Keeper tongues", "Kadim diller", {"read": 0.40, "lore_pts": 0.25})
node("sco5a", "scout", 5, "Cartographer", "Haritacı", {"scout_time": -0.25, "ping": 0.50}, excl="sco5")
node("sco5b", "scout", 5, "Keeper's eye", "Bekçi gözü", {"read": 0.50, "lore_pts": 0.25, "evade": 0.05}, excl="sco5")

node("ind1", "industry", 1, "Efficient lasers", "Verimli lazerler", {"mine": 0.15})
node("ind2", "industry", 2, "Market sense", "Pazar bilgisi", {"sell": 0.04})
node("ind3a", "industry", 3, "Deep cutting", "Derin kazı", {"mine": 0.30}, excl="ind3")
node("ind3b", "industry", 3, "Trader network", "Tüccar ağı", {"sell": 0.06, "upkeep": -0.05}, excl="ind3")
node("ind4", "industry", 4, "Armored holds", "Zırhlı ambarlar", {"armor": 0.25, "shield": 0.10})
node("ind5a", "industry", 5, "Planet eater", "Gezegen yiyen", {"mine": 0.50}, excl="ind5")
node("ind5b", "industry", 5, "Trade dynasty", "Ticaret hanedanı", {"sell": 0.10}, excl="ind5")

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
