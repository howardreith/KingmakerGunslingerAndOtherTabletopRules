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
toxicant = "ad9d36a0e5d7499498c6cc59f43b3afe"
mindchemist = "ff0241438902440ba5726c9a8545d1e7"
pair_id, pair_name = "31dd614828d00b851922618cbfb7c02d", "ToxicantArchetypeKMG_GunChemist_Archetype"
marker = "ZFavoredClass.StackingArchetypes+CombineArchetypes"


def single(guid, name):
    return dict(id=guid, name=name, parts=[])


def combined(guid, name, *parts):
    return dict(id=guid, name=name, parts=list(parts), wrapper=marker)


def with_rows(base, rows):
    return dict(base, classOrder=deepcopy(rows))


profile = dict(provider=None, companion=None, classOrder=[single("a", "Grenadier"), single(toxicant, "ToxicantArchetype"),
               single(mindchemist, "MindchemistArchetype"), single(own, "KMG_GunChemist_Archetype")])
pair = combined(pair_id, pair_name, toxicant, own)
check("ValidClassOrder", "no-provider", profile, [False])
check("ValidClassOrder", "no-provider-as-stacking", profile, [True], False)
check("ValidClassOrder", "pair without a provider", with_rows(profile, profile["classOrder"] + [pair]), [False], False)
profile.update(provider="ZFavoredClass@1.3.1", companion="TweakOrTreat@1.1.0",
               activeSettings={"enable_traits": True, "deity_for_everyone": True})
check("ValidClassOrder", "no-wrapper", profile, [True], False)
singles = profile["classOrder"]
native = combined("combo", "GrenadierToxicant", "a", toxicant)
profile["classOrder"] = singles + [native, pair]
rows = profile["classOrder"]
check("ValidClassOrder", "stacking with Mindchemist", profile, [True])
check("ValidClassOrder", "repeated reading", profile, [True])
check("ValidClassOrder", "stacking as no-provider", profile, [False], False)
later = combined("later", "MindchemistOther", mindchemist, "a")
check("ValidClassOrder", "a later unrelated row", with_rows(profile, rows + [later]), [True])
plain = dict(profile, companion=None, classOrder=[rows[0], rows[1]] + rows[3:])
check("ValidClassOrder", "stacking without Mindchemist", plain, [True])
check("ValidClassOrder", "Mindchemist missing from its fixture", dict(plain, companion="TweakOrTreat@1.1.0"), [True], False)
check("ValidClassOrder", "Mindchemist outside its fixture", dict(profile, companion=None), [True], False)
check("ValidClassOrder", "another companion version", dict(profile, companion="TweakOrTreat@9"), [True], False)
for name, changed in [
    ("missing pair (host refused it)", singles + [native]),
    ("duplicate pair", rows + [pair]),
    ("duplicate pair, new ID", rows + [dict(pair, id="other")]),
    ("pair before an earlier row", singles + [pair, native]),
    ("pair after a later row", singles + [native, later, pair]),
    ("reversed members", singles + [native, combined(pair_id, pair_name, own, toxicant)]),
    ("wrong partner", singles + [native, combined(pair_id, pair_name, "a", own)]),
    ("wrong pair ID", singles + [native, dict(pair, id="other")]),
    ("wrong pair name", singles + [native, dict(pair, name="other")]),
    ("three members", singles + [native, combined(pair_id, pair_name, toxicant, own, "a")]),
    ("extra third combination", rows + [combined("triple", "x", "a", toxicant, own)]),
    ("nested member", singles + [native, combined(pair_id, pair_name, "combo", own)]),
    ("one member", singles + [native, combined(pair_id, pair_name, own)]),
    ("lookalike marker", singles + [native, dict(pair, wrapper="Other.StackingArchetypes+CombineArchetypes")]),
    ("no independent combination", singles + [pair]),
    ("Gun Chemist not last", [singles[3]] + singles[:3] + [native, pair]),
    ("false predecessor", singles[:2] + [dict(singles[2], name="NotMindchemist")] + rows[3:])]:
    check("ValidClassOrder", name, with_rows(profile, changed), [True], False)
reject("ValidClassOrder", "stacking", profile, [True], {"provider": "ZFavoredClass@0",
       "classOrder.2.name": "other", "classOrder.4.parts": ["a", "a"], "classOrder.4.wrapper": "unknown",
       "classOrder.0.id": own, "classOrder.5.parts": [toxicant, toxicant]})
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
signal = dict(phase="signal", index=0, command=7, context=8, item=9, exact=True, ended=True, committed=False)
decision = dict(signal, phase="decision", index=1, classification="Opening", intent=True, used=False)
after = dict(signal, index=2, committed=True)
late = dict(command=7, context=8, before=dict(instanceHash=9), events=[signal,decision,after],
            heldUntilTick=True,tick=True, tickUses=5,uses=5,usesAfter=4,tickStock=dict(paperCartridges=1),
            stock=dict(paperCartridges=1),tickResumed=0,initialResumed=0,tickCancelled=0,initialCancelled=0,
            spentBefore=False,armedBefore=True,armedAfterClick=True,armedAfter=True)
check("ValidRecovery19", "retired", late, [True,True])
reject("ValidRecovery19", "retired", late, [True,True], {"events.1.ended":False, "heldUntilTick":False,
    "tickResumed":1, "tickUses":4, "tickStock.paperCartridges":0, "events.1.context":7,
    "events.0.item":8, "events.1.classification":"Manual", "events.2.committed":False,
    "events.1.intent":False, "events.1.used":True,"armedBefore":False, "armedAfterClick":False,
    "armedAfter":False, "usesAfter":5, "events":[signal,decision,decision,after]})
commits = [dict(command=2,actor="actor",target=t,slot=h,ordinal=i,roll=i+9,receipt=i+1,
                result="ordinary/1/0",item=10+i,bound=True) for i,(h,t) in enumerate([("main","a"),("off","b")])]
boundary = dict(finishedInTime=True, commandResult="Success", isFullAttack=True, attackRolls=2,
                commandHash=2,actorId="actor",originalTarget="a",replacement="b",commits=commits,
                itemsBefore=[dict(instanceHash=10+i,loadedRounds=1,layerStatus="Absent") for i in (0,1)],
                itemsAfter=[dict(instanceHash=10+i,loadedRounds=0) for i in (0,1)])
check("ValidReplacement19","same command",boundary,[])
reject("ValidReplacement19","replacement",boundary,[],{"finishedInTime":False,"commits.1.command":3,
    "commits.1.receipt":1,"commits.1.roll":9,"commits.0.slot":"off","commits.1.actor":"other",
    "commits.0.item":11,"commits.1.ordinal":0,"commits.1.bound":False,"attackRolls":3,
    "commits":[dict(commits[0],target="b"),dict(commits[1],target="a")],"itemsAfter.0.loadedRounds":1,
    "commits.1.result":"live/1/0"})
label="1 shot · Main hand · Empty\nNext reload · Paper · Free\nOff hand · Loaded · Paper · Infused\nNext reload · Paper · Free\nOne infused shot per round."
last=dict(actor="u", target="t", setup="EP", paper=True, freeMain=True, cursor=label, handled=True,
          cursorReadback=dict(route="HandleHoverChange",selected=["u"],target="t",rawText=label,
                              activeInHierarchy=True,gamepad=False),stock=dict(paperCartridges=1),
          clickStock=dict(paperCartridges=1),uses=1,clickUses=1,clickStable=True)
check("ValidLast19","one use before hover",last,[])
reject("ValidLast19","last",last,[],{"uses":2,"clickUses":0,"clickStable":False,
       "cursorReadback.route":"SetCursor","cursorReadback.activeInHierarchy":False,
       "cursorReadback.selected":["other"],"clickStock.paperCartridges":0})
