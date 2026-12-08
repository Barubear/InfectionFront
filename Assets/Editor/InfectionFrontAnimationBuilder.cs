using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class InfectionFrontAnimationBuilder
{
    private static readonly Dictionary<string, (int frames, float fps, bool loop)> Specs = new();
    static InfectionFrontAnimationBuilder()
    {
        Add("actors/player/IF_Player_Idle_Right_v01.png",4,4,true); Add("actors/player/IF_Player_Move_Right_v01.png",6,10,true);
        Add("actors/player/IF_Player_FireRifle_Right_v01.png",3,12,false); Add("actors/player/IF_Player_FireShotgun_Right_v01.png",3,10,false);
        Add("actors/player/IF_Player_Dash_Right_v01.png",3,12,false); Add("actors/player/IF_Player_Hurt_Right_v01.png",2,8,false);
        Add("actors/player/IF_Player_Death_Right_v01.png",5,6,false); Add("actors/player/IF_Player_MoveRifle_Right_v01.png",6,10,true);
        Add("actors/player/IF_Player_MoveShotgun_Right_v01.png",6,10,true); Add("actors/player/IF_Player_IdleShotgun_Right_v01.png",4,4,true);
        Add("actors/player/IF_Player_HurtShotgun_Right_v01.png",2,8,false);
        foreach (var t in new[]{"Common","Runner","Heavy","Boss"}) foreach(var a in new[]{"Idle","Move","Attack","Hurt","Death"})
        {
            int n=a=="Idle"?4:a=="Move"?6:a=="Attack"?(t=="Boss"?5:4):a=="Hurt"?2:(t=="Boss"?7:5);
            float fps=t=="Boss"?(a=="Idle"?3:a=="Move"?7:a=="Attack"?5:a=="Hurt"?8:4):t=="Common"?(a=="Idle"?4:a=="Move"?8:a=="Attack"?6:a=="Hurt"?8:6):t=="Runner"?(a=="Idle"?5:a=="Move"?12:a=="Attack"?8:a=="Hurt"?10:7):t=="Heavy"?(a=="Idle"?3:a=="Move"?6:a=="Attack"?5:a=="Hurt"?7:5):(a=="Idle"?3:a=="Move"?7:a=="Attack"?5:a=="Hurt"?8:4);
            Add($"actors/zombie/IF_Zombie_{t}_{a}_Right_v01.png",n,fps,a!="Death");
        }
        Add("effects/IF_FX_Muzzle_Rifle_v01.png",3,18,false); Add("effects/IF_FX_Muzzle_Shotgun_v01.png",3,18,false);
        Add("effects/IF_FX_Hit_v01.png",4,14,false); Add("effects/IF_FX_Dash_v01.png",4,16,false); Add("effects/IF_FX_LevelUp_v01.png",6,12,false); Add("effects/IF_FX_BossWarning_v01.png",4,4,true);
        Add("map/IF_Battle_Decor_v01.png",4,1,false); Add("ui/IF_UI_Button_v01.png",3,1,false); Add("ui/IF_UI_ProgressBar_v01.png",3,1,false);
    }
    private static void Add(string p,int f,float fps,bool loop)=>Specs[p]=(f,fps,loop);

    [MenuItem("Infection Front/Build Sprite Animations")]
    public static void Build()
    {
        var report=new List<string>(); int built=0;
        foreach(var kv in Specs)
        {
            string asset="Assets/assets/"+kv.Key; var (expected,fps,loop)=kv.Value;
            var sprites=AssetDatabase.LoadAllAssetsAtPath(asset).OfType<Sprite>().OrderBy(s=>s.rect.x).ToArray();
            if(sprites.Length!=expected){report.Add($"SKIP {kv.Key}: expected {expected} sprites, found {sprites.Length}");continue;}
            if(fps<=0){report.Add($"SKIP {kv.Key}: timing not defined");continue;}
            string output="Assets/Animations/"+Path.GetFileNameWithoutExtension(asset)+".anim";
            Directory.CreateDirectory("Assets/Animations");
            var clip=new AnimationClip { frameRate=fps, name=Path.GetFileNameWithoutExtension(asset) };
            var binding=EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite");
            var keys=new ObjectReferenceKeyframe[sprites.Length];
            for(int i=0;i<sprites.Length;i++) keys[i]=new ObjectReferenceKeyframe{time=i/fps,value=sprites[i]};
            AnimationUtility.SetObjectReferenceCurve(clip,binding,keys);
            var settings=AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime=loop; settings.loopBlend=false; AnimationUtility.SetAnimationClipSettings(clip,settings);
            AssetDatabase.DeleteAsset(output); AssetDatabase.CreateAsset(clip,output); built++;
        }
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        File.WriteAllLines("Assets/Animations/AnimationBuildReport.txt",new[]{"Built: "+built}.Concat(report));
        Debug.Log($"Infection Front animation build complete: {built} clips; {report.Count} skipped. See Assets/Animations/AnimationBuildReport.txt");
    }
}

