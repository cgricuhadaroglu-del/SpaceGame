# Ana yayın son sırası (ekler doğru yerlerine dizilir). gen.py main_arc*.py'den sonra exec eder.
ORDER = """m1_signal m1_crows m1_table m1_job_amber m1_job_azure m1_job_secret m1_dust m1_watcher m1_read m1_ready m1_net
m2_route m2_convoy m2_shades m2_empty m2_echo m2_answer m2_outfit m2_shardrain m2_den m2_refugees m2_rescue m2_raven m2_ledger
m3_chime m3_trust m3_listen m3_voyage m3_vault m3_split m3_gift m3_tuning m3_tally m3_border m3_spark m3_after_vela m3_after_noor m3_after_unite
m3_night m3_parley m3_herald m3_warmth m3_dream m3_reveal m3_broker m3_pieces
m4_muster m4_forge m4_council m4_raven_spared m4_raven_jailed m4_wardens m4_broker m4_tally_one m4_storm m4_lastnight m4_wake m4_orun m4_trace m4_lastkeeper m4_choice""".split()
for _new, _after in COMP_AFTER.items():  # yoldaş adımları (companion.py)
    ORDER.insert(ORDER.index(_after) + 1, _new)
_by = {d["id"]: d for d in M}
assert set(ORDER) == set(_by), set(ORDER) ^ set(_by)
M[:] = [_by[i] for i in ORDER]

# perde epigrafları (perde başlığından hemen sonra) ve ek satırlar (bedel, anılan tehdit)
for _sid, (_k, _en, _tr) in EPI.items():
    _st = _by[_sid]
    _l = line("narrator", "epi", _k, _en, _tr)
    _say = _st.setdefault("say", [])
    _at = next((i + 1 for i, x in enumerate(_say) if x["key"].startswith("MS_ACT_")), 0)
    _say.insert(_at, _l)
for _sid, _lines in EXTRA_DONE.items():
    _by[_sid].setdefault("done", []).extend(_lines)