for wrong in [label[:8],label.replace("Main hand","Off hand"),label.replace("Free","Move"),
              label.replace("Paper","Basic"),label.replace("Infused","Ordinary"),label.split("\nOne")[0]]:
    check("ValidLast19","changed text",dict(last,cursor=wrong,cursorReadback=dict(last["cursorReadback"],rawText=wrong)),[],False)
start = dict(spent=True,engaged=True,ready=True,free=True,paper=1,
             main=dict(instanceHash=3,loadedRounds=0,layerStatus="Absent"),
             off=dict(instanceHash=4,loadedRounds=1,layerStatus="Present",deadlineTicks=201,observedTicks=200))
check("ValidPaidReactionStart21","paid pending reaction",start,[])
reject("ValidPaidReactionStart21","start",start,[],{
    "spent":False, "engaged":False, "ready":False, "free":False, "paper":0,
    "main.loadedRounds":1, "off.loadedRounds":0, "off.layerStatus":"Absent",
    "off.instanceHash":3, "off.deadlineTicks":200})
paid = deepcopy(start)
paid.update(held=True,engagedByFoe=True,threatens=True,budget=1,canAct=True,foe="foe")
paid["off"].update(loadedAmmunition="kmg.ammunition.paper-cartridge",record="immutable")
shot = dict(ordinal=0,receipt=51,slot="main",target="foe",result="ordinary/1/0",actor="pc",
            bound=True,item=3,roll=46,command=42)
event = dict(paidStart=paid,beforeSpend=[paid["main"],paid["off"]],heldBeforeSpend=True,
             allowanceTarget="setup",foe="foe",victimId="original",actorId="pc",
             itemsBefore=[paid["main"],paid["off"]],itemsAfter=[paid["main"],paid["off"]],
             itemAtLoss=paid["main"],heldAtIssue=True,heldAtEnd=True,spent=True,finishedInTime=True,
             isFullAttack=True,usesSpent=0,liveDischarges=0,reactionRolls=1,pendingCancelled=True,
             settled=True,outstandingAtLoss=True,early=False,ticket=13,reserved=1,lossFrame=50,
             settledFrame=54,originalTarget="original",targetAtLoss="original",
             ammunitionBefore=dict(paperCartridges=1),ammunitionAfter=dict(paperCartridges=0),
             attackRolls=1,commits=[shot],actions=[dict(kind="commit",frame=55,afterSettlement=True),
             dict(kind="attack",frame=56,afterSettlement=True)],commandHash=42,mainReceipt=51,
             reactions=[dict(outcome="Taken",foe="foe",target="pc")])
# Independent snapshots, just as in the recorded JSON.
event=json.loads(json.dumps(event))
check("ValidPaidReaction22","paid hand retained",event,[])
reject("ValidPaidReaction22","paid",event,[],{
    "itemsAfter.1.loadedRounds":0, "itemsAfter.1.loadedAmmunition":"Basic",
    "commits":[dict(shot,slot="off",item=4)],
    "commits.0.item":4, "commits.0.slot":"off", "commits.0.command":45,"commits.0.actor":"other",
    "commits.0.receipt":52,"commits.0.target":"original","commits.0.ordinal":1,
    "commits.0.bound":False,"commits.0.result":"live/1/0","attackRolls":0,
    "outstandingAtLoss":False,"targetAtLoss":"other","ticket":0,"reserved":0,
    "reactions.0.foe":"other","reactions.0.outcome":"TimedOut","lossFrame":55,
    "actions.0.afterSettlement":False,"actions.1.frame":52,"early":True,"ammunitionAfter.paperCartridges":1,
    "usesSpent":1,"liveDischarges":1,"heldAtEnd":False,"paidStart.engagedByFoe":False,
    "paidStart.threatens":False,"paidStart.canAct":False,"paidStart.budget":0,"paidStart.spent":False,
    "allowanceTarget":"foe", "itemsAfter.1.deadlineTicks":205,"itemsAfter.1.observedTicks":201,
    "itemsBefore.1.layerStatus":"Expired","itemsAfter.1.record":"","paidStart.off.instanceHash":5,
    "beforeSpend.1.loadedRounds":0,"itemsAfter.0.instanceHash":5})
check("ValidPaidReaction22","extra bound attack",
      dict(event,attackRolls=2,commits=[shot,dict(shot,roll=47,receipt=52,ordinal=1)]),[],False)
# Rendered evidence is stricter than the count or the emitted string alone.
for orientation,expected in (
        ("EP", label),
        ("PE","×2 · Main hand · Loaded · Paper · Infused\nNext reload · Paper · Free\nOff hand · Empty\nNext reload · Paper · Free\nNo ammunition left."),
        ("grit","×0 · Main hand · Empty\nNext reload · Paper · Free\nOff hand · Empty\nNext reload · Paper · Free\nFree a hand to reload."),
        ("regain","1 shot · Main hand · Loaded · Paper · Ordinary\nNext reload · Paper · Free\nOff hand · Empty\nNext reload · Paper · Free\nFree a hand to reload.")):
    key = "cursor" if orientation in ("EP","PE") else "zeroCursor"
    args = [key,orientation if key=="zeroCursor" else "autoPaid"]
    ui = dict(source="u",hit="t",cursorTarget="t",cursorType="AttackCursor",focused=True,inGui=False,
              gamepad=False,selected=["u"],active=True,canvas=True,culled=False,alpha=1,onScreen=True,
              emitted=expected,rawText=expected,text=expected,held=True,stable=True,image=True)
    sample=dict(last,setup=orientation,zeroGrit=0)
    sample[key]=expected
    readback=key+"Readback"
    sample[readback]=ui
    check("CompleteHands22",orientation,sample,args)
    reject("CompleteHands22",orientation,sample,args,
           {readback+"."+k:v for k,v in dict(source="old",hit="b",cursorTarget="b",selected=["old"],
            cursorType="other",focused=False,gamepad=True,active=False,held=False,stable=False,
            canvas=False,culled=True,alpha=0,onScreen=False,image=False,inGui=True).items()})
    for wrong in (expected.split(" · ")[0],expected.replace("Main hand","Off hand"),
                  expected.replace("Next reload · Paper","Next reload · Basic"),expected.replace("Free","Move"),
                  expected.replace("Empty","Loaded · Paper · Ordinary"),expected.rsplit("\n",1)[0]):
        changed=deepcopy(sample)
        changed[key]=wrong
        changed[readback].update(text=wrong,rawText=wrong,emitted=wrong)
        check("CompleteHands22",orientation+" altered output",changed,args,False)
control = dict(cursor="one",cursorReadback=dict(visible=True))
check("HasControl23","present",control,[])
for text in [None,""," "]:
    check("HasControl23","empty",dict(control,cursor=text),[],False)
check("HasControl23","invisible",dict(control,cursorReadback=dict(visible=False)),[],False)
# These pass through the same foreground pin and latched failure as disposal.
pointer=dict(window=11,pid=7,focus=True,x=60,y=60)
check("SafePointer24","stationary",pointer,[])
reject("SafePointer24","abandon",pointer,[],dict(window=12,pid=8,focus=False,x=61,y=59))
check("SafePointer24","foreign switch",dict(pointer,window=13,pid=9),[],False)
quote=dict(completed=True,initiallyLegal=False,legal=True,registered=True,quote=False,repriced=True,
           terminal="Interrupt",acted=False,committed=False,standard=0,move=0,swift=0,reactions=0,
           before={"stock":1},after={"stock":1})
