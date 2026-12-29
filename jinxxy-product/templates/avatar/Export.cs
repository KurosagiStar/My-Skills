#if UNITY_EDITOR
using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
static class CannonExport {
  [MenuItem("Tools/Cannon Export")] static void Go(){
    /* CAMBIA rutas y nombres */ const string R="Assets/!RoxxieVR/Cannon/"; var o="<salida>/"; Directory.CreateDirectory(o); string log="";
    AssetDatabase.SaveAssets();
    var files=AssetDatabase.FindAssets("",new[]{R.TrimEnd('/')}).Select(AssetDatabase.GUIDToAssetPath).Distinct().Where(p=>!AssetDatabase.IsValidFolder(p)&&p!=R+"Fbx/Cannon Body.asset").ToArray();
    foreach(var d in AssetDatabase.GetDependencies(R+"Cannon System.prefab",true).Where(p=>!p.StartsWith(R))) log+="externo "+d+"\n";
    var z=AssetDatabase.LoadAssetAtPath<Material>(R+"Materials/Zippo.mat"); log+="zippo "+z.shader.name+" error="+ShaderUtil.ShaderHasError(z.shader)+"\n";
    AssetDatabase.ExportPackage(files,o+"Cannon System.unitypackage",ExportPackageOptions.Default); log+="archivos "+files.Length+"\nOK";
    File.WriteAllText("Temp/cannon_export.txt",log); }
}
#endif
