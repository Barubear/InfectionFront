using UnityEngine;
public partial class InfectionFrontGame {
 AudioSource interfaceSource,combatSource;
 float musicVolume=.3f,effectsVolume=.65f;bool audioPanel,audioWasPaused;
 void InitializeAudio(){
  musicVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("IF.MusicVolume",.3f));effectsVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("IF.EffectsVolume",.65f));
  audioSource.playOnAwake=false;audioSource.spatialBlend=0;audioSource.volume=effectsVolume;
  if(FindFirstObjectByType<AudioListener>()==null)gameObject.AddComponent<AudioListener>();
  interfaceSource=gameObject.AddComponent<AudioSource>();combatSource=gameObject.AddComponent<AudioSource>();
  ConfigureMusic(interfaceSource,art?(art.interfaceMusic?art.interfaceMusic:art.music):null);
  ConfigureMusic(combatSource,art?art.combatMusic:null);
 }
 void ConfigureMusic(AudioSource source,AudioClip clip){source.clip=clip;source.loop=true;source.playOnAwake=false;source.spatialBlend=0;source.volume=0;if(clip)source.Play();}
 void UpdateAudio(){
  if(!interfaceSource||!combatSource)return;
  bool battle=screen==Screen.Battle;float volume=musicVolume*(paused&&battle?.4f:1f);
  interfaceSource.volume=Mathf.MoveTowards(interfaceSource.volume,battle?0:volume,Time.unscaledDeltaTime*.6f);
  combatSource.volume=Mathf.MoveTowards(combatSource.volume,battle?volume:0,Time.unscaledDeltaTime*.6f);
  audioSource.volume=effectsVolume;
 }
 void DrawAudioSettings(){
  if(!tutorialOpen&&!developerPanel){Rect button=screen==Screen.Battle?new Rect(610,10,105,36):new Rect(650,490,130,36);
   if(Button(button.x,button.y,button.width,"声音设置")){audioWasPaused=paused;audioPanel=true;if(screen==Screen.Battle)paused=true;}
  }
  if(audioPanel)GUI.ModalWindow(8103,new Rect(255,120,450,300),AudioWindow,"声音设置");
 }
 void AudioWindow(int id){
  Box(3,25,444,272,new Color(.012f,.018f,.022f,.98f));
  GUI.Label(new Rect(25,45,380,30),"背景音乐     "+Mathf.RoundToInt(musicVolume*100)+"%",label);
  float music=GUI.HorizontalSlider(new Rect(30,86,385,24),musicVolume,0,1);
  GUI.Label(new Rect(25,120,380,30),"效果音          "+Mathf.RoundToInt(effectsVolume*100)+"%",label);
  float effects=GUI.HorizontalSlider(new Rect(30,161,385,24),effectsVolume,0,1);
  if(music!=musicVolume||effects!=effectsVolume){musicVolume=music;effectsVolume=effects;audioSource.volume=effectsVolume;PlayerPrefs.SetFloat("IF.MusicVolume",musicVolume);PlayerPrefs.SetFloat("IF.EffectsVolume",effectsVolume);}
  if(Button(25,210,120,"试听效果音"))Sound(art?art.rifle:null);
  if(Button(160,210,120,"恢复默认")){musicVolume=.3f;effectsVolume=.65f;audioSource.volume=effectsVolume;PlayerPrefs.SetFloat("IF.MusicVolume",musicVolume);PlayerPrefs.SetFloat("IF.EffectsVolume",effectsVolume);}
  if(Button(295,210,125,"关闭")){audioPanel=false;PlayerPrefs.Save();if(screen==Screen.Battle){paused=audioWasPaused;accumulator=0;}}
  GUI.Label(new Rect(25,260,390,25),"拖至0即可静音，设置会自动保存。",small);
 }

}