pair={"quote-Lightning":deepcopy(quote),"quote-ordinary":deepcopy(quote)}
check("QuotePair24","complete",pair,[])
for key in pair:
    check("QuotePair24","missing "+key,{k:r for k,r in pair.items() if k!=key},[],False)
    check("QuotePair24","absent ability",dict(pair,**{key:dict(missingAbility=True)}),[],False)
    reject("QuotePair24",key,pair,[],{key+"."+k:v for k,v in
        dict(completed=False,legal=False,acted=True,committed=True,quote=True,standard=1,move=1,swift=1,reactions=1).items()})
a=dict(exact=True,command=4,owner=4,binding=5,order=6,item=7,actor=8,target="v",container=9,price="Free",
       accepted=True,cancelled=False,submission=10)
b=dict(a,command=14,owner=14,binding=15,submission=11)
continuation=dict(exact=True,order=6,command=22,reload=14,binding=15,submission=11)
shot=dict(receipt="live/1/0",receiptId=23,commandId=22,itemId=7,actorId="u",targetId="v",hand="primary",bound=True)
case=dict(mode="transfer",issue=a,transfer=b,actor="u",target="v",actorHash=8,itemHash=7,priceAtTick="Free",
          freeAtIssue=True,retained=True,actorRolls=1,rolls=[shot],continuations=[continuation])
check("Continuation24","same order",case,[])
reject("Continuation24","correlation",case,[],{"rolls.0."+k:v for k,v in
    dict(commandId=14,actorId="other",targetId="other",itemId=9,bound=False,hand="secondary",receiptId=0,receipt="").items()})
reject("Continuation24","identity",case,[],{"actorRolls":2,"rolls":[],"rolls.0.receipt":None,"continuations":[],
    "continuations.0.reload":4,"continuations.0.order":10,"continuations.0.submission":10,"continuations.0.binding":5,
    "continuations.0.exact":False,"transfer.price":"Move","transfer.exact":False,"transfer.target":"other",
    "transfer.order":9,"transfer.owner":4,"transfer.submission":10,"retained":False,"freeAtIssue":False,"priceAtTick":"Move"})
check("Continuation24","duplicate",dict(case,rolls=[shot,shot]),[],False)
check("Continuation24","two resumes",dict(case,continuations=[continuation,continuation]),[],False)
new=dict(case,mode="newOrder",transfer=dict(b,order=16),continuations=[dict(continuation,order=16)],secondClick=True)
check("Continuation24","independent",new,[])
check("Continuation24","ignored",dict(new,secondClick=False),[],False)
check("Continuation24","same",dict(case,mode="newOrder",secondClick=True),[],False)
check("Continuation24","interrupted",dict(case,mode="cancelB",rolls=[],continuations=[],actorRolls=0),[])
check("Continuation24","lost",dict(case,mode="lost",rolls=[],continuations=[],actorRolls=0),[])
check("Continuation24","valid",dict(case,mode="valid",continuations=[dict(continuation,reload=4,binding=5,submission=10)]),[])
check("CompleteHands22","decision without a frame",dict(last,cursorDecision=dict(label=label,stable=True),cursor=None),["cursor","autoPaid"],False)
for mode,setup,why,count in [("wrecked","WO","This firearm is Wrecked.",2),("spent","EP","Test already fired an infused shot this round.",1),
                             ("dry","EO","No paper cartridges.",1),("both","OO","No paper cartridges.",2)]:
    loads={"W":"Empty","P":"Loaded · Paper · Infused","O":"Loaded · Paper · Ordinary","E":"Empty"}
    expected=("1 shot" if count==1 else "×2")+" · Main hand · "+loads[setup[0]]+"\nNext reload · Paper · Free\nOff hand · "+loads[setup[1]]+"\nNext reload · Paper · Free\n"+why
    readback=dict(ui,emitted=expected,rawText=expected,text=expected)
    record=dict(actor="u",actorName="Test",target="t",cursorReadback=readback,setup=setup,cursor=expected)
    check("PaidLabel24",mode,record,[mode,count])
    reject("PaidLabel24",mode,record,[mode,count],{"cursorReadback.active":False,"cursorReadback.source":"v",
           "cursor":expected.split(" · ")[0],"cursorReadback.emitted":"wrong","cursorReadback.hit":"old"})
stock=dict(blackPowder=3,leadBalls=3,paperCartridges=3)
empty=dict(instanceHash=7,loadedRounds=0,layerStatus="Absent",observedTicks=5)
start=dict(item=empty,ammunition=stock,intentArmed=True,uses=11)
loaded=dict(empty,loadedRounds=1,loadedAmmunition="kmg.ammunition.paper-cartridge",layerStatus="Present")
end=dict(start,item=loaded,ammunition=dict(stock,paperCartridges=2),uses=10)
for changed in (False,True):
    row=dict(before=start,after=start.copy() if changed else end,dual=True,same=True,bound=True,ticket=True,engaged=True,
             available=2,atTicket=0,settled=True,rolls=1 if changed else 2,committed=not changed,
             occasion="Cancelled" if changed else "Manual")
    reason="changed" if changed else "kept"
    check("ManualHeld26",reason,row,[changed])
    reject("ManualHeld26",reason,row,[changed],{"bound":False,"ticket":False,"atTicket":1,"rolls":0,"settled":False,
           "committed":changed,"occasion":"Background","after.uses":7,"after.item.loadedRounds":3,
           "after.ammunition.paperCartridges":0})
    if not changed:
        reject("ManualHeld26",reason,row,[False],{"after.item.loadedAmmunition":"Paper","after.item.layerStatus":"Absent"})
# One right-click, no originating attack order. Require the actual current item,
# a new load of the selected kind, exactly one debit when armed and its discharge.
for modifier in (-1, 0, 1, 2):
    paid = modifier >= 0
    active = dict(instanceHash=15, loadedRounds=1, loadedAmmunition="kmg.debug.lead-ball",
                  layerStatus="Present" if paid else "Absent", record=f"actor=x;modifier={modifier};riders=0" if paid else None,
                  deadlineTicks=56, observedTicks=9)
    tx = dict(command=22, order=0, ai=True, same=True, committed=True, item=active,
              origin="AutoUse", uses=9-int(paid))
    tx.update(cast=42, context=23, actor="x", callbackItem=15, owned=True, castCommitted=True, frame=9)
    begin = dict(cast=42, context=23, actor="x", command=22, quotedItem=15, frame=8)
    empty = dict(instanceHash=15, loadedRounds=0, condition="Normal")
    row = dict(code=modifier, begin=begin, natural=19, armed=paid, explode=modifier==1, acid=modifier==2, rolls=1, selected=True,
               pendingOff=not paid, onBeforeDelivery=True, switchAfter=modifier==2, switched=True,
               before=empty, after=deepcopy(empty), exactRoll=True, receipt=("live" if paid else "ordinary")+"/1/0",
               stock=dict(leadBalls=1, blackPowder=1, paperCartridges=0), uses=9, usesAfter=tx["uses"],
               stockAfter=dict(leadBalls=0, blackPowder=0, paperCartridges=0), inCombat=True,
               transactions=[tx], afterChange=deepcopy(active))
    name = "modifier-" + str(modifier)
    check("AutomaticRound", name, row, [])
    cleanup = dict(tx, item=None, callbackItem=0, committed=False, same=False, frame=10)
    settled = dict(row, transactions=[tx, cleanup])
    check("AutomaticRound", name+" cleanup", settled, [])
    reject("AutomaticRound", name+" cleanup", settled, [], {
        "transactions":[cleanup], "transactions.0.committed":False, "transactions.0.castCommitted":False,
        "transactions.1.committed":True, "transactions.1.item":active, "transactions.1.cast":43,
        "transactions.1.actor":"y", "transactions.1.command":21, "transactions.1.context":24,
        "transactions.1.callbackItem":15, "transactions.1.frame":7, "transactions.1.owned":False,
        "transactions.0.actor":"y", "transactions.0.context":24, "transactions.0.cast":45,
        "transactions.0.callbackItem":17, "natural":1, "after.condition":"Broken"})
    reject("AutomaticRound", name, row, [], {
        "transactions":[], "transactions.0.command":0, "transactions.0.order":24,
        "transactions.0.origin":"Background", "transactions.0.ai":False, "transactions.0.same":False,
        "transactions.0.item.instanceHash":42, "transactions.0.committed":False, "transactions.0.uses":7,
        "transactions.0.item.loadedAmmunition":"Paper", "inCombat":False, "selected":False,
        "before.loadedRounds":1, "after.loadedRounds":1, "stockAfter":{}, "stock.leadBalls":2,
        "stockAfter.blackPowder":1, "usesAfter":7, "rolls":2, "exactRoll":False, "receipt":"missing"})
    reject("AutomaticRound", name, row, [], {"transactions":[tx, tx]})
    if paid:
        reject("AutomaticRound", name, row, [], {"transactions.0.item.deadlineTicks":9,
               "transactions.0.item.record":"actor=x;modifier=8;riders=0"})
    else:
        reject("AutomaticRound", name, row, [], {"onBeforeDelivery":False})
    if modifier == 2:
        reject("AutomaticRound", name, row, [], {"switched":False, "afterChange.deadlineTicks":86,
               "afterChange.record":"actor=x;modifier=1;riders=0"})

