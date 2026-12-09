using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Entire prototype is engine drawn. Assign this optional catalog to replace placeholders.
public partial class InfectionFrontGame : MonoBehaviour {
 [SerializeField] InfectionFrontArt art;
 [SerializeField] Rect movementBounds=new Rect(20,20,920,500);
 [SerializeField] Vector2 cameraDeadZone=new Vector2(200,120);
 [SerializeField] float cameraFollowSpeed=7f;
 [SerializeField] float battleBackgroundScale=1.75f;
 Vector2 cameraOffset;

 const int NodeCount=15; Vector2[] cityPositions; List<int>[] cityLinks;
 class MapChange { public int node,from,to; public List<int> sources=new List<int>(); public string reason; }
 readonly HashSet<int> redRoads=new HashSet<int>();
 int RoadKey(int a,int b){return Math.Min(a,b)*NodeCount+Math.Max(a,b);}
 readonly List<MapChange> replay=new List<MapChange>();int[] replayLevels;List<int>[] spreadSources;int replayIndex;float replayTime;
 const float ReplayLineTime=.6f,ReplayNodeTime=.7f;
 bool ReplayDone {get{return replayIndex>=replay.Count;}}
 enum Screen { Menu, Map, Battle, Result }
 bool developerPanel;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
 bool devMinimumDifficulty,devGuaranteedBoss;
#else
 const bool devMinimumDifficulty=false,devGuaranteedBoss=false;
#endif
 bool upgradesOpen,nodePopup; float sidebarProgress; Vector2 reportScroll; GUIStyle nodeNumber;
 Screen screen; bool paused, ended, met; int[] grid,naturalGrowthTurns; float[] transmissionFactor; bool[] bossAlive,bossKilled,bossPrev;
 int selected,turn,level=1,points,kills,weapon,stable; float hp=80,maxHp=80,speed=180,rifleDamage=18,shotDamage=9;
 float hurtVignette; const float HurtVignetteDuration=.65f;
 float remaining,spawn,fire,dashCooldown,dashTime,invincible,accumulator; int difficulty,entryLevel,target,battleInfected; float xp,earned;
 const float DifficultyScale=1.4f; float battleDifficultyScale=1; float worldHealth=1,worldDamage=1,worldSpeed=1;
 public const float HealthPerInfected=.04f,DamagePerInfected=.03f,SpeedPerInfected=.01f;
 int[] reloadUpgrades=new int[2];
 static readonly float[] ClearHealPercent={0,.2f,.35f,.5f,.7f};
 float[] reloading=new float[2]; int[] ammo=new int[2],reserve=new int[2]; Vector2 player,aim,dashDirection,mouseAim; string result="",terminal="";
 struct DecorPlacement { public Sprite sprite; public Rect rect; }
 readonly List<DecorPlacement> decor=new List<DecorPlacement>();
 readonly List<Enemy> enemies=new List<Enemy>(); readonly List<Bullet> bullets=new List<Bullet>();
 GUISkin runtimeSkin;
 AudioSource audioSource; Texture2D white,bossRing; GUIStyle title,label,small; 
 bool waitForFireRelease;Transform weaponRoot;
 class VisualFX {public Transform attachment;public Sprite[] frames;public Vector2 position;public float age,duration,size,angle;}
 readonly List<VisualFX> visualFX=new List<VisualFX>();float animationClock,playerHurtTime;bool playerMoving;string playerAction="";
 void Effect(Sprite[] frames,Vector2 position,float duration,float size,float angle=0){if(frames!=null&&frames.Length>0)visualFX.Add(new VisualFX{frames=frames,position=position,duration=duration,size=size,angle=angle});}
 void DrawSprite(Sprite sprite,Vector2 center,float height,bool flip=false,float angle=0,Vector4 crop=default(Vector4)){
  if(!sprite)return;height*=1.75f;Rect r=sprite.textureRect;if(crop.z>0&&crop.w>0)r=new Rect(r.x+crop.x*r.width,r.y+crop.y*r.height,r.width*crop.z,r.height*crop.w);float width=height*r.width/r.height;
  Matrix4x4 old=GUI.matrix;GUI.matrix=old*Matrix4x4.Translate(new Vector3(center.x,center.y,0))*Matrix4x4.Rotate(Quaternion.Euler(0,0,angle))*Matrix4x4.Scale(new Vector3(flip?-1:1,1,1));
  GUI.DrawTextureWithTexCoords(new Rect(-width/2,-height/2,width,height),sprite.texture,new Rect(r.x/sprite.texture.width,r.y/sprite.texture.height,r.width/sprite.texture.width,r.height/sprite.texture.height),true);GUI.matrix=old;
 }
 void DrawVisualFX(){UpdateWeaponPose();foreach(var fx in visualFX){int frame=Mathf.Min(fx.frames.Length-1,(int)(fx.age/fx.duration*fx.frames.Length));Vector4 crop=art?(fx.frames==art.fxDash?art.fxDashCrop:fx.frames==art.fxLevelUp?art.fxLevelUpCrop:Vector4.zero):Vector4.zero;DrawSprite(fx.frames[frame],fx.attachment?(Vector2)fx.attachment.position:fx.position,fx.size,false,fx.attachment?fx.attachment.eulerAngles.z:fx.angle,crop);}}
 void UpdateWeaponPose(){
  if(!weaponRoot){var root=new GameObject("PlayerWeapon");weaponRoot=root.transform;weaponRoot.SetParent(transform,false);}
  weaponRoot.position=new Vector3(WeaponPivot().x,WeaponPivot().y,0);weaponRoot.rotation=Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg);
 }
 void MuzzleEffect(){
  Sprite[] frames=art?(weapon==0?art.fxRifleMuzzle:art.fxShotgunMuzzle):null;if(frames==null||frames.Length==0)return;
  UpdateWeaponPose();var flash=new GameObject("MuzzleFlash");flash.transform.SetParent(weaponRoot,false);flash.transform.localPosition=new Vector3(38,0,0);
  visualFX.Add(new VisualFX{frames=frames,attachment=flash.transform,duration=.16f,size=26});
 }
 Vector2 WeaponPivot(){return player+new Vector2(0,-41);}
 void DrawPlayer(){
  Sprite[] frames=art?(dashTime>0?art.playerRun:playerHurtTime>0?art.playerHurt:playerMoving?art.playerWalk:art.playerIdle):null;
  string action=dashTime>0?"run":playerHurtTime>0?"hurt":playerMoving?"walk":"idle";
  if(frames!=null&&frames.Length>0){int frame=(int)(animationClock*(action=="run"?18:action=="walk"?10:action=="hurt"?12:6))%frames.Length;DrawSprite(frames[frame],player+new Vector2(0,-26),48,aim.x<0);}else Actor(player,14,Color.cyan,art?art.player:null);
  Vector2 direction=aim;Vector2 center=WeaponPivot();Matrix4x4 old=GUI.matrix;
  GUI.matrix=old*Matrix4x4.Translate(new Vector3(center.x,center.y,0))*Matrix4x4.Rotate(Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg))*Matrix4x4.Scale(new Vector3(1,direction.x<0?-1:1,1));
  UIIcon(weapon==0?4:5,new Rect(-29,-14,66.5f,28));GUI.matrix=old;

 }
 class Enemy { public Vector2 p,knockDirection; public int type,attackState;public bool hitDone; public float hp,max,speed,attack,flash,charge,stop,knock,phaseTime,animTime,deadTime; }
 Sprite[][] commonFrames,runnerFrames;
 void DrawCommon(Enemy e){
  if(commonFrames==null&&art)commonFrames=new Sprite[][]{art.commonIdle,art.commonWalk,art.commonAttack,art.commonHurt,art.commonDead};
  if(e.type==1&&runnerFrames==null&&art&&art.runnerAnimationSheets!=null){runnerFrames=new Sprite[5][];for(int k=0;k<5;k++){var sheet=art.runnerAnimationSheets[k];if(!sheet)continue;runnerFrames[k]=new Sprite[sheet.width/128];for(int j=0;j<runnerFrames[k].Length;j++)runnerFrames[k][j]=Sprite.Create(sheet,new Rect(j*128,0,128,128),new Vector2(.5f,.5f),100);}}
  var animationFrames=e.type==1?runnerFrames:commonFrames;
  int action=e.hp<=0?4:e.flash>0?3:e.attackState==1?2:e.attackState==2||e.knock>0?0:1;
  if(animationFrames==null||animationFrames[action]==null||animationFrames[action].Length==0){Actor(e.p,13,Color.green,art?art.common:null);return;}
  var frames=animationFrames[action];float t=action==4?e.deadTime:action==2?e.phaseTime:e.animTime;int frame=action==4?Mathf.Min(frames.Length-1,(int)(t*10)):action==2?Mathf.Min(frames.Length-1,(int)(t/(e.type==2?.7f:e.type==1?.32f:.42f)*frames.Length)):(int)(t*(e.type==1?14:10))%frames.Length;
  // Use the full authored cell rather than textureRect's trimmed mesh bounds.
  Sprite sprite=frames[frame];Rect r=sprite.rect;float scale=1.125f;Vector2 center=e.p+new Vector2(0,-48);
  Matrix4x4 old=GUI.matrix;GUI.matrix=old*Matrix4x4.Translate(new Vector3(center.x,center.y,0))*Matrix4x4.Scale(new Vector3(player.x<e.p.x?-1:1,1,1));
  GUI.DrawTextureWithTexCoords(new Rect(-r.width*scale/2,-r.height*scale/2,r.width*scale,r.height*scale),sprite.texture,new Rect(r.x/sprite.texture.width,r.y/sprite.texture.height,r.width/sprite.texture.width,r.height/sprite.texture.height),true);GUI.matrix=old;
 }
 void DrawHeavy(Enemy e){
  Sprite[] frames=art?(e.hp<=0?art.heavyDead:e.attackState==1?art.heavyAttack:e.attackState==2||e.stop>0?art.heavyIdle:art.heavyWalk):null;
  if(frames==null||frames.Length==0){Actor(e.p,20,Color.gray,art?art.heavy:null);return;}
  int frame=e.hp<=0?Mathf.Min(frames.Length-1,(int)(e.deadTime/.8f*frames.Length)):e.attackState==1?Mathf.Min(frames.Length-1,(int)(e.phaseTime/.7f*frames.Length)):(int)(e.animTime*8)%frames.Length;
  Sprite sprite=frames[frame];Rect r=sprite.rect;const float scale=.78f;Vector2 center=e.p+new Vector2(0,14-r.height*scale/2);
  Matrix4x4 old=GUI.matrix;GUI.matrix=old*Matrix4x4.Translate(new Vector3(center.x,center.y,0))*Matrix4x4.Scale(new Vector3(player.x<e.p.x?-1:1,1,1));
  GUI.DrawTextureWithTexCoords(new Rect(-r.width*scale/2,-r.height*scale/2,r.width*scale,r.height*scale),sprite.texture,new Rect(r.x/sprite.texture.width,r.y/sprite.texture.height,r.width/sprite.texture.width,r.height/sprite.texture.height),true);GUI.matrix=old;
 }
 void DrawBoss(Enemy e){
 Sprite[] frames=art?(e.hp<=0?art.bossDead:e.flash>0?art.bossHurt:e.attackState==1?art.bossAttack:e.attackState==2?art.bossIdle:art.bossRun):null;
 if(frames==null||frames.Length==0){Actor(e.p,30,Color.red,art?art.boss:null);return;}
 float clock=e.hp<=0?e.deadTime:e.attackState==1?e.phaseTime:e.animTime;
 int frame=e.hp<=0?Mathf.Min(frames.Length-1,(int)(clock/1.3f*frames.Length)):e.flash>0?Mathf.Min(frames.Length-1,(int)((.1f-e.flash)/.1f*frames.Length)):e.attackState==1?Mathf.Min(frames.Length-1,(int)(clock/.65f*frames.Length)):(int)(clock*10)%frames.Length;
 Sprite sprite=frames[Mathf.Max(0,frame)];Rect r=sprite.rect;const float scale=.9f;Vector2 center=e.p+new Vector2(0,24-r.height*scale/2);
 Matrix4x4 old=GUI.matrix;GUI.matrix=old*Matrix4x4.Translate(new Vector3(center.x,center.y,0))*Matrix4x4.Scale(new Vector3(player.x<e.p.x?-1:1,1,1));
 GUI.DrawTextureWithTexCoords(new Rect(-r.width*scale/2,-r.height*scale/2,r.width*scale,r.height*scale),sprite.texture,new Rect(r.x/sprite.texture.width,r.y/sprite.texture.height,r.width/sprite.texture.width,r.height/sprite.texture.height),true);GUI.matrix=old;
 }
 void DrawBossTop(Enemy e){
 if(!bossRing){bossRing=new Texture2D(96,96,TextureFormat.RGBA32,false);var pixels=new Color[96*96];for(int y=0;y<96;y++)for(int x=0;x<96;x++){float r=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(48,48));pixels[y*96+x]=new Color(1,.08f,.04f,Mathf.Clamp01(1-Mathf.Abs(r-43)/3)*.9f);}bossRing.SetPixels(pixels);bossRing.Apply();}
 GUI.DrawTexture(new Rect(e.p.x-52,e.p.y-12,104,34),bossRing);
 DrawBoss(e);
 if(e.hp>0){Box(e.p.x-38,e.p.y-158,76,5,Color.black);Box(e.p.x-38,e.p.y-158,76*e.hp/e.max,5,Color.red);if(art&&art.bossMark)GUI.DrawTexture(new Rect(e.p.x-27,e.p.y-217,54,54),art.bossMark,ScaleMode.ScaleToFit);}
 }
 void TickBoss(Enemy e,float dt,bool dashProtected){
 e.animTime+=dt;e.flash-=dt;e.attack-=dt;e.charge+=dt;if(e.hp<=0){e.deadTime+=dt;return;}
 if(e.attackState==1){e.phaseTime+=dt;if(!e.hitDone&&e.phaseTime>=.3f){e.hitDone=true;if(Vector2.Distance(player,e.p)<=90&&invincible<=0&&!dashProtected)DamagePlayer(25*worldDamage);}if(e.phaseTime>=.65f){e.attackState=2;e.phaseTime=0;}}
 else if(e.attackState==2){e.phaseTime+=dt;if(e.phaseTime>=.5f){e.attackState=0;e.phaseTime=0;}}
 else if(Vector2.Distance(player,e.p)<=72&&e.attack<=0){e.attackState=1;e.phaseTime=0;e.hitDone=false;e.attack=1.4f;}
 else e.p+=(player-e.p).normalized*e.speed*(e.charge%1.4f<.25f?3.5f:1)*dt;
 e.p=ClampToGround(e.p,30);
 }
 void DamagePlayer(float damage){
  hp-=damage;invincible=.5f;hurtVignette=HurtVignetteDuration;playerHurtTime=.22f;Sound(art?art.hurt:null);if(hp<=0){hp=0;Finish(true);}
 }
 void TickCommon(Enemy e,float dt,bool dashProtected){
  e.animTime+=dt;e.attack-=dt;e.flash-=dt;
  if(e.hp<=0){e.deadTime+=dt;return;}
  if(e.knock>0){float step=Mathf.Min(dt,e.knock);e.p+=e.knockDirection*(ShotgunKnockbackDistance/ShotgunKnockbackTime)*step;e.knock=Mathf.Max(0,e.knock-dt);e.attackState=0;e.phaseTime=0;}
  else if(e.type==2&&e.stop>0){e.stop=Mathf.Max(0,e.stop-dt);}
  else if(e.attackState==1){
   e.phaseTime+=dt;
   if(!e.hitDone&&e.phaseTime>=(e.type==2?.29f:e.type==1?.16f:.21f)){e.hitDone=true;if(Vector2.Distance(player,e.p)<=52&&invincible<=0&&!dashProtected)DamagePlayer((e.type==2?20:e.type==1?8:10)*worldDamage);}
   if(e.phaseTime>=(e.type==2?.7f:e.type==1?.32f:.42f)){e.attackState=e.type==1?0:2;e.phaseTime=0;}
  }else if(e.attackState==2){e.phaseTime+=dt;if(e.phaseTime>=(e.type==2?.8f:.4f)){e.attackState=0;e.phaseTime=0;}}
  else if(Vector2.Distance(player,e.p)<=44&&e.attack<=0){e.attackState=1;e.phaseTime=0;e.hitDone=false;e.attack=e.type==1?.75f:1;Sound(art?(e.type==1?art.runnerAttack:e.type==2?art.heavyAttackSound:null):null);}
  else e.p+=(player-e.p).normalized*e.speed*dt;
  e.p=ClampToGround(e.p,e.type==2?20:13);
 }
 class Bullet { public Vector2 p,v; public float distance,damage; public bool shotgun; }
 // Per-neighbor transmission chance, indexed by source infection level.
 public const float Level1SpreadChance=.03f,Level2SpreadChance=.4f,Level3TwoTargetsChance=.4f;
 public const float ShotgunKnockbackDistance=45f,ShotgunKnockbackTime=.15f,HeavyStopTime=.3f;
 static readonly float[] times={0,30,32,34,36},intervals={0,1.15f,.82f,.58f,.43f},multipliers={0,1.05f,1.15f,1.4f,1.7f},speeds={0,1.02f,1.07f,1.16f,1.23f},damageMultipliers={0,1,1.05f,1.12f,1.2f};
 static readonly int[] targets={0,10,15,21,26},caps={0,15,20,25,30},mag={20,6};
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Bootstrap(){if(FindFirstObjectByType<InfectionFrontGame>()==null)new GameObject("Infection Front Runtime").AddComponent<InfectionFrontGame>();}
 void Awake(){white=Texture2D.whiteTexture; audioSource=gameObject.AddComponent<AudioSource>(); art=art?art:Resources.Load<InfectionFrontArt>("InfectionFrontArt"); InitializeAudio(); Reset();screen=Screen.Menu;}
 void Sound(AudioClip clip){if(clip&&effectsVolume>0)audioSource.PlayOneShot(clip);}
 void Reset(){endingPresented=false;endingDelay=0;redRoads.Clear();RandomizeCities();grid=CreateRandomGrid();naturalGrowthTurns=new int[NodeCount];transmissionFactor=new float[NodeCount];for(int i=0;i<NodeCount;i++)transmissionFactor[i]=1;bossAlive=new bool[NodeCount];bossKilled=new bool[NodeCount];bossPrev=new bool[NodeCount];turn=0;level=1;xp=0;points=stable=0;hp=maxHp=80;speed=180;rifleDamage=18;shotDamage=9;Array.Clear(reloadUpgrades,0,2);terminal="";selected=Array.FindIndex(grid,x=>x>0);Edges();screen=Screen.Map;paused=false;upgradesOpen=nodePopup=false;sidebarProgress=0;}
 public List<int> Neighbors(int i){return new List<int>(cityLinks[i]);}
 void SampleCities(){
  cityPositions=new Vector2[NodeCount];cityLinks=new List<int>[NodeCount];
  // Sample the whole region, with separation measured in the narrowest map layout.
  for(int i=0;i<NodeCount;i++){
   cityLinks[i]=new List<int>();Vector2 best=Vector2.zero;float clearance=-1;
   for(int attempt=0;attempt<256;attempt++){
    Vector2 sample=new Vector2(UnityEngine.Random.Range(.075f,.925f),UnityEngine.Random.Range(.09f,.91f));
    float distance=10000;for(int j=0;j<i;j++)distance=Mathf.Min(distance,Vector2.Scale(sample-cityPositions[j],new Vector2(510,325)).magnitude);
    if(distance>clearance){clearance=distance;best=sample;}
    if(distance>=90&&attempt>12)break;
   }
   cityPositions[i]=best;
  }
 }
 static float Cross(Vector2 a,Vector2 b,Vector2 c){return (b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);}
 bool CanLink(int a,int b){
  if(a==b||cityLinks[a].Count>=4||cityLinks[b].Count>=4||cityLinks[a].Contains(b))return false;
  Vector2 p=cityPositions[a],q=cityPositions[b];
  for(int i=0;i<NodeCount;i++)foreach(int j in cityLinks[i]){
   if(j<i||i==a||i==b||j==a||j==b)continue;
   if(Cross(p,q,cityPositions[i])*Cross(p,q,cityPositions[j])<=0&&Cross(cityPositions[i],cityPositions[j],p)*Cross(cityPositions[i],cityPositions[j],q)<=0)return false;
  }
  Vector2 start=Vector2.Scale(p,new Vector2(510,325)),end=Vector2.Scale(q,new Vector2(510,325)),delta=end-start;
  for(int i=0;i<NodeCount;i++)if(i!=a&&i!=b){Vector2 c=Vector2.Scale(cityPositions[i],new Vector2(510,325));float t=Mathf.Clamp01(Vector2.Dot(c-start,delta)/delta.sqrMagnitude);if(Vector2.Distance(c,start+t*delta)<42)return false;}
  return true;
 }
 void Link(int a,int b){cityLinks[a].Add(b);cityLinks[b].Add(a);}
 void RandomizeCities(){
  for(int attempt=0;attempt<200;attempt++){
   SampleCities();var reached=new HashSet<int>{UnityEngine.Random.Range(0,NodeCount)};
   while(reached.Count<NodeCount){
    int a=-1,b=-1;float best=float.MaxValue;
    foreach(int i in reached)for(int j=0;j<NodeCount;j++)if(!reached.Contains(j)&&CanLink(i,j)){
     float cost=Vector2.Scale(cityPositions[i]-cityPositions[j],new Vector2(510,325)).magnitude*UnityEngine.Random.Range(.85f,1.15f);
     if(cost<best){best=cost;a=i;b=j;}
    }
    if(a<0)break;Link(a,b);reached.Add(b);
   }
   if(reached.Count!=NodeCount)continue;
   for(int step=0;step<NodeCount*2;step++){
    int a=-1,b=-1;float best=float.MaxValue;
    for(int i=0;i<NodeCount;i++)for(int j=i+1;j<NodeCount;j++)if(CanLink(i,j)){
     float cost=Vector2.Distance(cityPositions[i],cityPositions[j])+(cityLinks[i].Count==1||cityLinks[j].Count==1?-10:0);
     if(cost<best){best=cost;a=i;b=j;}
    }
    if(a<0)break;Link(a,b);
   }
   int leaves=0,hubs=0;foreach(var links in cityLinks){if(links.Count==1)leaves++;if(links.Count>=3)hubs++;}
   if(leaves<=2&&hubs>=3){ValidateCityNetwork();return;}
  }
  // Bounded fallback: two nested, connected rings; no leaves, crossings or degree > 4.
  cityPositions=new Vector2[NodeCount];cityLinks=new List<int>[NodeCount];float angle=UnityEngine.Random.Range(0f,Mathf.PI*2);
  for(int i=0;i<NodeCount;i++){cityLinks[i]=new List<int>();float theta=angle+(i<10?i*Mathf.PI/5:(i-10)*Mathf.PI*2/5);float radius=i<10?.43f:.19f;cityPositions[i]=new Vector2(.5f+Mathf.Cos(theta)*radius,.5f+Mathf.Sin(theta)*radius);}
  for(int i=0;i<10;i++)Link(i,(i+1)%10);for(int i=0;i<5;i++){Link(10+i,10+(i+1)%5);Link(10+i,i*2);}ValidateCityNetwork();
 }
 void ValidateCityNetwork(){
  var visited=new HashSet<int>();var pending=new Stack<int>();pending.Push(0);
  while(pending.Count>0){int i=pending.Pop();if(!visited.Add(i))continue;foreach(int j in cityLinks[i])pending.Push(j);}
  Debug.Assert(visited.Count==NodeCount,"City network must be connected");int leaves=0;foreach(var links in cityLinks)if(links.Count==1)leaves++;Debug.Assert(leaves<=2,"At most two leaf cities");
  for(int i=0;i<NodeCount;i++){Debug.Assert(cityLinks[i].Count>=1&&cityLinks[i].Count<=4,"City degree must be 1–4");foreach(int j in cityLinks[i])Debug.Assert(i!=j&&cityLinks[j].Contains(i),"City edges must be symmetric");}
 }
 Vector2 CityCenter(int index,float width){var p=cityPositions[index];return new Vector2(30+p.x*width,105+p.y*325);}
 Rect CityPopup(int index,float width){Vector2 p=CityCenter(index,width);return new Rect(Mathf.Clamp(p.x-84,25,Mathf.Max(25,30+width-168)),Mathf.Clamp(p.y-90,82,398),168,42);}
 void DrawConnection(Vector2 a,Vector2 b,float radius,bool infected=false){
  Vector2 direction=(b-a).normalized;a+=direction*radius;b-=direction*radius;float length=Vector2.Distance(a,b);if(length<1)return;
  Matrix4x4 previous=GUI.matrix;GUI.matrix=previous*Matrix4x4.Translate(new Vector3(a.x,a.y,0))*Matrix4x4.Rotate(Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg));
  if(infected&&art&&art.infectionFrames!=null&&art.infectionFrames.Length>0){int f=art.infectionFrames.Length-1;Vector4 uv=art.infectionFrameUV[f];GUI.DrawTextureWithTexCoords(new Rect(0,-4,length,8),art.infectionFrames[f],new Rect(uv.x,uv.y,uv.z,uv.w),true);}else if(art&&art.connection){Vector4 uv=art.connectionUV;GUI.DrawTextureWithTexCoords(new Rect(0,-3,length,6),art.connection,new Rect(uv.x,uv.y,uv.z,uv.w),true);}else Box(0,-2,length,4,Color.gray);GUI.matrix=previous;
 }
 public int[] CreateRandomGrid(){
  // Four infected districts: at least one level 1 and at most one level 4.
  var levels=new int[NodeCount];var positions=new int[NodeCount];for(int i=0;i<NodeCount;i++)positions[i]=i;
  for(int i=NodeCount-1;i>0;i--){int j=UnityEngine.Random.Range(0,i+1);int temp=positions[i];positions[i]=positions[j];positions[j]=temp;}
  levels[positions[0]]=1;
  if(UnityEngine.Random.value<.5f){levels[positions[1]]=4;levels[positions[2]]=UnityEngine.Random.Range(1,4);levels[positions[3]]=UnityEngine.Random.Range(1,4);}
  else{levels[positions[1]]=3;levels[positions[2]]=3;levels[positions[3]]=UnityEngine.Random.Range(1,3);}
  // Relocate every initial high-level infection to a degree-3/4 city.
  for(int i=0;i<NodeCount;i++)if(levels[i]>=3&&cityLinks[i].Count<3){
   var eligible=new List<int>();for(int j=0;j<NodeCount;j++)if(cityLinks[j].Count>=3&&levels[j]<3)eligible.Add(j);
   int target=eligible[UnityEngine.Random.Range(0,eligible.Count)];int temp=levels[target];levels[target]=levels[i];levels[i]=temp;
  }
  return levels;
 }
 public int[] Spread(int[] old){return Spread(old,()=>UnityEngine.Random.value);}
 public int[] Spread(int[] old,Func<float> roll,int protectedNode=-1){
  var next=(int[])old.Clone();spreadSources=new List<int>[NodeCount];for(int i=0;i<NodeCount;i++)spreadSources[i]=new List<int>();
  // Two or more adjacent level-1 districts form one additional 50% pressure check.
  for(int i=0;i<NodeCount;i++){
   if(i==protectedNode||old[i]!=0||next[i]>old[i])continue;
   int light=0;float lightFactor=0;foreach(int j in Neighbors(i))if(j!=protectedNode&&old[j]==1){light++;lightFactor+=transmissionFactor[j];}
   if(light>=2&&roll()<Level2SpreadChance*(lightFactor/light)){next[i]=old[i]+1;foreach(int j in Neighbors(i))if(j!=protectedNode&&old[j]==1&&spreadSources[i].Count<2)spreadSources[i].Add(j);}
  }
  var order=new List<int>();for(int i=0;i<NodeCount;i++)order.Add(i);order.Sort((a,b)=>{int c=old[a].CompareTo(old[b]);return c!=0?c:a.CompareTo(b);});
  foreach(int source in order){
   if(old[source]<1||source==protectedNode)continue;
   var candidates=Neighbors(source);candidates.RemoveAll(i=>old[i]>=old[source]||i==protectedNode||next[i]>old[i]);
   // Randomly choose at most two targets before probability rolls; no directional bias.
   for(int k=candidates.Count-1;k>0;k--){int j=Math.Min(k,(int)(roll()*(k+1)));int temp=candidates[k];candidates[k]=candidates[j];candidates[j]=temp;}
   int count=old[source]==4?2:old[source]==3?(roll()<Level3TwoTargetsChance?2:1):(roll()<(old[source]==2?Level2SpreadChance:Level1SpreadChance)?1:0);
   for(int k=0;k<Math.Min(count,candidates.Count);k++){
    int targetIndex=candidates[k];if(transmissionFactor[source]<1&&roll()>=transmissionFactor[source])continue;
    next[targetIndex]=old[targetIndex]+1;if(spreadSources[targetIndex].Count==0)spreadSources[targetIndex].Add(source);
   }
  }
  return next;
 }
 void Edges(){for(int i=0;i<NodeCount;i++){bool condition=grid[i]==4;foreach(int j in Neighbors(i))condition &= grid[j]==4;if(!condition)bossAlive[i]=false;else if(!bossPrev[i]&&!bossKilled[i])bossAlive[i]=UnityEngine.Random.value<.2f;bossPrev[i]=condition;}}
 void StartBattle(){waitForFireRelease=true;entryLevel=grid[selected];if(entryLevel==0)return;difficulty=devMinimumDifficulty?1:entryLevel;battleInfected=Array.FindAll(grid,x=>x>0).Length;worldHealth=1+HealthPerInfected*battleInfected;worldDamage=(1+DamagePerInfected*battleInfected)*damageMultipliers[difficulty];worldSpeed=1+SpeedPerInfected*battleInfected;battleDifficultyScale=devMinimumDifficulty?1:DifficultyScale;worldHealth*=battleDifficultyScale;worldDamage*=battleDifficultyScale;if(devMinimumDifficulty)worldHealth=worldDamage=worldSpeed=1;remaining=times[difficulty];target=targets[difficulty];kills=0;earned=0;ended=met=paused=false;spawn=fire=dashCooldown=dashTime=invincible=hurtVignette=0;player=new Vector2(480,270);cameraOffset=Vector2.zero;aim=Vector2.right;weapon=0;for(int i=0;i<2;i++){ammo[i]=mag[i];reserve[i]=mag[i]*4;reloading[i]=0;}enemies.Clear();bullets.Clear();foreach(var fx in visualFX)if(fx.attachment)Destroy(fx.attachment.gameObject);visualFX.Clear();animationClock=playerHurtTime=0;playerAction="";BuildDecor();if(bossAlive[selected]||(devGuaranteedBoss&&entryLevel==4&&!bossKilled[selected]))Spawn(3);screen=Screen.Battle;}
 void BuildDecor(){
 decor.Clear();if(!art||art.battleDecor==null||art.battleDecor.Length==0)return;
 int count=UnityEngine.Random.Range(10,17);
 for(int i=0;i<count;i++){var sprite=art.battleDecor[UnityEngine.Random.Range(0,art.battleDecor.Length)];if(!sprite)continue;float h=UnityEngine.Random.Range(50f,90f),w=h*sprite.rect.width/sprite.rect.height;decor.Add(new DecorPlacement{sprite=sprite,rect=new Rect(UnityEngine.Random.Range(15f,945f-w),UnityEngine.Random.Range(70f,465f-h),w,h)});}
 }
 void DrawDecor(){foreach(var d in decor){var t=d.sprite.texture;var r=d.sprite.textureRect;GUI.DrawTextureWithTexCoords(d.rect,t,new Rect(r.x/t.width,r.y/t.height,r.width/t.width,r.height/t.height),true);}}
 Texture2D BattleGround(){if(art&&art.battleGrounds!=null&&entryLevel>=1&&entryLevel<=art.battleGrounds.Length&&art.battleGrounds[entryLevel-1])return art.battleGrounds[entryLevel-1];return art?art.ground:null;}
 void BeginReplay(int[] before,int local){
 replay.Clear();replayLevels=(int[])before.Clone();replayIndex=0;replayTime=0;
 int start=before[selected];while(start!=local){int next=start+Math.Sign(local-start);replay.Add(new MapChange{node=selected,from=start,to=next,reason=next<start?"清剿 / 感染降低":"行动失败 / 感染加剧"});if(next==0)foreach(int neighbor in Neighbors(selected))if(redRoads.Contains(RoadKey(selected,neighbor)))replay[replay.Count-1].sources.Add(neighbor);start=next;}
 }
 void RecordWorldReplay(int local){
 int localCount=replay.Count;
 for(int i=0;i<NodeCount;i++){int before=i==selected?local:replayLevels[i];if(grid[i]==before)continue;
 var change=new MapChange{node=i,from=before,to=grid[i],reason="自然增长"};if(spreadSources!=null&&spreadSources[i].Count>0){change.sources.AddRange(spreadSources[i]);change.reason="邻接传播";}replay.Add(change);}
 var world=replay.GetRange(localCount,replay.Count-localCount);
 world.Sort((a,b)=>{int sa=a.sources.Count>0?(a.sources[0]==selected?local:replayLevels[a.sources[0]]):a.from;int sb=b.sources.Count>0?(b.sources[0]==selected?local:replayLevels[b.sources[0]]):b.from;int c=sa.CompareTo(sb);return c!=0?c:a.node.CompareTo(b.node);});
 replay.RemoveRange(localCount,replay.Count-localCount);replay.AddRange(world);
 }
 void UpdateReplay(float dt){
 if(ReplayDone)return;replayTime+=dt;
 while(!ReplayDone){var c=replay[replayIndex];float duration=(c.sources.Count>0?ReplayLineTime:0)+ReplayNodeTime;if(replayTime<duration)break;replayTime-=duration;replayLevels[c.node]=c.to;foreach(int source in c.sources){if(c.to==0)redRoads.Remove(RoadKey(source,c.node));else if(c.to>c.from)redRoads.Add(RoadKey(source,c.node));}replayIndex++;}
 }
 Vector2 ReplayPosition(int i){return new Vector2(425+cityPositions[i].x*500,110+cityPositions[i].y*300);}
 void DrawReplay(){
 Rect area=new Rect(410,85,530,350);if(art&&art.strategyBackground)GUI.DrawTexture(area,art.strategyBackground,ScaleMode.ScaleAndCrop);
 for(int i=0;i<NodeCount;i++)foreach(int j in Neighbors(i))if(j>i)DrawConnection(ReplayPosition(i),ReplayPosition(j),23,redRoads.Contains(RoadKey(i,j)));
 MapChange active=ReplayDone?null:replay[replayIndex];float line=active!=null&&active.sources.Count>0?ReplayLineTime:0;
 bool clearing=active!=null&&active.to<active.from;
 float lineClock=clearing?replayTime-ReplayNodeTime:replayTime;
 if(active!=null&&line>0&&lineClock>=0&&lineClock<line&&art&&art.infectionFrames!=null&&art.infectionFrames.Length>0){
  int frame=Mathf.Min(art.infectionFrames.Length-1,(int)(lineClock/line*art.infectionFrames.Length));if(clearing)frame=art.infectionFrames.Length-1-frame;
  foreach(int source in active.sources){Vector2 a=ReplayPosition(source),b=ReplayPosition(active.node),d=(b-a).normalized;a+=d*23;b-=d*23;
   Matrix4x4 old=GUI.matrix;GUI.matrix=old*Matrix4x4.Translate(new Vector3(a.x,a.y,0))*Matrix4x4.Rotate(Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg));
   Vector4 uv=art.infectionFrameUV[frame];GUI.DrawTextureWithTexCoords(new Rect(0,-5,Vector2.Distance(a,b),10),art.infectionFrames[frame],new Rect(uv.x,uv.y,uv.z,uv.w),true);GUI.matrix=old;
  }
 }
 for(int i=0;i<NodeCount;i++){
  Vector2 p=ReplayPosition(i);float size=50;Texture2D texture=art&&art.nodeIcons!=null?art.nodeIcons[replayLevels[i]]:null;int number=replayLevels[i];
  if(active!=null&&active.node==i&&(clearing||replayTime>=line)){float t=Mathf.Clamp01((replayTime-(clearing?0:line))/ReplayNodeTime);size=50+26*Mathf.Sin(t*Mathf.PI);int stage=Math.Min(active.from,active.to),f=Mathf.Min(4,(int)(t*5));if(active.to<active.from)f=4-f;
   if(art&&art.nodeChangeFrames!=null&&stage*5+f<art.nodeChangeFrames.Length)texture=art.nodeChangeFrames[stage*5+f];number=t<.5f?active.from:active.to;}
  if(texture)GUI.DrawTexture(new Rect(p.x-size/2,p.y-size/2,size,size),texture,ScaleMode.ScaleToFit);
  if(ReplayDone&&(bossAlive[i]||(devGuaranteedBoss&&grid[i]==4&&!bossKilled[i]))&&art&&art.bossMark)GUI.DrawTexture(new Rect(p.x+10,p.y-35,32,32),art.bossMark,ScaleMode.ScaleToFit);
  var numberStyle=new GUIStyle(label){fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};numberStyle.normal.textColor=new Color(.48f,.025f,.035f);GUI.Label(new Rect(p.x-20,p.y-18,40,36),number.ToString(),numberStyle);
 }
 Text(425,440,ReplayDone?"区域变化回放完成":("变化 "+(replayIndex+1)+" / "+replay.Count+" · "+active.reason+" · 城市 "+(active.node+1)),small);
 }
 void ResolveWorldGrowth(bool death,int[] previous){
  int[] snapshot=(int[])grid.Clone();
  int[] next=Spread(snapshot,()=>UnityEngine.Random.value,!death&&snapshot[selected]<previous[selected]?selected:-1);
  for(int i=0;i<NodeCount;i++){
   bool survivedHere=i==selected&&!death;
   // A changed infection stage starts a fresh growth cycle.
   if(snapshot[i]!=previous[i])naturalGrowthTurns[i]=0;
   if(snapshot[i]==0||survivedHere){naturalGrowthTurns[i]=0;continue;}
   int period=snapshot[i]<=2?2:snapshot[i]==3?3:4;
   if(snapshot[i]!=3||UnityEngine.Random.value<.3f)naturalGrowthTurns[i]++;
   if(naturalGrowthTurns[i]>=period){naturalGrowthTurns[i]=0;next[i]=Mathf.Max(next[i],Mathf.Min(4,snapshot[i]+1));}
   if(next[i]!=snapshot[i])naturalGrowthTurns[i]=0;
  }
  grid=next;
 }
 void Finish(bool death){if(ended)return;ended=true;endingPresented=false;endingDelay=0;reportScroll=Vector2.zero;if(!death&&!met)transmissionFactor[selected]=Mathf.Max(.2f,transmissionFactor[selected]*.8f);float healed=0;if(!death&&met){float previousHp=hp;hp=Mathf.Min(maxHp,hp+maxHp*ClearHealPercent[entryLevel]);healed=hp-previousHp;}int before=grid[selected];int[] previous=(int[])grid.Clone();grid[selected]=death?Math.Min(4,before+1):met?0:Math.Max(0,before-1);int local=grid[selected];BeginReplay(previous,local);ResolveWorldGrowth(death,previous);RecordWorldReplay(local);int changes=0;bool equal=true;for(int i=0;i<NodeCount;i++){if(grid[i]!=(i==selected?local:previous[i]))changes++;if(grid[i]!=previous[i])equal=false;}stable=equal?stable+1:0;turn++;Edges();terminal=Array.TrueForAll(grid,x=>x==0)?"VICTORY / 全城净化":Array.TrueForAll(grid,x=>x==4)?"DEFEAT / 防线崩溃":"";result=(death?"行动失败":met?"清剿成功":"撤回防线 · 感染抑制")+"\n\n普通击杀  "+kills+"    获得经验  "+earned.ToString("0.#")+"\n节点感染  "+before+" → "+local+" → "+grid[selected]+"    世界增长变化  "+changes+"\n"+(death?"已恢复生命；经验与 Boss 战果保留。":met?"攻略恢复生命 +"+healed.ToString("0.0")+"（最大生命的"+(ClearHealPercent[entryLevel]*100).ToString("0")+"%）":"传播压制：当前传播倍率 "+transmissionFactor[selected].ToString("0.00")+"（本局持续）");if(death)hp=maxHp;screen=Screen.Result;if(death)Sound(art?art.death:null);if(terminal=="")Sound(art?(death?art.defeat:met?art.extraction:art.incomplete):null);}
 public static int ExperienceToNext(int currentLevel){int n=currentLevel-1;return 40+20*n+5*n*n;}
 public static float KillExperience(int enemyType,int currentLevel){return new float[]{1f,2f,3.5f,25f}[enemyType]*1.5f*(1+.05f*(currentLevel-1));}
 void Gain(float value){earned+=value;xp+=value;while(xp>=ExperienceToNext(level)){xp-=ExperienceToNext(level);level++;points++;hp=maxHp;Effect(art?art.fxLevelUp:null,player,.6f,80);Sound(art?art.levelUp:null);}}
 void Spawn(int type=-1){if(type==3)Sound(art?art.bossWarning:null);if(type<0){float r=UnityEngine.Random.value;type=difficulty==1?(r<(devMinimumDifficulty?1f:.65f)?0:1):difficulty==2?(r<.75f?0:r<.95f?1:2):difficulty==3?(r<.55f?0:r<.85f?1:2):(r<.4f?0:r<.75f?1:2);}Vector2 best=Vector2.zero;float far=-1;for(int k=0;k<8;k++){Vector2 p=k%2==0?new Vector2(UnityEngine.Random.Range(20,940),k%4==0?25:515):new Vector2(k%4==1?20:940,UnityEngine.Random.Range(25,515));float d=(p-player).sqrMagnitude;if(d>far){far=d;best=p;}}best=ClampToGround(best,type==3?30:type==2?20:13);float health=new float[]{30,22,90,600}[type]*multipliers[difficulty]*worldHealth;enemies.Add(new Enemy{p=best,type=type,hp=health,max=health,speed=new float[]{70,135,45,55}[type]*speeds[difficulty]*worldSpeed});}
 bool Key(string key){
#if ENABLE_INPUT_SYSTEM
 var k=Keyboard.current;if(k==null)return false;switch(key){case "w":return k.wKey.isPressed||k.upArrowKey.isPressed;case "s":return k.sKey.isPressed||k.downArrowKey.isPressed;case "a":return k.aKey.isPressed||k.leftArrowKey.isPressed;case "d":return k.dKey.isPressed||k.rightArrowKey.isPressed;case "space":return k.spaceKey.wasPressedThisFrame;case "esc":return k.escapeKey.wasPressedThisFrame;case "r":return k.rKey.wasPressedThisFrame;case "1":return k.digit1Key.wasPressedThisFrame;case "2":return k.digit2Key.wasPressedThisFrame;}
#else
 if(key=="esc")return Input.GetKeyDown(KeyCode.Escape);if(key=="space")return Input.GetKeyDown(KeyCode.Space);return key=="r"||key=="1"||key=="2"?Input.GetKeyDown(key):Input.GetKey(key);
#endif
 return false;}
 void Update(){UpdateAudio();if(screen==Screen.Result){UpdateReplay(Time.unscaledDeltaTime);UpdateCampaignResult(Time.unscaledDeltaTime);return;}if(screen==Screen.Map){sidebarProgress=Mathf.MoveTowards(sidebarProgress,upgradesOpen?1:0,Time.unscaledDeltaTime*5);return;}if(screen!=Screen.Battle)return;if(Key("esc")){paused=!paused;accumulator=0;}if(paused)return;
#if ENABLE_INPUT_SYSTEM
 Vector2 mouse=Mouse.current!=null?Mouse.current.position.ReadValue():Vector2.zero;bool rifleHeld=Mouse.current!=null&&Mouse.current.leftButton.isPressed;bool shotgunHeld=Mouse.current!=null&&Mouse.current.rightButton.isPressed;
#else
 Vector2 mouse=Input.mousePosition;bool rifleHeld=Input.GetMouseButton(0);bool shotgunHeld=Input.GetMouseButton(1);
#endif
 mouseAim=(new Vector2(mouse.x,UnityEngine.Screen.height-mouse.y)-ViewOffset())/ViewScale();aim=(mouseAim+cameraOffset-WeaponPivot()).normalized;
 if(waitForFireRelease&&!rifleHeld&&!shotgunHeld)waitForFireRelease=false;bool shooting=!waitForFireRelease&&(rifleHeld||shotgunHeld);if(shooting)weapon=shotgunHeld?1:0;if(Key("r")){Reload(0);Reload(1);}Vector2 move=new Vector2((Key("d")?1:0)-(Key("a")?1:0),(Key("s")?1:0)-(Key("w")?1:0)).normalized;
 if(Key("space")&&dashCooldown<=0){dashTime=.18f;dashCooldown=3;invincible=Mathf.Max(invincible,.22f);dashDirection=move==Vector2.zero?aim:move;Effect(art?art.fxDash:null,player,.3f,45,Mathf.Atan2(dashDirection.y,dashDirection.x)*Mathf.Rad2Deg);Sound(art?art.dash:null);}accumulator=Mathf.Min(accumulator+Time.deltaTime,5f/60);while(accumulator>=1f/60&&screen==Screen.Battle){Tick(1f/60,move,shooting);accumulator-=1f/60;}}
 public static float ReloadDuration(int index,int upgrades){return (index==0?1.2f:1.5f)/(1+.15f*upgrades);}
 void Reload(int index){if(reloading[index]>0||ammo[index]>=mag[index]||reserve[index]<=0)return;reloading[index]=ReloadDuration(index,reloadUpgrades[index]);Sound(art?art.reload:null);}
 string WeaponStatus(int index){return (weapon==index?"> ":"")+(index==0?"左键 · 步枪":"右键 · 霰弹枪")+"  "+ammo[index]+" / "+reserve[index]+(reloading[index]>0?"  装填 "+reloading[index].ToString("0.0")+"s":"  就绪");}
 Vector2 ClampToGround(Vector2 position,float radius){return new Vector2(Mathf.Clamp(position.x,movementBounds.xMin+radius,movementBounds.xMax-radius),Mathf.Clamp(position.y,movementBounds.yMin+radius,movementBounds.yMax-radius));}
 void FollowCamera(float dt){
  Vector2 relative=player-cameraOffset-new Vector2(480,270),half=cameraDeadZone*.5f;
  Vector2 excess=new Vector2(relative.x-Mathf.Clamp(relative.x,-half.x,half.x),relative.y-Mathf.Clamp(relative.y,-half.y,half.y));
  cameraOffset+=excess*(1-Mathf.Exp(-cameraFollowSpeed*dt));
 }
 bool BulletHitsBody(Enemy enemy,Vector2 start,Vector2 end){
  Rect bounds=enemy.type==3?new Rect(enemy.p.x-48,enemy.p.y-155,96,179):enemy.type==2?new Rect(enemy.p.x-44,enemy.p.y-84,88,104):enemy.type<=1?new Rect(enemy.p.x-27,enemy.p.y-54,54,81):new Rect(enemy.p.x-(enemy.type==3?30:enemy.type==2?20:13),enemy.p.y-(enemy.type==3?30:enemy.type==2?20:13),(enemy.type==3?60:enemy.type==2?40:26),(enemy.type==3?60:enemy.type==2?40:26));
  bounds.xMin-=3;bounds.xMax+=3;bounds.yMin-=3;bounds.yMax+=3;
  Vector2 delta=end-start;float near=0,far=1;
  for(int axis=0;axis<2;axis++){float origin=axis==0?start.x:start.y,direction=axis==0?delta.x:delta.y,min=axis==0?bounds.xMin:bounds.yMin,max=axis==0?bounds.xMax:bounds.yMax;
   if(Mathf.Abs(direction)<.00001f){if(origin<min||origin>max)return false;continue;}
   float a=(min-origin)/direction,b=(max-origin)/direction;if(a>b){float tmp=a;a=b;b=tmp;}near=Mathf.Max(near,a);far=Mathf.Min(far,b);if(near>far)return false;
  }
  return true;
 }
 void Tick(float dt,Vector2 move,bool shooting){
 playerMoving=move.sqrMagnitude>0;playerHurtTime=Mathf.Max(0,playerHurtTime-dt);
 string nextAction=dashTime>0?"run":playerHurtTime>0?"hurt":playerMoving?"walk":"idle";if(nextAction!=playerAction){playerAction=nextAction;animationClock=0;}animationClock+=dt;
 foreach(var fx in visualFX){fx.age+=dt;if(fx.age>=fx.duration&&fx.attachment)Destroy(fx.attachment.gameObject);}visualFX.RemoveAll(fx=>fx.age>=fx.duration);
remaining-=dt;fire-=dt;dashCooldown-=dt;invincible-=dt;hurtVignette=Mathf.Max(0,hurtVignette-dt);float dashStep=Mathf.Min(dt,Mathf.Max(0,dashTime));player+=dashDirection*(180/.18f)*dashStep+move*speed*(dt-dashStep);dashTime-=dt;player=ClampToGround(player,14);FollowCamera(dt);aim=(mouseAim+cameraOffset-WeaponPivot()).normalized;
 for(int i=0;i<2;i++){if(reloading[i]>0){reloading[i]=Mathf.Max(0,reloading[i]-dt);if(reloading[i]<=0){int add=Math.Min(mag[i]-ammo[i],reserve[i]);ammo[i]+=add;reserve[i]-=add;}}}
 if(shooting&&fire<=0&&reloading[weapon]<=0){if(ammo[weapon]<=0)Reload(weapon);else{ammo[weapon]--;if(ammo[weapon]==0)Reload(weapon);fire=weapon==0?.2f:.5f;int count=weapon==0?1:6;for(int j=0;j<count;j++){float angle=Mathf.Atan2(aim.y,aim.x)+(count==1?0:Mathf.Deg2Rad*(-30+12*j));bullets.Add(new Bullet{p=WeaponPivot()+aim*35,v=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(weapon==0?700:520),distance=weapon==0?600:180,damage=weapon==0?rifleDamage:shotDamage,shotgun=weapon==1});}MuzzleEffect();Sound(art?(weapon==0?art.rifle:art.shotgun):null);}}
 int normal=enemies.FindAll(e=>e.type!=3&&e.hp>0).Count;if(normal<Mathf.CeilToInt(caps[difficulty]*battleDifficultyScale)){spawn+=dt;if(spawn>=intervals[difficulty]/battleDifficultyScale){spawn-=intervals[difficulty]/battleDifficultyScale;Spawn();}}
 for(int j=bullets.Count-1;j>=0;j--){var b=bullets[j];Vector2 bulletStart=b.p;b.p+=b.v*dt;b.distance-=b.v.magnitude*dt;foreach(var e in enemies){if(e.hp<=0)continue;if(BulletHitsBody(e,bulletStart,b.p)){e.hp-=b.damage;e.flash=.1f;Effect(art?art.fxHit:null,b.p,.2f,22);
 if(b.shotgun&&e.type!=3){if(e.type==2)e.stop=HeavyStopTime;else{e.knock=ShotgunKnockbackTime;e.knockDirection=b.v.normalized;}}
b.distance=-1;if(e.hp<=0){Sound(art?art.enemyDeath:null);Gain(KillExperience(e.type,level));if(e.type==3){bossKilled[selected]=true;bossAlive[selected]=false;met=true;}else{kills++;if(kills>=target)met=true;}}break;}}if(b.distance<=0||b.p.x<0||b.p.x>960||b.p.y<0||b.p.y>540)bullets.RemoveAt(j);}
 enemies.RemoveAll(e=>e.hp<=0&&(e.deadTime>=(e.type==3?1.5f:e.type==2?1f:.7f)));foreach(var e in enemies){if(e.type==3){TickBoss(e,dt,dashTime>0||dashStep>0);if(screen!=Screen.Battle)return;continue;}if(e.type<=2){TickCommon(e,dt,dashTime>0||dashStep>0);if(screen!=Screen.Battle)return;continue;}e.attack-=dt;e.flash-=dt;e.charge+=dt;float charge=e.type==3&&e.charge%1.4f<.25f?3.5f:1;if(e.knock>0){float step=Mathf.Min(dt,e.knock);e.p+=e.knockDirection*(ShotgunKnockbackDistance/ShotgunKnockbackTime)*step;e.knock=Mathf.Max(0,e.knock-dt);}else if(e.stop>0){e.stop=Mathf.Max(0,e.stop-dt);}else e.p+=(player-e.p).normalized*e.speed*charge*dt;e.p=ClampToGround(e.p,e.type==3?30:e.type==2?20:13);if(Vector2.Distance(player,e.p)<14+(e.type==3?30:e.type==2?20:13)&&e.attack<=0&&invincible<=0&&dashTime<=0&&dashStep<=0){hp-=new int[]{10,8,20,25}[e.type]*worldDamage;invincible=.5f;hurtVignette=HurtVignetteDuration;playerHurtTime=.22f;e.attack=1;Sound(art?art.hurt:null);if(hp<=0){hp=0;Finish(true);return;}}}if(remaining<=0)Finish(false);}
 void OnApplicationFocus(bool focus){if(!focus&&screen==Screen.Battle){paused=true;accumulator=0;}}
 bool HasUI(int index){return art&&art.uiTextures!=null&&index>=0&&index<art.uiTextures.Length&&art.uiTextures[index];}
 void UIIcon(int index,Rect rect){
  if(!HasUI(index))return;
  Rect uv=new Rect(0,0,1,1);
  if(art.uiUV!=null&&index<art.uiUV.Length){var v=art.uiUV[index];if(v.z>0&&v.w>0)uv=new Rect(v.x,v.y,v.z,v.w);}
  if(index>=2&&index<=8){float aspect=art.uiTextures[index].width*uv.width/(art.uiTextures[index].height*uv.height);float width=Mathf.Min(rect.width,rect.height*aspect),height=width/aspect;rect=new Rect(rect.center.x-width/2,rect.center.y-height/2,width,height);}
  Color previous=GUI.color;GUI.color=Color.white;GUI.DrawTextureWithTexCoords(rect,art.uiTextures[index],uv,true);GUI.color=previous;
 }
 void WeaponIcon(int index,Rect bounds){
  if(!HasUI(index))return;
  Vector4 v=art.uiUV!=null&&index<art.uiUV.Length?art.uiUV[index]:new Vector4(0,0,1,1);
  float aspect=art.uiTextures[index].width*Mathf.Max(.001f,v.z)/(art.uiTextures[index].height*Mathf.Max(.001f,v.w));
  // Fit the rotated bounding box, retaining the source proportions.
  float height=Mathf.Min(bounds.width,bounds.height)/(.707107f*(aspect+1));
  Rect image=new Rect(bounds.center.x-height*aspect/2,bounds.center.y-height/2,height*aspect,height);
  Matrix4x4 previous=GUI.matrix;
  // Compose in logical HUD coordinates before the existing window scale.
  Vector3 pivot=new Vector3(bounds.center.x,bounds.center.y,0);
  GUI.matrix=previous*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,-45))*Matrix4x4.Translate(-pivot);
  UIIcon(index,image);GUI.matrix=previous;
 }
 void HUDNumber(float x,float y,string text,int size=18){
  var style=new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=FontStyle.Bold};
  style.normal.textColor=Color.black;GUI.Label(new Rect(x+1,y+1,350,32),text,style);
  style.normal.textColor=Color.white;GUI.Label(new Rect(x,y,350,32),text,style);
 }
 void HurtVignette(){
  if(hurtVignette<=0)return;
  float fade=Mathf.Clamp01(hurtVignette/HurtVignetteDuration);fade=Mathf.Sqrt(fade);
  Color previous=GUI.color;
  Box(0,0,960,540,new Color(0,0,0,.2f*fade));
  if(HasUI(10)){
   // Stretch the outer strips inward while keeping all four corners anchored.
   float[] src={0,.22f,.78f,1},dst={0,.31f,.69f,1};
   GUI.color=new Color(1,1,1,.95f*fade);
   for(int row=0;row<3;row++)for(int col=0;col<3;col++){
    if(row==1&&col==1)continue;
    Rect target=new Rect(dst[col]*960,dst[row]*540,(dst[col+1]-dst[col])*960,(dst[row+1]-dst[row])*540);
    Rect uv=new Rect(src[col],1-src[row+1],src[col+1]-src[col],src[row+1]-src[row]);
    GUI.DrawTextureWithTexCoords(target,art.uiTextures[10],uv,true);
   }
  }
  GUI.color=previous;
 }
 void CooldownMask(Rect rect,float fraction){float h=rect.height*Mathf.Clamp01(fraction);if(h>0)Box(rect.x,rect.yMax-h,rect.width,h,new Color(.45f,.45f,.45f,.65f));}
 void PlayerHUD(){
 Box(10,452,350,84,new Color(.015f,.025f,.03f,.82f));UIIcon(0,new Rect(10,452,350,84));
 HUDNumber(70,458,Mathf.CeilToInt(hp)+" / "+maxHp+"    Lv."+level);UIIcon(2,new Rect(36,463,24,24));
 UIIcon(9,new Rect(69,483,236,12));Box(71,485,232,8,new Color(.12f,.13f,.13f));Box(71,485,232*Mathf.Clamp01(hp/maxHp),8,new Color(.3f,.75f,.4f));
 UIIcon(3,new Rect(36,497,24,24));HUDNumber(70,495,xp.ToString("0.#")+" / "+ExperienceToNext(level)+"   技能点 "+points,16);
 UIIcon(9,new Rect(69,518,236,10));Box(71,520,232,6,new Color(.12f,.13f,.13f));Box(71,520,232*(float)xp/ExperienceToNext(level),6,new Color(.45f,.65f,.9f));
 }
 void CombatHUD(){
 Box(615,428,335,108,new Color(.015f,.025f,.03f,.82f));
 for(int i=0;i<2;i++){
  float x=628+i*112;Rect icon=new Rect(x,451,92,54);
  WeaponIcon(i==0?4:5,icon);CooldownMask(icon,reloading[i]/ReloadDuration(i,reloadUpgrades[i]));
  HUDNumber(x,430,i==0?"左键 · 步枪":"右键 · 霰弹",14);
  UIIcon(7,new Rect(x+2,507,18,26));HUDNumber(x+25,506,ammo[i]+" / "+reserve[i],20);
 }
 Rect dashIcon=new Rect(870,454,58,48);UIIcon(6,dashIcon);CooldownMask(dashIcon,dashCooldown/3f);HUDNumber(876,430,"闪避",14);HUDNumber(870,507,"Space",16);
 }
 void Box(float x,float y,float w,float h,Color c){GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),white);GUI.color=Color.white;}
 void Text(float x,float y,string text,GUIStyle style=null){GUI.Label(new Rect(x,y,900,100),text,style??label);}
 bool Button(float x,float y,float w,string text,bool enabled=true){GUI.enabled=enabled;Rect rect=new Rect(x,y,w,36);if(HasUI(1))UIIcon(1,rect);bool b=GUI.Button(rect,text,HasUI(1)?new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter}:GUI.skin.button);GUI.enabled=true;return b;}
 void Actor(Vector2 p,float size,Color color,Texture2D texture){if(texture){GUI.DrawTexture(new Rect(p.x-size,p.y-size,size*2,size*2),texture,ScaleMode.ScaleToFit);return;}Box(p.x-size,p.y-size,size*2,size*2,color);Box(p.x-size+4,p.y-4,5,4,Color.black);Box(p.x+size-9,p.y-4,5,4,Color.black);}
 void QuitGame(){
#if UNITY_EDITOR
 UnityEditor.EditorApplication.isPlaying=false;
#else
 Application.Quit();
#endif
 }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
 void ApplyDeveloperMap(int preset){
  if(screen==Screen.Battle)return;
  int keep=UnityEngine.Random.Range(0,NodeCount);
  for(int i=0;i<NodeCount;i++){grid[i]=preset==3?(i==keep?3:4):(i==keep?1:0);naturalGrowthTurns[i]=0;transmissionFactor[i]=1;bossAlive[i]=false;bossPrev[i]=false;}
  redRoads.Clear();replay.Clear();replayLevels=(int[])grid.Clone();replayIndex=0;replayTime=0;stable=0;nodePopup=false;tutorialOpen=false;
  selected=keep;terminal="";Edges();screen=Screen.Map;developerPanel=false;
 }
 void DeveloperWindow(int id){
 GUI.Label(new Rect(20,35,390,35),"调试开关 · 下一次进入战斗生效");
 devMinimumDifficulty=GUI.Toggle(new Rect(20,80,390,35),devMinimumDifficulty,"最低难度：1级配置，不受全图感染强化");
 devGuaranteedBoss=GUI.Toggle(new Rect(20,125,390,35),devGuaranteedBoss,"4级必出 Boss（已击杀节点不重生）");
 GUI.Label(new Rect(20,170,390,45),"开关在重开后保留，退出运行后恢复关闭。");
  GUI.Label(new Rect(20,210,390,25),"地图预设 · 立即应用，保留玩家成长",small);
 if(Button(20,242,390,"只剩一个1级节点"))ApplyDeveloperMap(1);
 if(Button(20,286,390,"仅一个3级节点，其余全部4级"))ApplyDeveloperMap(3);
 if(Button(135,342,160,"关闭"))developerPanel=false;
 }
