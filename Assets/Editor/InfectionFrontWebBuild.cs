using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class InfectionFrontWebBuild {
 public static void Build(){
  PlayerSettings.companyName="Infection Front";PlayerSettings.productName="Infection Front";
  PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
  PlayerSettings.WebGL.decompressionFallback=false;
  PlayerSettings.WebGL.dataCaching=true;
  PlayerSettings.runInBackground=false;
  PlayerSettings.defaultWebScreenWidth=1280;PlayerSettings.defaultWebScreenHeight=720;
  var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
  var report=BuildPipeline.BuildPlayer(scenes,"Builds/Web",BuildTarget.WebGL,BuildOptions.None);
  if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Web build failed: "+report.summary.result);
  Debug.Log("WEB_BUILD_SUCCESS "+report.summary.totalSize);
 }
}
