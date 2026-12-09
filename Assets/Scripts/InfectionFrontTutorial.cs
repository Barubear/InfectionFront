using UnityEngine;

public partial class InfectionFrontGame {
 bool tutorialOpen;int tutorialPage;Vector2 tutorialScroll;
 readonly string[] helpTitles={"欢迎来到感染前线","区域、道路与城市等级","移动、瞄准与镜头","两种武器与独立装填","闪避与受伤","普通感染者与狂奔者","重型感染者与Boss","限时清剿与撤离","高等级向低等级传播","自然增长与三级进化","行动结果与感染压制","经验、升级与六项成长","战线压力与行动结算","胜利、失败与僵持","准备出发"};
 readonly string[] helpBodies={
 "城市正在被感染吞噬，你需要逐个进入危险地区，清理尸群，把整片区域夺回来。点击地图上的感染城市，再选择“进入战斗”就能出发。每结束一场战斗，地图上的局势都会变化；留在地图上思考和加点，不会浪费回合。",
 "每座城市都是一个节点，连接线表示城市之间的道路，也是感染传播的通道。节点上的数字越大，感染越严重，战斗也越危险。零级表示安全，不能进入战斗；其余城市都可以挑战。带有骷髅标记的城市藏着Boss，出发前请做好准备。",
 "用WASD或方向键移动，用鼠标瞄准。左键使用步枪，右键使用霰弹枪，按住就能连续开火。镜头会在你离开画面中央区域后平滑跟随。想歇一下，可以按Esc暂停；切出游戏窗口也会自动暂停。",
 "步枪适合在远处准确消灭敌人，霰弹枪适合近距离对付聚在一起的尸群。按R装填，两把枪可以各自装弹：一把正在装填时，仍能用另一把战斗。打空弹匣也会自动装填。右下角的灰色遮罩消失后，就能再次开火。弹药会在下一场战斗开始时补满。霰弹还能击退普通和狂奔僵尸，让重型僵尸短暂停步，但无法控制Boss。",
 "按空格向移动方向冲刺；没有移动时，会朝瞄准方向冲刺。冲刺过程中不会受伤，很适合穿过包围或躲开攻击。闪避图标上的灰色遮罩表示它还在冷却。受伤时，画面边缘会闪红并略微变暗，同时给你一小段保护时间，避免连续受伤。",
 "普通感染者会追着你走，靠近后挥出一次攻击，再停顿一下继续追击。狂奔者跑得更快，攻击后也不会歇脚，会紧紧跟着你。看到敌人开始出手，就及时拉开距离或冲刺躲避；霰弹枪也能将它们推开。",
 "重型感染者更耐打、攻击更重，但动作慢，出手后的停顿也最长，适合抓住空当反击。Boss则有更大的攻击范围，还会冲锋逼近；留意它的头顶标记和脚下红圈，别在它面前停留太久。当一座完全感染的城市及其所有邻城都陷落时，就有机会出现Boss。击杀记录会保留，已经打倒的Boss不会重生。",
 "每次行动都有时间限制。消灭足够多的普通敌人，或打倒Boss，就能解锁撤离。你可以立刻离开，也可以继续冒险获取经验。完成目标后，安全撤离或坚持到时间结束，才能真正清理这座城市。千万别放松警惕：即使已经达标，只要随后死亡，这次行动仍会失败。",
 "感染只沿道路传播，而且只能从高等级城市传向低等级城市，同级之间不会互相传染。感染越严重，向外扩散的威胁越大；轻度感染通常传播较慢，但多个轻度感染城市包围一处安全地区时，也会增加危险。每回合一个城市最多上升一级，不会在同一回合连锁蔓延。你刚刚清理或压低等级的城市，会在当回合暂时退出传播结算。",
 "即使没有被邻城传染，放着不管的感染城市也会逐渐恶化。轻度和中度感染会随回合增长，重度感染则需要多次积累，才会自然变成完全感染。只要你进入城市并活着回来，就能打断它当回合的自然恶化。完全感染已经是最高等级，但它仍会威胁相邻城市。",
 "成功清剿会把城市变为安全区，并恢复一部分生命；挑战的地区越危险，成功后的恢复越多。时间到了、目标没完成，但你还活着，也不算白跑：城市感染会降低，以后的传播能力也会被削弱。死亡则会让当地感染加剧，不过经验和已击杀Boss的记录不会丢失，恢复生命后还能继续战役。",
 "击杀敌人就能获得经验，越强的敌人通常给得越多。升级时会回满生命，并得到一个属性点；越往后，升级需要的经验也越多。打开地图右侧的加点栏，可以强化生命、移动速度、两把枪的伤害，或分别加快它们的装填速度。选适合自己打法的方向，不必急着把点数用完。",
 "感染城市越多，敌人就越强；高感染地区的尸群也更密集、更危险。可以先清理容易的城市积累成长，也可以优先压制危险的传播源。\n\n行动结束后，左侧会总结战果，右侧会依次演示城市的变化。先看你清理了哪里，再看感染从哪些道路扩散出去。红色道路表示发生过传播，会一直保留到其中一端被清零。等动画播完，再返回地图规划下一次行动。",
 "把所有城市清理为安全区，就能赢得这场战役；如果所有城市都变成完全感染，防线就会崩溃。单次死亡不会直接结束整局，你仍能带着已有成长继续作战。地图长期没有变化时会提示“战线僵持”，但你可以继续行动，也可以重开，尝试另一种策略。",
 "准备好后，就从一座感染城市开始行动吧。重开会生成新的城市布局，并清空本局成长和战果。你可以随时从地图右上角重新查看这些说明。记得留意整张地图，带着每次行动的收获调整下一步计划。"
 };
 void OpenTutorial(){tutorialPage=0;tutorialScroll=Vector2.zero;tutorialOpen=true;nodePopup=false;}
 void HelpSprite(Sprite sprite,Rect rect){if(!sprite)return;Rect r=sprite.rect;float scale=Mathf.Min(rect.width/r.width,rect.height/r.height);GUI.DrawTextureWithTexCoords(new Rect(rect.center.x-r.width*scale/2,rect.center.y-r.height*scale/2,r.width*scale,r.height*scale),sprite.texture,new Rect(r.x/sprite.texture.width,r.y/sprite.texture.height,r.width/sprite.texture.width,r.height/sprite.texture.height),true);}
 Vector2 HelpCity(int index){int row=index/5,col=index%5;return new Vector2(110+col*137+(row%2)*12,92+row*50);}
 void HelpRoad(Vector2 a,Vector2 b){int steps=Mathf.CeilToInt(Vector2.Distance(a,b)/2);for(int i=0;i<=steps;i++){Vector2 p=Vector2.Lerp(a,b,(float)i/steps);Box(p.x-1.5f,p.y-1.5f,3,3,new Color(.7f,.1f,.08f));}}
 bool TutorialHasImage(){return tutorialPage!=7&&tutorialPage!=helpTitles.Length-1;}
 void TutorialIllustration(){
  if(!TutorialHasImage())return;
  Rect canvas=new Rect(35,70,710,150);Box(canvas.x,canvas.y,canvas.width,canvas.height,new Color(.025f,.045f,.05f));
  bool shown=false;
  if(art){
   if(tutorialPage==0&&art.cover){GUI.DrawTexture(canvas,art.cover,ScaleMode.ScaleAndCrop);shown=true;}
   if(tutorialPage==1||tutorialPage==8||tutorialPage==9||tutorialPage==10||tutorialPage==13){
    for(int i=0;i<5;i++){if(art.nodeIcons!=null&&art.nodeIcons.Length>i&&art.nodeIcons[i]){GUI.DrawTexture(new Rect(90+i*125,95,85,85),art.nodeIcons[i],ScaleMode.ScaleToFit);shown=true;}GUI.Label(new Rect(115+i*125,185,80,30),i+"级",label);}
   }
   if(tutorialPage==2&&art.controlsGuide){GUI.DrawTexture(canvas,art.controlsGuide,ScaleMode.ScaleToFit);shown=true;}
   if(tutorialPage==12){
    if(art.strategyBackground)GUI.DrawTexture(canvas,art.strategyBackground,ScaleMode.ScaleAndCrop);
    for(int i=0;i<NodeCount;i++){if(i%5<4)HelpRoad(HelpCity(i),HelpCity(i+1));if(i<10)HelpRoad(HelpCity(i),HelpCity(i+5));}
    for(int i=0;i<NodeCount;i++){int infection=i%3==0?3:4;Vector2 pos=HelpCity(i);if(art.nodeIcons!=null&&art.nodeIcons.Length>infection)GUI.DrawTexture(new Rect(pos.x-19,pos.y-19,38,38),art.nodeIcons[infection],ScaleMode.ScaleToFit);var style=new GUIStyle(small){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};style.normal.textColor=new Color(.48f,.025f,.035f);GUI.Label(new Rect(pos.x-15,pos.y-15,30,30),infection.ToString(),style);}
    shown=true;
   }
   if(tutorialPage==3){UIIcon(4,new Rect(130,95,190,95));UIIcon(5,new Rect(445,95,190,95));shown=HasUI(4)||HasUI(5);}
   if(tutorialPage==4){UIIcon(6,new Rect(330,85,115,115));shown=HasUI(6);}
   if(tutorialPage==5){if(art.commonIdle!=null&&art.commonIdle.Length>0){HelpSprite(art.commonIdle[0],new Rect(160,75,140,140));shown=true;}if(art.runnerAnimationSheets!=null&&art.runnerAnimationSheets.Length>0){var t=art.runnerAnimationSheets[0];if(t){GUI.DrawTextureWithTexCoords(new Rect(455,75,140,140),t,new Rect(0,0,128f/t.width,1));shown=true;}}}
   if(tutorialPage==6){if(art.heavyIdle!=null&&art.heavyIdle.Length>0){HelpSprite(art.heavyIdle[0],new Rect(160,75,140,140));shown=true;}if(art.bossIdle!=null&&art.bossIdle.Length>0){HelpSprite(art.bossIdle[0],new Rect(455,75,140,140));shown=true;}}
   if(tutorialPage==11){UIIcon(2,new Rect(185,95,90,90));UIIcon(3,new Rect(495,95,90,90));shown=HasUI(2)||HasUI(3);}
  }
  if(!shown){Box(65,88,650,112,new Color(.16f,.17f,.18f));GUI.Label(new Rect(65,123,650,42),"图示待补充",new GUIStyle(label){alignment=TextAnchor.MiddleCenter});}
 }
 void TutorialWindow(int id){
  if(GUI.Button(new Rect(14,12,92,32),"关闭 / 跳过")){tutorialOpen=false;return;}
  GUI.Label(new Rect(140,13,570,40),helpTitles[tutorialPage],new GUIStyle(label){fontSize=24,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter});
  TutorialIllustration();
  var body=new GUIStyle(label){wordWrap=true,fontSize=18};
  float measured=body.CalcHeight(new GUIContent(helpBodies[tutorialPage]),675)+12;
  bool hasImage=TutorialHasImage();float bodyHeight=hasImage?180:Mathf.Min(270,measured);
  float bodyY=hasImage?235:245-bodyHeight/2;
  float height=Mathf.Max(bodyHeight,measured);
  tutorialScroll=GUI.BeginScrollView(new Rect(40,bodyY,700,bodyHeight),tutorialScroll,new Rect(0,0,675,height));GUI.Label(new Rect(0,0,675,height),helpBodies[tutorialPage],body);GUI.EndScrollView();
  GUI.enabled=tutorialPage>0;if(GUI.Button(new Rect(45,435,145,36),"◀ 上一页")){tutorialPage--;tutorialScroll=Vector2.zero;}GUI.enabled=true;
  GUI.Label(new Rect(300,439,180,30),(tutorialPage+1)+" / "+helpTitles.Length,new GUIStyle(label){alignment=TextAnchor.MiddleCenter});
  if(GUI.Button(new Rect(590,435,145,36),tutorialPage==helpTitles.Length-1?"开始行动":"下一页 ▶")){if(tutorialPage==helpTitles.Length-1)tutorialOpen=false;else{tutorialPage++;tutorialScroll=Vector2.zero;}}
 }
}
