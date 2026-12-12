using System.Linq;
using ShadowVale.Map01;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ShadowVale.Editor
{
    /// <summary>
    /// 12/12: the standing throw starts at the wind-up of Nam_Throw as it is today (Map01NamActions.ThrowWindUp), not at the
    /// .42 of the first take, where the stone has already left the hand. Only touches Act_ThrowAim / Act_Throw on ActionsUpper
    /// (start offsets, no clips, no other states); safe to run again.
    ///   Unity -batchmode -executeMethod ShadowVale.Editor.ThrowWindUpSetup.Run -quit
    /// </summary>
    public static class ThrowWindUpSetup
    {
        [MenuItem("ShadowVale/Characters/Fix standing throw wind-up (12-12)")]
        public static void Run()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerAnimatorBuilder.ControllerPath);
            var sm = controller.layers.Single(l => l.name == StoryAnimationSetup.ActionsUpperLayer).stateMachine;
            var aim = sm.states.Single(s => s.state.name == "Act_ThrowAim").state;
            var thrown = sm.states.Single(s => s.state.name == "Act_Throw").state;
            aim.cycleOffset = Map01NamActions.ThrowWindUp; EditorUtility.SetDirty(aim);
            int n = 0;
            foreach (var t in sm.anyStateTransitions.Concat(sm.states.SelectMany(s => s.state.transitions)).Where(t => t.destinationState == thrown)) {
                t.offset = Map01NamActions.ThrowWindUp; EditorUtility.SetDirty(t); n++;
            }
            EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
            Debug.Log($"[Throw wind-up] {n} transitions into Act_Throw start at {Map01NamActions.ThrowWindUp}");
        }
    }
}
