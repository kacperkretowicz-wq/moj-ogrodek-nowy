using UnityEngine;

public class GardenButterfly : MonoBehaviour
{
    public NativeGarden garden;
    public Animator animator;
    public SpriteRenderer[] parts;
    // Skala świata (mapa wg zdjęcia; 1 = ogród bez zmian).
    public float skala=1;
    public bool IsSheltered {get;private set;}
    public int VisitCount {get;private set;}
    Vector3 start,target;float elapsed,duration=2;int nextBed;bool resting,retreating;float visibility=1;
    void Start(){if(!garden)garden=FindAnyObjectByType<NativeGarden>();transform.position=garden.beds[0].root.position+Vector3.up*1.4f*skala;ChooseFlower();}
    void ChooseFlower()
    {
        start=transform.position;bool found=false;
        for(int attempt=0;attempt<garden.beds.Length;attempt++){int index=(nextBed+attempt)%garden.beds.Length;var plant=garden.state.plants[index];if(!plant.planted||plant.growth<.62f)continue;
            target=garden.beds[index].flowers[2].transform.position+Vector3.up*.9f*skala;nextBed=(index+1)%garden.beds.Length;found=true;break;}
        if(!found)target=(skala==1?garden.halina.position:garden.beds[0].root.position)+new Vector3(1.5f,1.8f,0)*skala;
        duration=Mathf.Max(1.6f,Vector3.Distance(start,target)/(1.3f*skala));elapsed=0;resting=false;animator.SetBool("Flying",true);
    }
    void Update()
    {
        if(garden.IsRaining&&!retreating&&!IsSheltered){retreating=true;resting=false;start=transform.position;target=start+new Vector3(-3,2,0)*skala;elapsed=0;duration=.9f;animator.SetBool("Flying",true);}
        if(!garden.IsRaining&&IsSheltered){IsSheltered=false;retreating=false;ChooseFlower();}
        if(IsSheltered)return;
        elapsed+=Time.deltaTime;
        if(resting){transform.position=target+Vector3.up*Mathf.Sin(elapsed*3)*.035f*skala;if(elapsed>2.3f)ChooseFlower();}
        else{
            float k=Mathf.Clamp01(elapsed/duration),e=k*k*(3-2*k);Vector3 control=(start+target)*.5f+Vector3.up*.65f*skala;
            transform.position=(1-e)*(1-e)*start+2*(1-e)*e*control+e*e*target;
            Vector3 direction=target-start;float angle=Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90;
            transform.rotation=Quaternion.Lerp(transform.rotation,Quaternion.Euler(0,0,angle),Time.deltaTime*4);
            if(retreating){visibility=1-e;SetOpacity(visibility);}
            else{visibility=Mathf.MoveTowards(visibility,1,Time.deltaTime*2);SetOpacity(visibility);}
            if(k>=1){if(retreating){IsSheltered=true;SetOpacity(0);}else{VisitCount++;resting=true;elapsed=0;animator.SetBool("Flying",false);}}
        }
    }
    void SetOpacity(float value){foreach(var part in parts){var color=part.color;color.a=value;part.color=color;}}
}

