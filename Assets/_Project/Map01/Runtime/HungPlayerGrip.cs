using System.Collections.Generic;
using System.Linq;
using ShadowVale.Gameplay.Combat;
using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>
    /// Fits the playable Hùng's rifle to his own hands after humanoid retargeting. Hùng plays Nam's clips (AC_Player);
    /// this is the one Hùng-only correction. Carrying, the rifle rides the WeaponAnchor exactly as Nam's clip and grip
    /// config put it (HungPlayerSetup calibrated the anchor to Nam's) and only the left hand is pulled onto the handguard,
    /// because Hùng's arms are shorter. Aiming and firing work the same way with Nam's aim takes, aim seat and BarrelAim.
    /// </summary>
    [DefaultExecutionOrder(1300)] // after NamMotionRefresh (1000) and T005fApprovedPose (1200), which re-pose the hand the rifle hangs from
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerCombat))]
    public sealed class HungPlayerGrip : MonoBehaviour
    {
        // Where Nam's left palm holds the handguard while carrying, in the rifle's own space (measured in game 11/12).
        static readonly Vector3 Support = new(-.08f, -.026f, .331f);
        // The same while aiming or firing (Aim_Rifle / Fire takes with the aim seat), measured on Nam in game 11/12.
        static readonly Vector3 AimSupport = new(-.044f, -.001f, .338f);
        // Nam's head joint lies 12.8 cm from the rifle's axis when aiming (cheek on the stock). Hùng's neck is longer
        // (shoulders 26 cm under the head joint, Nam 17 cm), so the retargeted head stays ~17 cm off: tilt it in.
        const float CheekToAxis = .128f, MaxNeckTilt = 15f, MaxClavicleReach = 20f;
        // Nam's left palm in the rifle's space through each reload take, 41 samples over the state's normalized time
        // (measured in game 11/12 on Nam, ZzSongSongVideoTests). Hùng's shorter, differently-rested arms leave his
        // retargeted left hand in the air; following Nam's path relative to the gun puts it on the magazine and pouch.
        static readonly Dictionary<string, Vector3[]> ReloadPalm = new() {
            { "Reload_Rifle", new Vector3[] { new(-0.0491f, 0.0135f, 0.3095f), new(-0.0491f, 0.0135f, 0.3095f), new(-0.0491f, 0.0135f, 0.3095f), new(-0.0443f, 0.0120f, 0.3114f), new(-0.0131f, 0.0162f, 0.3114f), new(0.0409f, 0.0060f, 0.2885f), new(0.0524f, -0.0217f, 0.2244f), new(0.0460f, -0.0249f, 0.1929f), new(0.0425f, -0.0257f, 0.1876f), new(0.0438f, -0.0271f, 0.1896f), new(0.0599f, -0.0220f, 0.2011f), new(0.1353f, -0.0094f, 0.2252f), new(0.2859f, -0.0332f, 0.2224f), new(0.4112f, -0.1181f, 0.1905f), new(0.4569f, -0.1984f, 0.1639f), new(0.4499f, -0.2467f, 0.1308f), new(0.4046f, -0.2735f, 0.0915f), new(0.3454f, -0.2946f, 0.0643f), new(0.3013f, -0.3065f, 0.0554f), new(0.2877f, -0.3020f, 0.0516f), new(0.3019f, -0.2698f, 0.0507f), new(0.3198f, -0.1803f, 0.0620f), new(0.2609f, -0.0563f, 0.1191f), new(0.1393f, -0.0121f, 0.1783f), new(0.0653f, -0.0223f, 0.1901f), new(0.0453f, -0.0248f, 0.1871f), new(0.0399f, -0.0227f, 0.1882f), new(0.0470f, -0.0179f, 0.2037f), new(0.0514f, -0.0231f, 0.2697f), new(0.0117f, -0.0352f, 0.3248f), new(-0.0341f, -0.0132f, 0.3211f), new(-0.0472f, 0.0014f, 0.3133f), new(-0.0493f, 0.0054f, 0.3106f), new(-0.0496f, 0.0064f, 0.3117f), new(-0.0492f, 0.0110f, 0.3119f), new(-0.0503f, 0.0158f, 0.3106f), new(-0.0526f, 0.0139f, 0.3105f), new(-0.0524f, 0.0110f, 0.3104f), new(-0.0561f, 0.0030f, 0.3116f), new(-0.0780f, -0.0270f, 0.3228f), new(-0.0795f, -0.0262f, 0.3313f) } },
            { "ReloadEmpty_Rifle", new Vector3[] { new(-0.0473f, 0.0118f, 0.3109f), new(-0.0473f, 0.0118f, 0.3109f), new(-0.0473f, 0.0118f, 0.3109f), new(-0.0185f, 0.0150f, 0.3116f), new(0.0437f, 0.0013f, 0.2786f), new(0.0498f, -0.0259f, 0.2051f), new(0.0433f, -0.0251f, 0.1881f), new(0.0442f, -0.0268f, 0.1899f), new(0.0771f, -0.0180f, 0.2082f), new(0.2170f, -0.0153f, 0.2289f), new(0.4020f, -0.1053f, 0.1943f), new(0.4576f, -0.2067f, 0.1601f), new(0.4323f, -0.2586f, 0.1139f), new(0.3621f, -0.2890f, 0.0705f), new(0.3016f, -0.3063f, 0.0553f), new(0.2889f, -0.2969f, 0.0505f), new(0.3154f, -0.2252f, 0.0541f), new(0.2729f, -0.0738f, 0.1094f), new(0.1262f, -0.0139f, 0.1816f), new(0.0535f, -0.0245f, 0.1888f), new(0.0417f, -0.0245f, 0.1874f), new(0.0384f, -0.0249f, 0.2003f), new(0.0171f, -0.0325f, 0.2395f), new(-0.0662f, -0.0363f, 0.2552f), new(-0.1384f, -0.0295f, 0.2026f), new(-0.1667f, -0.0347f, 0.1327f), new(-0.1799f, -0.0497f, 0.1101f), new(-0.1814f, -0.0503f, 0.1465f), new(-0.1449f, -0.0344f, 0.2249f), new(-0.0814f, -0.0030f, 0.2962f), new(-0.0395f, 0.0035f, 0.3209f), new(-0.0461f, 0.0029f, 0.3158f), new(-0.0488f, 0.0063f, 0.3122f), new(-0.0471f, 0.0042f, 0.3131f), new(-0.0469f, 0.0024f, 0.3135f), new(-0.0503f, 0.0065f, 0.3127f), new(-0.0516f, 0.0156f, 0.3089f), new(-0.0533f, 0.0143f, 0.3094f), new(-0.0583f, 0.0022f, 0.3124f), new(-0.0803f, -0.0289f, 0.3235f), new(-0.0795f, -0.0262f, 0.3313f) } },
            { "ReloadCrouch_Rifle", new Vector3[] { new(-0.0099f, 0.0383f, 0.2912f), new(-0.0099f, 0.0383f, 0.2912f), new(-0.0099f, 0.0383f, 0.2912f), new(0.0583f, 0.0490f, 0.2659f), new(0.0614f, 0.0035f, 0.2159f), new(0.0477f, -0.0247f, 0.1863f), new(0.0428f, -0.0170f, 0.1891f), new(-0.0027f, 0.0126f, 0.2186f), new(-0.1263f, -0.1105f, 0.2920f), new(-0.0661f, -0.2985f, 0.3092f), new(-0.0144f, -0.3141f, 0.2643f), new(-0.0344f, -0.3240f, 0.2783f), new(-0.1542f, -0.3773f, 0.3096f), new(-0.2147f, -0.2859f, 0.2468f), new(-0.0949f, -0.1632f, 0.2189f), new(0.0318f, -0.0268f, 0.1953f), new(0.0494f, -0.0211f, 0.1854f), new(0.0473f, -0.0239f, 0.1871f), new(0.0441f, -0.0252f, 0.1883f), new(0.0486f, -0.0235f, 0.1858f), new(0.0487f, -0.0155f, 0.1963f), new(0.0021f, 0.0769f, 0.3150f), new(-0.1119f, 0.1228f, 0.2923f), new(-0.1201f, 0.1365f, 0.2532f), new(-0.1335f, 0.1194f, 0.2162f), new(-0.1542f, 0.1118f, 0.1655f), new(-0.1498f, 0.0945f, 0.1725f), new(-0.1481f, 0.0752f, 0.1738f), new(-0.1188f, 0.0689f, 0.1900f), new(-0.0835f, 0.0858f, 0.2063f), new(-0.0739f, 0.1049f, 0.2730f), new(-0.0214f, 0.0732f, 0.3405f), new(-0.0465f, 0.0037f, 0.3129f), new(-0.0474f, -0.0017f, 0.3123f), new(-0.0490f, 0.0028f, 0.3136f), new(-0.0489f, 0.0036f, 0.3115f), new(-0.0459f, 0.0043f, 0.3127f), new(-0.0458f, 0.0039f, 0.3138f), new(-0.0354f, -0.0007f, 0.3141f), new(0.0018f, -0.0304f, 0.3167f), new(0.0075f, -0.0382f, 0.3183f) } },
        };
        // The same palm in the body's space: offset from the hips bone, turned into the player's facing and divided by the
        // avatar's human scale (Nam, measured in game 11/12). Where Nam's hand leaves the rifle for the magazine pouch, the
        // gun-relative path above ends at Hùng's chest because he carries the rifle higher; this one reaches his own belt.
        static readonly Dictionary<string, Vector3[]> ReloadBody = new() {
            { "Reload_Rifle", new Vector3[] { new(-0.1083f, 0.4302f, 0.6022f), new(-0.1083f, 0.4302f, 0.6022f), new(-0.1083f, 0.4302f, 0.6022f), new(-0.0774f, 0.4315f, 0.5854f), new(-0.0512f, 0.4054f, 0.5443f), new(-0.0547f, 0.3726f, 0.4724f), new(-0.0437f, 0.3867f, 0.3909f), new(-0.0433f, 0.4117f, 0.3645f), new(-0.0491f, 0.4387f, 0.3633f), new(-0.0571f, 0.4594f, 0.3654f), new(-0.0863f, 0.4641f, 0.3749f), new(-0.1610f, 0.4189f, 0.4047f), new(-0.2748f, 0.2979f, 0.4021f), new(-0.3702f, 0.1790f, 0.3213f), new(-0.4046f, 0.1169f, 0.2315f), new(-0.3878f, 0.1007f, 0.1722f), new(-0.3425f, 0.1258f, 0.1335f), new(-0.2979f, 0.1815f, 0.1015f), new(-0.2706f, 0.2343f, 0.0844f), new(-0.2581f, 0.2588f, 0.0837f), new(-0.2541f, 0.2609f, 0.1039f), new(-0.2422f, 0.2690f, 0.1804f), new(-0.1885f, 0.3664f, 0.2896f), new(-0.1206f, 0.5080f, 0.3069f), new(-0.0790f, 0.5760f, 0.2766f), new(-0.0588f, 0.5902f, 0.2740f), new(-0.0506f, 0.5889f, 0.2924f), new(-0.0564f, 0.5673f, 0.3419f), new(-0.0913f, 0.5431f, 0.4301f), new(-0.1138f, 0.5408f, 0.4908f), new(-0.0997f, 0.5206f, 0.5079f), new(-0.1011f, 0.4871f, 0.5139f), new(-0.0974f, 0.4743f, 0.5333f), new(-0.0938f, 0.4669f, 0.5623f), new(-0.0970f, 0.4559f, 0.5870f), new(-0.1063f, 0.4417f, 0.6041f), new(-0.1226f, 0.4279f, 0.6117f), new(-0.1381f, 0.4171f, 0.6127f), new(-0.1570f, 0.4151f, 0.6002f), new(-0.2145f, 0.4089f, 0.5231f), new(-0.2431f, 0.3684f, 0.4339f) } },
            { "ReloadEmpty_Rifle", new Vector3[] { new(-0.1019f, 0.4416f, 0.5813f), new(-0.1019f, 0.4416f, 0.5813f), new(-0.1019f, 0.4416f, 0.5813f), new(-0.0734f, 0.4182f, 0.5427f), new(-0.0692f, 0.3812f, 0.4509f), new(-0.0537f, 0.4029f, 0.3644f), new(-0.0607f, 0.4374f, 0.3535f), new(-0.0713f, 0.4654f, 0.3548f), new(-0.1201f, 0.4624f, 0.3697f), new(-0.2421f, 0.3644f, 0.3940f), new(-0.3786f, 0.1979f, 0.3129f), new(-0.4150f, 0.1187f, 0.1970f), new(-0.3770f, 0.1131f, 0.1316f), new(-0.3150f, 0.1676f, 0.0876f), new(-0.2743f, 0.2366f, 0.0627f), new(-0.2599f, 0.2635f, 0.0643f), new(-0.2583f, 0.2634f, 0.1181f), new(-0.2141f, 0.3545f, 0.2547f), new(-0.1315f, 0.5267f, 0.2842f), new(-0.0840f, 0.5904f, 0.2559f), new(-0.0688f, 0.5964f, 0.2688f), new(-0.0690f, 0.5820f, 0.3120f), new(-0.0775f, 0.5863f, 0.3669f), new(-0.0379f, 0.6195f, 0.4014f), new(0.0427f, 0.6040f, 0.4043f), new(0.1146f, 0.5706f, 0.3673f), new(0.1128f, 0.5652f, 0.3415f), new(0.0669f, 0.5566f, 0.3772f), new(-0.0005f, 0.5158f, 0.4582f), new(-0.0772f, 0.4464f, 0.5344f), new(-0.1286f, 0.4486f, 0.5447f), new(-0.1466f, 0.4806f, 0.5178f), new(-0.1423f, 0.4936f, 0.4936f), new(-0.1373f, 0.4892f, 0.4951f), new(-0.1321f, 0.4858f, 0.5223f), new(-0.1316f, 0.4760f, 0.5591f), new(-0.1413f, 0.4579f, 0.5831f), new(-0.1624f, 0.4381f, 0.5926f), new(-0.1909f, 0.4273f, 0.5812f), new(-0.2469f, 0.4196f, 0.5005f), new(-0.2676f, 0.3768f, 0.4117f) } },
            { "ReloadCrouch_Rifle", new Vector3[] { new(-0.1428f, -0.0195f, 0.4259f), new(-0.1428f, -0.0195f, 0.4259f), new(-0.1428f, -0.0195f, 0.4259f), new(-0.0773f, -0.0450f, 0.3691f), new(-0.0714f, 0.0095f, 0.2782f), new(-0.0635f, 0.0518f, 0.2194f), new(-0.0559f, 0.0393f, 0.2217f), new(-0.0803f, 0.0311f, 0.2658f), new(-0.2354f, 0.1569f, 0.2249f), new(-0.2847f, 0.1918f, -0.0066f), new(-0.1975f, 0.1642f, -0.0853f), new(-0.2082f, 0.1612f, -0.1052f), new(-0.3249f, 0.3123f, -0.0806f), new(-0.3111f, 0.3722f, 0.1598f), new(-0.2225f, 0.2265f, 0.2945f), new(-0.1640f, 0.0660f, 0.2998f), new(-0.1713f, 0.0793f, 0.2949f), new(-0.1861f, 0.0618f, 0.3190f), new(-0.1963f, 0.0437f, 0.3516f), new(-0.1842f, 0.0407f, 0.3711f), new(-0.1577f, 0.0278f, 0.3634f), new(-0.1973f, -0.0625f, 0.4538f), new(-0.1365f, -0.0060f, 0.5605f), new(-0.0681f, -0.0057f, 0.5608f), new(-0.0459f, 0.0231f, 0.5301f), new(-0.0258f, 0.0727f, 0.5012f), new(-0.0526f, 0.0846f, 0.4501f), new(-0.0707f, 0.1039f, 0.4123f), new(-0.0873f, 0.0864f, 0.3937f), new(-0.1039f, 0.0460f, 0.3842f), new(-0.1846f, -0.0133f, 0.3758f), new(-0.2204f, -0.0941f, 0.3374f), new(-0.2307f, -0.0347f, 0.3275f), new(-0.2310f, -0.0362f, 0.3649f), new(-0.2547f, -0.0111f, 0.3872f), new(-0.2854f, -0.0055f, 0.3644f), new(-0.2819f, -0.0307f, 0.3542f), new(-0.2603f, -0.0487f, 0.3640f), new(-0.2430f, -0.0359f, 0.3763f), new(-0.2325f, 0.0846f, 0.3893f), new(-0.2291f, 0.2147f, 0.3576f) } },
        };
        // Nam's left-hand bone in his own palm frame (forward = wrist→middle knuckle, up = palm normal from index→little),
        // measured in game 11/12. The magazine's in-hand pose (ReloadMagazineCarrier.Take) is sampled in Nam's hand-bone
        // frame; Hùng's V119 hand bone has other axes and a ×110 scale, so the carrier gets a stand-in with Nam's frame.
        static readonly Quaternion NamHandInPalm = new(.5001f, -.4999f, -.4996f, .5004f);
        // Nam's palm frame (forward = wrist→middle knuckle, up = palm normal) through the same takes: in the rifle's space
        // and in the player's facing. Hùng's wrist is turned to it, so he grips the magazine the way Nam does.
        static readonly Dictionary<string, Quaternion[]> ReloadPalmTurnGun = new() {
            { "Reload_Rifle", new Quaternion[] { new(0.4250f, 0.4182f, 0.5545f, -0.5805f), new(0.4250f, 0.4182f, 0.5545f, -0.5805f), new(0.4250f, 0.4182f, 0.5545f, -0.5805f), new(0.4506f, 0.4245f, 0.5774f, -0.5323f), new(0.3708f, 0.4350f, 0.6815f, -0.4571f), new(0.0394f, 0.3559f, 0.8858f, -0.2953f), new(-0.2465f, 0.2096f, 0.9438f, -0.0670f), new(-0.3325f, 0.1689f, 0.9271f, 0.0387f), new(-0.3446f, 0.1615f, 0.9229f, 0.0583f), new(-0.3385f, 0.1620f, 0.9253f, 0.0545f), new(-0.2960f, 0.1996f, 0.9337f, 0.0263f), new(-0.0973f, 0.3357f, 0.9337f, -0.0776f), new(0.3107f, 0.4175f, 0.8213f, -0.2338f), new(0.6248f, 0.2998f, 0.6604f, -0.2893f), new(0.7191f, 0.2426f, 0.6229f, -0.1897f), new(0.7177f, 0.3395f, 0.6062f, -0.0466f), new(0.6536f, 0.5416f, 0.5272f, 0.0386f), new(0.5245f, 0.7338f, 0.4249f, 0.0766f), new(0.3823f, 0.8412f, 0.3699f, 0.0964f), new(0.3132f, 0.8727f, 0.3636f, 0.0898f), new(0.3211f, 0.8592f, 0.3945f, 0.0557f), new(0.3143f, 0.7954f, 0.5182f, -0.0099f), new(0.1219f, 0.6406f, 0.7550f, -0.0687f), new(-0.1539f, 0.3574f, 0.9200f, -0.0466f), new(-0.3008f, 0.1671f, 0.9387f, 0.0196f), new(-0.3431f, 0.1395f, 0.9276f, 0.0492f), new(-0.3462f, 0.1588f, 0.9233f, 0.0499f), new(-0.3190f, 0.2179f, 0.9221f, 0.0216f), new(-0.1621f, 0.3906f, 0.8994f, -0.1103f), new(0.1056f, 0.5348f, 0.7982f, -0.2562f), new(0.3561f, 0.5368f, 0.6678f, -0.3730f), new(0.4963f, 0.4656f, 0.5846f, -0.4417f), new(0.5217f, 0.4335f, 0.5543f, -0.4823f), new(0.4816f, 0.4299f, 0.5583f, -0.5211f), new(0.4384f, 0.4287f, 0.5586f, -0.5586f), new(0.3976f, 0.4276f, 0.5551f, -0.5924f), new(0.3652f, 0.4202f, 0.5495f, -0.6230f), new(0.3447f, 0.4126f, 0.5419f, -0.6460f), new(0.3353f, 0.4060f, 0.5578f, -0.6416f), new(0.3382f, 0.4180f, 0.6044f, -0.5878f), new(0.3725f, 0.4593f, 0.5844f, -0.5557f) } },
            { "ReloadEmpty_Rifle", new Quaternion[] { new(0.4527f, 0.4226f, 0.5674f, -0.5428f), new(0.4527f, 0.4226f, 0.5674f, -0.5428f), new(0.4527f, 0.4226f, 0.5674f, -0.5428f), new(0.3862f, 0.4350f, 0.6658f, -0.4673f), new(-0.0076f, 0.3342f, 0.9053f, -0.2621f), new(-0.3027f, 0.1791f, 0.9361f, 0.0006f), new(-0.3436f, 0.1634f, 0.9231f, 0.0563f), new(-0.3377f, 0.1626f, 0.9255f, 0.0544f), new(-0.2510f, 0.2356f, 0.9389f, 0.0009f), new(0.1218f, 0.4075f, 0.8896f, -0.1664f), new(0.6045f, 0.3154f, 0.6679f, -0.2985f), new(0.7210f, 0.2509f, 0.6240f, -0.1666f), new(0.6968f, 0.4242f, 0.5784f, -0.0058f), new(0.5661f, 0.6853f, 0.4531f, 0.0680f), new(0.3828f, 0.8409f, 0.3702f, 0.0963f), new(0.3088f, 0.8739f, 0.3661f, 0.0828f), new(0.3292f, 0.8287f, 0.4522f, 0.0197f), new(0.1575f, 0.6712f, 0.7218f, -0.0611f), new(-0.1794f, 0.3245f, 0.9280f, -0.0356f), new(-0.3251f, 0.1431f, 0.9341f, 0.0355f), new(-0.3455f, 0.1492f, 0.9253f, 0.0472f), new(-0.3362f, 0.1866f, 0.9217f, 0.0512f), new(-0.2952f, 0.3118f, 0.9020f, 0.0443f), new(-0.2999f, 0.4812f, 0.8211f, 0.0658f), new(-0.3547f, 0.6032f, 0.6948f, 0.1661f), new(-0.4050f, 0.6838f, 0.5529f, 0.2504f), new(-0.4482f, 0.6952f, 0.5014f, 0.2538f), new(-0.4814f, 0.6420f, 0.5601f, 0.2058f), new(-0.3717f, 0.6061f, 0.6987f, 0.0794f), new(0.0018f, 0.6160f, 0.7642f, -0.1915f), new(0.4000f, 0.5151f, 0.6269f, -0.4262f), new(0.5315f, 0.4581f, 0.5457f, -0.4581f), new(0.5514f, 0.4503f, 0.5416f, -0.4470f), new(0.5416f, 0.4363f, 0.5571f, -0.4538f), new(0.5120f, 0.4253f, 0.5603f, -0.4929f), new(0.4598f, 0.4273f, 0.5544f, -0.5464f), new(0.4067f, 0.4318f, 0.5456f, -0.5920f), new(0.3652f, 0.4228f, 0.5394f, -0.6300f), new(0.3395f, 0.4101f, 0.5519f, -0.6418f), new(0.3361f, 0.4180f, 0.6039f, -0.5896f), new(0.3725f, 0.4593f, 0.5844f, -0.5557f) } },
            { "ReloadCrouch_Rifle", new Quaternion[] { new(0.2876f, 0.6421f, 0.6074f, -0.3688f), new(0.2876f, 0.6421f, 0.6074f, -0.3688f), new(0.2876f, 0.6421f, 0.6074f, -0.3688f), new(-0.0849f, 0.5888f, 0.8003f, -0.0754f), new(-0.2808f, 0.2666f, 0.9206f, 0.0505f), new(-0.3419f, 0.1575f, 0.9247f, 0.0576f), new(-0.3456f, 0.1807f, 0.9179f, 0.0735f), new(-0.4362f, 0.5303f, 0.6478f, 0.3299f), new(-0.4131f, 0.5202f, 0.6482f, 0.3722f), new(-0.1030f, 0.2551f, 0.9078f, 0.3167f), new(0.0895f, 0.2929f, 0.9222f, 0.2361f), new(0.1266f, 0.2646f, 0.9352f, 0.1986f), new(-0.1722f, -0.0138f, 0.9431f, 0.2841f), new(-0.4680f, 0.1536f, 0.8034f, 0.3347f), new(-0.4347f, 0.2857f, 0.8316f, 0.1945f), new(-0.3526f, 0.1998f, 0.9119f, 0.0640f), new(-0.3343f, 0.1660f, 0.9259f, 0.0579f), new(-0.3379f, 0.1615f, 0.9254f, 0.0586f), new(-0.3437f, 0.1599f, 0.9234f, 0.0597f), new(-0.3354f, 0.1665f, 0.9252f, 0.0611f), new(-0.3200f, 0.1851f, 0.9261f, 0.0757f), new(-0.2789f, 0.3511f, 0.8458f, 0.2890f), new(-0.5256f, 0.4176f, 0.6749f, 0.3065f), new(-0.5281f, 0.4958f, 0.5933f, 0.3509f), new(-0.4810f, 0.5408f, 0.6337f, 0.2731f), new(-0.4826f, 0.5969f, 0.5821f, 0.2680f), new(-0.5148f, 0.5163f, 0.5773f, 0.3676f), new(-0.5514f, 0.4517f, 0.6459f, 0.2734f), new(-0.5298f, 0.3793f, 0.7559f, 0.0637f), new(-0.4610f, 0.3907f, 0.7964f, -0.0235f), new(-0.3076f, 0.4002f, 0.8456f, -0.1739f), new(0.3666f, 0.4291f, 0.6929f, -0.4487f), new(0.5762f, 0.4128f, 0.5703f, -0.4151f), new(0.5696f, 0.4211f, 0.5678f, -0.4193f), new(0.5618f, 0.4358f, 0.5534f, -0.4339f), new(0.5510f, 0.4499f, 0.5376f, -0.4527f), new(0.5453f, 0.4561f, 0.5354f, -0.4561f), new(0.5457f, 0.4538f, 0.5384f, -0.4543f), new(0.5440f, 0.4540f, 0.5340f, -0.4613f), new(0.5222f, 0.4634f, 0.5024f, -0.5099f), new(0.4957f, 0.4813f, 0.4822f, -0.5387f) } },
        };
        static readonly Dictionary<string, Quaternion[]> ReloadPalmTurnBody = new() {
            { "Reload_Rifle", new Quaternion[] { new(0.3351f, -0.0540f, 0.9404f, 0.0217f), new(0.3351f, -0.0540f, 0.9404f, 0.0217f), new(0.3351f, -0.0540f, 0.9404f, 0.0217f), new(0.3507f, -0.0587f, 0.9316f, 0.0754f), new(0.2640f, -0.0210f, 0.9322f, 0.2466f), new(-0.0657f, 0.0838f, 0.8034f, 0.5858f), new(-0.3495f, 0.1299f, 0.4976f, 0.7832f), new(-0.4277f, 0.1251f, 0.3268f, 0.8334f), new(-0.4475f, 0.1305f, 0.2639f, 0.8444f), new(-0.4534f, 0.1362f, 0.2372f, 0.8483f), new(-0.4258f, 0.1211f, 0.2662f, 0.8562f), new(-0.2761f, 0.0688f, 0.4603f, 0.8409f), new(-0.0343f, -0.0944f, 0.7511f, 0.6526f), new(0.0712f, -0.3055f, 0.8709f, 0.3784f), new(0.1021f, -0.4343f, 0.8359f, 0.3196f), new(0.2045f, -0.4566f, 0.7615f, 0.4121f), new(0.3757f, -0.3490f, 0.6782f, 0.5263f), new(0.5170f, -0.1801f, 0.5614f, 0.6206f), new(0.5712f, -0.0412f, 0.4461f, 0.6878f), new(0.5697f, 0.0202f, 0.4023f, 0.7164f), new(0.5327f, 0.0083f, 0.4355f, 0.7256f), new(0.3893f, -0.0110f, 0.5052f, 0.7701f), new(0.0469f, 0.0684f, 0.4867f, 0.8696f), new(-0.3584f, 0.1309f, 0.3272f, 0.8645f), new(-0.5563f, 0.1361f, 0.1858f, 0.7984f), new(-0.5892f, 0.1693f, 0.1562f, 0.7745f), new(-0.5707f, 0.2059f, 0.1847f, 0.7732f), new(-0.4888f, 0.2363f, 0.2775f, 0.7926f), new(-0.2323f, 0.2706f, 0.5454f, 0.7586f), new(0.0982f, 0.2212f, 0.7882f, 0.5659f), new(0.3075f, 0.0684f, 0.9013f, 0.2974f), new(0.3641f, -0.0797f, 0.9209f, 0.1139f), new(0.3712f, -0.1147f, 0.9197f, 0.0557f), new(0.3584f, -0.0856f, 0.9281f, 0.0524f), new(0.3432f, -0.0559f, 0.9367f, 0.0420f), new(0.3254f, -0.0388f, 0.9444f, 0.0266f), new(0.3037f, -0.0356f, 0.9521f, 0.0054f), new(0.2847f, -0.0367f, 0.9578f, -0.0127f), new(0.2646f, -0.0315f, 0.9638f, -0.0054f), new(0.2156f, -0.0029f, 0.9757f, 0.0397f), new(0.1911f, 0.0115f, 0.9806f, 0.0420f) } },
            { "ReloadEmpty_Rifle", new Quaternion[] { new(0.3369f, -0.0558f, 0.9379f, 0.0601f), new(0.3369f, -0.0558f, 0.9379f, 0.0601f), new(0.3369f, -0.0558f, 0.9379f, 0.0601f), new(0.2624f, -0.0262f, 0.9381f, 0.2247f), new(-0.1343f, 0.0869f, 0.7608f, 0.6289f), new(-0.4147f, 0.1155f, 0.3866f, 0.8156f), new(-0.4558f, 0.1134f, 0.2646f, 0.8422f), new(-0.4648f, 0.1195f, 0.2248f, 0.8480f), new(-0.4059f, 0.0938f, 0.3012f, 0.8577f), new(-0.1580f, -0.0223f, 0.6258f, 0.7635f), new(0.0427f, -0.2844f, 0.8741f, 0.3914f), new(0.0857f, -0.4453f, 0.8309f, 0.3224f), new(0.2505f, -0.4268f, 0.7401f, 0.4553f), new(0.4594f, -0.2435f, 0.6132f, 0.5947f), new(0.5502f, -0.0614f, 0.4635f, 0.6918f), new(0.5454f, 0.0025f, 0.4209f, 0.7248f), new(0.4444f, -0.0326f, 0.4939f, 0.7467f), new(0.0796f, 0.0297f, 0.4971f, 0.8635f), new(-0.4134f, 0.1057f, 0.2877f, 0.8574f), new(-0.5927f, 0.1229f, 0.1407f, 0.7835f), new(-0.5909f, 0.1724f, 0.1503f, 0.7737f), new(-0.5354f, 0.2025f, 0.2157f, 0.7911f), new(-0.3811f, 0.2572f, 0.3171f, 0.8295f), new(-0.1795f, 0.3721f, 0.3559f, 0.8382f), new(-0.0217f, 0.4905f, 0.3057f, 0.8158f), new(0.0762f, 0.6259f, 0.2395f, 0.7383f), new(0.0611f, 0.6904f, 0.2372f, 0.6807f), new(0.0020f, 0.6436f, 0.3100f, 0.6998f), new(0.0256f, 0.4923f, 0.4940f, 0.7162f), new(0.1944f, 0.2356f, 0.7979f, 0.5196f), new(0.3208f, -0.0062f, 0.9318f, 0.1700f), new(0.3543f, -0.0890f, 0.9298f, 0.0447f), new(0.3545f, -0.1050f, 0.9280f, 0.0452f), new(0.3417f, -0.1148f, 0.9309f, 0.0594f), new(0.3300f, -0.0989f, 0.9368f, 0.0613f), new(0.3189f, -0.0603f, 0.9447f, 0.0463f), new(0.3008f, -0.0310f, 0.9529f, 0.0247f), new(0.2722f, -0.0271f, 0.9618f, 0.0002f), new(0.2381f, -0.0249f, 0.9709f, -0.0043f), new(0.1819f, 0.0045f, 0.9824f, 0.0422f), new(0.1599f, 0.0177f, 0.9859f, 0.0467f) } },
            { "ReloadCrouch_Rifle", new Quaternion[] { new(0.3164f, -0.2329f, 0.9194f, 0.0160f), new(0.3164f, -0.2329f, 0.9194f, 0.0160f), new(0.3164f, -0.2329f, 0.9194f, 0.0160f), new(0.2461f, -0.1280f, 0.8033f, 0.5271f), new(-0.0534f, -0.2872f, 0.5435f, 0.7870f), new(-0.1882f, -0.3354f, 0.4238f, 0.8200f), new(-0.1650f, -0.3325f, 0.4202f, 0.8280f), new(0.2045f, -0.0114f, 0.3649f, 0.9083f), new(0.2472f, -0.0444f, 0.3533f, 0.9012f), new(0.1253f, -0.5259f, 0.4005f, 0.7398f), new(0.1158f, -0.6255f, 0.5431f, 0.5480f), new(0.0468f, -0.6515f, 0.5800f, 0.4867f), new(-0.1692f, -0.6519f, 0.2418f, 0.6985f), new(-0.1001f, -0.2404f, 0.1607f, 0.9520f), new(-0.0269f, -0.1030f, 0.3044f, 0.9466f), new(-0.1338f, -0.2336f, 0.3453f, 0.8991f), new(-0.1404f, -0.2618f, 0.2927f, 0.9089f), new(-0.0976f, -0.2566f, 0.2932f, 0.9158f), new(-0.0544f, -0.2441f, 0.3109f, 0.9170f), new(-0.0225f, -0.2311f, 0.3294f, 0.9152f), new(0.0085f, -0.2562f, 0.3566f, 0.8984f), new(0.2452f, -0.2444f, 0.3173f, 0.8829f), new(0.1558f, 0.0292f, 0.3114f, 0.9370f), new(0.2045f, 0.1107f, 0.3524f, 0.9065f), new(0.1666f, 0.0602f, 0.4823f, 0.8579f), new(0.1513f, 0.0758f, 0.5194f, 0.8376f), new(0.1248f, -0.0082f, 0.4170f, 0.9003f), new(-0.0091f, -0.0805f, 0.4303f, 0.8990f), new(-0.1807f, -0.1540f, 0.5121f, 0.8254f), new(-0.2150f, -0.2038f, 0.5832f, 0.7564f), new(-0.2856f, -0.2966f, 0.7024f, 0.5806f), new(-0.0730f, -0.4149f, 0.9004f, -0.1089f), new(0.1174f, -0.4623f, 0.8286f, -0.2931f), new(0.1849f, -0.4787f, 0.8081f, -0.2890f), new(0.1970f, -0.4822f, 0.8123f, -0.2624f), new(0.1621f, -0.4657f, 0.8245f, -0.2775f), new(0.1742f, -0.4734f, 0.8116f, -0.2948f), new(0.2058f, -0.4863f, 0.7944f, -0.3002f), new(0.2307f, -0.4693f, 0.8039f, -0.2833f), new(0.2577f, -0.3321f, 0.8883f, -0.1851f), new(0.2530f, -0.1562f, 0.9508f, -0.0866f) } },
        };
        static readonly HumanBodyBones[] ArmBones = {
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand };

        private PlayerCombat combat;
        private Animator actor;
        private Weapon rifle;
        private Map01NamActions actions;
        private Health health;
        private int actionLayer;
        private float raised, firedUntil;
        private Transform[] arms;
        private ReloadMagazineCarrier magazines;
        private Transform magazineRoot, magazineHand;
        // Renderers of the rifle hidden while the binoculars are up or coming down (see HideBehindBinoculars).
        private readonly System.Collections.Generic.Dictionary<Renderer, bool> binocularHidden = new();
        private bool binocularsLatched;
        static readonly int BinocularsState = Animator.StringToHash("Act_Binoculars"), BinocularsCrouchState = Animator.StringToHash("Act_BinocularsCrouch");

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            health = GetComponent<Health>();
            actor = GetComponentsInChildren<Animator>(true).First(a => a.name == "Model");
            actionLayer = actor.GetLayerIndex(Map01NamActions.UpperLayer);
            combat.Attacked += OnAttack;
            // PlayerHung is built from Nam's prefab, which carries Nam's calibrated support grip (wrist point and
            // finger rotations measured on Nam's bones). On Hùng's skeleton it drags the left hand and bends the
            // fingers wrongly, and it runs after this component — Hùng's left hand is handled here instead.
            foreach (var namGrip in GetComponentsInChildren<RifleLeftHandGrip>(true)) namGrip.enabled = false;
        }
        private void OnDisable() => ShowRifle();
        // Nam's binocular take has both hands at the eyes, and the rifle rides the right hand: it points straight
        // up through the head. The first-person camera hides it while the glasses are up, but shows it again the
        // moment they come down, while the action layer still blends the arms down (0.15 s). Keep the rifle hidden
        // from the binocular state until that layer has let go.
        private void HideBehindBinoculars()
        {
            if (rifle == null || actionLayer <= 0) return;
            bool layerOn = actor.GetLayerWeight(actionLayer) > .01f;
            if (layerOn && IsBinocularState(actor.GetCurrentAnimatorStateInfo(actionLayer).shortNameHash)
                        || layerOn && actor.IsInTransition(actionLayer) && IsBinocularState(actor.GetNextAnimatorStateInfo(actionLayer).shortNameHash))
                binocularsLatched = true;
            else if (!layerOn) binocularsLatched = false;
            if (!binocularsLatched) { ShowRifle(); return; }
            foreach (var r in rifle.GetComponentsInChildren<Renderer>(true))
                if (!binocularHidden.ContainsKey(r)) { binocularHidden.Add(r, r.forceRenderingOff); r.forceRenderingOff = true; }
        }
        static bool IsBinocularState(int hash) => hash == BinocularsState || hash == BinocularsCrouchState;
        private void ShowRifle()
        {
            if (binocularHidden.Count == 0) return;
            foreach (var pair in binocularHidden) if (pair.Key != null) pair.Key.forceRenderingOff = pair.Value;
            binocularHidden.Clear();
        }
        private void OnAttack(WeaponKind kind, Vector3 origin) { if (kind == WeaponKind.Rifle) firedUntil = Time.time + .35f; }
        private void LateUpdate()
        {
            // Full-body actions, reloads and cinematic playables own the hands themselves.
            if (!combat.enabled || combat.EquippedKind != WeaponKind.Rifle || actor.runtimeAnimatorController == null) { raised = 0; ShowRifle(); return; }
            // The AK slung on the back is a second, inactive rifle Weapon: always take the one in the hands.
            if (rifle == null || !rifle.gameObject.activeInHierarchy) { ShowRifle(); rifle = GetComponentsInChildren<Weapon>().FirstOrDefault(w => w.Kind == WeaponKind.Rifle); }
            HideBehindBinoculars();
            AimMagazineCarrier();
            if (combat.IsReloading) { raised = 0; Reload(); return; }
            if (actions == null) actions = GetComponent<Map01NamActions>();
            if ((actions != null && actions.Busy) || (actionLayer > 0 && actor.GetLayerWeight(actionLayer) > .01f)) return;
            if (health != null && health.IsDead) return;
            if (rifle == null) return;
            if (arms == null) arms = ArmBones.Select(b => actor.GetBoneTransform(b)).ToArray();
            if (arms.Any(b => b == null)) return;
            raised = Mathf.MoveTowards(raised, combat.IsAiming || Time.time < firedUntil ? 1 : 0, Time.deltaTime / .16f);

            // Carry and aim alike: Nam's clips, PlayerCombat's carry/aim seat and BarrelAim (after this) place the rifle;
            // only Hùng's left palm is pulled onto the handguard, where Nam's sits in that pose.
            var left = arms[5];
            var hold = Vector3.Lerp(Support, AimSupport, raised);
            var wristTarget = rifle.transform.TransformPoint(hold) - (LeftPalm(left) - left.position);
            ReachWithClavicle(wristTarget);
            for (int i = 0; i < 2; i++) TutorialCapturePoses.Arm(actor, false, rifle.transform.TransformPoint(hold) - (LeftPalm(left) - left.position));
            if (raised > .001f) CheekToStock(raised);
        }
        // Hùng's arms are shorter than Nam's: when the handguard is out of the left arm's reach, bring the shoulder
        // forward (protraction, as a shooter does) by turning the clavicle, never more than MaxClavicleReach.
        private void ReachWithClavicle(Vector3 wristTarget)
        {
            var clavicle = actor.GetBoneTransform(HumanBodyBones.LeftShoulder);
            Transform upper = arms[3], lower = arms[4], hand = arms[5];
            if (clavicle == null) return;
            float reach = (Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, hand.position)) * .97f;
            float short_ = Vector3.Distance(upper.position, wristTarget) - reach;
            if (short_ <= 0) return;
            Vector3 from = upper.position - clavicle.position, to = wristTarget - clavicle.position;
            // turn just far enough that the shoulder joint comes `short_` closer, within the cap
            float angle = Mathf.Min(MaxClavicleReach, Mathf.Rad2Deg * short_ / Mathf.Max(.05f, from.magnitude), Vector3.Angle(from, to));
            var axis = Vector3.Cross(from, to);
            if (axis.sqrMagnitude < 1e-8f) return;
            clavicle.rotation = Quaternion.AngleAxis(angle, axis.normalized) * clavicle.rotation;
        }
        // Lay the cheek on the stock as Nam's does: tilt the neck so the head joint comes to Nam's distance from the
        // rifle's axis, by at most MaxNeckTilt, faded in with the aim.
        private void CheekToStock(float weight)
        {
            var neck = actor.GetBoneTransform(HumanBodyBones.Neck);
            var head = actor.GetBoneTransform(HumanBodyBones.Head);
            if (neck == null || head == null || rifle.Muzzle == null) return;
            Vector3 muzzle = rifle.Muzzle.position, back = -rifle.Muzzle.forward;
            Vector3 onAxis = muzzle + back * Mathf.Max(0, Vector3.Dot(head.position - muzzle, back));
            Vector3 off = head.position - onAxis;
            if (off.magnitude <= CheekToAxis) return;
            Vector3 wanted = onAxis + off.normalized * CheekToAxis;
            Vector3 from = head.position - neck.position, to = wanted - neck.position;
            float angle = Mathf.Min(MaxNeckTilt, Vector3.Angle(from, to)) * weight;
            var axis = Vector3.Cross(from, to);
            if (axis.sqrMagnitude < 1e-8f) return;
            neck.rotation = Quaternion.AngleAxis(angle, axis.normalized) * neck.rotation;
        }
        // PlayerHung's right hand has two WeaponAnchors: PlayerCombat puts the rifle under one, the magazine carrier was
        // wired to the other, empty one, so it never found a rifle and the magazine stayed in the gun through every reload.
        // Point the carrier at wherever the rifle in the hands actually hangs.
        private void AimMagazineCarrier()
        {
            if (rifle == null || rifle.transform.parent == magazineRoot) return;
            if (magazines == null) magazines = actor.GetComponent<ReloadMagazineCarrier>();
            if (magazines == null) return;
            magazineRoot = rifle.transform.parent;
            if (magazineHand == null) magazineHand = NamFrameHand();
            if (magazineHand != null) magazines.Configure(actor, magazineHand, magazineRoot, magazines.Takes);
        }
        // A child of Hùng's left hand at the wrist, unscaled, turned so that it sits in his palm the way Nam's hand bone
        // sits in Nam's: the magazine then lies across Hùng's fingers as it does across Nam's.
        private Transform NamFrameHand()
        {
            var hand = actor.GetBoneTransform(HumanBodyBones.LeftHand);
            if (!PalmFrame(hand, out var palm)) return null;
            var stand = new GameObject("HungMagazineHand").transform;
            stand.SetParent(hand, false);
            stand.SetPositionAndRotation(hand.position, palm * NamHandInPalm);
            stand.localScale = Vector3.one / hand.lossyScale.x;
            return stand;
        }
        private void Reload()
        {
            int layer = actor.GetLayerIndex("UpperBody");
            if (rifle == null || layer < 0) return;
            var state = actor.IsInTransition(layer) ? actor.GetNextAnimatorStateInfo(layer) : actor.GetCurrentAnimatorStateInfo(layer);
            var name = StateName(state);
            if (!ReloadPalm.TryGetValue(name, out var path)) return; // prone reloads and pose players own the hands
            float t = Mathf.Clamp01(state.normalizedTime) * (path.Length - 1); int i = Mathf.Min((int)t, path.Length - 2);
            float u = t - i;
            var onGun = Vector3.Lerp(path[i], path[i + 1], u);
            var target = rifle.transform.TransformPoint(onGun);
            var turn = ReloadPalmTurnGun[name];
            var palmTurn = rifle.transform.rotation * Quaternion.Slerp(turn[i], turn[i + 1], u);
            // Off the gun (pouch): follow the body path instead, faded in by how far Nam's palm is from the rifle's axis
            // (20 cm → gun, 35 cm → body), so the magazine, charging handle and handguard stay gun-relative.
            var hips = actor.GetBoneTransform(HumanBodyBones.Hips);
            float awayFromGun = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.20f, .35f, new Vector2(onGun.x, onGun.y).magnitude));
            if (hips != null && awayFromGun > 0 && ReloadBody.TryGetValue(name, out var body))
            {
                target = Vector3.Lerp(target, hips.position + transform.rotation * (Vector3.Lerp(body[i], body[i + 1], u) * actor.humanScale), awayFromGun);
                var bodyTurn = ReloadPalmTurnBody[name];
                palmTurn = Quaternion.Slerp(palmTurn, transform.rotation * Quaternion.Slerp(bodyTurn[i], bodyTurn[i + 1], u), awayFromGun);
            }
            var left = actor.GetBoneTransform(HumanBodyBones.LeftHand);
            // The wrist turns with Nam's palm so the hand closes on the magazine as his does; without it Hùng's retargeted
            // wrist stays palm-up and the magazine lies on it like a tray.
            Quaternion? wrist = PalmFrame(left, out var palmNow) ? palmTurn * (Quaternion.Inverse(palmNow) * left.rotation) : null;
            for (int k = 0; k < 2; k++)
            {
                var palmOffset = LeftPalm(left) - left.position;
                if (wrist.HasValue) palmOffset = wrist.Value * (Quaternion.Inverse(left.rotation) * palmOffset);
                TutorialCapturePoses.Arm(actor, false, target - palmOffset, 1, wrist);
            }
        }
        private static string StateName(AnimatorStateInfo state)
        {
            foreach (var name in ReloadPalm.Keys) if (state.IsName(name)) return name;
            return "";
        }
        // Hùng's palm frame, built the same way as Nam's baked one.
        private bool PalmFrame(Transform hand, out Quaternion palm)
        {
            palm = Quaternion.identity;
            var middle = actor.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            var index = actor.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
            var little = actor.GetBoneTransform(HumanBodyBones.LeftLittleProximal);
            if (hand == null || middle == null || index == null || little == null) return false;
            var along = middle.position - hand.position;
            palm = Quaternion.LookRotation(along, Vector3.Cross(along, index.position - little.position));
            return true;
        }
        private static Vector3 LeftPalm(Transform hand)
        {
            foreach (Transform child in hand)
                if (child.name.EndsWith("End", System.StringComparison.OrdinalIgnoreCase)) return Vector3.Lerp(hand.position, child.position, .45f);
            return hand.position;
        }
        private void OnDestroy() { if (combat != null) combat.Attacked -= OnAttack; }
    }
}