for name in ("normal","full","armDuring","offDuring"):
    full = name in ("full","offDuring")
    repeats = name in ("full","armDuring")
    paid = 2 if repeats else 0
    shot = dict(commandId=11, actorId="a", targetId="t", itemId=10, bound=True, hand="primary")
    rolls = [dict(shot,ordinal=i,receiptId=31+i,rollId=41+i,
                  receipt=("live" if i<=paid else "ordinary")+"/1/0") for i in range(3)]
    loaded = dict(instanceHash=10, loadedRounds=1, loadedAmmunition="kmg.ammunition.paper-cartridge",
                  layerStatus="Present" if repeats else "Absent", record=";modifier=2;" if repeats else None,
                  deadlineTicks=300, observedTicks=22)
    steps = [dict(succeeded=True,costCommitted=repeats,frame=8+i,uses=9-min(i+1,paid),
                  targetId="t",item=deepcopy(loaded)) for i in range(2)]
    row = dict(bab=7,haste=True,onePistol=True,earnedOrder=[dict(hand="primary") for _ in range(3)],
               finishedInTime=True,isFullAttack=True,commandResult="Success",plannedAttacks=3,attackRolls=3,
               reloadsAtChange=0,fullBefore=full,nextBefore=not full,fullChanged=repeats,nextChanged=not repeats,
               acidChanged=True,explodeChanged=False,changed=7,usesBefore=9,usesSpent=paid,
               fullAttackInfusions=paid,liveDischarges=paid+1,ammunitionBefore=dict(paperCartridges=6),
               ammunitionAfter=dict(paperCartridges=4),itemBefore=dict(instanceHash=10,loadedRounds=1,record=";modifier=1;"),
               commandHash=11,commandId=11,actorId="a",targetId="t",reloads=steps,boundRolls=rolls)
    iterative = dict(row,alchemistLevel=15,bab=11,haste=False)
    check("NaturalIteratives",name,iterative,[name])
    reject("NaturalIteratives",name,iterative,[name],{"alchemistLevel":8,"bab":6,"haste":True,
        "plannedAttacks":2,"attackRolls":4,"boundRolls.2.targetId":"other","reloads.1.succeeded":False})
    check("LiveSequenceReceipts",name,dict(row,commandResult="Interrupt"),[name])
    reject("LiveSequenceReceipts",name,row,[name],{"boundRolls.2.commandId":0,"reloads.1.succeeded":False})
    check("CompleteLiveSequence",name,row,[name])
    reject("CompleteLiveSequence",name,row,[name],{"commandResult":"Interrupt","finishedInTime":False,
        "plannedAttacks":4,"attackRolls":4,"bab":11,"haste":False,"fullBefore":not full,"nextChanged":repeats,
        "acidChanged":False,"boundRolls.1.commandId":12,"boundRolls.1.hand":"secondary","boundRolls.2.actorId":"b",
        "boundRolls.1.targetId":"wrong","boundRolls.1.receiptId":31,"boundRolls.2.rollId":41,
        "boundRolls.2.ordinal":1,"reloads.0.frame":2,"reloads.1.uses":3,"reloads.1.item.instanceHash":3})
    for n in (2,4):
        # Even a self-consistent payment and receipt count cannot change the earned count.
        wrong = deepcopy(row)
        debit = n-1 if repeats else 0
        wrong.update(plannedAttacks=n,attackRolls=n,usesSpent=debit,liveDischarges=1+debit,fullAttackInfusions=debit)
        wrong["ammunitionAfter"]["paperCartridges"]=7-n
        wrong["reloads"]=[dict(steps[0],uses=9-min(i+1,debit)) for i in range(n-1)]
        wrong["boundRolls"]=[dict(rolls[min(i,2)],ordinal=i,rollId=41+i,receiptId=31+i) for i in range(n)]
        check("CompleteLiveSequence",name+str(n),wrong,[name],False)

pin = dict(name="Manual_1_gcbar24.zks",sha256="e984863614089eb83cf943d4e00a5d95031c047508fffe0798f7e44cebc8df95")
check("PreWalletInput","original",pin,[])
reject("PreWalletInput","collision",pin,[],{"name":"unrelated.zks","sha256":"0"*64})
for paper in (False, True):
    row=dict(fresh=True,allReady=True,commands=1,command=77,exact=True,finished=True,terminal="Success",
             before=dict(money=200,flare=1,paper=2,dragon=3),used=True,allBlocked=True,
             after=dict(money=176 if paper else 180,flare=1 if paper else 21,paper=22 if paper else 2,dragon=3))
    name="paper" if paper else "flare"
    check("PaidRecipe",name,row,[paper])
    reject("PaidRecipe",name,row,[paper],{"after.money":200,"after.flare":0,"after.paper":0,
        "after.dragon":23,"commands":2,"exact":False,"used":False,"allBlocked":False,
        "terminal":"Interrupt","finished":False,"allReady":False,"fresh":False})

held = dict(frame=4,ticket=12,quoted=True,armed=True,before=False,after=True,stillReserved=True,command=9,item=15,
            uses=8,stock=dict(paperCartridges=1))
row = dict(duringReaction=held,afterA=dict(loadedRounds=1,layerStatus="Present",instanceHash=15,
           loadedAmmunition="kmg.ammunition.paper-cartridge",record=";modifier=1;"),issue=dict(command=9),
           itemHash=15,uses=8,usesAfterA=7,ticketSettled=True,commitFrame=7,stock=dict(paperCartridges=1),
           stockAfterA=dict(paperCartridges=0))
check("LiveReactionChoice","during",row,[])
reject("LiveReactionChoice","during",row,[],{"duringReaction.stillReserved":False,"duringReaction.before":True,
       "duringReaction.after":False,"duringReaction.quoted":False,"afterA.instanceHash":16,"ticketSettled":False,
       "afterA.record":";modifier=0;","commitFrame":4,"usesAfterA":6,"stockAfterA.paperCartridges":1})