#endif
 void ApplyUIFont(){
  if(!art||!art.uiFont)return;
  if(!runtimeSkin){
   runtimeSkin=Instantiate(GUI.skin);runtimeSkin.font=art.uiFont;
   foreach(var property in typeof(GUISkin).GetProperties())if(property.PropertyType==typeof(GUIStyle)&&property.CanRead){var style=property.GetValue(runtimeSkin,null) as GUIStyle;if(style!=null)style.font=art.uiFont;}
   foreach(var style in runtimeSkin.customStyles)if(style!=null)style.font=art.uiFont;
  }
  GUI.skin=runtimeSkin;
 }
 float ViewScale(){return Mathf.Min(UnityEngine.Screen.width/960f,UnityEngine.Screen.height/540f);}
 Vector2 ViewOffset(){float scale=ViewScale();return new Vector2((UnityEngine.Screen.width-960*scale)/2,(UnityEngine.Screen.height-540*scale)/2);}
 void OnGUI(){ApplyUIFont();float scale=ViewScale();Vector2 offset=ViewOffset();GUI.matrix=Matrix4x4.TRS(new Vector3(offset.x,offset.y,0),Quaternion.identity,new Vector3(scale,scale,1));if(title==null){title=new GUIStyle(GUI.skin.label){fontSize=38,fontStyle=FontStyle.Bold};label=new GUIStyle(GUI.skin.label){fontSize=17};small=new GUIStyle(GUI.skin.label){fontSize=13};}Box(0,0,960,540,new Color(.035f,.055f,.065f));
 if(screen==Screen.Menu){
 if(art&&art.cover)GUI.DrawTexture(new Rect(0,0,960,540),art.cover,ScaleMode.ScaleAndCrop);
 if(art&&art.titleLogo){Vector4 uv=art.titleLogoUV;float aspect=art.titleLogo.width*uv.z/(art.titleLogo.height*uv.w);float w=Mathf.Min(600,220*aspect),h=w/aspect;GUI.DrawTextureWithTexCoords(new Rect(480-w/2,90+(220-h)/2,w,h),art.titleLogo,new Rect(uv.x,uv.y,uv.z,uv.w),true);}
 if(Button(355,335,250,"开始游戏")){Reset();OpenTutorial();}
 if(Button(355,385,250,"退出游戏"))QuitGame();
 }
 else if(screen==Screen.Map){
 if(art&&art.strategyBackground)GUI.DrawTexture(new Rect(0,0,960,540),art.strategyBackground,ScaleMode.ScaleAndCrop);
 Text(35,12,"城市战线",title);Text(590,20,"回合 "+turn+"   感染区 "+Array.FindAll(grid,x=>x>0).Length+" / "+NodeCount);
 Text(35,57,"1级3% · 双1级40% · 2级40% · 3级40%传2点 · 4级2点",small);
 float panelX=Mathf.Lerp(960,590,sidebarProgress);
 float mapWidth=Mathf.Lerp(880,510,sidebarProgress);
 float nodeWidth=Mathf.Lerp(84,76,sidebarProgress),nodeHeight=nodeWidth;
 for(int i=0;i<NodeCount;i++)foreach(int j in Neighbors(i))if(j>i)DrawConnection(CityCenter(i,mapWidth),CityCenter(j,mapWidth),nodeWidth*.42f,redRoads.Contains(RoadKey(i,j)));
 Rect popup=selected>=0?CityPopup(selected,mapWidth):new Rect();
 bool popupOwnsPointer=nodePopup&&popup.Contains(Event.current.mousePosition);
 if(nodePopup&&Event.current.type==EventType.MouseDown&&!popup.Contains(Event.current.mousePosition))nodePopup=false;
 for(int i=0;i<NodeCount;i++){
  Vector2 center=CityCenter(i,mapWidth);float x=center.x-nodeWidth/2,y=center.y-nodeHeight/2;
  Color col=grid[i]==0?new Color(.13f,.3f,.3f):Color.Lerp(new Color(.55f,.48f,.16f),new Color(.7f,.16f,.14f),grid[i]/4f);
  bool hasIcon=art&&art.nodeIcons!=null&&grid[i]<art.nodeIcons.Length&&art.nodeIcons[grid[i]];
  Rect nodeRect=new Rect(x,y,nodeWidth,nodeHeight);
  if(hasIcon)GUI.DrawTexture(nodeRect,art.nodeIcons[grid[i]],ScaleMode.ScaleToFit);
  else Box(x,y,nodeWidth,nodeHeight,col);
  // Only outline the selection; never tint the transparent pixels behind the icon.
  if(selected==i&&nodePopup){Color edge=new Color(.35f,.85f,.75f);Box(x-2,y-2,nodeWidth+4,2,edge);Box(x-2,y+nodeHeight,nodeWidth+4,2,edge);Box(x-2,y,2,nodeHeight,edge);Box(x+nodeWidth,y,2,nodeHeight,edge);}
  if(nodeNumber==null){nodeNumber=new GUIStyle(GUI.skin.label){fontSize=27,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};nodeNumber.normal.textColor=new Color(.48f,.025f,.035f);}
  // Draw the level directly over the icon without a background plate.
  Rect badge=new Rect(x+(nodeWidth-30)/2,y+(nodeHeight-32)/2,30,32);
  GUI.Label(badge,grid[i].ToString(),nodeNumber);
  // Nodes use explicit hit testing so opening a popup cannot shift IMGUI button IDs.
  if(!popupOwnsPointer&&Event.current.type==EventType.MouseDown&&Event.current.button==0&&nodeRect.Contains(Event.current.mousePosition)){
   selected=i;nodePopup=grid[i]>0&&terminal=="";GUIUtility.keyboardControl=0;Event.current.Use();
  }
  bool marked=bossAlive[i]||(devGuaranteedBoss&&grid[i]==4&&!bossKilled[i]);
  if(marked&&art&&art.bossMark)GUI.DrawTexture(new Rect(x+nodeWidth-45,y-10,48,48),art.bossMark,ScaleMode.ScaleToFit);
 }
 const float tabWidth=38;
 string tabText=upgradesOpen?"▶\n收\n起":"◀\n加\n点\n"+points;
 if(GUI.Button(new Rect(panelX-tabWidth,180,tabWidth,120),tabText)){upgradesOpen=!upgradesOpen;nodePopup=false;}
 if(sidebarProgress>0){
  GUI.BeginGroup(new Rect(panelX,75,370,370));
  Box(0,0,370,370,new Color(.07f,.1f,.12f));Text(12,8,"角色加点 · 剩余 "+points);
  Text(12,42,"移速 "+speed+"  步枪 "+rifleDamage+"  霰弹 "+shotDamage+"×6",small);
  string[] names={"生命上限 +20","移动速度 +20","步枪伤害 +5","霰弹每弹丸 +2","步枪装填速度 +15% ("+ReloadDuration(0,reloadUpgrades[0]).ToString("0.00")+"s)","霰弹装填速度 +15% ("+ReloadDuration(1,reloadUpgrades[1]).ToString("0.00")+"s)"};
  for(int i=0;i<6;i++)if(Button(12,78+i*43,340,names[i],points>0)){points--;if(i==0){maxHp+=20;hp=Mathf.Min(maxHp,hp+20);}if(i==1)speed+=20;if(i==2)rifleDamage+=5;if(i==3)shotDamage+=2;if(i==4)reloadUpgrades[0]++;if(i==5)reloadUpgrades[1]++;}
  GUI.EndGroup();
 }
 // Render above the sidebar and map, without conditional IMGUI control IDs.
 if(nodePopup&&selected>=0&&grid[selected]>0&&terminal==""){
  popup=CityPopup(selected,mapWidth);
  Box(popup.x-2,popup.y-2,popup.width+4,popup.height+4,new Color(.3f,.65f,.55f));
  Box(popup.x,popup.y,popup.width,popup.height,new Color(.045f,.075f,.07f,.98f));UIIcon(1,popup);
  var actionStyle=new GUIStyle(label){fontSize=19,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};actionStyle.normal.textColor=Color.white;
  GUI.Label(popup,"进入战斗 · "+grid[selected]+"级",actionStyle);
  if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&popup.Contains(Event.current.mousePosition)){Event.current.Use();nodePopup=false;StartBattle();return;}
 }
 if(terminal!=""||stable>=8)Text(375,455,terminal!=""?terminal:"战线僵持 · 可继续行动或重开",small);
 }
 else if(screen==Screen.Battle){Matrix4x4 screenMatrix=GUI.matrix;GUI.matrix=screenMatrix*Matrix4x4.Translate(new Vector3(-cameraOffset.x,-cameraOffset.y,0));if(BattleGround())GUI.DrawTexture(new Rect(480-480*battleBackgroundScale,270-270*battleBackgroundScale,960*battleBackgroundScale,540*battleBackgroundScale),BattleGround(),ScaleMode.StretchToFill);else{for(int x=0;x<960;x+=48)Box(x,0,1,540,new Color(.08f,.12f,.13f));for(int y=0;y<540;y+=48)Box(0,y,960,1,new Color(.08f,.12f,.13f));}DrawDecor();foreach(var e in enemies){if(e.type==3)continue;Color color=e.flash>0?Color.white:new Color[]{new Color(.4f,.65f,.3f),new Color(.8f,.6f,.2f),new Color(.5f,.45f,.6f),new Color(.8f,.15f,.2f)}[e.type];Texture2D texture=art?(e.type==0?art.common:e.type==1?art.runner:e.type==2?art.heavy:art.boss):null;if(e.type<=1)DrawCommon(e);else if(e.type==2)DrawHeavy(e);else DrawBoss(e);if(e.hp>0)Box(e.p.x-18,e.p.y-(e.type==3?120:e.type==2?96:81),36*e.hp/e.max,3,Color.red);}foreach(var b in bullets){Sprite[] frames=art?(b.shotgun?art.fxPellet:art.fxBullet):null;if(frames!=null&&frames.Length>0)DrawSprite(frames[0],b.p,b.shotgun?5:6,false,Mathf.Atan2(b.v.y,b.v.x)*Mathf.Rad2Deg);else Box(b.p.x-2,b.p.y-2,4,4,Color.yellow);}DrawPlayer();DrawVisualFX();foreach(var boss in enemies)if(boss.type==3)DrawBossTop(boss);GUI.matrix=screenMatrix;foreach(var bossEnemy in enemies)if(bossEnemy.type==3)Text(350,55,"BOSS  "+Mathf.CeilToInt(bossEnemy.hp)+" / "+bossEnemy.max);HurtVignette();UIIcon(8,new Rect(mouseAim.x-10,mouseAim.y-10,20,20));Box(0,0,960,48,new Color(.02f,.03f,.04f,.9f));Text(15,8,"剩余 "+Mathf.CeilToInt(remaining)+"s    清剿 "+kills+" / "+target);if(Button(730,10,135,met?"立即撤离":"目标未完成",met&&!paused))Finish(hp<=0);if(Button(875,10,70,"暂停"))paused=true;if(met)Text(350,420,"目标已完成 · 可撤离或继续战斗");Text(350,75,"感染区 "+battleInfected+"  敌生命×"+worldHealth.ToString("0.00")+"  伤害×"+worldDamage.ToString("0.00")+"  移速×"+worldSpeed.ToString("0.00"),small);if(paused){Box(220,150,520,260,new Color(.02f,.03f,.04f,.96f));Text(280,180,"行动暂停",title);if(Button(280,270,400,"继续行动")){paused=false;accumulator=0;}}}
 else {
 Text(25,35,"行动报告",title);Text(425,35,"战线变化",title);
 var reportStyle=new GUIStyle(label){wordWrap=true};string reportText=result+(string.IsNullOrEmpty(terminal)?"":"\n\n"+terminal);
 float contentHeight=Mathf.Max(290,reportStyle.CalcHeight(new GUIContent(reportText),335)+16);
 reportScroll=GUI.BeginScrollView(new Rect(25,110,365,300),reportScroll,new Rect(0,0,340,contentHeight));GUI.Label(new Rect(0,0,335,contentHeight),reportText,reportStyle);GUI.EndScrollView();
 DrawReplay();if(ReplayDone&&terminal==""&&Button(25,430,330,"返回战略地图"))screen=Screen.Map;
 }
 if(screen==Screen.Map||(screen==Screen.Battle&&!paused))PlayerHUD();
 if(screen==Screen.Battle&&!paused)CombatHUD();
 if(screen!=Screen.Battle){
 if(screen==Screen.Map&&Button(790,20,130,"游戏说明"))OpenTutorial();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
 if(Button(410,490,210,"开发者模式"+((devMinimumDifficulty||devGuaranteedBoss)?" · 已启用":""))){developerPanel=true;nodePopup=false;}
#endif
 if(screen!=Screen.Menu&&(screen!=Screen.Result||ReplayDone)&&Button(790,490,130,"重新开始"))Reset();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
if(developerPanel)GUI.ModalWindow(8101,new Rect(265,65,430,400),DeveloperWindow,"开发者模式");
#endif
}DrawAudioSettings();if(tutorialOpen){GUI.color=new Color(0,0,0,.65f);GUI.DrawTexture(new Rect(0,0,960,540),white);GUI.color=Color.white;GUI.ModalWindow(8102,new Rect(90,25,780,490),TutorialWindow,"");}DrawCampaignResult();}
}






