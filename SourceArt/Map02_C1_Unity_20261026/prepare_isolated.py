"""Copy only C1 dependencies to this chat's existing test worktree, preserving other work."""
from pathlib import Path
import subprocess,shutil,json,sys
ROOT=Path(__file__).resolve().parents[2];target=Path(sys.argv[1])
assert target.name=='ShadowVale' and 'map1-boot-investigation-20261023' in str(target)
paths=['Assets/_Project/Map01/Runtime/Map02Arrival.cs','Assets/_Project/Map01/Runtime/Map02Arrival.Misstep.cs','Assets/_Project/Map01/Runtime/Map02Arrival.Misstep.cs.meta','Assets/_Project/Map01/Runtime/Map02Arrival.ApprovedC1.cs','Assets/_Project/Map01/Runtime/Map02ArrivalC1Data.cs','Assets/_Project/Map01/Editor/Map02ArrivalC1Import.cs','Assets/_Project/Map01/Tests/Map02ArrivalMisstepTests.cs','Assets/_Project/Map01/Tests/Map02ArrivalMisstepTests.cs.meta','Assets/_Project/Map01/Tests/Map02ArrivalMisstepFilm.cs','Assets/_Project/Map01/Tests/Map02ArrivalMisstepFilm.cs.meta','Assets/_Project/Map01/Tests/Map02ApprovedC1Tests.cs','Assets/_Project/Map01/Tests/Map02ArrivalTests.cs']
for folder in ['Assets/_Project/Art/Map02ArrivalC1','Assets/Resources/Map02ArrivalC1','SourceArt/Map02_C1_Unity_20261026']:
    paths.extend(p.relative_to(ROOT).as_posix() for p in (ROOT/folder).rglob('*') if p.is_file())
for rel in sorted(set(paths)):
    p=target/rel;p.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(ROOT/rel,p)
# Only the arrival-briefing grounding fix, not the unreviewed Day 1 content.
rel='Assets/_Project/Map01/Runtime/Map02ChapterDirector.cs'
text=subprocess.check_output(['git','show','HEAD:'+rel],cwd=ROOT).decode('utf-8')
text=text.replace('float holdClock,detectionClock;Vector3 workOrigin;AudioSource signalAudio;','float holdClock,detectionClock;Vector3 workOrigin;AudioSource signalAudio;\n        float arrivalBriefingFloor;')
old='namPose=new Map01CinematicPose(actor,null,false);';new='namPose=new Map01CinematicPose(actor,null,task.id=="D1_01");\n            if(task.id=="D1_01"){var arrival=FindFirstObjectByType<Map02Arrival>();arrivalBriefingFloor=arrival?.SpawnPoints?.Length>0?arrival.SpawnPoints[0].y:lockedPosition.y;}'
assert old in text;text=text.replace(old,new)
old='            SampleDayScene();UpdateHungRadio();';assert old in text;text=text.replace(old,'            if(sceneTask.id=="D1_01")namPose?.Ground(arrivalBriefingFloor);\n'+old)
# The handoff conversation must prime Thành's locomotion before holding him.
needle='ordinaryWalk:null);ArrangeDayFamily();';assert needle in text
text=text.replace(needle,'ordinaryWalk:null);roles["Anh Thành"].PrimeLocomotion();ArrangeDayFamily();')
(target/rel).write_text(text,encoding='utf-8')
paths.append(rel)
(ROOT/'Docs/Reviews/C1_Unity_20261026/commit-candidates.json').write_text(json.dumps(sorted(set(paths)),indent=2),encoding='utf-8')
print('C1_ISOLATED_PREPARED',len(set(paths)))
