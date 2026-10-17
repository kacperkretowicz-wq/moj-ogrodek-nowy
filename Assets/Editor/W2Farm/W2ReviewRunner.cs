using System;
using System.IO;
using System.Linq;
using Ember.SceneBuild;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Ember.W2Farm
{
    public static class W2ReviewRunner
    {
        // Keep the public measurement API usable by test assemblies without JSON plugins.
        [Serializable] public sealed class CoverageResult
        {
            public bool pass;
            public double empty_grass_pct;
            public int occupied_alpha_pixels;
            public int[] frame;
            public string method;
            public override string ToString()=>JsonUtility.ToJson(this);
        }
        [Serializable] public sealed class VisibilityResult
        {
            public int opaquePixels,obscuredPixels;
            public bool inFrame,westOfHouse;
            public override string ToString()=>JsonUtility.ToJson(this);
        }
        public static void Run()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("W2 Run wymaga osobnego Editora batchmode.");
            string output=Argument("-w2Out")??"/workspace/koordynacja/review/w2-budowa/odbior";
            try { Review(output);EditorApplication.Exit(0); }
            catch(Exception ex) { Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"ERROR.txt"),ex.ToString());Debug.LogException(ex);EditorApplication.Exit(1); }
        }
        static string Argument(string key)
        { var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:null; }
        static void Json(string path,object value)=>File.WriteAllText(path,JsonConvert.SerializeObject(value,Formatting.Indented)+"\n");
        static object CameraState(Camera camera)=>new {
            position=new[]{camera.transform.position.x,camera.transform.position.y,camera.transform.position.z},
            camera.orthographicSize,camera.aspect,sortMode=camera.transparencySortMode.ToString(),
            sortAxis=new[]{camera.transparencySortAxis.x,camera.transparencySortAxis.y,camera.transparencySortAxis.z}
        };
        static void SaveFrame(Camera camera,string path)
        { using(var image=new Captured(Render(camera,1080,2340)))File.WriteAllBytes(path,image.Texture.EncodeToPNG()); }

        public static void Review(string output)
        {
            Directory.CreateDirectory(output);
            using(var bootstrap=Bootstrap())ReviewScenes(output);
        }
        static W2TemporaryScene Bootstrap()
        {
            // Only a pristine, empty batch startup belongs to this runner.
            // Never adopt a user's untitled scene or infer ownership from !isDirty.
            var startup=SceneManager.GetActiveScene();
            if(Application.isBatchMode&&SceneManager.sceneCount==1&&string.IsNullOrEmpty(startup.path)&&
                !startup.isDirty&&startup.GetRootGameObjects().Length==0)
            {
                return W2TemporaryScene.SaveEmpty(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single));
            }
            return null;
        }
        static void ReviewScenes(string output)
        {
            object beforeCamera=null,savedCamera=null;
            int expectedNumbers=21;
            using(var built=W2FarmGenerator.Build())
            {
                bool r17=W2R17.IsBuilt(built);
                if(r17) expectedNumbers=W2R17.ExpectedSignNumbers(built).Length;
                var layout=W2LayoutValidator.Check(built);File.WriteAllText(Path.Combine(output,"LayoutValidator.json"),layout.ToJson());
                if(!layout.Pass) throw new InvalidOperationException(layout.ToText());
                var camera=built.Root.phoneCamera;
                beforeCamera=CameraState(camera);
                var coverage=Coverage(built);
                Json(Path.Combine(output,"gestosc.json"),coverage);
                // r17 (mapa wg zdjęcia): las wypełnia mapę jak na zdjęciu właściciela; pokrycie tylko raportujemy.
                if(!coverage.pass&&!r17) throw new InvalidOperationException("Pusta trawa poza 45–60%: "+coverage);
                using(var image=new Captured(Render(camera,1080,2340)))
                {
                    File.WriteAllBytes(Path.Combine(output,"telefon.png"),image.Texture.EncodeToPNG());
                    var visibility=Visibility(built,camera,image.Texture);
                    Json(Path.Combine(output,"stragan-widocznosc.json"),visibility);
                    if(visibility.obscuredPixels>0||visibility.opaquePixels<=100||!visibility.inFrame)
                        throw new InvalidOperationException("Stragan zasłonięty lub poza kadrem; zobacz stragan-widocznosc.json");
                }
                var center=camera.transform.position;float size=camera.orthographicSize,aspect=camera.aspect;
                // Całość includes every actual sprite alpha and all parcel surfaces,
                // without letting the large background dictate the camera bounds.
                var bounds=new Bounds(Vector3.zero,Vector3.zero);bool first=true;
                foreach(var item in built.Items.Where(i=>i.gameObject.activeInHierarchy))
                {
                    var bb=item.visual?W2LayoutValidator.Visible(item,built.Registry):new Bounds(item.transform.position,Vector3.one);
                    if(item.kind=="odblokowanie")
                    {
                        var r=item.footprint;bb=new Bounds(item.transform.position,Vector3.zero);
                        foreach(var p in new[]{W2FarmGenerator.Project(r.xMin,r.yMin),W2FarmGenerator.Project(r.xMax,r.yMin),W2FarmGenerator.Project(r.xMax,r.yMax),W2FarmGenerator.Project(r.xMin,r.yMax)})bb.Encapsulate(p);
                    }
                    if(first) { bounds=bb;first=false; } else bounds.Encapsulate(bb);
                }
                try
                {
                    camera.aspect=1080f/2340;camera.orthographicSize=Mathf.Max(bounds.size.y/2,bounds.size.x/camera.aspect/2)+1.2f;
                    camera.transform.position=new Vector3(bounds.center.x,bounds.center.y,-10);
                    using(var image=new Captured(Render(camera,1080,2340)))File.WriteAllBytes(Path.Combine(output,"calosc.png"),image.Texture.EncodeToPNG());
                }
                finally { camera.transform.position=center;camera.orthographicSize=size;camera.aspect=aspect; }
                W2FarmGenerator.Persist(built,Path.Combine(output,"backup"));
                savedCamera=CameraState(camera);
                SaveFrame(camera,Path.Combine(output,"telefon-saved.png"));
            }
            // Prove that the saved scene/prefab retain generated meshes, materials,
            // all protected identities and the original phone camera after reload.
            var previous=SceneManager.GetActiveScene();
            var reloaded=EditorSceneManager.OpenScene(W2FarmGenerator.ScenePath,OpenSceneMode.Additive);
            try
            {
                var root=reloaded.GetRootGameObjects().Single(g=>g.GetComponent<W2FarmRoot>());
                var camera=root.GetComponent<W2FarmRoot>().phoneCamera;
                var reloadedCamera=CameraState(camera);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(W2FarmGenerator.PrefabPath);
                if(!prefab) throw new IOException("Brak zapisanego prefabu W2");
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,reloaded);
                try
                {
                    var a=root.GetComponentsInChildren<W2SceneItem>(true);var b=instance.GetComponentsInChildren<W2SceneItem>(true);
                    if(a.Length!=b.Length||a.Count(i=>i.kind=="roslina")!=36||a.Any(i=>i.visual&&!i.contactShadow)||root.GetComponentsInChildren<MeshFilter>().Any(m=>!m.sharedMesh))
                        throw new InvalidOperationException("Reload sceny/prefabu utracił obiekty lub zasoby");
                    string Metadata(W2SceneItem[] items)=>string.Join("\n",items.OrderBy(i=>i.id,StringComparer.Ordinal).Select(i=>
                        i.id+"|"+i.proposedLevel+"|"+i.removalKind+"|"+i.removalCost+"|"+i.removalDay+"|"+i.removalSeconds+"|"+i.removalXp+"|"+i.removalMaterial));
                    int costs=a.Count(i=>i.removalBadge),prefabCosts=b.Count(i=>i.removalBadge);
                    if(!W2LayoutValidator.NoCostLabels(root.GetComponent<W2FarmRoot>())||
                        !W2LayoutValidator.NoCostLabels(instance.GetComponent<W2FarmRoot>())||Metadata(a)!=Metadata(b))
                        throw new InvalidOperationException("Reload sceny/prefabu utracił kontrakt przeszkód lub poziomy r9");
                    // Preserve the original failing sequence: instantiate the
                    // second hierarchy, deactivate it, then render the scene.
                    instance.SetActive(false);
                    SaveFrame(camera,Path.Combine(output,"telefon-reload.png"));
                    // Also render the instantiated prefab alone. Activation and
                    // group registration must not change the saved composition.
                    root.SetActive(false);
                    instance.SetActive(true);
                    var prefabCamera=instance.GetComponent<W2FarmRoot>().phoneCamera;
                    SaveFrame(prefabCamera,Path.Combine(output,"telefon-prefab.png"));
                    int numbers=a.Count(i=>i.levelNumber),prefabNumbers=b.Count(i=>i.levelNumber);
                    if(numbers!=expectedNumbers||prefabNumbers!=expectedNumbers||root.GetComponentsInChildren<TextMesh>(true).Length!=0||instance.GetComponentsInChildren<TextMesh>(true).Length!=0)
                        throw new InvalidOperationException("Reload sceny/prefabu zmienił liczby lub zachował etykiety tekstowe");
                    Json(Path.Combine(output,"reload.json"),new { pass=true,sceneItems=a.Length,prefabItems=b.Length,flowers=36,
                        numbers,prefabNumbers,costs,prefabCosts,beforeCamera,savedCamera,reloadedCamera,prefabCamera=CameraState(prefabCamera) });
                }
                finally { Object.DestroyImmediate(instance); }
            }
            finally
            {
                EditorSceneManager.CloseScene(reloaded,true);
                if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
            }
            Json(Path.Combine(output,"wynik-unity.json"),new { pass=true,scene=W2FarmGenerator.ScenePath,prefab=W2FarmGenerator.PrefabPath,render="Camera.Render, Built-in, 1080×2340",visualAcceptance="do oceny koordynatora" });
        }

        // Match the conservative PIL union: artwork and roads only. Ground
        // tints, text, shadows and the procedural core fence cannot fill grass.
        public static CoverageResult Coverage(W2Build built)
        {
            var camera=built.Root.phoneCamera;var background=camera.backgroundColor;
            var numbers=built.Items.SelectMany(i=>new Renderer[]{i.levelNumber,i.removalBadge}).Where(r=>r).ToArray();
            var hidden=built.Root.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&
                (!(r is SpriteRenderer)||r.sortingOrder==PlanSceneBuilder.GroundOrder||numbers.Contains(r)||r.sharedMaterial.shader.name=="Ember/W2/MultiplyShadow")).ToArray();
            Texture2D image=null;
            try
            {
                foreach(var r in hidden)r.enabled=false;
                camera.backgroundColor=Color.clear;
                image=Render(camera,1080,2340,true);
                int occupied=image.GetPixels32().Count(p=>p.a>=16);
                double empty=100.0*(1-occupied/(1080.0*2340));
                return new CoverageResult { pass=empty>=45&&empty<=60,empty_grass_pct=empty,
                    occupied_alpha_pixels=occupied,frame=new[]{1080,2340},
                    method="Camera.Render alfa >=16/255; bez cieni, tintów, tekstu i proceduralnego płotu rdzenia" };
            }
            finally
            {
                foreach(var r in hidden)if(r)r.enabled=true;
                camera.backgroundColor=background;if(image)Object.DestroyImmediate(image);
            }
        }

        public static Texture2D Render(Camera camera,int width,int height,bool preserveAlpha=false,
            bool updateSortingGroups=true,bool warmUp=true)
        {
            if(width<=0||height<=0)throw new ArgumentOutOfRangeException(nameof(width),"Rozmiar renderu musi być dodatni.");
            // Isolate the target scene without editing renderers in foreign scenes.
            ulong available=EditorSceneManager.CalculateAvailableSceneCullingMask();
            if(available==0)throw new InvalidOperationException("Brak wolnej maski sceny dla renderu W2.");
            var scene=camera.gameObject.scene;ulong sceneMask=EditorSceneManager.GetSceneCullingMask(scene);
            ulong cameraMask=camera.overrideSceneCullingMask;
            var active=RenderTexture.active;var previous=camera.targetTexture;
            var clearFlags=camera.clearFlags;bool msaa=camera.allowMSAA,hdr=camera.allowHDR;
            bool dynamicResolution=camera.allowDynamicResolution,srgbWrite=GL.sRGBWrite;
            float aspect=camera.aspect;Texture2D image=null;RenderTexture target=null;
            try
            {
                // Fix the readback contract instead of inheriting quality/HDR
                // defaults. The temporary RT has one sample and no mip chain.
                target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,1);
                image=new Texture2D(width,height,preserveAlpha?TextureFormat.RGBA32:TextureFormat.RGB24,false,false);
                EditorSceneManager.SetSceneCullingMask(scene,available);camera.overrideSceneCullingMask=available;
                camera.aspect=width/(float)height;camera.targetTexture=target;
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.allowMSAA=false;camera.allowHDR=false;camera.allowDynamicResolution=false;
                // Manual Camera.Render in the same Editor tick must not use a
                // stale group registry after Build, reload or prefab activation.
                // Diagnostics can skip both this update and the discarded frame
                // to compare consecutive captures without changing the world.
                if(updateSortingGroups)SortingGroup.UpdateAllSortingGroups();
                void Draw()
                {
                    RenderTexture.active=target;GL.sRGBWrite=target.sRGB;
                    GL.Clear(true,true,camera.backgroundColor);
                    camera.Render();
                }
                // Warm every new camera/RT equally, including reload and prefab
                // captures. r7's cold no-operation pair differed by 1 px / 1/255.
                // Both setup frames are discarded; this is not a retry-to-pass.
                if(warmUp) { Draw();Draw(); }
                Draw();RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,width,height),0,0,false);image.Apply(false,false);return image;
            }
            catch { if(image)Object.DestroyImmediate(image);throw; }
            finally
            {
                try
                {
                    camera.targetTexture=previous;camera.aspect=aspect;
                    camera.clearFlags=clearFlags;camera.allowMSAA=msaa;camera.allowHDR=hdr;
                    camera.allowDynamicResolution=dynamicResolution;
                    camera.overrideSceneCullingMask=cameraMask;EditorSceneManager.SetSceneCullingMask(scene,sceneMask);
                }
                finally
                {
                    try { if(target)RenderTexture.ReleaseTemporary(target); }
                    finally
                    {
                        // RT release/binding can change native GL state. Restore
                        // the caller's active RT first and sRGB write state last.
                        RenderTexture.active=active;GL.sRGBWrite=srgbWrite;
                    }
                }
            }
        }
        public static VisibilityResult Visibility(W2Build built,Camera camera,Texture2D full)
        {
            var stall=built.Items.Single(i=>i.id=="S");var entry=built.Registry.Get(stall.registryId);
            var others=built.Root.GetComponentsInChildren<Renderer>().Where(r=>r!=stall.visual&&r.enabled).ToArray();
            Texture2D isolated=null,source=null;int opaque=0,obscured=0;
            var bounds=W2LayoutValidator.Visible(stall,built.Registry);
            var lo=camera.WorldToViewportPoint(bounds.min);var hi=camera.WorldToViewportPoint(bounds.max);
            try
            {
                foreach(var r in others)r.enabled=false;
                isolated=Render(camera,full.width,full.height);
                source=new Texture2D(2,2,TextureFormat.RGBA32,false);source.LoadImage(File.ReadAllBytes(entry.Sprite));
                float upp=(float)built.Registry.UnitsPerPixel(entry);
                var origin=(Vector2)stall.transform.position-new Vector2((float)entry.PivotX*source.width,(float)entry.PivotY*source.height)*upp;
                var actual=full.GetPixels32();var expected=isolated.GetPixels32();
                for(int y=Mathf.Max(0,Mathf.FloorToInt(lo.y*full.height));y<Mathf.Min(full.height,Mathf.CeilToInt(hi.y*full.height));y++)
                for(int x=Mathf.Max(0,Mathf.FloorToInt(lo.x*full.width));x<Mathf.Min(full.width,Mathf.CeilToInt(hi.x*full.width));x++)
                {
                    var world=camera.ViewportToWorldPoint(new Vector3((x+.5f)/full.width,(y+.5f)/full.height,10));
                    float u=(world.x-origin.x)/(source.width*upp),v=(world.y-origin.y)/(source.height*upp),du=1f/source.width,dv=1f/source.height;
                    if(u<du||u>1-du||v<dv||v>1-dv||source.GetPixelBilinear(u,v).a<.999f||source.GetPixelBilinear(u-du,v).a<.999f||source.GetPixelBilinear(u+du,v).a<.999f||source.GetPixelBilinear(u,v-dv).a<.999f||source.GetPixelBilinear(u,v+dv).a<.999f)continue;
                    opaque++;int i=y*full.width+x;var a=actual[i];var b=expected[i];
                    if(Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)>6)obscured++;
                }
                return new VisibilityResult { opaquePixels=opaque,obscuredPixels=obscured,inFrame=lo.x>=0&&lo.y>=0&&hi.x<=1&&hi.y<=1,westOfHouse=stall.transform.position.x<built.Items.Single(i=>i.id=="G01").transform.position.x };
            }
            finally { foreach(var r in others)if(r)r.enabled=true;if(isolated)Object.DestroyImmediate(isolated);if(source)Object.DestroyImmediate(source); }
        }
        sealed class Captured : IDisposable
        {
            public readonly Texture2D Texture;
            public Captured(Texture2D texture) { Texture=texture; }
            public void Dispose()=>Object.DestroyImmediate(Texture);
        }
    }
}
