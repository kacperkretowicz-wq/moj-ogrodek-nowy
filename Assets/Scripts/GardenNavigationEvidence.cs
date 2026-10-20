using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class GardenNavigationEvidence : MonoBehaviour
{
    public string outputDirectory;
    NativeGarden garden;GardenNavigation navigation;string backup;Vector3 home;
    readonly List<string> checks=new();
    void Check(bool valid,string name){if(!valid)throw new System.Exception("Navigation validation failed: "+name);checks.Add(name);}
    IEnumerator Start()
    {
        garden=FindAnyObjectByType<NativeGarden>();navigation=garden.GetComponent<GardenNavigation>();
        backup=JsonUtility.ToJson(garden.state);home=garden.halina.position;Directory.CreateDirectory(outputDirectory);
        garden.ResetState();garden.RefreshState();garden.CloseSheet();
        for(int index=0;index<garden.beds.Length;index++){
            Vector3 target=garden.WateringPosition(index);var path=navigation.FindPath(home,target);
            Check(path!=null,"bed "+index+": route exists");
            Vector3 previous=home;
            foreach(var point in path){Check(navigation.IsClear(previous,point),"bed "+index+": segment avoids inflated bed footprints");previous=point;}
            Check(navigation.IsWalkable(target),"bed "+index+": work station has foot clearance");
            garden.state.plants[index].growth=.5f;garden.SelectBed(index);int water=garden.state.water;float moisture=garden.state.plants[index].moisture;
            garden.WaterSelected();bool observedWater=false,captured=false;float deadline=Time.time+30;
            while(garden.IsWorking&&Time.time<deadline){
                Check(navigation.IsWalkable(garden.halina.position),"bed "+index+": moving feet stay outside bed footprints");
                if(garden.halinaAnimator.GetCurrentAnimatorStateInfo(0).IsName("Water")){
                    observedWater=true;if(!captured){Capture("rabata_"+index+".png");captured=true;}
                }
                yield return null;
            }
            Check(!garden.IsWorking,"bed "+index+": work cycle completes");
            Check(observedWater,"bed "+index+": Water animator state observed");
            Check(garden.state.water==water,"bed "+index+": source watering remains free");
            Check(Mathf.Abs(garden.state.plants[index].moisture-moisture-30)<.3f,"bed "+index+": original moisture reward");
            Check(Vector3.Distance(home,garden.halina.position)<.01f,"bed "+index+": returns home");
        }
        // Keep a concise report; foot clearance was checked on every live movement frame.
        var report=new List<string>();foreach(var line in checks)if(!line.Contains("moving feet"))report.Add(line);
        File.WriteAllText(Path.Combine(outputDirectory,"validation.txt"),string.Join("\n",report)+"\nLive per-frame clearance checks: "+checks.FindAll(x=>x.Contains("moving feet")).Count);
        garden.state=JsonUtility.FromJson<UnityGardenSave>(backup);garden.RefreshState();garden.SelectBed(0);
        Debug.Log("NAVIGATION_VALIDATION_PASS all six beds");Destroy(this);
    }
    void Capture(string name)
    {
        var camera=garden.gardenCamera;var old=camera.targetTexture;var active=RenderTexture.active;
        var rt=new RenderTexture(540,960,24);var texture=new Texture2D(540,960,TextureFormat.RGB24,false);
        camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,540,960),0,0);texture.Apply();
        File.WriteAllBytes(Path.Combine(outputDirectory,name),texture.EncodeToPNG());camera.targetTexture=old;RenderTexture.active=active;rt.Release();Destroy(rt);Destroy(texture);
    }
}