for dual in (False,True):
    state = dict(spare=102 if dual else 0,spareRounds=int(dual),rounds=0,uses=9,standard=0,move=0,swift=0,resumed=1,inventory=dict(leadBalls=1,blackPowder=1))
    row=dict(before=state,after=deepcopy(state),selected=True,initiallyActed=False,bound=not dual,noOrder=True,
             quoted=True,brain=True,present=True,acted=False,finished=True,withdrawn=True,terminal="Interrupt",
             rolls=0,gun=101,off=102 if dual else 0,sameSlot=True,manualResult="Success",manualActed=True,manualPurpose="Manual",manualUses=8,
             manualItem=dict(instanceHash=101,loadedRounds=1,layerStatus="Present"),manualStock=dict(leadBalls=0,blackPowder=0))
    check("ValidWithdrawal",str(dual),row,[dual])
    reject("ValidWithdrawal",str(dual),row,[dual],{"initiallyActed":True,"bound":dual,"noOrder":False,"before.spare":19,"after.spareRounds":2,
          "acted":True,"after.move":3,"after.uses":8,"after.resumed":2,"after.inventory.leadBalls":0,
          "sameSlot":False,"manualItem.instanceHash":103,"off":0 if dual else 102,"manualPurpose":"AutoUse","manualResult":"Interrupt","manualUses":7})
actions = [dict(event="action",frame=i+1,command=91,reloads=i,result="Success" if i==2 else "None") for i in range(3)]
interrupt = dict(event="interrupt",frame=3,command=91)
row = dict(plannedAttacks=3,commandId=91,lifecycle=actions)
check("FullActionResults","resolved",row,[])
check("FullActionResults","after resolution",dict(row,lifecycle=actions+[interrupt]),[])
check("FullActionResults","interrupted early",dict(row,lifecycle=actions[:2]+[interrupt]+actions[2:]),[],False)
reject("FullActionResults","incomplete",row,[],{"lifecycle":actions[:2],"lifecycle.0.result":"Success",
    "lifecycle.2.result":"Interrupt","lifecycle.2.command":93,"lifecycle.2.frame":1,
    "lifecycle.2.reloads":3,"plannedAttacks":2})
alone = "Dispelling requires a direct hit. The cone deals no extra alchemical damage."
paired = "The cone cannot dispel or deal extra alchemical damage. The discovery’s splash effect still applies."
for action, load in (("scatter", "Basic"), ("breath", "Dragon’s Breath")):
    for mode, accepted, rejected in (("paired", paired, alone), ("alone", alone, paired)):
        key = mode + "-" + action
        def cone(text, ammo=load):
            labels = ["Main hand · Loaded · " + ammo + " · Infused", "Next reload · Dragon’s Breath", text]
            if action == "breath":
                labels.append("If the infusion deals damage, add its minimum. Apply splash effects separately.")
            return dict(visibleText=labels)
        check("ConeTooltipMatches", key, cone(accepted), [key, True])
        if action == "scatter":
            # Reload Firearm after this round's Basic purchase: the next reload is ordinary.
            quiet = cone("")
            check("ConeTooltipMatches", key + " ordinary next reload", quiet, [key, False])
            check("ConeTooltipMatches", key + " promise without purchase", cone(accepted), [key, False], False)
            check("ConeTooltipMatches", key + " promise without purchase, other wording", cone(rejected), [key, False], False)
        if action == "breath":
            prior = "An infusion adds its minimum damage and splash effects separately."
            wrong = cone(accepted)
            wrong["visibleText"][-1] = prior
            check("ConeTooltipMatches", key + " unconditional damage", wrong, [key, True], False)
            both = cone(accepted)
            both["visibleText"].append(prior)
            check("ConeTooltipMatches", key + " contradictory damage", both, [key, True], False)
        check("ConeTooltipMatches", key + " wrong load", cone(accepted, "Paper"), [key, True], False)
        for label, invalid in (("opposite", rejected), ("both", accepted + " " + rejected),
                               ("obsolete", "Dispelling requires a direct hit. This cone gains no benefit from the infusion."),
                               ("missing", ""), ("cut", accepted[:-6])):
            check("ConeTooltipMatches", key + " " + label, cone(invalid), [key, True], False)

mode_key = "GunChemist_InfuseNextReload"
intro = "Infuse your first eligible manual or automatic reload each round for one daily use."
tail = "Later reloads in the same full attack stay ordinary. Already loaded rounds keep their effects. Normally you can fire one infused shot per round."
full_key = "GunChemist_InfuseFullAttack"
basic = "Spend one use of alchemical ordnance on your first reload each round. Automatic reloads count. Both hands share this limit. Changing discoveries affects future reloads. Loaded rounds keep their effects."
full = "Spend one use of alchemical ordnance each time you reload, manually or automatically. During a full attack, you can fire multiple infused shots, even after switching targets. A paid round stays loaded if you have to wait to fire it."
previous = "Infuse the first eligible reload each round and each eligible reload for another shot of the same full attack, even after a kill. Each costs one daily use."
for key, current, other, old in [(mode_key, basic, full, intro+" "+tail), (full_key, full, basic, previous)]:
    check("ModeTooltipMatches",key,dict(visibleText=[current],truncated=[]),[key])
    for why, words in [("obsolete", old), ("swapped",other), ("short",current[:-12]), ("contaminated",current+" "+old)]:
        check("ModeTooltipMatches",key+" "+why,dict(visibleText=[words],truncated=[]),[key],False)
    check("ModeTooltipMatches",key+" clipped",dict(visibleText=[current],truncated=["Description"]),[key],False)
    # A correct description must not hide a conflicting sentence from the earlier draft.
    for label, stale in [
        ("obsolete wait", "If you’ve fired an infused shot this round, wait until next round to infuse another."),
        ("ordinary follow-ups", "Later reloads in a full attack use ordinary ammunition."),
        ("full attack restriction", "You can also infuse each reload during the same full attack, even after a kill."),
    ]:
        check("ModeTooltipMatches", key+" appended "+label, dict(visibleText=[current+" "+stale], truncated=[]), [key], False)
        check("ModeTooltipMatches", key+" extra "+label, dict(visibleText=[current, stale], truncated=[]), [key], False)
    for why, text in [("preview", current+" Next reload · Paper"),
                      ("wrong price", current.replace("one use","two uses"))]:
        check("ModeTooltipMatches",key+" "+why,dict(visibleText=[text],truncated=[]),[key],False)
check("ModeTooltipMatches","old target",dict(visibleText=[full.replace("even after switching targets","against the same target")],truncated=[]),[full_key],False)
check("ModeTooltipMatches","stale target appended",dict(visibleText=[full,"Only against the same target."],truncated=[]),[full_key],False)
check("ModeTooltipMatches","missing hands",dict(visibleText=[basic.replace("Both hands share this limit. ","")],truncated=[]),[mode_key],False)


# Raw tooltip labels go through the same collection step as the live capture.
# The earlier keyword filter dropped a separate stale label before matching.
# Only rendered labels supply required text; every label is searched for stale text.
def captured(*texts, slot, clipped=(), culled=(), transparent=(), background=(), tooltips=1, owns=True,
             shows=None, fact=None, buff=None):
    labels = [dict(name="Label%d" % i, text=t, truncated=i in clipped, culled=i in culled,
                   alpha=0.0 if i in transparent else 1.0, tooltip=True) for i, t in enumerate(texts)]
    labels += [dict(name="Background", text=t, truncated=False, culled=False, alpha=1.0, tooltip=False) for t in background]
    shown = "KMG_" + slot + "_Ability" if shows is None else shows
    card = shown if fact is None else fact
    return dict(tooltips=tooltips, labels=labels, ownsHover=owns, shows=shown, slotFact=card,
                sameBlueprint=shown is not None and shown == card, buff=buff)


