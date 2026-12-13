# Yazım geçişi (kullanıcı 13.12 20:32Z: deneyimli yazar; Diablo'nun karanlık atmosferi, Warhammer'ın katmanlı lore'u gibi,
# kendi evrenimizde): perde epigrafları, ihanet (Gri Simsar), bedel (Usta'nın gri öksürüğü), anılan ama görülmeyen tehdit (Boş Ana).
S("MS_WHO_LEM", "Archivist Lem Sarıcı, Azure Union", "Arşivci Lem Sarıcı, Mavi Birlik")

EPI = {
    "m1_signal": ("MS_EPI_1", "\"For forty years the gates never fell silent. So we forgot how to listen to them.\" — from the dock log of Tamay Ersoy",
                  "\"Kırk yıl boyunca kapılar hiç susmadı. Biz de onları dinlemeyi unuttuk.\" — Tamay Ersoy'un iskele defterinden"),
    "m2_route": ("MS_EPI_2", "\"Dust does not come through the gate. It comes in the pocket of whoever left the gate open.\" — Azure Union quarantine order, article one",
                 "\"Toz kapıdan girmez. Toz, kapıyı açık bırakanın cebinde gelir.\" — Mavi Birlik karantina yönergesi, birinci madde"),
    "m3_chime": ("MS_EPI_3", "\"We were gardeners. What does a gardener do while the garden burns? Keeps watering.\" — Orun bell inscription, untranslated for nine centuries",
                 "\"Biz bahçıvandık. Bahçe yanarken bahçıvan ne yapar? Sulamaya devam eder.\" — Orun çan yazıtı, dokuz yüzyıl çevrilmeden kaldı"),
    "m4_muster": ("MS_EPI_4", "\"Every gate is someone. Every crossing is a weight. No one is left who has not paid.\" — House of Memory, last entry",
                  "\"Her kapı birisi. Her geçiş bir yük. Ödemeyen kimse kalmadı.\" — Hafıza Hanesi, son kayıt"),
}

M.append(step("m3_broker", 3,
    ("The grey hand", "Gri el"),
    ("The grey credits lead into the Azure Union's own archive in {0}. Someone inside has been buying the key for the Ash. Find them: read the archive's sealed records, bribe a clerk, or break the guards who protect the buyer.",
     "Gri krediler Mavi Birlik'in kendi arşivine, {0} sistemine çıkıyor. İçeriden biri anahtarı Kül için satın alıyor. Onu bul: arşivin mühürlü kayıtlarını oku, bir kâtibe rüşvet ver ya da alıcıyı koruyan muhafızları dağıt."),
    say=[line("noor", "stern", "MS_M3_BROKER_SAY1",
              "If you are right, captain, then I have been signing the orders that paid for this. Find the name. Then give it to me before you give it to anyone else.",
              "Haklıysanız kaptan, buna para ödeyen emirleri ben imzalamışım demektir. Adı bulun. Sonra herkesten önce bana verin.")],
    done=[line("lem", "calm", "MS_M3_BROKER_DONE1",
               "Lem Sarıcı. Thirty years in the archive. I have read every death in the Union, captain. Every one. The Ash offered me a way out of the list. Wouldn't you take it?",
               "Lem Sarıcı. Arşivde otuz yıl. Birlik'teki her ölümü okudum kaptan. Her birini. Kül bana listeden çıkış teklif etti. Siz almaz mıydınız?"),
          line("noor", "tired", "MS_M3_BROKER_DONE2", "He taught my daughter to read. ...Put him in irons. Gently.",
               "Kızıma okumayı o öğretti. ...Zincire vurun. Nazikçe.")],
    alts=[alt("lore_read", "explore", count=2), alt("pay", "trade", system="port:republic_a", amount=4000), alt("kill", "combat", system="port:republic_a", count=6)],
    spawn={"kind": "pirates", "count": 5, "system": "port:republic_a"},
    reward={"fragment": False, "research": 20, "flag": "broker_found"}))

