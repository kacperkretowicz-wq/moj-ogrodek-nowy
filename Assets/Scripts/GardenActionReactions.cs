using UnityEngine;
using UnityEngine.UI;

// Presentation follows successful garden actions. Effects never award or consume items.
public sealed class GardenActionReactions : MonoBehaviour
{
    [SerializeField] NativeGarden garden;
    [SerializeField] Sprite[] productIcons;
    [SerializeField] string[] species;
    [SerializeField] Material moteTemplate;
    // Skala świata (mapa wg zdjęcia; 1 = ogród bez zmian).
    public float skala=1;
    const int PoolSize=6;
    sealed class Reaction
    {
        public GameObject root;
        public ParticleSystem motes;
        public LineRenderer ring;
        public RectTransform toast;
        public CanvasGroup alpha;
        public Image icon;
        public Text label;
        public Text quality;
        public Vector3 point;
        public int bed=-1;
        public float age=2;
    }
    readonly Reaction[] pool=new Reaction[PoolSize];
    Material ringMaterial,particleMaterial;
    int next;
    bool initialized;
    public int PlayedCount {get;private set;}
    public int ActiveCount {get;private set;}
    public int Capacity => PoolSize;

    public void Configure(NativeGarden value,string[] ids,Sprite[] icons,Material template)
    {garden=value;species=ids;productIcons=icons;moteTemplate=template;}
    void OnEnable()
    {
        if(!garden)garden=GetComponent<NativeGarden>();
        garden.Planted+=Planted;garden.Harvested+=Harvested;garden.Watered+=Watered;
    }
    void Start()=>Initialize();
    void OnDisable()
    {
        if(garden){garden.Planted-=Planted;garden.Harvested-=Harvested;garden.Watered-=Watered;}
        foreach(var effect in pool)if(effect!=null){effect.age=2;if(effect.alpha)effect.alpha.alpha=0;if(effect.motes)effect.motes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);if(effect.ring)effect.ring.enabled=false;}
        ActiveCount=0;
    }
    void Initialize()
    {
        if(initialized)return;initialized=true;
        ringMaterial=new Material(Shader.Find("Sprites/Default"));
        // A serialized material keeps the shader in Android player builds.
        particleMaterial=moteTemplate?new Material(moteTemplate):new Material(Shader.Find("Sprites/Default"));
        for(int i=0;i<PoolSize;i++) {
            var effect=new Reaction();pool[i]=effect;
            effect.root=new GameObject("Odpowiedź rabatki · "+i);effect.root.transform.SetParent(transform,false);
            effect.ring=effect.root.AddComponent<LineRenderer>();effect.ring.sharedMaterial=ringMaterial;effect.ring.useWorldSpace=false;
            effect.ring.loop=true;effect.ring.positionCount=24;effect.ring.widthMultiplier=.023f;effect.ring.numCornerVertices=2;effect.ring.enabled=false;
            var dust=new GameObject("Nasiona i płatki · cząsteczki");dust.transform.SetParent(effect.root.transform,false);
            effect.motes=dust.AddComponent<ParticleSystem>();effect.motes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=effect.motes.main;main.playOnAwake=false;main.loop=false;main.duration=.8f;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.4f,.65f);main.startSize=new ParticleSystem.MinMaxCurve(.04f,.085f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.45f,1.15f);main.gravityModifier=.12f;main.maxParticles=12;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=effect.motes.emission;emission.enabled=false;var shape=effect.motes.shape;shape.enabled=false;
            var size=effect.motes.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
            var color=effect.motes.colorOverLifetime;color.enabled=true;var fade=new Gradient();fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,.55f),new GradientAlphaKey(0,1)});color.color=fade;
            var renderer=dust.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=particleMaterial;renderer.renderMode=ParticleSystemRenderMode.Billboard;
            effect.motes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var toast=new GameObject("Plon · komunikat "+i,typeof(RectTransform),typeof(CanvasGroup));toast.transform.SetParent(garden.hud.transform,false);
            effect.toast=(RectTransform)toast.transform;effect.toast.sizeDelta=new Vector2(190,46);effect.alpha=toast.GetComponent<CanvasGroup>();effect.alpha.alpha=0;effect.alpha.blocksRaycasts=false;effect.alpha.interactable=false;
            var icon=new GameObject("Oryginalny plon",typeof(RectTransform),typeof(Image));icon.transform.SetParent(toast.transform,false);effect.icon=icon.GetComponent<Image>();effect.icon.preserveAspect=true;effect.icon.raycastTarget=false;effect.icon.rectTransform.sizeDelta=new Vector2(38,38);effect.icon.rectTransform.anchoredPosition=new Vector2(-63,0);
            var label=new GameObject("Ilość",typeof(RectTransform),typeof(Text),typeof(Outline));label.transform.SetParent(toast.transform,false);effect.label=label.GetComponent<Text>();effect.label.font=garden.actionLabel.font;effect.label.fontStyle=FontStyle.Bold;effect.label.fontSize=24;effect.label.color=new Color(.35f,.23f,.14f);effect.label.alignment=TextAnchor.MiddleLeft;effect.label.raycastTarget=false;effect.label.rectTransform.sizeDelta=new Vector2(123,42);effect.label.rectTransform.anchoredPosition=new Vector2(20,0);var outline=label.GetComponent<Outline>();outline.effectColor=new Color(1,.96f,.83f,.95f);outline.effectDistance=new Vector2(1.3f,-1.3f);
            var quality=new GameObject("Jakość zebranego plonu",typeof(RectTransform),typeof(Text),typeof(Outline));quality.transform.SetParent(toast.transform,false);effect.quality=quality.GetComponent<Text>();effect.quality.font=garden.actionLabel.font;effect.quality.fontSize=14;effect.quality.fontStyle=FontStyle.Bold;effect.quality.color=effect.label.color;effect.quality.alignment=TextAnchor.MiddleLeft;effect.quality.raycastTarget=false;effect.quality.rectTransform.sizeDelta=new Vector2(140,22);effect.quality.rectTransform.anchoredPosition=new Vector2(28,-23);quality.GetComponent<Outline>().effectColor=new Color(1,.96f,.83f,.95f);quality.GetComponent<Outline>().effectDistance=new Vector2(1,-1);
        }
    }
    Sprite Product(int bed)
    {
        string id=garden.state.plants[bed].species;
        for(int i=0;i<species.Length&&i<productIcons.Length;i++)if(species[i]==id)return productIcons[i];
        return garden.beds[bed].phases[3];
    }
    void Planted(int bed)=>Play(bed,"Posadzone",garden.speciesCatalog.Find(garden.state.plants[bed].species)?.seedPacket,new Color(.79f,.65f,.34f),false);
    void Harvested(int bed,int amount)=>Play(bed,"+"+amount,Product(bed),new Color(1,.84f,.48f),true);
    void Watered(int bed)=>Play(bed,"Podlane",garden.waterIcon,new Color(.62f,.8f,.88f),false);
    void Play(int bed,string text,Sprite icon,Color color,bool harvest)
    {
        if(!isActiveAndEnabled||bed<0||bed>=garden.beds.Length)return;Initialize();
        // Rapid successive care/harvest on one bed should show the latest result.
        foreach(var earlier in pool)if(earlier.bed==bed&&earlier.age<1.3f){
            earlier.age=2;earlier.alpha.alpha=0;earlier.ring.enabled=false;
            earlier.motes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        var effect=pool[next++%PoolSize];effect.motes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        effect.age=0;effect.bed=bed;effect.point=garden.beds[bed].root.position+Vector3.up*.35f*skala;effect.root.transform.position=effect.point;
        int order=garden.beds[bed].soil.sortingOrder;effect.ring.sortingOrder=order+6;effect.ring.enabled=true;
        var renderer=effect.motes.GetComponent<ParticleSystemRenderer>();renderer.sortingOrder=order+90;
        var main=effect.motes.main;main.startColor=color;effect.motes.Play();
        for(int i=0;i<(harvest?8:5);i++){float angle=(20+i*140f/7)*Mathf.Deg2Rad;var emit=new ParticleSystem.EmitParams{position=effect.point+Vector3.up*.15f,velocity=new Vector3(Mathf.Cos(angle)*.65f,Mathf.Sin(angle)*.9f,0),startColor=color};effect.motes.Emit(emit,1);}
        effect.icon.sprite=icon;effect.icon.enabled=icon;effect.label.text=text;effect.quality.text=harvest?GardenCropInventory.QualityPlural(garden.LastHarvestQuality)+" plony":"";effect.alpha.alpha=1;PlayedCount++;
    }
    void LateUpdate()
    {
        if(!initialized||!garden||!garden.hud||!garden.gardenCamera)return;ActiveCount=0;
        foreach(var effect in pool){if(effect.age>=1.3f)continue;ActiveCount++;effect.age+=Time.unscaledDeltaTime;
            float k=Mathf.Clamp01(effect.age/.55f),radius=Mathf.Lerp(.12f,.88f,1-(1-k)*(1-k))*skala;
            for(int i=0;i<24;i++){float angle=i*Mathf.PI*2/24;effect.ring.SetPosition(i,new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius*.44f,0));}
            var color=new Color(1,.92f,.66f,(1-k)*.62f);effect.ring.startColor=effect.ring.endColor=color;effect.ring.enabled=k<1;
            var canvas=(RectTransform)garden.hud.transform;RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,garden.gardenCamera.WorldToScreenPoint(effect.point+Vector3.up*1.15f*skala),garden.hud.worldCamera,out var anchor);
            // Leave the existing crop-flight path clear; keep labels inside the canvas.
            anchor.x=Mathf.Clamp(anchor.x+(anchor.x<0?125:-125),canvas.rect.xMin+111,canvas.rect.xMax-111);
            float rise=Mathf.Clamp01(effect.age/.7f);effect.toast.anchoredPosition=anchor+Vector2.up*(28*(1-(1-rise)*(1-rise)));effect.toast.localScale=Vector3.one*Mathf.Lerp(.86f,1,Mathf.Clamp01(effect.age/.15f));
            effect.alpha.alpha=1-Mathf.Clamp01((effect.age-.85f)/.4f);
        }
    }
    void OnDestroy()
    {
        foreach(var effect in pool)if(effect!=null){if(effect.toast)Destroy(effect.toast.gameObject);if(effect.root)Destroy(effect.root);}
        if(ringMaterial)Destroy(ringMaterial);if(particleMaterial)Destroy(particleMaterial);
    }
}
