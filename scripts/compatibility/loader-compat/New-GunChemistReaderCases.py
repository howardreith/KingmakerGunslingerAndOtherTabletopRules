"""Build reader-only controls in memory. Added fields are synthetic, never native evidence."""
from copy import deepcopy
import hashlib
import json
from pathlib import Path
import sys


def evidence(filename, digest):
    data = (Path(sys.argv[1]) / filename).read_bytes()
    if hashlib.sha256(data).hexdigest() != digest:
        raise ValueError("Unexpected historical input " + filename)
    return json.loads(data)["fullAttacks"]


click = evidence("192042-01-player-follow-ups.json", "4c053a55b18328f528189d26014f1b3b1d2b768f2e1c532bb928cca6cae63cd6")
fast = evidence("191310-01-fast-ordnance.json", "d2dac0d5b9388d596d96ea95c667b795723d81c53946bfc246a73fadd26f713a")
cases = []


def check(reader, name, row, args, expected=True):
    cases.append(dict(reader=reader, name=name, row=deepcopy(row), args=args, expected=expected))


def reject(reader, name, row, args, mutations):
    for field, value in mutations.items():
        changed = deepcopy(row)
        keys = field.split(".")
        key = lambda part: int(part) if part.isdigit() else part
        node = changed
        for part in keys[:-1]:
            node = node[key(part)]
        assert node[key(keys[-1])] != value
        node[key(keys[-1])] = value
        check(reader, name + "/" + field, changed, args, False)


for label, original in click["playerOrders"].items():
    row = deepcopy(original)
    count = 2 if label.endswith(("paper", "paperMiss")) else 1
    args = [count, label in ("chemist-paidMiss", "chemist-paperMiss", "chemist-autoOff"), label.endswith("Miss")]
    check("ValidClick", label + "/original-incomplete", row, args, False)
    row.update(cursor=("×2" if count == 2 else "1 shot") + " · Loaded", action="Standard", acted=True, finished=True,
               commandResult="Success", interrupted=False, flareAfter=row["flareBefore"])
    for index, shot in enumerate(row["discharges"]):
        shot.update(ordinal=index, hand="primary", commandId=row["command"], bound=True, receiptId=index + 1)
    check("ValidClick", label + "/synthetic-completion", row, args)
    if label == "chemist-paperMiss":
        reject("ValidClick", label, row, args, {
            "discharges": row["discharges"][:1], "discharges.1.commandId": -100,
            "discharges.1.targetId": "elsewhere", "discharges.1.receiptId": 1, "discharges.1.observed.hit": False,
            "discharges.1.ordinal": 0, "discharges.1.hand": "secondary", "discharges.1.itemId": 42,
            "discharges.1.actorId": "other", "discharges.1.rollId": row["discharges"][0]["rollId"],
            "discharges.0.observed.hit": True, "discharges.1.bound": False, "handled": False, "action": "Free",
            "interrupted": True, "commandResult": "Interrupt", "moveAfter": 3, "standardAfter": 0,
            "usesAfter": 99, "flareAfter": 13, "cursor": "1 shot", "full": False, "finished": False,
            "after.paperCartridges": row["before"]["paperCartridges"]})


for index in (-1, 0, 1, 2, 3, 4):
    name = "cue-" + ("ordinary" if index < 0 else str(index))
    row = deepcopy((click if index == 1 else fast)[name])
    args = [index, False, False]
    check("ValidContact", name + "/original-incomplete", row, args, False)
    _, target, actor, _ = row["lastCue"].split("/")
    row.update(actorId=actor, targetId=target, failures=0)
    row.setdefault("rings", 0)  # the earlier five samples did not measure rings
    paid = index >= 0
    shot = dict(receiptId=1, ordinal=0, commandId=123, itemId=row["item"]["instanceHash"], rollId=99, hand="primary",
                targetId=target, actorId=actor, bound=True, receipt=("live" if paid else "ordinary") + "/1/0",
                observed={"hit": True}, delivered=paid, applied=int(paid), contact=row["lastCue"] if paid else None)
    attempt = row["attempts"][0]
    attempt.update(discharges=[shot], finished=True, commandId=123, actorId=actor, targetId=target,
                   itemBefore=row["item"], rings=row["rings"], impacts=row["impactCount"], deliveries=row["deliveriesDelta"])
    check("ValidContact", name + "/synthetic-completion", row, args)
    if index == 2:
        reject("ValidContact", name, row, args, {"attempts.0.discharges": [], "deliveriesDelta": 0,
               "attempts.0.discharges.0.contact": row["lastCue"].replace("Acid", "Fire"),
               "attempts.0.discharges.0.applied": 0, "lastCue": "other", "failures": 1,
               "activeAfter": 1, "impactCount": 0, "rings": 1, "attempts.0.discharges.0.observed.hit": False})
    if index == 0:
        for miss in (True, False):
            shot.update(applied=0, delivered=not miss, observed={"hit": not miss}, contact=None)
            attempt.update(deliveries=int(not miss), impacts=0)
            row.update(impactCount=0, deliveriesDelta=int(not miss))
            check("ValidContact", "synthetic-miss" if miss else "synthetic-immunity", row, [0, miss, not miss])
    if index == 1:
        reject("ValidContact", name, row, args, {"rings": 0, "attempts.0.rings": 2})