M.append(step("m4_broker", 4,
    ("The archivist's last request", "Arşivcinin son isteği"),
    ("Lem asks to see you before the end. He says he knows where the Ash will strike first, and he wants one thing in return: to be let go, through the gate, to them.",
     "Lem sondan önce seni görmek istiyor. Kül'ün önce nereye vuracağını bildiğini söylüyor ve karşılığında tek bir şey istiyor: kapıdan, onlara bırakılmak."),
    say=[line("lem", "calm", "MS_M4_BROKER_SAY1",
              "I will not live long in a cell, captain, and I do not want to die at all. Out there, nobody dies. Nobody remembers either. I have decided that is a fair trade.",
              "Bir hücrede uzun yaşamam kaptan, ölmeyi de hiç istemiyorum. Orada kimse ölmüyor. Kimse hatırlamıyor da. Bunun adil bir takas olduğuna karar verdim.")],
    choice=[
        opt("m4_broker", "release", "Let him go to the Ash", "Kül'e gitmesine izin ver",
            "He tells you everything. Research +40. Noor will never fully trust you again. Azure -15.",
            "Sana her şeyi anlatır. Araştırma +40. Noor sana bir daha tam güvenmez. Mavi -15.",
            research=40, rep={"republic_a": -15}, flag="lem_released",
            then=[line("narrator", "act", "MS_M4_BROKER_RELEASE",
                       "He walks into the gate's light without looking back. For a moment his outline stays, made of dust, still holding his reading glasses. Then it is only dust.",
                       "Arkasına bakmadan kapının ışığına yürüyor. Bir an silueti kalıyor, tozdan, hâlâ okuma gözlüğünü tutarak. Sonra yalnızca toz.")]),
        opt("m4_broker", "trial", "Hand him to Noor for trial", "Yargılanması için Noor'a teslim et",
            "Azure +15. He says nothing more. The first strike will come as a surprise.",
            "Mavi +15. Bir şey daha söylemez. İlk saldırı sürpriz olur.",
            rep={"republic_a": 15}, flag="lem_tried",
            then=[line("noor", "stern", "MS_M4_BROKER_TRIAL", "He will be judged by the law he helped me write. That is the only mercy I have left.",
                        "Yazmama yardım ettiği yasayla yargılanacak. Elimde kalan tek merhamet bu.")]),
        opt("m4_broker", "silence", "Leave him in the cell, unanswered", "Onu hücresinde, cevapsız bırak",
            "Nothing gained, nothing given. He dies of grey cough in the spring.",
            "Ne kazanç ne bedel. İlkbaharda gri öksürükten ölür.",
            flag="lem_left",
            then=[line("narrator", "act", "MS_M4_BROKER_SILENCE", "The guards say he spent his last weeks reading the death lists aloud, every name, as if someone might be listening.",
                        "Gardiyanlar son haftalarını ölüm listelerini yüksek sesle okuyarak geçirdiğini söylüyor, her adı, biri dinliyormuş gibi.")]),
    ], site="port:republic_a"))

# bedel ve anılan tehdit: var olan adımlara ek satırlar
EXTRA_DONE = {
    "m3_reveal": [line("narrator", "act", "MS_M3_REVEAL_DONE3",
                       "Usta coughs into his sleeve and folds it away quickly. Not quickly enough. The cloth is grey.",
                       "Usta koluna öksürüyor ve hemen katlayıp saklıyor. Yeterince hızlı değil. Bez gri.")],
    "m3_dream": [line("whisper", "keeper", "MS_M3_DREAM_DONE3",
                      "...and behind the place between, further out, something older listens to all of us... ...we call it the Hollow Mother... ...pray it stays asleep...",
                      "...ve aradaki yerin ardında, daha uzakta, hepimizi dinleyen daha eski bir şey var... ...ona Boş Ana diyoruz... ...uyanmaması için dua et...")],
    "m4_lastkeeper": [line("whisper", "keeper", "MS_M4_LASTKEEPER_DONE3",
                           "...one more thing, small one. The fence did not only keep our children out. It kept us quiet. Something beyond them was listening for noise.",
                           "...bir şey daha ufaklık. Çit yalnızca çocuklarımızı dışarıda tutmadı. Bizi de sessiz tuttu. Onların ötesinde bir şey gürültü dinliyordu.")],
    "m4_storm": [line("usta", "worried", "MS_M4_STORM_DONE2",
                      "I'm fine. It's just dust in the lungs. Every old salvager has some. ...Don't look at me like that. Go.",
                      "İyiyim. Ciğerde biraz toz, o kadar. Her yaşlı hurdacıda vardır. ...Bana öyle bakma. Git.")],
}
for k, en, tr in [
    ("LEM_RELEASED", "Some say that on quiet nights the archive's dust settles into the shape of a man reading.",
     "Bazıları sessiz gecelerde arşivin tozunun okuyan bir adam şekline büründüğünü söyler."),
    ("LEM_TRIED", "Lem Sarıcı's trial lasted one day. His defence was a list of names. The court read all of them before passing sentence.",
     "Lem Sarıcı'nın davası bir gün sürdü. Savunması bir isim listesiydi. Mahkeme hükmü vermeden önce hepsini okudu."),
    ("HOLLOW", "Far beyond the gates, the Tally recorded a single signal the night the choice was made. They have not stopped counting it. It has not stopped repeating.",
     "Kapıların çok ötesinde Sayıcılar, kararın verildiği gece tek bir sinyal kaydetti. Onu saymayı bırakmadılar. O da tekrarlamayı bırakmadı."),
]:
    S("MS_EPILOGUE_" + k, en, tr)
