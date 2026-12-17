using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace ShadowVale.Map01
{
    /// <summary>
    /// Map 2's food and water: each day and each night one lot of supplies waits on the bench by the straw cart
    /// (Map01Loot container <see cref="PhaseSupplyContainer"/>, the web's lt_m2_phase_supply), taken with [E] and
    /// never saved up (Map02ChapterState.supplyPhase); wild greens grow along the river banks (the bushes of Map 1,
    /// Map01ForageSiteData) and grow back after picking; supper with Lành's family on Night 1 (N1_01) fills both bars.
    /// The river runs in from the sea, so an empty flask comes up with salt water anywhere along it.
    /// </summary>
    public sealed partial class Map02Mission
    {
        public const string PhaseSupplyContainer="m2_phase_supply";
        /// <summary>The task whose supper fills hunger and thirst.</summary>
        public const string SupperTask="N1_01";
        const float SupplyReach=2.4f,ForageReach=1.8f,BushSpacing=18f,GrassMargin=.6f;
        static readonly float[] BushFromBank={3.2f,2.5f,4.5f,6f};
        const int MinClearBushes=3;
        const int MaxBushes=6;
        const float PickedHeight=.4f;

        sealed class RiverBush{public Transform site,bush;public int greens;public float regrowAt;}
        readonly List<RiverBush> riverBushes=new List<RiverBush>();
        GameObject supplyPile;
        bool bushesPlanted,supperHooked;
        float bushRegrowSeconds=240;

        /// <summary>True while this day's or night's supplies wait on the bench.</summary>
        public bool SupplyWaiting=>Chapter!=null&&Chapter.Workbench!=null&&!Chapter.State.finished&&Chapter.State.supplyPhase<Chapter.State.phase;
        // The supplies lie on the bench: wherever [E] would open the bench, it hands them over first (the bench opens on
        // the next press). Measured across the ground, not up to the bench top.
        bool NearSupply=>SupplyWaiting&&!CharacterGearLocked&&Player!=null&&
            (Vector3.ProjectOnPlane(Player.position-Chapter.SupplySpot,Vector3.up).magnitude<SupplyReach||Bag!=null&&Bag.NearWorkbench());
        /// <summary>How many wild-greens bushes grow along Map 2's river (the tests read this).</summary>
        public int RiverBushCount=>riverBushes.Count;
        /// <summary>Where the bushes stand.</summary>
        public IEnumerable<Vector3> RiverBushPositions=>riverBushes.Select(b=>b.site.position);

        /// <summary>What [E] does here before the bench: take the supplies, pick greens.</summary>
        string SurvivalPrompt=>NearSupply?"Nhận vật tư "+(Chapter.State.phase%2==0?"ban ngày":"ban đêm"):NearestBush()!=null?"Hái rau dại":null;
        /// <summary>After the bench: fill an empty flask at the river.</summary>
        string FlaskPrompt=>Bag!=null&&Bag.CanFillFlask?"Múc nước sông vào bi đông rỗng":null;

        void TickSurvivalPlaces()
        {
            if(!supperHooked&&Chapter!=null){Chapter.TaskCompleted+=OnSurvivalTask;supperHooked=true;}
            if(!bushesPlanted)PlantRiverBushes();
            if(Chapter?.Workbench!=null)
            {
                if(supplyPile==null)supplyPile=BuildSupplyPile(Chapter.SupplySpot,Chapter.Workbench.rotation);
                if(supplyPile.activeSelf!=SupplyWaiting)supplyPile.SetActive(SupplyWaiting);
            }
            foreach(var b in riverBushes)
            {
                float height=1;
                if(b.regrowAt>0)
                {
                    if(Time.time>=b.regrowAt)b.regrowAt=0;
                    else height=Mathf.Lerp(1,PickedHeight,Mathf.Clamp01((b.regrowAt-Time.time)/bushRegrowSeconds));
                }
                var size=new Vector3(Mathf.Lerp(.8f,1,height),height,Mathf.Lerp(.8f,1,height));
                if(b.bush.localScale!=size)b.bush.localScale=size;
            }
        }

        void OnSurvivalTask(string id){if(id==SupperTask){Vitals?.Model.Refill();Say("Bữa cơm với gia đình chị Lành: no bụng, đỡ khát.");}}

        /// <summary>[E] at the bench while supplies wait: this phase's lot goes into the bag.</summary>
        public bool TryTakeSupplies()
        {
            if(!NearSupply)return false;
            var loot=Map01Loot.Load();
            var table=loot.ContainerTable(PhaseSupplyContainer);
            int phase=Chapter.State.phase;
            Chapter.State.supplyPhase=phase;
            var drops=Map01LootRoller.Roll(loot,table,7919*(phase+1)+Chapter.State.nightPatrolSeed);
            foreach(var drop in drops)Bag.Receive(drop.item,drop.count);
            if(!CharacterGearLocked)Map01NamActions.For(CharacterHudSession.For(gameObject))?.Play(Map01NamActions.PickUp,288f/30f/2.4f,true);
            Say(drops.Count==0?"Hôm nay không có vật tư.":"Nhận vật tư: "+string.Join(", ",drops.Select(d=>d.count+" "+ForestInventory.InlineName(d.item)))+".");
            if(supplyPile!=null)supplyPile.SetActive(false);
            return true;
        }

        /// <summary>[E] beside a bush with greens on it: two bundles (three from a sprawling one); it grows back.</summary>
        public bool TryPickGreens()
        {
            var b=NearestBush();if(b==null||CharacterGearLocked)return false;
            Bag.Receive("wild_greens",b.greens);
            b.regrowAt=Time.time+bushRegrowSeconds;
            Map01NamActions.For(CharacterHudSession.For(gameObject))?.Play(Map01NamActions.PickUp,288f/30f/2.4f,true,putGunAway:true);   // gun away, both hands for the greens
            return true;
        }

        RiverBush NearestBush()
        {
            if(Player==null)return null;RiverBush found=null;float best=ForageReach;
            foreach(var b in riverBushes){if(b.regrowAt>0)continue;float d=Vector3.Distance(Player.position,b.site.position);if(d<best){best=d;found=b;}}
            return found;
        }

        /// <summary>
        /// Up to <see cref="MaxBushes"/> bushes a few metres up the banks of the scene's rivers: on walkable ground, out
        /// of the water, <see cref="BushSpacing"/> apart, clear of the store and, where the banks allow, out of the tall canal
        /// grass that would hide them. Worked out from the river itself, so
        /// they follow the river if it is re-laid.
        /// </summary>
        void PlantRiverBushes()
        {
            if(Player==null||Chapter==null)return;
            bushesPlanted=true;
            var data=Resources.Load<Map01ForageSiteData>(Map01ForageSiteData.ResourcePath);
            if(data==null)return;
            bushRegrowSeconds=Mathf.Max(1,data.regrowSeconds);
            var rivers=FindObjectsByType<RiverWater>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).OrderBy(r=>r.name).ToArray();
            var store=Chapter.Sites.TryGetValue("store",out var s)?s.position:Player.position;
            var root=new GameObject("Map 2 wild greens along the river").transform;root.SetParent(transform);
            var spots=new List<Vector3>();
            // The banks are patched with tall canal grass (combined meshes a few metres across) that swallows a bush:
            // first pass keeps clear of it, a second takes grassy ground only if too few clear spots were found.
            var grass=FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)
                .Where(r=>r.name.IndexOf("grass",System.StringComparison.OrdinalIgnoreCase)>=0).Select(r=>r.bounds).ToArray();
            bool InGrass(Vector3 at)=>grass.Any(b=>at.x>b.min.x-GrassMargin&&at.x<b.max.x+GrassMargin&&at.z>b.min.z-GrassMargin&&at.z<b.max.z+GrassMargin);
            for(int pass=0;pass<2&&spots.Count<(pass==0?MaxBushes:MinClearBushes);pass++)
            foreach(var river in rivers)
            {
                int count=Mathf.Min(river.leftBank.Length,river.rightBank.Length);
                for(int i=1;i<count-1&&spots.Count<MaxBushes;i++)
                for(int side=0;side<2&&spots.Count<MaxBushes;side++)
                {
                    var bank=side==0?river.leftBank[i]:river.rightBank[i];var across=side==0?river.rightBank[i]:river.leftBank[i];
                    var outward=Vector3.ProjectOnPlane(bank-across,Vector3.up).normalized;if(outward==Vector3.zero)continue;
                    foreach(float from in BushFromBank)
                    {
                        if(!NavMesh.SamplePosition(bank+outward*from,out var hit,1.2f,NavMesh.AllAreas))continue;
                        var at=hit.position;
                        if(rivers.Any(r=>r.TrySample(at,0,out _)))continue;                   // not in the water
                        if(spots.Any(p=>Vector3.Distance(p,at)<BushSpacing))continue;
                        if(Vector3.Distance(at,store)<10)continue;                            // the store and its bench stay clear
                        if(pass==0&&InGrass(at))continue;                                     // seen, not hidden in the reeds
                        spots.Add(at);break;
                    }
                }
            }
            for(int k=0;k<spots.Count;k++)
            {
                var site=new GameObject($"Wild greens {k:00}").transform;site.SetParent(root);
                site.SetPositionAndRotation(spots[k],Quaternion.Euler(0,(k*137)%360,0));
                int style=k%3;Transform bush;
                var model=data.bushes.Length>0?data.bushes[style%data.bushes.Length]:null;
                if(model!=null){bush=Instantiate(model,site,false).transform;foreach(var c in bush.GetComponentsInChildren<Collider>())Destroy(c);}
                else{bush=GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;Destroy(bush.GetComponent<Collider>());bush.SetParent(site,false);bush.localScale=new Vector3(.5f,.25f,.5f);}
                bush.name="Bush";bush.localPosition=Vector3.down*.02f;
                riverBushes.Add(new RiverBush{site=site,bush=bush,greens=style==1?3:2});
            }
        }

        /// <summary>A dry ration and a flask of fresh water on the bench's end: the supplies waiting.</summary>
        GameObject BuildSupplyPile(Vector3 at,Quaternion turn)
        {
            var pile=new GameObject("Map 2 supplies on the bench");pile.transform.SetParent(transform);pile.transform.SetPositionAndRotation(at,turn);
            var catalog=Map01ItemCatalog.Load();
            void Put(string id,Vector3 local,float yaw)
            {
                var model=catalog!=null?catalog.Model(id):null;
                Transform t;
                if(model!=null){t=Instantiate(model,pile.transform,false).transform;foreach(var c in t.GetComponentsInChildren<Collider>())Destroy(c);}
                else{t=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;Destroy(t.GetComponent<Collider>());t.SetParent(pile.transform,false);t.localScale=new Vector3(.15f,.08f,.1f);}
                t.localPosition=local;t.localRotation=Quaternion.Euler(0,yaw,0);
            }
            Put("ration_dry",new Vector3(-.12f,0,0),12);
            Put("ration_dry",new Vector3(-.1f,.05f,.02f),-8);
            Put("water_flask_fresh",new Vector3(.16f,0,.05f),30);
            return pile;
        }
    }
}