separate = [
    ("wait", "If you’ve fired an infused shot this round, wait until next round to infuse another."),
    ("ordinary follow-ups", "Later reloads in a full attack use ordinary ammunition."),
    ("full attack restriction", "You can also infuse each reload during the same full attack, even after a kill."),
]
for key, title, current in [(mode_key, "Infuse Reloads", basic), (full_key, "Infuse Full Attack", full)]:
    mode = lambda *texts, **kw: captured(*texts, slot=kw.pop("slot", key), **kw)
    check("CapturedModeTooltipMatches", key + " clean", mode(title, current), [key])
    stale = separate + ([("same target", "Only against the same target.")] if key == full_key else [])
    for label, line in stale:
        check("CapturedModeTooltipMatches", key + " separate " + label, mode(title, current, line), [key], False)
        check("CapturedModeTooltipMatches", key + " culled " + label, mode(title, current, line, culled=(2,)), [key], False)
        check("CapturedModeTooltipMatches", key + " background " + label, mode(title, current, background=[line]), [key])
    check("CapturedModeTooltipMatches", key + " clipped title", mode(title, current, clipped=(0,)), [key], False)
    check("CapturedModeTooltipMatches", key + " culled description", mode(title, current, culled=(1,)), [key], False)
    check("CapturedModeTooltipMatches", key + " culled title only", mode(title, current, culled=(0,)), [key])
    check("CapturedModeTooltipMatches", key + " rich text", mode("<b>" + title + "</b>", "<color=#fff>" + current + "</color>"), [key])
    check("CapturedModeTooltipMatches", key + " two tooltips", mode(title, current, tooltips=2), [key], False)
    check("CapturedModeTooltipMatches", key + " no tooltip", mode(tooltips=0), [key], False)
    other = full_key if key == mode_key else mode_key
    check("CapturedModeTooltipMatches", key + " other slot's tooltip", mode(title, current, slot=other), [key], False)
    check("CapturedModeTooltipMatches", key + " stale tooltip data", mode(title, current, owns=False), [key], False)
    # The hidden buff shares the prefix and description with its toggle.
    hidden = "KMG_" + key + "_Buff"
    toggle = "KMG_" + key + "_Ability"
    check("CapturedModeTooltipMatches", key + " hidden buff shown", mode(title, current, shows=hidden, fact=toggle), [key], False)
    check("CapturedModeTooltipMatches", key + " hidden buff alone", mode(title, current, shows="", buff=hidden), [key], False)
    check("CapturedModeTooltipMatches", key + " buff beside toggle", mode(title, current, buff=hidden), [key], False)
    check("CapturedModeTooltipMatches", key + " mismatched card", mode(title, current, fact="KMG_" + key + "_Other"), [key], False)
    check("CapturedModeTooltipMatches", key + " transparent description", mode(title, current, transparent=(1,)), [key], False)
    check("CapturedModeTooltipMatches", key + " transparent stale label", mode(title, current, separate[0][1], transparent=(2,)), [key], False)
hands = "Main hand · Blunderbuss · Loaded · Basic · Infused · Next reload · Dragon’s Breath"
prior_paired = "No area dispel or alchemical damage. Only the splash rider applies."
prior_alone = "No ordnance effect on a cone. Dispelling requires a direct hit."
scatter, reload = "ScatterShot", "ReloadTestMusket"
for advice, line in (("alone-scatter", alone), ("paired-scatter", paired)):
    check("CapturedConeTooltipMatches", advice + " loaded round", captured("Scatter Shot", hands, line, slot=scatter), [advice, True, scatter])
    check("CapturedConeTooltipMatches", advice + " culled warning", captured("Scatter Shot", hands, line, slot=scatter, culled=(2,)), [advice, True, scatter], False)
    check("CapturedConeTooltipMatches", advice + " clipped warning", captured("Scatter Shot", hands, line, slot=scatter, clipped=(2,)), [advice, True, scatter], False)
    check("CapturedConeTooltipMatches", advice + " ordinary next reload", captured("Reload Firearm", hands, slot=reload), [advice, False, reload])
    check("CapturedConeTooltipMatches", advice + " culled hand details", captured("Reload Firearm", hands, slot=reload, culled=(1,)), [advice, False, reload], False)
    check("CapturedConeTooltipMatches", advice + " clipped hand details", captured("Reload Firearm", hands, slot=reload, clipped=(1,)), [advice, False, reload], False)
    check("CapturedConeTooltipMatches", advice + " separate stale promise", captured("Reload Firearm", hands, line, slot=reload), [advice, False, reload], False)
    check("CapturedConeTooltipMatches", advice + " culled stale promise", captured("Reload Firearm", hands, line, slot=reload, culled=(2,)), [advice, False, reload], False)
    check("CapturedConeTooltipMatches", advice + " background promise", captured("Reload Firearm", hands, background=[line], slot=reload), [advice, False, reload])
    # Scatter Shot's capture must not stand in for Reload Firearm, even with the same advice.
    check("CapturedConeTooltipMatches", advice + " Scatter capture for Reload", captured("Scatter Shot", hands, line, slot=scatter), [advice, True, reload], False)
    check("CapturedConeTooltipMatches", advice + " stale tooltip data", captured("Reload Firearm", hands, line, slot=reload, owns=False), [advice, True, reload], False)
    for label, prior in (("prior paired", prior_paired), ("prior alone", prior_alone)):
        check("CapturedConeTooltipMatches", advice + " ordinary reload with " + label, captured("Reload Firearm", hands, prior, slot=reload), [advice, False, reload], False)
        check("CapturedConeTooltipMatches", advice + " loaded round with " + label, captured("Scatter Shot", hands, line, prior, slot=scatter), [advice, True, scatter], False)
        check("ConeTooltipMatches", advice + " ordinary reload appended " + label, dict(visibleText=["Main hand · Blunderbuss · Loaded · Basic · Infused", "Next reload · Dragon’s Breath " + prior]), [advice, False], False)

# Reload Firearm on an empty gun with Dragon's Breath selected and a fresh Basic purchase.
# The equipped gun's own hand details must name it and end with the expected cost.
def empty_hands(gun, cost):
    return "Main hand · " + gun + " · Empty\nNext reload · Dragon’s Breath · " + cost
for gun in ("Pistol", "Musket"):
    args = [gun, "Unavailable", False]
    check("CapturedEmptyReloadMatches", gun + " impossible", captured("Reload Firearm", empty_hands(gun, "Unavailable"), slot=reload), args)
    check("CapturedEmptyReloadMatches", gun + " nominal cost", captured("Reload Firearm", empty_hands(gun, "Move"), slot=reload), args, False)
    check("CapturedEmptyReloadMatches", gun + " free once", captured("Reload Firearm", empty_hands(gun, "Free once (Move)"), slot=reload), args, False)
    check("CapturedEmptyReloadMatches", gun + " missing cost", captured("Reload Firearm", empty_hands(gun, ""), slot=reload), args, False)
    check("CapturedEmptyReloadMatches", gun + " promised splash", captured("Reload Firearm", empty_hands(gun, "Unavailable"), paired, slot=reload), args, False)
    check("CapturedEmptyReloadMatches", gun + " prior splash", captured("Reload Firearm", empty_hands(gun, "Unavailable"), prior_paired, slot=reload), args, False)
    check("CapturedEmptyReloadMatches", gun + " culled hand details", captured("Reload Firearm", empty_hands(gun, "Unavailable"), slot=reload, culled=(1,)), args, False)
    check("CapturedEmptyReloadMatches", gun + " promise recorded", captured("Reload Firearm", empty_hands(gun, "Unavailable"), slot=reload), [gun, "Unavailable", True], False)
