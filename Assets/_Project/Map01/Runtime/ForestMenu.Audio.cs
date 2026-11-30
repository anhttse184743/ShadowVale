using UnityEngine;
using UnityEngine.SceneManagement;
using ShadowVale.Bootstrap;
namespace ShadowVale.Map01
{
    public sealed partial class ForestMenu
    {
        AudioSource titleMusic;
        void StopTitleMusic(){if(titleMusic!=null)titleMusic.Stop();}
        void TickTitleMusic()
        {
            bool play=SceneManager.GetActiveScene().name==GameBootstrap.MenuScene&&!HasGameplay&&visible&&!loading&&(intro==null||!intro.Active)&&!GameCredits.Rolling;
            if(!play){StopTitleMusic();return;}
            if(titleMusic==null){
                var clip=Resources.Load<AudioClip>("Menu/Music");if(clip==null)return;
                titleMusic=gameObject.AddComponent<AudioSource>();titleMusic.clip=clip;titleMusic.playOnAwake=false;
                titleMusic.loop=true;titleMusic.spatialBlend=0;titleMusic.volume=.38f;titleMusic.ignoreListenerPause=true;
            }
            if(!titleMusic.isPlaying)titleMusic.Play();
        }
    }
}
