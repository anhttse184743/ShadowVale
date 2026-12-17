using System;
using System.Collections.Generic;
using System.Linq;
using ShadowVale.AI.Coordination;
using ShadowVale.AI.Perception;
using ShadowVale.AI.Tactical;
using ShadowVale.Gameplay.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShadowVale.Map01
{
    /// <summary>
    /// Nam as a character in Map 2: the bag shared with Map 1, weapons and the spare rifle when a gun breaks,
    /// items on the ground, interactions, noise, the character panel, and their save and restore.
    /// </summary>
    public sealed partial class Map02Mission
    {
        public Map01Inventory Bag {get;private set;}
        public Map01Hud CharacterHud {get;private set;}
        public ForestSettings CharacterSettings {get;private set;}
        public ForestBundle CharacterContent {get;private set;}
        public Camera GameCamera=>cameraRig!=null?cameraRig.GetComponent<Camera>():Camera.main;
        public float Stamina=>Vitals!=null?Vitals.Model.Stamina:CharacterSettings?.stamina??0;
        /// <summary>Breath, hunger and thirst (PlayerVitals), shared with Map 1 and carried over from it.</summary>
        public PlayerVitals Vitals {get;private set;}
        public bool CharacterGearLocked=>!string.IsNullOrEmpty(Chapter?.State.carry)||Chapter?.CompanionLocksGear==true||Chapter?.DayActivityActive==true||Chapter?.MovementLocked==true;
        bool CharacterAttacksAllowed=>Chapter?.NightPatrolScriptedApproach!=true;
        public bool CharacterCanHeal=>!CharacterGearLocked||Chapter?.ScoutEscortActive==true;
        public bool CharacterCanSprint=>Chapter?.MovementLocked!=true&&Stamina>2;   // wounded he still runs, a little slower (WoundedPace)
        // The player's panel still blocks controls, but field crafting must leave enemies active.
        public bool CharacterWorldBlocked=>!Ready||Paused||Cinematic||Chapter?.LocksInput==true||World.story.failed
            ||(Panel!=0&&!(Panel==1&&CharacterHud?.FieldCraftingOpen==true));
        public string HudMessage=>message;
        public bool HudMessageVisible=>Time.unscaledTime<messageUntil;
        public readonly List<ForestPoint> CharacterWorkpoints=new List<ForestPoint>();
        bool syncingBag;readonly Dictionary<string,int> bagOverflow=new Dictionary<string,int>();
        readonly List<Map02GroundItem> groundItems=new List<Map02GroundItem>();
        public IReadOnlyList<Map02GroundItem> GroundItems=>groundItems;
        public MapExploration Exploration {get;private set;}
        public Material CharacterTrail {get;private set;}
        [Serializable] public sealed class GroundSnapshot {public string id;public int count;public float condition;public Vector3 position;}
        public bool IsExplored(Vector3 at)=>Exploration!=null&&Exploration.IsExplored(at);

        void InitializeCharacter()
        {
            var data=Resources.Load<CharacterHudData>("Hud/CharacterHudData");
            if(data==null||data.balance==null||data.content==null)throw new InvalidOperationException("Missing shared character HUD data.");
            CharacterSettings=PublishedContent.ApplySurvival(JsonUtility.FromJson<ForestSettings>(data.balance.text));
            CharacterContent=PublishedContent.Apply(JsonUtility.FromJson<ForestBundle>(data.content.text));
            // Night 3's waves are squads like Map 1's: Map 2's baked tactical graph (Resources/TacticalGraphs/Map 2) and the
            // squad coordinator, which plans each wave with the session's solver.
            TacticalGraphHost.Attach(gameObject,~0,null);
            // Day 2's bridge ambush comes one soldier at a time (Tài's pacing, kept): a squad of one is planned too.
            SquadCoordinator.Attach(gameObject,CoordinationSettings.ForScene(gameObject.scene.name)).Settings.MinGroupAgents=1;
            Vitals=PlayerVitals.Attach(gameObject,CharacterSettings,true);
            // From Map 1 he arrives as he left it: out of breath, hungry or thirsty as he was on the boat.
            if(arrival?.CharacterBag!=null)Vitals.Model.Restore(VitalsState.Upgrade(arrival.CharacterVitals,arrival.CharacterStamina));
            Vitals.Controllable=()=>Ready&&!InputBlocked&&Player!=null;
            Vitals.NearWater=()=>Player!=null&&SurvivalWater.Near(Player.position);
            Exploration=new MapExploration(Rect.MinMaxRect(-Map02Navigation.HalfSize,-Map02Navigation.HalfSize,Map02Navigation.HalfSize,Map02Navigation.HalfSize));
            Bag=gameObject.AddComponent<Map01Inventory>();
            var skills=player.GetComponent<ShadowVale.Gameplay.Skills.PlayerSkills>();if(skills==null)player.gameObject.AddComponent<ShadowVale.Gameplay.Skills.PlayerSkills>();
            InitializeSkills();
            CharacterTrail=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            Map01Pistol.Install(CharacterHudSession.For(gameObject));Map01Mosin.Install(CharacterHudSession.For(gameObject));
            gameObject.AddComponent<Map01StoneThrow>();
            SyncBagFromTotals(true,arrival?.CharacterBag);
            Bag.Changed+=WriteBagTotals;
            Bag.GunBroke+=OnCharacterGunBroke;
            Bag.RestoreFieldToolkit(arrival?.CharacterBag?.fieldKitVersion ?? 0);
            CharacterHud=gameObject.AddComponent<Map01Hud>();
            InitializeCharacterEffects();
            Map01NamActions.For(CharacterHudSession.For(gameObject));
            NamMotionRefresh.Install(CharacterHudSession.For(gameObject));   // the K-54, knife, throwing and jumping takes, as in Map 1
            if(NamProneMotion.Install(CharacterHudSession.For(gameObject))!=null)
            {
                // Lying prone (Z) belongs to Day 2 / Night 2's stealth; Day 1 and Day 3 / Night 3 are staged without it.
                var proneAllowed=player.ProneAllowed;player.ProneAllowed=()=>(Chapter==null||Chapter.State.phase==2||Chapter.State.phase==3)&&proneAllowed();
            }
            combat.SlotPressed=slot=>{if(CharacterGearLocked){Say("Hoàn tất việc đang mang trước khi đổi trang bị.");return true;}return Bag.OnSlotKey(slot);};
            combat.ReserveRounds=()=>Bag.Count(Bag.HeldAmmoId);
            combat.DrawRounds=requested=>{int n=Mathf.Min(requested,Bag.Count(Bag.HeldAmmoId));Bag.Spend(Bag.HeldAmmoId,n);return n;};
            combat.GunUsable=()=>!Bag.HeldGunBroken();
            combat.AttackAllowed=()=>CharacterAttacksAllowed;
            combat.InputAllowed=()=>!InputBlocked&&!Bag.SuppressFire&&!Bag.ThrowableEquipped;
            combat.Attacked+=CharacterAttack;
            player.SprintAllowed=()=>CharacterCanSprint;
            var bench=new GameObject("Map 2 shared workbench access");bench.transform.SetParent(transform);
            // By the straw cart (Map02ChapterWorkbench), or where the cart will stand if it is not set out yet.
            bench.transform.position=Chapter.Workbench!=null?Chapter.Workbench.position:Chapter.Sites["store"].position;
            var point=bench.AddComponent<ForestPoint>();point.kind=ForestPointKind.Workbench;point.label="Bàn chế tạo / sửa súng";CharacterWorkpoints.Add(point);
        }
        void CharacterAttack(WeaponKind kind,Vector3 at)
        {
            var held=Bag.HeldGun();if(held!=null)Bag.Wear(held.Value,Bag.WearPerShot(Bag.IdOf(Map01Inventory.Gun.InSlot(held.Value))));
        }
        string brokenGun;
        // Swapped on the next frame, not inside the shot that wore the gun out.
        void OnCharacterGunBroke(Map01Inventory.Gun gun,string id){if(gun.Slot==Map01Inventory.Slot.Primary)brokenGun=id;}
        /// <summary>The long gun in hand wore out: a working one from the bag takes its place, the worn one goes into the bag.</summary>
        void SwapToSpareGun()
        {
            var id=brokenGun;brokenGun=null;
            for(int i=0;i<Map01Inventory.BagSize;i++)
            {
                var cell=Bag.Cell(i);
                if(cell==null||Map01Inventory.SlotOf(cell.id)!=Map01Inventory.Slot.Primary||Bag.IsBroken(Map01Inventory.Gun.InCell(i)))continue;
                if(!Bag.EquipFromCell(i))return;
                Bag.Draw(Map01Inventory.Slot.Primary);Say("Súng hỏng — đã đổi sang khẩu dự phòng. Khẩu hỏng để trong túi (Tab).");return;
            }
            Say(ForestInventory.Name(id)+" vừa hỏng hẳn — kẹt cò. Sửa bằng bộ sửa chữa (Tab) hoặc dùng súng ngắn / dao.");
        }
        /// <summary>Night 3's gear: a second long gun in the bag, for when the first wears out in the fighting. True if given.</summary>
        public bool IssueSpareRifle()
        {
            int have=Inventory.TryGetValue(RifleItemId,out int n)?n:0;if(have>=2)return false;
            Inventory[RifleItemId]=2;SyncBagFromTotals();return true;
        }
        public void SyncBagFromTotals(bool initial=false,Map01Inventory.Layout layout=null)
        {
            if(Bag==null||syncingBag)return;
            var totals=Bag.Items;
            if(!initial&&Inventory.All(p=>p.Value==((totals.TryGetValue(p.Key,out int n)?n:0)+(bagOverflow.TryGetValue(p.Key,out int extra)?extra:0)))&&totals.All(p=>Inventory.TryGetValue(p.Key,out int n)&&n>=p.Value))return;
            syncingBag=true;
            try
            {
                var previous=layout??Bag.CaptureLayout();
                var items=Inventory.Where(p=>!ForestInventory.IsRetired(p.Key))
                    .Select(p=>new ForestIngredient{item_id=p.Key,count=p.Value}).ToList();
                // Legacy Map 2 snapshots did not list carried weapons. Preserve the actual rifle ID.
                if(!items.Any(i=>Map01Inventory.SlotOf(i.item_id)==Map01Inventory.Slot.Primary))items.Add(new ForestIngredient{item_id=RifleItemId,count=initial&&layout==null?1:0});
                Bag.RestoreFromSave(items.ToArray(),Stones,null,0);
                if(!initial||layout!=null)Bag.RestoreLayout(previous);
                bagOverflow.Clear();foreach(var item in items){int extra=item.count-Bag.Count(item.item_id);if(extra>0)bagOverflow[item.item_id]=extra;}
            }
            finally{syncingBag=false;}
            WriteBagTotals();
        }
        void WriteBagTotals()
        {
            if(syncingBag||Bag==null)return;
            Inventory.Clear();foreach(var item in Bag.Items)Inventory[item.Key]=item.Value;
            foreach(var extra in bagOverflow)Inventory[extra.Key]=(Inventory.TryGetValue(extra.Key,out int n)?n:0)+extra.Value;
            Stones=Bag.Stones;
        }
        Item[] CaptureCharacterItems()
        {
            if(Bag==null)return Inventory.Select(p=>new Item{id=p.Key,count=p.Value}).ToArray();
            var items=Bag.CaptureItems().ToDictionary(i=>i.item_id,i=>i.count);
            foreach(var extra in bagOverflow)items[extra.Key]=(items.TryGetValue(extra.Key,out int n)?n:0)+extra.Value;
            return items.OrderBy(i=>i.Key).Select(i=>new Item{id=i.Key,count=i.Value}).ToArray();
        }
        void TickCharacter()
        {
            SyncBagFromTotals();
            if(brokenGun!=null)SwapToSpareGun();
            if(Exploration.Reveal(Player.position,14))RefreshExplorationTexture();
            TickSurvivalPlaces();
            if(InputBlocked)return;
            // Breath, hunger and thirst tick in PlayerVitals (shared with Map 1).
            var kb=Keyboard.current;if(kb==null)return;
            if(Bag.ThrowableEquipped&&!CharacterGearLocked)
            {if(kb.digit1Key.wasPressedThisFrame)Bag.OnSlotKey(0);else if(kb.digit2Key.wasPressedThisFrame)Bag.OnSlotKey(1);else if(kb.digit3Key.wasPressedThisFrame)Bag.OnSlotKey(2);else if(kb.digit4Key.wasPressedThisFrame)Bag.OnSlotKey(3);}
            if(Mouse.current==null||!Mouse.current.leftButton.isPressed)Bag.SuppressFire=false;
            if(kb.hKey.wasPressedThisFrame&&CharacterCanHeal)Bag.UseItem("medkit_small");
            if(kb.backquoteKey.wasPressedThisFrame)CharacterHud.ToggleObjective();
            var throwing=GetComponent<Map01StoneThrow>();
            if(Bag.ThrowableEquipped&&!CharacterGearLocked&&!Bag.SuppressFire&&Mouse.current!=null){if(Mouse.current.rightButton.wasPressedThisFrame)throwing.Cancel();else if(Mouse.current.leftButton.wasPressedThisFrame)throwing.BeginAim();else if(Mouse.current.leftButton.wasReleasedThisFrame)throwing.Release();}
        }
        Map02GroundItem NearestGroundItem()=>groundItems.Where(g=>g!=null&&Vector3.Distance(Player.position,g.transform.position)<3).OrderBy(g=>(g.transform.position-Player.position).sqrMagnitude).FirstOrDefault();
        void TryCharacterInteraction()
        {
            var item=NearestGroundItem();
            if(item!=null)
            {
                // He stoops for it as in Map 1 (Map01PlayerInteraction.Rummage); walking off cuts it short.
                if(PickupCharacterItem(item)&&!CharacterGearLocked)Map01NamActions.For(CharacterHudSession.For(gameObject))?.Play(Map01NamActions.PickUp,288f/30f/2.4f,true);
                return;
            }
            if(TryTakeSupplies()||TryPickGreens())return;
            if(!CharacterGearLocked&&Bag.NearWorkbench()){SetCharacterPanel(4);return;}
            Bag.TryFillFlask(true);   // the river runs in from the sea: an empty flask comes up with salt water
        }
        void RestoreCharacter(Snapshot data)
        {
            if(Bag==null)return;
            Vitals.Model.Restore(data.hasCharacterState?VitalsState.Upgrade(data.vitals,data.stamina):new VitalsState());
            var layout=data.bagLayout;
            // rifleItemId remains authoritative for old saves and existing weapon-switch callers.
            if(layout!=null&&(layout.primary=="rifle_standard"||layout.primary==Map01M16.Id)&&layout.primary!=RifleItemId)
            {var old=layout.primary;if(Inventory.TryGetValue(old,out int count)&&count>0)Inventory[old]=count-1;Inventory[RifleItemId]=(Inventory.TryGetValue(RifleItemId,out int n)?n:0)+1;layout=JsonUtility.FromJson<Map01Inventory.Layout>(JsonUtility.ToJson(layout));layout.primary=RifleItemId;}
            SyncBagFromTotals(true,layout);
            if(!string.IsNullOrEmpty(data.crafting)){var savedLayout=Bag.CaptureLayout();Bag.RestoreFromSave(Bag.CaptureItems(),Stones,data.crafting,data.craftRemaining);Bag.RestoreLayout(savedLayout);}
            Exploration.Restore(data.exploration);Exploration.Reveal(Player.position,14);RefreshExplorationTexture();
            foreach(var item in groundItems)if(item!=null)Destroy(item.gameObject);groundItems.Clear();
            foreach (var saved in data.ground ?? Array.Empty<GroundSnapshot>())
            {
                if (ForestInventory.IsRetired(saved.id)) continue;
                DropCharacterItem(saved.id, saved.count, saved.condition);
                groundItems[groundItems.Count - 1].transform.position = saved.position;
            }
            Bag.RestoreFieldToolkit(data.bagLayout?.fieldKitVersion ?? 0);
            player.SprintAllowed=()=>CharacterCanSprint;
            GetComponent<Map01StoneThrow>()?.Cancel();
        }
        public int CharacterNoise(Vector3 point,float radius,NoiseKind kind)
        {
            int count=0;foreach(var enemy in Chapter.Enemies)if(enemy!=null&&!enemy.Dead&&enemy.gameObject.activeInHierarchy&&Vector3.Distance(enemy.transform.position,point)<radius){enemy.Hear(point,kind!=NoiseKind.Stone);count++;}
            // Telemetry (noise_emitted) and the AI debug views; Map 2's guards hear through Hear above, not the bus
            ShadowVale.Core.Events.EventBus.Publish(new NoiseEvent(point,radius,kind,count));return count;
        }
        public (int killed,int wounded) CharacterExplosion(Vector3 point)
        {
            int killed=0,wounded=0;foreach(var enemy in Chapter.Enemies.Where(e=>e!=null&&!e.Dead&&e.gameObject.activeInHierarchy))
            {float d=Vector3.Distance(enemy.transform.position,point);if(d>Map01StoneThrow.WoundRadius)continue;enemy.HitPoints.TakeDamage(enemy.HitPoints.Max*(d<=Map01StoneThrow.KillRadius?4:.6f),point,Player.gameObject);if(d<=Map01StoneThrow.KillRadius)killed++;else wounded++;}return(killed,wounded);
        }
        public void SetCharacterPanel(int panel)
        {
            Panel=panel;player.RestoreMotion(false);Bag.SuppressFire=true;
            UpdatePointerMode();
        }
        public void DropCharacterItem(string id,int count,float condition)
        {
            var go=new GameObject("Dropped "+id);go.transform.position=Player.position+Player.forward+Vector3.up*.2f;
            var item=go.AddComponent<Map02GroundItem>();item.id=id;item.count=count;item.condition=condition;
            var visual=GameObject.CreatePrimitive(PrimitiveType.Cube);visual.transform.SetParent(go.transform,false);visual.transform.localScale=Vector3.one*.2f;
            Destroy(visual.GetComponent<Collider>());groundItems.Add(item);
        }
        public bool PickupCharacterItem(Map02GroundItem item)
        {
            if(item==null||!groundItems.Contains(item)||Vector3.Distance(Player.position,item.transform.position)>3)return false;
            groundItems.Remove(item);Bag.Receive(item.id,item.count,item.condition);Destroy(item.gameObject);return true;
        }
        void DestroyCharacter()
        {
            if(combat!=null)combat.Attacked-=CharacterAttack;
            RemoveTelemetry();
            foreach(var item in groundItems)if(item!=null)Destroy(item.gameObject);
            foreach(var texture in new[]{explorationFog,characterMapRim,characterMapDisk,characterAlly,characterEnemy})if(texture!=null)Destroy(texture);
            if(CharacterTrail!=null)Destroy(CharacterTrail);
        }
    }
    public sealed class Map02GroundItem:MonoBehaviour {public string id;public int count;public float condition;}
}
