using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>
    /// A named cluster of scenery that a published map layout can hide (maps.layout.game_rules.difficulty
    /// .levels.&lt;level&gt;.hidden_groups). The group only references its members, so the art hierarchy and
    /// prefab instances stay untouched. Its id is what the web Designer stores: never rename it once published.
    /// Members must be plain scenery: renderers only, no colliders and no scripts (see <see cref="MapLayout.Check"/>).
    /// Created and exported by ShadowVale > Map Layout (MapLayoutGroupsTool).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MapLayoutGroup : MonoBehaviour
    {
        [Tooltip("Stable id stored by published content. Lowercase letters, digits and underscores; starts with a letter.")]
        [SerializeField] private string id = "";
        [Tooltip("Name the Designer sees on the web.")]
        [SerializeField] private string displayName = "";
        [Tooltip("Scenery hidden together. Select LOD group roots (or plain mesh objects), not their LOD children.")]
        [SerializeField] private Transform[] members = Array.Empty<Transform>();

        public string Id => id;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? id : displayName;
        public IReadOnlyList<Transform> Members => members ?? Array.Empty<Transform>();

        /// <summary>Sets the group up from code (the editor tool and tests).</summary>
        public void Configure(string groupId, string name, Transform[] groupMembers)
        {
            id = groupId;
            displayName = name;
            members = groupMembers ?? Array.Empty<Transform>();
        }
    }
}
