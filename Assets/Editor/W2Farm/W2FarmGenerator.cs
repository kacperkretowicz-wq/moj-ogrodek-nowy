using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Ember.SceneBuild;
using Ember.Quality.DepthRule;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Ember.W2Farm
{
    public sealed class W2Build : IDisposable
    {
        public Scene Scene;
        public W2FarmRoot Root;
        public JObject Plan, Manifest;
        public AssetRegistry Registry;
        internal W2TemporaryScene TemporaryScene;
        public readonly List<Object> Transient = new List<Object>();
        public IEnumerable<W2SceneItem> Items => Root.GetComponentsInChildren<W2SceneItem>(true);
        public void Dispose()
        {
            try { TemporaryScene?.Dispose(); }
            finally
            {
                foreach(var o in Transient) if(o&&!AssetDatabase.Contains(o)) Object.DestroyImmediate(o);
                Transient.Clear();
            }
        }
    }

    public static class W2FarmGenerator
    {
        public const string Data="Tools/SceneLoop/W2/Composition/";
        public const string ScenePath="Assets/Scenes/W2/W2Farma.unity";
        public const string PrefabPath="Assets/Scenes/W2/W2Farma.prefab";
        public const string Generated="Assets/Scenes/W2/Generated/";
        public static string Sha(string path)
        { using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant(); }
        public static Vector2 Project(double x,double y)=>new Vector2((float)((x-y)/2),(float)(-(x+y)/4));
        static Vector2 V(JToken t)=>new Vector2((float)t[0],(float)t[1]);

        [MenuItem("Tools/Ember/W2/Build separate scene and prefab")]
        public static void BuildMenu()
        {
            var previous=SceneManager.GetActiveScene();
            using(var built=Build())
            {
                var report=W2LayoutValidator.Check(built);
                if(!report.Pass) throw new InvalidOperationException(report.ToText());
                Persist(built,"Docs/Evidence/W2/backups/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff"));
            }
            if(previous.IsValid()&&previous.isLoaded) SceneManager.SetActiveScene(previous);
            Debug.Log("W2 zapisano: "+ScenePath+" oraz "+PrefabPath);
        }

        // Add a scene through the Editor API; the empty scaffold has its own path
        // before building, so a second Build never needs to save the first one.
        public static W2Build Build(bool validateLogic=true)
        {
            W2TemporaryScene.RequireSavedScenes();
            var text=File.ReadAllText(Data+"w2.plan.json");
            var registry=AssetRegistry.Parse(File.ReadAllText(Data+"w2.registry.json"));
            var manifest=JObject.Parse(File.ReadAllText(Data+"build.json"));
            if(Sha(Data+"w2.plan.json")!=(string)manifest["plan_sha256"]||Sha(Data+"w2.registry.json")!=(string)manifest["registry_sha256"])
                throw new InvalidOperationException("Niezgodny hash kompozycji W2; uruchom prepare.py");
            if(validateLogic)
            {
                var logic=PlanLogicValidator.Validate(text,registry);
                if(!logic.Pass) throw new InvalidOperationException(logic.ToText());
            }
            var contract=W2PlanContract.Validate(text,registry);
            if(!contract.Pass) throw new InvalidOperationException(contract.ToText());
            var previous=SceneManager.GetActiveScene();
            var temporary=W2TemporaryScene.CreateAdditive();
            var built=new W2Build { Plan=JObject.Parse(text),Manifest=manifest,Registry=registry,
                Scene=temporary.Scene,TemporaryScene=temporary };
            try
            {
                SceneManager.SetActiveScene(built.Scene);
                var root=new GameObject("W2 Farma (r9 na r8, osobna scena)").AddComponent<W2FarmRoot>();
                built.Root=root;root.seed=72026;root.sourcePlanSha256=(string)manifest["source_plan_sha256"];
                root.compositionSha256=(string)manifest["plan_sha256"];
                var painter=new W2SurfaceBuilder(built);
                // r17: polany w lesie i płot z przęseł-sprite'ów; bez wypełnionych rombów i linii proceduralnych.
                bool r17=W2R17.Is(built.Plan);
                painter.Ground();
                var roads=manifest["roads"];
                var roadContact=Sprite(root.transform,"Drogi W2 — mikrostyk",(string)roads["asset"],V(roads["center"])+new Vector2(.025f,-.02f),V(roads["size_u"]),PlanSceneBuilder.PathOrder-1);
                roadContact.sharedMaterial=W2SurfaceBuilder.ShadowMaterial(built);
                var road=Sprite(root.transform,"Drogi W2 — wspólny brzeg",(string)roads["asset"],V(roads["center"]),V(roads["size_u"]),PlanSceneBuilder.PathOrder);
                road.gameObject.isStatic=true;
                var plan=ScenePlan.Parse(text);
                // Reserve parents are metadata/ground, so their visible slots stay active.
                foreach(var o in plan.Objects.Where(o=>o.Type=="odblokowanie"))
                {
                    var item=Item(root.transform,o,registry);item.locked=true;
                    if(!r17) painter.Parcel(item.transform,o);
                }
                foreach(var o in plan.Objects.Where(o=>o.Draw)) Place(built,o);
                // Preserve all 36 protected identities, attached to their original beds.
                foreach(var o in plan.Objects.Where(o=>o.Type=="roslina"))
                {
                    var parent=built.Items.Single(i=>i.id==(string)o.Raw["parent"]);
                    var plant=Place(built,o);plant.transform.SetParent(parent.transform,true);
                    plant.gameObject.SetActive(false);
                }
                if(!r17) painter.Boundary(plan);
                root.phoneCamera=CameraFor(root.transform,built.Plan);
                root.ConfigurePhoneCamera();
                FinalizeWorldSorting(root);
                return built;
            }
            catch { built.Dispose(); throw; }
            finally { if(previous.IsValid()&&previous.isLoaded) SceneManager.SetActiveScene(previous); }
        }

        // W2 is a static composition. Keep the existing depth bands and Y order,
        // then resolve exact ties by semantic ID, never Unity's registration or
        // instance ID. Include the ungrouped fence meshes in the same ranking so
        // compressing orders cannot move the fence behind/in front of all actors.
        // Recompute from geometry, not current orders: validation must detect drift.
        internal static Dictionary<Component,int> WorldSortingOrders(W2FarmRoot root)
        {
            var entries=new List<(Component target,int depth,float y,string id,int part)>();
            foreach(var item in root.GetComponentsInChildren<W2SceneItem>(true))
            {
                var group=item.GetComponent<SortingGroup>();
                // The plan anchor is the object's feet/base. Shadow contact is
                // an artwork offset, so it must not reorder different variants
                // (including hidden flowers) relative to those feet.
                float groundY=item.transform.position.y;
                int depth=PlanSceneBuilder.DepthOrder(groundY);
                if(group) entries.Add((group,depth,groundY,item.id,0));
                else if(item.kind=="plot_rdzenia")
                {
                    var meshes=item.GetComponentsInChildren<MeshRenderer>(true);
                    for(int i=0;i<meshes.Length;i++)
                    {
                        var mesh=meshes[i];
                        // Boundary emits two rails, then two posts at depth + 1.
                        int offset=mesh.name=="Słupek"?1:0;
                        entries.Add((mesh,depth+offset,mesh.bounds.center.y,item.id,i));
                    }
                }
            }
            if(entries.Count>short.MaxValue-DepthRule.ActorBaseOrder+1)
                throw new InvalidOperationException("W2 przekracza zakres unikalnych sortingOrder.");
            return entries.OrderBy(e=>e.depth).ThenByDescending(e=>e.y)
                .ThenBy(e=>e.id,StringComparer.Ordinal).ThenBy(e=>e.part)
                .Select((e,i)=>(e.target,order:DepthRule.ActorBaseOrder+i))
                .ToDictionary(e=>e.target,e=>e.order);
        }

        static void FinalizeWorldSorting(W2FarmRoot root)
        {
            foreach(var entry in WorldSortingOrders(root))
                if(entry.Key is SortingGroup group) group.sortingOrder=entry.Value;
                else ((Renderer)entry.Key).sortingOrder=entry.Value;
            // All children, inactive protected flowers and boundary meshes now
            // exist. Commit the native group registry before returning a camera
            // that a caller can render immediately in this same Editor tick.
            SortingGroup.UpdateAllSortingGroups();
        }

        static W2SceneItem Item(Transform parent,PlanObject o,AssetRegistry registry)
        {
            var go=new GameObject(o.Id);go.transform.SetParent(parent,false);
            var entry=registry.Get(o.Registry);
            var anchor=entry?.Anchor=="stopy"?o.Feet:o.BaseCenter;
            go.transform.position=Project(anchor.X,anchor.Y);
            var item=go.AddComponent<W2SceneItem>();
            item.id=o.Id;item.kind=o.Type;item.registryId=o.Registry;item.sourceAsset=o.Asset;
            item.sourceGuid=o.Asset==null?null:AssetDatabase.AssetPathToGUID(o.Asset);
            item.footprint=new Rect((float)o.X,(float)o.Y,(float)o.W,(float)o.H);
            item.locked=(bool?)o.Raw?["zablokowany"]==true||o.State=="zamkniete";
            item.protectedObject=(bool?)o.Raw?["chroniony"]==true;
            item.landscapeGroup=(string)o.Raw?["strefa"]??(string)o.Raw?["gaj_w2"];
            item.proposedLevel=(int?)o.Raw?["poziom_propozycja_W7"]??(o.Id=="S"||(string)o.Raw?["rola_slotu"]=="pasieka_rezerwa"?(int?)o.Raw?["od_poziomu"]:null)??0;
            return item;
        }

        static W2SceneItem Place(W2Build built,PlanObject o)
        {
            var registry=built.Registry;
            var resolution=registry.Resolve(o,AssetGate.GeometryW1);
            if(!resolution.Ok) throw new InvalidOperationException(resolution.Error);
            var e=resolution.Entry;
            if((string)e.Metadata?["guid"]!=AssetDatabase.AssetPathToGUID(e.Sprite))
                throw new InvalidOperationException("Niezgodny GUID: "+e.Sprite);
            var item=Item(built.Root.transform,o,registry);
            var group=item.gameObject.AddComponent<SortingGroup>();
            SceneDepth.Actor(group,item.transform.position.y);
            var layers=(o.Raw?["warstwy_sprite"] as JArray)?.Select(t=>(string)t).ToArray()??Array.Empty<string>();
            bool greenhouse=o.Id=="GH"&&layers.Length==2;
            item.visual=Artwork(item.transform,"Visuals",greenhouse?layers[0]:e.Sprite,e,registry,0);
            if(greenhouse) Artwork(item.transform,"Glazing",layers[1],e,registry,1);
            string soil=o.Soil??(o.Type=="grzadka"?layers.FirstOrDefault(p=>p.Contains("bed-soil")):null);
            if(soil!=null) Artwork(item.transform,"Soil",soil,e,registry,-1);
            var spec=built.Manifest["shadows"]?[e.Id]??throw new InvalidOperationException("Brak cienia "+e.Id);
            var shadow=Sprite(built.Root.transform,o.Id+" ContactShadow",(string)spec["asset"],
                (Vector2)item.transform.position+V(spec["center"]),V(spec["size_u"]),PlanSceneBuilder.ShadowOrder);
            shadow.sharedMaterial=W2SurfaceBuilder.ShadowMaterial(built);
            shadow.gameObject.SetActive(o.Type!="roslina");
            item.contactShadow=shadow;item.shadowDarkening=(float)spec["darkening"];
            item.shadowCast=V(spec["cast"]);item.shadowContact=(Vector2)item.transform.position+V(spec["contact"]);
            // Keep shadows with hidden plants; they can be enabled by a future planting compositor.
            if(o.Type=="roslina") shadow.transform.SetParent(item.transform,true);
            if(W2R17.HasLevel(o.Raw))
            {
                // r17: poziom z katalogu odblokowań zapisany na tabliczce (także pary rabat, tunel, „Wkrótce”).
                item.proposedLevel=(int)o.Raw["poziom_tabliczki"];
                item.levelNumber=Artwork(item.transform,"Numer poziomu",W2R17.LevelAsset(o.Raw),e,registry,2);
            }
            else if(o.Raw?["rola_slotu"]?.ToString()=="tabliczka_lock_sign"||o.Raw?["rola_slotu"]?.ToString()=="tabliczka_targu")
            {
                var lot=built.Plan["layout_ogrodu"]["obiekty"].Single(l=>(string)l["id"]==(string)o.Raw["parent"]);
                int level=o.Raw?["rola_slotu"]?.ToString()=="tabliczka_targu"?2:(int)lot["poziom_propozycja_W7"];
                item.proposedLevel=level;
                // Same canvas, pivot and scale as the original board. No world
                // labels or dynamic font atlas, only the proposed level number.
                item.levelNumber=Artwork(item.transform,"Numer poziomu",Generated+"level-"+level+".png",e,registry,2);
            }
            if(o.Raw?["oczyszczanie"] is JObject removal)
            {
                item.removalKind=(string)o.Raw["rodzaj_przeszkody"];
                item.removalCost=(int)removal["koszt"]["monety"];
                item.removalSeconds=(int)removal["czas_s"];item.removalDay=(int)removal["od_dnia"];
                item.removalXp=(int)removal["nagroda"]["xp"];
                item.removalMaterial=((JObject)removal["nagroda"]["materialy"]).Properties().Single().Name;
                // Prices remain metadata for a later tap UI; no world badge.
            }
            return item;
        }

        static SpriteRenderer Artwork(Transform parent,string name,string path,RegistryEntry e,AssetRegistry registry,int order)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(!sprite) throw new InvalidOperationException("Brak zaimportowanego sprite'a: "+path);
            var sr=new GameObject(name,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            sr.transform.SetParent(parent,false);sr.sprite=sprite;SceneDepth.Local(sr,order);
            float scale=(float)(registry.UnitsPerPixel(e)*sprite.pixelsPerUnit);
            sr.transform.localScale=Vector3.one*scale;
            // Preserve importers; registry pivot is an instance offset only.
            sr.transform.localPosition=(Vector3)((sprite.pivot-new Vector2((float)e.PivotX*sprite.rect.width,(float)e.PivotY*sprite.rect.height))*(float)registry.UnitsPerPixel(e));
            return sr;
        }

        internal static SpriteRenderer Sprite(Transform parent,string name,string path,Vector2 center,Vector2 size,int order)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(!sprite) throw new InvalidOperationException("Brak sprite'a W2: "+path);
            var sr=new GameObject(name,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            sr.transform.SetParent(parent,false);sr.sprite=sprite;sr.transform.position=center;
            sr.transform.localScale=new Vector3(size.x*sprite.pixelsPerUnit/sprite.rect.width,size.y*sprite.pixelsPerUnit/sprite.rect.height,1);
            SceneDepth.Ground(sr,order);return sr;
        }

        static Camera CameraFor(Transform parent,JObject plan)
        {
            var camera=new GameObject("W2 Phone Camera").AddComponent<Camera>();camera.transform.SetParent(parent,false);
            var bounds=(JArray)plan["definicja_kadru"]["granice_rzutowane_XY_u"];
            // Source bounds use image Y-down; Unity is Y-up.
            camera.transform.position=new Vector3((float)(((double)bounds[0]+(double)bounds[2])/2),
                (float)(-((double)bounds[1]+(double)bounds[3])/2),-10);
            camera.orthographic=true;camera.orthographicSize=(float)(((double)bounds[3]-(double)bounds[1])/2);
            camera.aspect=1080f/2340;camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color32(172,210,118,255);
            camera.nearClipPlane=.1f;camera.farClipPlane=50;camera.allowHDR=false;camera.allowMSAA=false;
            return camera;
        }

        // All generated assets belong to W2. Existing results get a byte-for-byte
        // backup before any save; input scenes are neither opened nor saved here.
        public static void Persist(W2Build built,string backup)
        {
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i)!=built.Scene&&SceneManager.GetSceneAt(i).path==ScenePath)
                    throw new InvalidOperationException("Scena wynikowa W2 jest już otwarta; zamknij ją samodzielnie przed zapisem.");
            Directory.CreateDirectory(backup);
            foreach(var path in new[]{ScenePath,PrefabPath,Generated+"Meshes.asset"})
                foreach(var suffix in new[]{"",".meta"}) if(File.Exists(path+suffix))
                    File.Copy(path+suffix,Path.Combine(backup,Path.GetFileName(path)+suffix),false);
            string bundle=Generated+"Meshes.asset";
            // New meshes/materials are owned by this output bundle; old bundles
            // stay as versioned backups rather than being deleted/overwritten.
            if(File.Exists(bundle))
            {
                string target=Generated+"Meshes-"+Guid.NewGuid().ToString("N")+".asset";
                string error=AssetDatabase.MoveAsset(bundle,target);
                if(error!="") throw new IOException(error);
            }
            var transient=built.Transient.Where(o=>o&&!AssetDatabase.Contains(o)).ToArray();
            if(transient.Length>0)
            {
                AssetDatabase.CreateAsset(transient[0],bundle);
                foreach(var asset in transient.Skip(1)) AssetDatabase.AddObjectToAsset(asset,bundle);
                built.Transient.Clear();
            }
            var bundleAsset=AssetDatabase.LoadMainAssetAtPath(bundle);
            if(bundleAsset)AssetDatabase.SaveAssetIfDirty(bundleAsset);
            PrefabUtility.SaveAsPrefabAsset(built.Root.gameObject,PrefabPath,out bool success);
            if(!success||!EditorSceneManager.SaveScene(built.Scene,ScenePath)) throw new IOException("Nie zapisano W2");
        }
    }
}
