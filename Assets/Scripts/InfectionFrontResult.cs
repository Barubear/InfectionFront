using UnityEngine;
public partial class InfectionFrontGame {
 bool endingPresented;float endingDelay;
 bool CampaignResultReady {get{return screen==Screen.Result&&endingPresented;}}
 void UpdateCampaignResult(float dt){
  if(screen!=Screen.Result||!ReplayDone||string.IsNullOrEmpty(terminal)||endingPresented)return;
  endingDelay+=dt;if(endingDelay<.35f)return;
  endingPresented=true;developerPanel=audioPanel=tutorialOpen=false;
  Sound(art?(terminal.StartsWith("VICTORY")?art.endingVictory:art.endingDefeat):null);
 }
 void DrawCampaignResult(){
  if(!CampaignResultReady)return;
  Box(0,0,960,540,new Color(0,0,0,.82f));
  GUI.ModalWindow(8104,new Rect(200,35,560,470),CampaignResultWindow,"",GUIStyle.none);
 }
 void CampaignResultWindow(int id){
  bool won=terminal.StartsWith("VICTORY");
  Box(0,0,560,470,new Color(.025f,.035f,.04f,.99f));
  Texture2D illustration=art?(won?art.resultVictory:art.resultDefeat):null;
  if(illustration)GUI.DrawTexture(new Rect(170,15,220,220),illustration,ScaleMode.ScaleToFit);
  var heading=new GUIStyle(title){alignment=TextAnchor.MiddleCenter};heading.normal.textColor=won?new Color(.9f,.8f,.45f):new Color(.95f,.4f,.35f);
  GUI.Label(new Rect(30,240,500,55),won?"城市重获新生":"防线已经沦陷",heading);
  GUI.Label(new Rect(35,300,490,55),won?"所有城市都已清理，感谢你守住了这片家园。":"感染吞噬了所有城市。再来一次，试试新的战术。",new GUIStyle(label){alignment=TextAnchor.MiddleCenter,wordWrap=true});
  GUI.Label(new Rect(35,354,490,32),"战役回合 "+turn+"    最终等级 Lv."+level,new GUIStyle(label){alignment=TextAnchor.MiddleCenter});
  if(Button(65,408,200,"再玩一次")){developerPanel=audioPanel=tutorialOpen=false;Reset();}
  if(Button(295,408,200,"退出游戏"))QuitGame();
 }
}
