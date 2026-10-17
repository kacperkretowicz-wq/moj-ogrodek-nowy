using System.Collections;
using UnityEngine;

// A touch tool, independent of every resident. The native clip owns its pose and pour window.
public class GardenCareEffects : MonoBehaviour
{
    public NativeGarden garden;
    public Animator animator;
    public Transform rig,spout;
    public SpriteRenderer tool;
    public ParticleSystem stream;
    public GardenWaterImpact impacts;
    // Skala świata (mapa wg zdjęcia ustawia ją przy podpięciu rabat; 1 = ogród bez zmian).
    public float skala=1;
    public int WaterCycles {get;private set;}
    public int PourParticles {get;private set;}
    public bool IsPouring {get;private set;}
    int bedIndex; float cadence; int emitted;bool activeCycle;
    void Awake(){tool.enabled=false;stream.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
    public IEnumerator Water(int index)
    {
        bedIndex=index;emitted=0;cadence=0;IsPouring=false;activeCycle=true;
        rig.position=garden.beds[index].root.position+new Vector3(-.75f,1.35f,0)*skala;
        tool.sortingOrder=garden.beds[index].soil.sortingOrder+60;
        stream.GetComponent<ParticleSystemRenderer>().sortingOrder=tool.sortingOrder-1;
        tool.enabled=true;animator.Play("Watering",0,0);animator.Update(0);
        float deadline=Time.time+2.5f;
        do{yield return null;}while(Time.time<deadline&&animator.GetCurrentAnimatorStateInfo(0).normalizedTime<1);
        IsPouring=false;activeCycle=false;tool.enabled=false;WaterCycles++;
    }
    public void BeginPour(){if(!activeCycle)return;IsPouring=true;cadence=0;stream.Play();}
    public void EndPour(){IsPouring=false;}
    void Update()
    {
        if(!IsPouring||emitted>=10)return;
        cadence-=Time.deltaTime;
        while(cadence<=0&&emitted<10){EmitDrop(emitted++);cadence+=.055f;}
    }
    void EmitDrop(int index)
    {
        Vector3 to=GardenNavigation.World(GardenNavigation.Ground(garden.beds[bedIndex].root.position+Vector3.up*.25f*skala)+new Vector2((index%3-1)*.37f,(index/3%3-1)*.26f)*skala);
        Vector3 from=spout.position;const float lifetime=.36f;
        Vector3 gravity=new Vector3(0,-6,0)*skala;
        var particle=new ParticleSystem.EmitParams{position=from,velocity=(to-from-gravity*.5f*lifetime*lifetime)/lifetime,startLifetime=lifetime,startSize=.07f*skala,startColor=new Color(.68f,.87f,.94f,.92f)};
        stream.Emit(particle,1);PourParticles++;
        StartCoroutine(ImpactAfterFlight(to,garden.beds[bedIndex].soil.sortingOrder+7,lifetime));
    }
    IEnumerator ImpactAfterFlight(Vector3 point,int order,float delay){yield return new WaitForSeconds(delay);garden.RefreshBedVisual(bedIndex);impacts?.Emit(point,order);}
    void OnDisable(){IsPouring=false;activeCycle=false;if(tool)tool.enabled=false;if(stream)stream.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
}
