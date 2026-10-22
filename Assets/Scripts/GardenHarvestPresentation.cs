using System;
using UnityEngine;

// Jeden reprezentatywny plon dla szybkiej serii zbiorów. Zapasy są już zapisane przez
// NativeGarden; lot i suma przy ikonie nie przyznają żadnych przedmiotów.
[DisallowMultipleComponent]
public sealed class GardenHarvestPresentation : MonoBehaviour
{
    public const float Duration=.93f;
    NativeGarden garden;
    RectTransform root,icon,target;
    Canvas targetCanvas;
    UnityEngine.UI.Image image;
    Action<int> arrived;
    Vector2 start;
    float age=Duration;
    int count;
    bool listening;
    public int ActiveCount=>count>0&&age<Duration?1:0;
    public int Capacity=>1;
    public int Arrivals {get;private set;}
    public long ArrivedAmount {get;private set;}
    public Vector2 LastArrivalScreen {get;private set;}
    public RectTransform Target=>target;
    public RectTransform Flight=>icon;

    public void Configure(NativeGarden value)
    {
        Unsubscribe();Cancel();garden=value;
        if(!garden||!garden.hud)return;
        root=(RectTransform)garden.hud.transform;
        if(!icon){var go=new GameObject("Plon do Spiżarni · pula",typeof(RectTransform),typeof(UnityEngine.UI.Image));go.transform.SetParent(root,false);icon=(RectTransform)go.transform;icon.sizeDelta=new Vector2(64,76);image=go.GetComponent<UnityEngine.UI.Image>();image.preserveAspect=true;image.raycastTarget=false;go.SetActive(false);}
        if(!target)SetTarget(garden.journal&&garden.journal.basketButton?(RectTransform)garden.journal.basketButton.transform:(RectTransform)garden.tabs[0].transform,null);
        Subscribe();
    }
    public void SetTarget(RectTransform value,Action<int> onArrival)
    {target=value;var c=target?target.GetComponentInParent<Canvas>():null;targetCanvas=c?c.rootCanvas:null;arrived=onArrival;}
    void OnEnable()=>Subscribe();
    void Subscribe(){if(listening||!garden||!isActiveAndEnabled)return;garden.Harvested+=Harvested;listening=true;}
    void Unsubscribe(){if(listening&&garden)garden.Harvested-=Harvested;listening=false;}
    void OnDisable(){Unsubscribe();Cancel();}
    void OnDestroy(){Unsubscribe();if(icon)Destroy(icon.gameObject);}
    public void Cancel(){count=0;age=Duration;if(icon)icon.gameObject.SetActive(false);}
    void Harvested(int bed,int amount)
    {
        if(!isActiveAndEnabled||!garden||!icon||!target||amount<=0||bed<0||bed>=garden.beds.Length)return;
        // Jedna ikona reprezentuje serię; liczba w doku sumuje faktycznie zaakceptowane plony.
        if(ActiveCount>0){count=(int)Math.Min(int.MaxValue,(long)count+amount);return;}
        var b=garden.beds[bed];image.sprite=b.phases.Length>3?b.phases[3]:null;
        if(!image.sprite)return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,garden.gardenCamera.WorldToScreenPoint(b.root.position+Vector3.up*.6f),garden.hud.worldCamera,out start);
        age=0;count=amount;icon.anchoredPosition=start;icon.localScale=Vector3.one*.35f;icon.localRotation=Quaternion.identity;icon.gameObject.SetActive(true);
    }
    void LateUpdate()
    {
        if(ActiveCount==0)return;
        if(!garden||!root||!target||!target.gameObject.activeInHierarchy){Cancel();return;}
        age+=Time.unscaledDeltaTime;
        Vector2 screen=RectTransformUtility.WorldToScreenPoint(targetCanvas&&targetCanvas.renderMode!=RenderMode.ScreenSpaceOverlay?targetCanvas.worldCamera:null,target.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,screen,garden.hud.worldCamera,out var end);
        var spread=new Vector2(-24,64);var lifted=start+spread;
        if(age<.28f){float k=Mathf.Clamp01(age/.28f);icon.anchoredPosition=start+spread*Mathf.Sin(k*Mathf.PI*.5f);icon.localScale=Vector3.one*Mathf.Lerp(.35f,1,k);}
        else{float k=Mathf.Clamp01((age-.28f)/.65f),e=k*k;var control=(lifted+end)*.5f+Vector2.right*70;icon.anchoredPosition=(1-e)*(1-e)*lifted+2*(1-e)*e*control+e*e*end;icon.localScale=Vector3.one*Mathf.Lerp(1,.3f,e);icon.localRotation=Quaternion.Euler(0,0,Mathf.Sin(k*Mathf.PI)*12);}
        if(age<Duration)return;
        icon.anchoredPosition=end;LastArrivalScreen=RectTransformUtility.WorldToScreenPoint(garden.hud.renderMode==RenderMode.ScreenSpaceOverlay?null:garden.hud.worldCamera,icon.position);
        int amount=count;count=0;icon.gameObject.SetActive(false);Arrivals++;ArrivedAmount+=amount;arrived?.Invoke(amount);
    }
}
