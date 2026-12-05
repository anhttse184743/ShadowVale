using UnityEngine;
namespace ShadowVale.Map01
{
    public sealed partial class ForestMenu
    {
        AudioSource titleMusic;
        void StopTitleMusic(){if(titleMusic!=null)titleMusic.Stop();}
        void TickTitleMusic()
        {
            if(!ShowingTitle){StopTitleMusic();return;}
            if(titleMusic==null){
                var clip=Resources.Load<AudioClip>("Menu/Music");if(clip==null)return;
                titleMusic=gameObject.AddComponent<AudioSource>();titleMusic.clip=clip;titleMusic.playOnAwake=false;
                titleMusic.loop=true;titleMusic.spatialBlend=0;titleMusic.volume=.38f;titleMusic.ignoreListenerPause=true;
            }
            if(!titleMusic.isPlaying)titleMusic.Play();
        }
    }
}
