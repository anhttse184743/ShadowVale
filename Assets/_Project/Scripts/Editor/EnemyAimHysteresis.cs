using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ShadowVale.Editor
{
    /// <summary>
    /// 10/12 (tutorial guard review): an engaged guard creeping to cover at ~.3–.6 m/s flipped Aim ↔ Locomotion
    /// every few frames (both transitions sat on Speed .3), so the rifle bobbed up and down while his feet slid.
    /// Aim now ends only above <see cref="AimExitSpeed"/>. Patches AC_Enemy in place — a full BuildEnemy would drop
    /// the commander states other installers add. Idempotent.
    /// </summary>
    public static class EnemyAimHysteresis
    {
        public const float AimExitSpeed = .8f;

        [MenuItem("ShadowVale/Characters/Enemy aim hysteresis (10-12)")]
        public static void Run()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(EnemyAnimatorBuilder.ControllerPath);
            if (controller == null) { Debug.LogError("[EnemyAimHysteresis] no " + EnemyAnimatorBuilder.ControllerPath); return; }
            var root = controller.layers[0].stateMachine;
            var aim = root.states.Select(s => s.state).FirstOrDefault(s => s.name == "Aim");
            int patched = 0;
            if (aim != null)
                foreach (var t in aim.transitions) {
                    if (t.destinationState == null || t.destinationState.name != "Locomotion") continue;
                    var conditions = t.conditions;
                    for (int i = 0; i < conditions.Length; i++)
                        if (conditions[i].parameter == "Speed" && conditions[i].mode == AnimatorConditionMode.Greater && !Mathf.Approximately(conditions[i].threshold, AimExitSpeed)) {
                            conditions[i].threshold = AimExitSpeed; patched++;
                        }
                    t.conditions = conditions;
                }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[EnemyAimHysteresis] aim found={aim != null}, conditions patched={patched}");
        }
    }
}