own = "9c4057e8cd07421181e4add54b8cfad3"
profile = dict(provider=None, classOrder=[dict(id="a", name="Toxicant", parts=[]),
               dict(id="b", name="Mindchemist", parts=[]), dict(id=own, name="GunChemist", parts=[])])
check("ValidClassOrder", "no-provider", profile, [False])
check("ValidClassOrder", "no-provider-as-stacking", profile, [True], False)
profile.update(provider="ZFavoredClass@1.3.1", activeSettings={"enable_traits": True, "deity_for_everyone": True})
check("ValidClassOrder", "no-wrapper", profile, [True], False)
profile["classOrder"].append(dict(id="pair", name="combo", parts=["a", "b"],
                                 wrapper="ZFavoredClass.StackingArchetypes+CombineArchetypes"))
check("ValidClassOrder", "stacking", profile, [True])
reject("ValidClassOrder", "stacking", profile, [True], {"provider": "ZFavoredClass@0",
       "classOrder.1.name": "other", "classOrder.3.parts": ["a", "a"], "classOrder.3.wrapper": "unknown",
       "classOrder.0.id": own})
check("ValidProviderSettings", "both observed", profile, [])
reject("ValidProviderSettings", "flags", profile, [], {
    "activeSettings.enable_traits": False, "activeSettings.deity_for_everyone": False,
    "activeSettings": {"test": True}, "provider": "other"})
for changed in [None, {}, {"enable_traits": True}, {"deity_for_everyone": True}, {"enable_traits": "true", "deity_for_everyone": True}]:
    row = dict(profile, activeSettings=changed)
    check("ValidClassOrder", "structure independent", row, [True])
    check("ValidProviderSettings", "unverified settings", row, [], False)
leaves = [dict(id=key, guard=True, allows=False) for key in
          ("c505a41104f4478abc15b931f4155337", "ef3178904ea401132d5b9911273078ff")]
check("ValidBonusPair", "both leaves", leaves, [True])
check("ValidBonusPair", "missing leaf", leaves[:1], [True], False)
check("ValidBonusPair", "same leaf twice", [leaves[0]] * 2, [True], False)
conversions = ["converted" + str(i) for i in range(9)]
native = "1ee30ffd28843b84282b04e5d4e8bc7b"
view = dict(offeredIds=conversions + ["other"], selectableIds=conversions[:2])
check("ValidDiscoveryOffers", "converted", view, [True, conversions])
reject("ValidDiscoveryOffers", "disabled duplicate", view, [True, conversions],
       {"offeredIds": conversions + conversions[-1:]})
reject("ValidDiscoveryOffers", "disabled replaced", view, [True, conversions],
       {"offeredIds": conversions + [native]})
check("ValidDiscoveryOffers", "ordinary", dict(offeredIds=[native], selectableIds=[native]), [False, conversions])
# One spare, three original attacks, two committed. Deliberately keep all
# counts fixed in the bonus and source mutations.
steps = [dict(hand=h, penalty=p, base=101+p) for h,p in
         [("primary",0), ("secondary",0), ("primary",-5)]]
rolls = [dict(hand=steps[i]["hand"], ordinal=i, receiptId=i+1, sourceIndex=i,
              commandId=8, itemId=21+i, actorId="a", targetId="b", bound=True, sources=1,
              twf=-4, iterative=0, bonus=97) for i in (0,1)]
proof = dict(native=[x["hand"] for x in steps], beforeOrder=steps, retained=[0,1,2], rolls=rolls,
             commandId=8, actor="a", target="b", primary=dict(instanceHash=21), secondary=dict(instanceHash=22),
             sources=["loaded","freereload","contingent"], skipped=[2], contingent=[2],
             light=False, allRolls=2, promised=2, claim=True)
check("ValidHand17", "scarce-three-for-two", proof, [2,True])
reject("ValidHand17", "scarce", proof, [2,True], {
    "rolls.1.bonus":98, "rolls.0.twf":-2, "rolls.0.sources":0, "rolls.1.iterative":-5,
    "rolls.1.commandId":9, "rolls.1.targetId":"b2", "rolls.1.actorId":"a2",
    "rolls.0.bound":False, "rolls.1.receiptId":1, "rolls.1.sourceIndex":2,
    "rolls.1.itemId":21, "rolls.1.ordinal":0, "rolls.1.hand":"primary", "retained":[0,1],
    "rolls":rolls + [rolls[0]], "skipped":[], "allRolls":3, "contingent":[], "claim":False,
    "sources":["loaded","freereload","loaded"], "promised":3})
for name in ["commandId","actor","target","native","retained","sources","skipped","rolls"]:
    missing=deepcopy(proof)
    del missing[name]
    check("ValidHand17", "missing-"+name, missing, [2,True], False)
print(json.dumps(cases))