check("CapturedEmptyReloadMatches", "pistol capture read as musket", captured("Reload Firearm", empty_hands("Pistol", "Unavailable"), slot=reload), ["Musket", "Unavailable", False], False)
check("CapturedEmptyReloadMatches", "musket capture read as pistol", captured("Reload Firearm", empty_hands("Musket", "Unavailable"), slot=reload), ["Pistol", "Unavailable", False], False)
legal = ["Blunderbuss", "Standard", True]
check("CapturedEmptyReloadMatches", "Blunderbuss legal", captured("Reload Firearm", empty_hands("Blunderbuss", "Standard"), paired, slot=reload), legal)
check("CapturedEmptyReloadMatches", "Blunderbuss legal, advice in its own label", captured("Reload Firearm", empty_hands("Blunderbuss", "Standard") + "\n" + paired, slot=reload), legal)
for label, cost in (("missing cost", ""), ("Unknown", "Unknown"), ("Full round", "Full round"), ("Unavailable", "Unavailable")):
    check("CapturedEmptyReloadMatches", "Blunderbuss " + label, captured("Reload Firearm", empty_hands("Blunderbuss", cost) + "\n" + paired, slot=reload), legal, False)
check("CapturedEmptyReloadMatches", "Blunderbuss missing advice", captured("Reload Firearm", empty_hands("Blunderbuss", "Standard"), slot=reload), legal, False)
check("CapturedEmptyReloadMatches", "Blunderbuss culled advice", captured("Reload Firearm", empty_hands("Blunderbuss", "Standard"), paired, slot=reload, culled=(2,)), legal, False)
check("CapturedEmptyReloadMatches", "Blunderbuss Scatter capture", captured("Scatter Shot", empty_hands("Blunderbuss", "Standard"), paired, slot=scatter), legal, False)
check("CapturedEmptyReloadMatches", "pistol capture read as Blunderbuss", captured("Reload Firearm", empty_hands("Pistol", "Standard"), paired, slot=reload), legal, False)

# Current dual-pistol decisions price each hand from the facts at the estimate.
# Historical rendered captures above keep their captured prices.
def hands24(count, setup, costs, why):
    load = {"W": "Empty", "P": "Loaded · Paper · Infused", "O": "Loaded · Paper · Ordinary", "E": "Empty"}
    return (count + " · Main hand · " + load[setup[0]] + "\nNext reload · Paper · " + costs[0] + "\nOff hand · " +
            load[setup[1]] + "\nNext reload · Paper · " + costs[1] + "\n" + why)
U, F = "Unavailable", "Free"
for mode, setup, paper, handling, costs, why, count in [
        ("wrecked", "WO", 1, True, (U, F), "This firearm is Wrecked.", 2),
        ("wrecked", "OW", 1, True, (F, U), "This firearm is Wrecked.", 2),
        ("dry", "OO", 0, True, (U, U), "No paper cartridges.", 2),
        ("grit", "EE", 2, True, (F, F), "No ammunition left.", 2),
        ("regain", "OE", 2, False, (U, U), "Free a hand to reload.", 1)]:
    label = hands24("1 shot" if count == 1 else "×" + str(count), setup, costs, why)
    row = dict(setup=setup, actorName="Test", stock=dict(paperCartridges=paper), handling=handling,
               cursorDecision=dict(label=label, stable=True, count=count))
    name = mode + " " + setup
    check("CurrentPaidLabel24", name, row, [mode, count])
    for wrong in ((F, F), (U, U), (costs[1], costs[0])):
        if wrong != costs:
            stale = deepcopy(row)
            stale["cursorDecision"]["label"] = hands24("1 shot" if count == 1 else "×" + str(count), setup, wrong, why)
            check("CurrentPaidLabel24", name + " priced " + "/".join(wrong), stale, [mode, count], False)
    check("CurrentPaidLabel24", name + " unstable", dict(row, cursorDecision=dict(row["cursorDecision"], stable=False)), [mode, count], False)
for key, mode, setup, paper, free, costs, why, count in [
        ("zeroCursor", "grit", "EE", 2, False, (U, U), "Free a hand to reload.", "×0"),
        ("zeroCursor", "regain", "OE", 2, False, (U, U), "Free a hand to reload.", "1 shot"),
        ("cursor", "autoPaid", "EP", 1, True, (F, F), "One infused shot per round.", "1 shot"),
        # No paper: the empty main pistol's failed reload is the first limit, with its own reason.
        ("cursor", "autoPaid", "EP", 0, True, (U, U), "No paper cartridges.", "1 shot"),
        # Reversed keeps this round's Basic purchase: the off reload is ordinary, the third attack lacks paper.
        ("cursor", "autoPaid", "PE", 1, True, (F, F), "No ammunition left.", "×2")]:
    first = ("Empty" if mode == "grit" else "Loaded · Paper · Ordinary" if key == "zeroCursor" else
             "Loaded · Paper · Infused" if setup == "PE" else "Empty")
    second = "Empty" if key == "zeroCursor" or setup == "PE" else "Loaded · Paper · Infused"
    label = (count + " · Main hand · " + first + "\nNext reload · Paper · " + costs[0] + "\nOff hand · " + second +
             "\nNext reload · Paper · " + costs[1] + "\n" + why)
    row = {"setup": setup, "stock": dict(paperCartridges=paper), "handling": True, "zeroFree": free,
           key + "Decision": dict(label=label, stable=True)}
    check("CurrentHands22", key + " " + mode + " stock " + str(paper), row, [key, mode])
    stale = deepcopy(row)
    stale[key + "Decision"]["label"] = label.replace("· " + costs[0], "· " + (F if costs[0] == U else U))
    check("CurrentHands22", key + " " + mode + " stock " + str(paper) + " old price", stale, [key, mode], False)
    if key == "cursor":
        for wrong_why, wrong_count in (("One infused shot per round.", "1 shot"), ("No paper cartridges.", count),
                                       ("No ammunition left.", count), (why, "×2" if count == "1 shot" else "1 shot")):
            if (wrong_why, wrong_count) == (why, count):
                continue
            stale = deepcopy(row)
            stale[key + "Decision"]["label"] = wrong_count + label[len(count):].replace("\n" + why, "\n" + wrong_why)
            check("CurrentHands22", key + " " + setup + " stock " + str(paper) + " says " + wrong_count + ", " + wrong_why,
                  stale, [key, mode], False)
for test, reason, count in [("both-off", "Both pistols are Wrecked.", "×0"), ("both-on", "Both pistols are Wrecked.", "×0"),
                            ("empty", "No paper cartridges.", "×0"), ("limb", "Only non-firearm attacks are available.", "1 attack"),
                            ("class", "This character cannot fire this weapon right now.", "×0")]:
    load, supply = ("Loaded · Paper · Ordinary", "Basic") if test == "class" else ("Empty", "Paper")
    def refusal(cost):
        state = load + "\nNext reload · " + supply + " · " + cost
        return count + " · Main hand · " + state + "\nOff hand · " + state + "\n" + reason
    check("Refusal24", test, dict(cursorDecision=dict(label=refusal(U), stable=True)), [test])
    check("Refusal24", test + " old price", dict(cursorDecision=dict(label=refusal("Standard" if test == "class" else F), stable=True)), [test], False)
    check("Refusal24", test + " unstable", dict(cursorDecision=dict(label=refusal(U), stable=False)), [test], False)

rules = ["gun-chemist-ui-rules-"+key+".png" for key in
         ("basic","paper","flare","dragon","feature","kit","empty","wrecked","broken","trained","broken-stowed","ordinary","stable","expired","stowed","transferred","breath")]
