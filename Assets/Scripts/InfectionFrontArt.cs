using UnityEngine;
[CreateAssetMenu(menuName="Infection Front/Presentation Catalog")]
public class InfectionFrontArt : ScriptableObject {
 public Texture2D player, common, runner, heavy, boss, ground;
 public Texture2D[] battleGrounds=new Texture2D[4],nodeIcons=new Texture2D[5];
 public Texture2D bossMark;
 public Texture2D cover,strategyBackground,connection,titleLogo;
 public Vector4 titleLogoUV;
 public Vector4 connectionUV;
 public Sprite[] battleDecor;
 public Texture2D[] uiTextures;
 public Vector4[] uiUV;
 public Texture2D[] infectionFrames,nodeChangeFrames;
 public Vector4[] infectionFrameUV;
 public Sprite[] playerIdle,playerWalk,playerRun,playerHurt;
 public Sprite[] fxRifleMuzzle,fxShotgunMuzzle,fxBullet,fxPellet,fxDash,fxLevelUp,fxHit;
 public Vector4 fxDashCrop,fxLevelUpCrop;
 public Texture2D[] commonAnimationSheets;
 public Sprite[] commonIdle,commonWalk,commonAttack,commonHurt,commonDead;
 public Texture2D[] runnerAnimationSheets;
 public Sprite[] heavyIdle,heavyWalk,heavyAttack,heavyDead;
 public Sprite[] bossIdle,bossRun,bossAttack,bossHurt,bossDead;
 public Texture2D controlsGuide;
 public Texture2D resultVictory,resultDefeat;
 public Font uiFont;
 public AudioClip endingVictory,endingDefeat;
 public AudioClip combatMusic,interfaceMusic,bossWarning,enemyDeath,heavyAttackSound,runnerAttack,incomplete;
 public AudioClip music, rifle, shotgun, reload, hurt, death, dash, levelUp, extraction, victory, defeat;
}

