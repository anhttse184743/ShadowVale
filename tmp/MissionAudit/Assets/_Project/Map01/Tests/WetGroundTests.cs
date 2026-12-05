using System.Collections;
using NUnit.Framework;
using ShadowVale.Gameplay.Audio;
using ShadowVale.Gameplay.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShadowVale.Map01.Tests
{
    public sealed class WetGroundTests : ForestSceneTestBase
    {
        [Test]
        public void ForestWoodTouchesMudAndAddsNoMovementObstacles()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            var water = new SerializedObject(Object.FindFirstObjectByType<Map01ShallowWater>());
            var ground = (MeshCollider)water.FindProperty("ground").objectReferenceValue;
            var floor = GameObject.Find("Mangrove forest floor");
            Assert.IsEmpty(floor.GetComponentsInChildren<Collider>());
            var tiles = floor.GetComponentsInChildren<MeshFilter>();
            Assert.IsNotEmpty(tiles);
            Physics.SyncTransforms();
            foreach (var tile in tiles)
            {
                var material = tile.GetComponent<Renderer>().sharedMaterial;
                Assert.IsNotNull(material.GetTexture("_BumpMap"));
                Assert.IsTrue(material.IsKeywordEnabled("_NORMALMAP"));
                var mesh = tile.sharedMesh;
                Assert.Greater(mesh.vertexCount, 0);
                Assert.AreEqual(mesh.vertexCount, mesh.tangents.Length);
                float low = float.MaxValue, high = float.MinValue;
                foreach (var vertex in mesh.vertices)
                {
                    var p = tile.transform.TransformPoint(vertex);
                    if (!ground.Raycast(new Ray(p+Vector3.up,Vector3.down),out var hit,2))
                        Assert.Fail("Missing ground under " + p);
                    low = Mathf.Min(low,p.y-hit.point.y);
                    high = Mathf.Max(high,p.y-hit.point.y);
                }
                Assert.That(low,Is.InRange(-.35f,0f));
                Assert.That(high,Is.InRange(.08f,.62f));
            }
        }

        [Test]
        public void ShelterRoofMeetsTheMudOutsideTheStairwell()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            var data = new SerializedObject(Object.FindFirstObjectByType<Map01ShallowWater>());
            var ground = (MeshCollider)data.FindProperty("ground").objectReferenceValue;
            var roof = GameObject.Find("Ground roof surface").GetComponent<Renderer>();
            Assert.AreSame(ground.GetComponent<Renderer>().sharedMaterial,roof.sharedMaterial);
            Physics.SyncTransforms();
            var box = roof.transform.parent.Find("Earth covered roof").GetComponent<Collider>();
            Assert.AreEqual(box.bounds.max.y,roof.bounds.max.y,.001f);
            foreach (var axis in new[] { Vector3.left,Vector3.right,Vector3.forward,Vector3.back })
            for (int i = -31; i <= 31; i++)
            {
                var offset = Vector3.Scale(roof.bounds.extents,
                    axis + Vector3.Cross(axis,Vector3.up) * (i/32f));
                if (axis == Vector3.back && Mathf.Abs(offset.x)<3) continue;
                var p = roof.bounds.center + offset + axis*.01f + Vector3.up;
                Assert.IsTrue(ground.Raycast(new Ray(p,Vector3.down),out var hit,2),p.ToString());
                Assert.AreEqual(box.bounds.max.y,hit.point.y,.01f,p.ToString());
            }
        }

        [Test]
        public void CurvedChannelsHaveWetBedsAndVisibleSurfaces()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            var water = Object.FindFirstObjectByType<Map01ShallowWater>();
            var data = new SerializedObject(water);
            var bed = (MeshCollider)data.FindProperty("ground").objectReferenceValue;
            var surface = (RiverWater)data.FindProperty("ripples").objectReferenceValue;
            var probe = surface.gameObject.AddComponent<MeshCollider>();
            try
            {
                probe.sharedMesh = surface.GetComponent<MeshFilter>().sharedMesh;
                Physics.SyncTransforms();
                int count = 0;
                foreach (var b in water.Basins)
                {
                    if (b.bend == 0) continue;
                    count++;
                    for (int i = -4; i <= 4; i++)
                    {
                        float a = i * .1f;
                        var side = new Vector2(-b.direction.y, b.direction.x);
                        var p = b.center + b.direction * (a * b.radius.x)
                            + side * ((b.BendAt(a) + .16f * Mathf.Sin(a*4+b.phase)) * b.radius.y);
                        var ray = new Ray(new Vector3(p.x,b.level+1,p.y),Vector3.down);
                        Assert.IsTrue(bed.Raycast(ray,out var foot,2));
                        Assert.IsTrue(water.TryGetSurface(foot.point,out float y), $"Dry channel at {p}");
                        Assert.IsTrue(probe.Raycast(ray,out var visible,2), $"Missing surface at {p}");
                        Assert.AreEqual(visible.point.y,y,.001f);
                    }
                }
                Assert.GreaterOrEqual(count,18);
            }
            finally { Object.DestroyImmediate(probe); }
        }

        [Test]
        public void WaterPoolsAndRutsHaveCollisionBeds()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            var water = Object.FindFirstObjectByType<Map01ShallowWater>();
            Assert.IsNotNull(water);
            var data = new SerializedObject(water);
            var ground = (MeshCollider)data.FindProperty("ground").objectReferenceValue;
            Assert.AreSame(ground.sharedMesh, ground.GetComponent<MeshFilter>().sharedMesh);
            var basins = data.FindProperty("basins");
            Assert.GreaterOrEqual(basins.arraySize, 20);
            var surface = (RiverWater)data.FindProperty("ripples").objectReferenceValue;
            Assert.Greater(surface.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0), 0u);
            Assert.GreaterOrEqual(GameObject.Find("Termite mounds").GetComponentsInChildren<MeshCollider>().Length, 4);
            Physics.SyncTransforms();
            for (int i = 0; i < basins.arraySize; i++)
            {
                var basin = basins.GetArrayElementAtIndex(i);
                var foot = OnBed(ground, basin);
                Assert.IsTrue(water.TryGetSurface(foot, out float level), $"Basin {i} needs shallow water.");
                Assert.That(level - foot.y, Is.InRange(.025f, .17f));
                Assert.IsFalse(water.TryGetSurface(foot + Vector3.up * .3f, out _), "An airborne foot is dry.");
            }
        }

        [UnityTest]
        public IEnumerator WalkingThroughARutPlaysWaterStepsAndMakesRipples()
        {
            Map01OpeningCutscene.CancelPending();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            yield return new EnterPlayMode();
            yield return WaitForMap01Ready();
            var mission = Object.FindFirstObjectByType<Map01Mission>();
            mission.GetComponent<Map01Story>().Progress.rescueAccepted = true;
            mission.GetComponent<Map01Rescue>().MarkIntroSeen();
            var water = mission.GetComponent<Map01ShallowWater>();
            var data = new SerializedObject(water);
            var ground = (MeshCollider)data.FindProperty("ground").objectReferenceValue;
            var basins = data.FindProperty("basins");
            var rut = FirstRut(basins);
            var body = mission.player.GetComponent<CharacterController>();
            var foot = OnBed(ground, rut);
            body.enabled = false;
            mission.player.position = foot + Vector3.up * .03f;
            body.enabled = true;
            Physics.SyncTransforms();

            var footsteps = mission.player.GetComponent<PlayerFootsteps>();
            Assert.AreEqual(FootSurface.Water, footsteps.SurfaceProbe());
            Assert.IsTrue(footsteps.Bank.Resolve(FootSurface.Water, MoveStance.Walk, true, out _, out _, out _, out _));
            Assert.IsTrue(footsteps.Bank.Resolve(FootSurface.Water, MoveStance.Walk, false, out _, out _, out _, out _));
            Assert.AreEqual(1f, mission.MovementSurfaceMultiplier, .001f, "A shallow rut should not slow normal movement.");
            var ripples = (RiverWater)data.FindProperty("ripples").objectReferenceValue;
            int before = ripples.RippleCount;
            var direction = rut.FindPropertyRelative("direction").vector2Value;
            for (int i = 0; i < 12; i++)
            {
                body.Move(new Vector3(direction.x * .14f, -.05f, direction.y * .14f));
                yield return null;
            }
            Assert.Greater(ripples.RippleCount, before, "A real footstep in the water should leave a ripple.");
            yield return new ExitPlayMode();
        }

        private static SerializedProperty FirstRut(SerializedProperty basins)
        {
            for (int i = 0; i < basins.arraySize; i++)
            {
                var basin = basins.GetArrayElementAtIndex(i);
                if (basin.FindPropertyRelative("radius").vector2Value.x > 4)
                    return basin;
            }
            throw new System.InvalidOperationException("No water rut in the scene.");
        }

        private static Vector3 OnBed(MeshCollider ground, SerializedProperty basin)
        {
            var center = basin.FindPropertyRelative("center").vector2Value;
            float top = ground.bounds.max.y + 1f;
            Assert.IsTrue(ground.Raycast(new Ray(new Vector3(center.x, top, center.y), Vector3.down),
                out var hit, ground.bounds.size.y + 2f));
            return hit.point;
        }
    }
}
