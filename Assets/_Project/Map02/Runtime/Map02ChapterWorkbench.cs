using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace ShadowVale.Map01
{
    /// <summary>
    /// The crafting bench beside the straw cart, where until now only an invisible one stood: Map 1's bench
    /// (Map02ChapterLayout.workbenchArt), set down on open, walkable ground next to the cart, its long side to the
    /// cart. The bench's [E] point (Map02Mission.CharacterWorkpoints) moves onto it, and each day's or night's
    /// supplies wait on its free end (<see cref="SupplySpot"/>, Map02Mission.Supply).
    /// </summary>
    public sealed partial class Map02ChapterDirector
    {
        /// <summary>The bench by the straw cart; null until the cart is set out.</summary>
        public Transform Workbench {get;private set;}
        /// <summary>The top of the bench's free end, where the supplies are laid.</summary>
        public Vector3 SupplySpot {get;private set;}
        /// <summary>Half the bench's solid block (CraftingWorkbenchEntrance's blocker: 2.8 × 0.94 × 1.08 m).</summary>
        public static readonly Vector3 BenchHalf=new Vector3(1.4f,.47f,.54f);
        /// <summary>Sides of the cart tried in turn, away from the store first (the store's crates are on its west).</summary>
        static readonly Vector3[] BenchSides={Vector3.right,Vector3.forward,Vector3.back,Vector3.left};

        void PlaceWorkbench()
        {
            if(Workbench!=null||StrawCart==null)return;
            var cart=CartBounds();
            Vector3 at=default;Quaternion turn=Quaternion.identity;bool found=false;
            var store=sites.TryGetValue("store",out var s)?s.position:StrawCart.transform.position;
            var note=new System.Text.StringBuilder();
            foreach(var side in BenchSides)
            {
                foreach(float gap in new[]{.7f,1.3f,2f})
                {
                    float reach=Mathf.Abs(side.x)*cart.extents.x+Mathf.Abs(side.z)*cart.extents.z+BenchHalf.z+gap;
                    var spot=new Vector3(cart.center.x,StrawCart.transform.position.y,cart.center.z)+side*reach;
                    var facing=Quaternion.LookRotation(-side,Vector3.up);
                    note.Append($"{side}+{gap}: ");
                    // The store's receiving bay and the crates stacked beside it (Map02ChapterDayOne.Props) stay clear.
                    if(InStoreYard(spot,facing,store)){note.Append("store yard; ");continue;}
                    if(!NavMesh.SamplePosition(spot,out var ground,.6f,NavMesh.AllAreas)){note.Append("no ground; ");continue;}
                    spot=ground.position;
                    // Its long side to the cart; nothing solid in its box above ankle height (walls, fences, the cart).
                    // Only what stays put counts: people, the player and anything with a body move on, and the bench's
                    // place must not depend on who happened to stand there when the chapter began.
                    var blocker=Physics.OverlapBox(spot+Vector3.up*(BenchHalf.y+.35f),BenchHalf+new Vector3(.15f,0,.15f),facing,~0,QueryTriggerInteraction.Ignore)
                        .FirstOrDefault(c=>c.attachedRigidbody==null&&c.GetComponentInParent<CharacterController>()==null&&c.GetComponentInParent<NavMeshAgent>()==null&&c.GetComponentInParent<Animator>()==null);
                    if(blocker!=null){note.Append("blocked by "+blocker.name+"; ");continue;}
                    at=spot;turn=facing;found=true;note.Append("chosen");break;
                }
                if(found)break;
            }
            PlacementNote=note.ToString();
            if(!found){turn=Quaternion.LookRotation(Vector3.left);at=new Vector3(cart.max.x+BenchHalf.z+.7f,StrawCart.transform.position.y,cart.center.z);}

            GameObject bench;
            if(Layout?.workbenchArt!=null)bench=Instantiate(Layout.workbenchArt,at,turn,root.transform);
            else
            {
                bench=GameObject.CreatePrimitive(PrimitiveType.Cube);bench.transform.SetParent(root.transform);
                bench.transform.SetPositionAndRotation(at+Vector3.up*BenchHalf.y,turn);bench.transform.localScale=BenchHalf*2;
            }
            bench.name="Workbench by the straw cart";
            Workbench=bench.transform;
            Physics.SyncTransforms();
            // The supplies sit on the end of the top away from the store, on whatever the bench's colliders say is its top.
            var end=at+turn*new Vector3(BenchHalf.x-.45f,0,0);
            SupplySpot=end+Vector3.up*(BenchHalf.y*2);
            var ray=new Ray(end+Vector3.up*3,Vector3.down);float best=float.PositiveInfinity;
            foreach(var c in bench.GetComponentsInChildren<Collider>())if(c.Raycast(ray,out var hit,4)&&hit.distance<best){best=hit.distance;SupplySpot=hit.point;}
            foreach(var point in Mission.CharacterWorkpoints)
                if(point!=null&&point.kind==ForestPointKind.Workbench)point.transform.SetPositionAndRotation(at,turn);
        }

        /// <summary>How the bench's place was chosen, side by side (the tests print it).</summary>
        public string PlacementNote {get;private set;}

        /// <summary>True when any corner of the bench at <paramref name="at"/> falls in the store's yard: its receiving
        /// bay and the row of crates west of it, a margin around both.</summary>
        static bool InStoreYard(Vector3 at,Quaternion turn,Vector3 store)
        {
            foreach(var corner in new[]{new Vector3(1,0,1),new Vector3(-1,0,1),new Vector3(1,0,-1),new Vector3(-1,0,-1),Vector3.zero})
            {
                var p=at+turn*Vector3.Scale(corner,BenchHalf)-store;
                if(p.x>-1.6f&&p.x<.9f&&p.z>-1f&&p.z<4.2f)return true;   // the bay's west half and the crate row
            }
            return false;
        }

        Bounds CartBounds()
        {
            var b=new Bounds(StrawCart.transform.position,Vector3.one);bool any=false;
            foreach(var r in StrawCart.GetComponentsInChildren<Renderer>()){if(!any){b=r.bounds;any=true;}else b.Encapsulate(r.bounds);}
            return b;
        }
    }
}
