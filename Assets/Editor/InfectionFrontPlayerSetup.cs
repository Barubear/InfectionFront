using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

public static class InfectionFrontPlayerSetup
{
    [MenuItem("Infection Front/Create Player Object And Controller")]
    public static void Create()
    {
        const string folder="Assets/Animations";
        const string controllerPath=folder+"/Player.controller";
        if(!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets","Animations");
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if(controller==null) controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var sm=controller.layers[0].stateMachine;
        foreach(var state in sm.states) sm.RemoveState(state.state);
        string[] clips={
            "IF_Player_Idle_Right_v01","IF_Player_Dash_Right_v01","IF_Player_FireRifle_Right_v01","IF_Player_FireShotgun_Right_v01",
            "IF_Player_Hurt_Right_v01","IF_Player_HurtShotgun_Right_v01","IF_Player_Death_Right_v01",
            "IF_Player_IdleShotgun_Right_v01","IF_Player_MoveRifle_Right_v01","IF_Player_MoveShotgun_Right_v01"};
        AnimatorState idle=null;
        foreach(var clipName in clips)
        {
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>($"{folder}/{clipName}.anim");
            if(clip==null){Debug.LogWarning("Missing Player clip: "+clipName);continue;}
            var state=sm.AddState(clipName); state.motion=clip;
            if(clipName=="IF_Player_Idle_Right_v01") idle=state;
        }
        if(idle!=null) sm.defaultState=idle;
        controller.AddParameter("Moving",AnimatorControllerParameterType.Bool);
        controller.AddParameter("Weapon",AnimatorControllerParameterType.Int);
        controller.AddParameter("Action",AnimatorControllerParameterType.Int);
        EditorUtility.SetDirty(controller);
        var scene=SceneManager.GetActiveScene();
        var player=GameObject.Find("Player");
        if(player==null){player=new GameObject("Player"); Undo.RegisterCreatedObjectUndo(player,"Create Player");}
        player.transform.position=Vector3.zero;
        var sr=player.GetComponent<SpriteRenderer>() ?? Undo.AddComponent<SpriteRenderer>(player);
        var animator=player.GetComponent<Animator>() ?? Undo.AddComponent<Animator>(player);
        animator.runtimeAnimatorController=controller;
        var idleSprites=AssetDatabase.LoadAllAssetsAtPath("Assets/assets/actors/player/IF_Player_Idle_Right_v01.png");
        foreach(var o in idleSprites) if(o is Sprite sp && sp.name.EndsWith("_0")){sr.sprite=sp;break;}
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        Debug.Log("Player object and controller created with "+sm.states.Length+" animation states.");
    }
}