new_cards = ["breath-stowed", "breath-reequipped", "breath-unloaded"]
die_rule = "Dragon’s Breath misfires on a natural 1 on either damage die."
dragon_load = "Loaded: Dragon's Breath Cartridge"
ordinary_cone = "Base misfire on a natural 1–2"
for key in ["breath"] + new_cards:
    loaded = key != "breath-unloaded"
    correct = die_rule if loaded else ordinary_cone
    load_label = dragon_load if loaded else "Unloaded"
    def breath_card(text, label=load_label):
        return {key + "Texts": ["Capacity 1\nRange increment 10 ft. · " + text, label]}
    check("BreathCardMatches", key, breath_card(correct), [key, loaded])
    for bad in [ordinary_cone if loaded else die_rule, die_rule + " " + ordinary_cone, correct[:-3]]:
        check("BreathCardMatches", key + " wrong risk", breath_card(bad), [key, loaded], False)
    check("BreathCardMatches", key + " wrong load", breath_card(correct, "Unloaded" if loaded else dragon_load),
          [key, loaded], False)
for damaged in (False, True):
    for loaded in (False, True):
        for role in ("owner", "borrower", "stowed"):
            key = "battered-" + ("broken-" if damaged else "normal-") + ("loaded-" if loaded else "empty-") + role
            new_cards.append(key)
            header = "Broken. Use Quick Clear." if damaged else "Normal"
            borrow = "This wielder cannot fire it." if damaged else "This firearm counts as Broken for this wielder."
            note = borrow if role == "borrower" else ""
            risk = "Base misfire on a natural 1"
            if loaded and role == "owner":
                risk = "Misfire on a natural 1–5" if damaged else "Misfire on a natural 1"
            if loaded and role == "borrower" and not damaged:
                risk = "Misfire on a natural 1–5"
            def pistol_card(warning=note, value=risk, physical=header, repeat=""):
                return {key + "Texts": [physical, "Capacity 1" + repeat + "\nRange increment 20 ft. · " + value + "\n" + warning]}
            args = [key, role, damaged, loaded]
            check("BatteredCardMatches", key, pistol_card(), args)
            check("BatteredCardMatches", key + " stale ownership", pistol_card("" if note else borrow), args, False)
            check("BatteredCardMatches", key + " wrong risk", pistol_card(value="Misfire on a natural 1–3"), args, False)
            check("BatteredCardMatches", key + " missing header", pistol_card(physical=""), args, False)
            check("BatteredCardMatches", key + " repeated condition", pistol_card(repeat=" · " + header), args, False)
rules.extend("gun-chemist-ui-rules-" + key + ".png" for key in new_cards)
menu = ["gun-chemist-ui-craft-ammunition-menu.png","gun-chemist-ui-paper-menu-payment.png"]
check("RulesPhotoSet","missing new views",dict(screenshots=rules+menu),[],False)
menu += ["gun-chemist-ui-"+k+".png" for k in ("parent-palette","parent-bar","craft-bar-expanded","craft-disabled")]
check("RulesPhotoSet","wallet and rules",dict(screenshots=rules+menu),[])
for state in ["empty", "wrecked", "broken", "trained", "broken-stowed"] + new_cards:
    check("RulesPhotoSet","missing "+state,dict(screenshots=[f for f in rules+menu if not f.endswith("-rules-"+state+".png")]),[],False)
check("RulesPhotoSet","old set",dict(screenshots=rules),[],False)
check("RulesPhotoSet","duplicate",dict(screenshots=rules+menu[:-1]+[menu[0]]),[],False)
check("RulesPhotoSet","wrong image",dict(screenshots=rules+menu[:-1]+["unrelated.png"]),[],False)
check("RulesPhotoSet","extra image",dict(screenshots=rules+menu+[menu[1]]),[],False)

parent = ["Craft Ammunition", "Duration", "<b>Instantaneous</b>", "Saving Throw", "None", "Spell resistance", "Choose a recipe"]
for i, value in ((-1, ""), (2, "<null>Instantaneous"), (4, "None<null>"), (2, "None"), (4, "Instantaneous"), (0, "Other")):
    sample = list(parent)
    if i >= 0:
        sample[i] = value
    check("CraftParentFields", "parent " + str(i) + value,
          dict(active=[dict(raw=sample), dict(raw=["Instantaneous", "None"])]), [], i < 0)

if len(sys.argv) > 2:
    data = Path(sys.argv[2]).read_bytes()
    if hashlib.sha256(data).hexdigest() != "9955ff74588df402dc13a901893522c2de4d6be3944dce5c96049bde703f51f1":
        raise ValueError("Unexpected pt3d purchase-turns result")
    turns = json.loads(data)["kmgDeedLifecycle_purchase-turns"]["turnBased"]
    for name in ("opening", "repeat", "kill"):
        check("PurchaseTurnProof", "pt3d " + name, turns[name], [name])
    kill = turns["kill"]
    for count in (1, 2):
        row = deepcopy(kill)
        row["usesAfter"] = 7-count
        row["paperSpent"] = count
        row["receipts"] = row["receipts"][:count]
        attack = row["attack"]
        for field in ("attackRolls", "deliveries", "liveDischarges"):
            attack[field] = count
        attack["ammunitionAfter"]["paperCartridges"] += 3-count
        for field in ("commits", "rollItems", "rollTargets"):
            attack[field] = attack[field][:count]
        check("PurchaseTurnProof", "matched truncation " + str(count), row, ["kill"], False)
    for field, value in dict(delivered=False, targetId=kill["first"], applied=0, contact=None, actorId="other",
                             ordinal=1, rollId=kill["receipts"][0]["rollId"], receiptId=kill["receipts"][1]["receiptId"],
                             itemId=44, commandId=55, hand="secondary", bound=False).items():
        row = deepcopy(kill)
        row["receipts"][2][field] = value
        check("PurchaseTurnProof", "bad final " + field, row, ["kill"], False)
    row = deepcopy(kill)
    row["attack"]["finishedInTime"] = False
    check("PurchaseTurnProof", "timeout", row, ["kill"], False)
    attack = dict(kill["attack"], advanced=True, terminal=[dict(kind=k, rolls=3, deliveries=3)
                                                           for k in ("interrupt", "ended")])
    check("PurchaseTurnEnd", "late", attack, [3])
    for field in ("rolls", "deliveries"):
        changed = deepcopy(attack)
        changed["terminal"][0][field] = 2
        check("PurchaseTurnEnd", "early " + field, changed, [3], False)
    check("PurchaseTurnEnd", "stalled", dict(attack, advanced=False), [3], False)

if len(sys.argv) > 3:
    data = Path(sys.argv[3]).read_bytes()
    if hashlib.sha256(data).hexdigest() != "0ce47dff74c92b3be0c893ef4b9dbb9feaf5108d70aaa6d05373089ffcfae46d":
        raise ValueError("Unexpected pt3h combined result")
    rows = json.loads(data)["kmgDeedLifecycle_combined-attacks"]["combined"]
    for key in ("lossOn", "lossOff", "replacement"):
        x = rows[key]
        replaces = key == "replacement"
        check("PaidHandBoundary293", key, x, [replaces])
        for field in ("attackRolls", "usesSpent", "sequenceBoundaries"):
            check("PaidHandBoundary293", key + field, dict(x, **{field: x[field]+1}), [replaces], False)
        changed = deepcopy(x)
        changed["paidSequence"][-1]["targetId"] = x["target"] if replaces else x["replacement"]
        check("PaidHandBoundary293", key + " stale victim", changed, [replaces], False)
        changed = deepcopy(x)
        changed["itemsAfter"][1]["loadedRounds"] = int(replaces)
        check("PaidHandBoundary293", key + " wrong offhand", changed, [replaces], False)
        if replaces:
            changed = deepcopy(x)
            changed["commits"] = changed["commits"][:1]
            changed["paidSequence"] = changed["paidSequence"][:1]
        else:
            changed = deepcopy(x)
            changed["itemsAfter"][1]["deadlineTicks"] += 1
        check("PaidHandBoundary293", key + " missing shot or renewed layer", changed, [replaces], False)

print(json.dumps(cases))
